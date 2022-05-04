using Domain.Configuration;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using System;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class DIAServiceEventConsumer : IConsumer<ServiceAvailabilityDIARequestEvent>
    {
        #region Fields
        private readonly ILogger<DIAServiceEventConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly DIAService _diaService;
        #endregion

        
        public DIAServiceEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
             IPublishEndpoint publishEndpoint,
            ILogger<DIAServiceEventConsumer> logger,
            DIAService diaService)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _diaService = diaService;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestEvent> context)
        {
            _logger.LogInformation("DIAServiceEventConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

            var returnEventData = new ServiceAvailabilityDIAResponseEvent()
            {
                QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
                QuoteRequestId = context.Message.QuoteRequesttId,
                QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
            };


            try
            {
               
                (ServiceAvailabilityDIAResponseEvent returnEventData1, MSPostResponse responseMSPost) = 
                    await _diaService.CallMSPostRfq(returnEventData, context.Message._msDiaRquest);

                returnEventData = returnEventData1;

                if (responseMSPost != null)
                {
                   //Get MS Calll
                    (ServiceAvailabilityDIAResponseEvent returnEventData2, int returnPartnerResponseId )= 
                        await _diaService.CallMSGetRfq(returnEventData, responseMSPost.rfqTrackNum);

                    returnEventData = returnEventData2;

                    if (returnPartnerResponseId>0 && returnEventData._msResponse!=null)
                    {
                        #region PIM Call
                        
                        returnEventData =await _diaService.GetPIMAPICall(returnEventData, returnPartnerResponseId);
                        
                        #endregion
                    }
                }

                //publish the response.
                await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);

                await context.RespondAsync<MessageAccepted>(new
                {
                    Value = $"Received: {context.Message.Id}"
                });

            }
            catch (Exception ex)
            {
                _logger.LogError("DIAServiceEventConsumer.Consume Exception {0} ", ex.Message);
            }
            finally
            {
                _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
            }

        }

        private async Task<(ServiceAvailabilityDIAResponseEvent,MSPostResponse)> CallMSPostRfq(ServiceAvailabilityDIAResponseEvent returnEventData, MSRequest msRequest)
        {
            MSPostResponse msPostResponse = null;
            int _quoteRequestLocationProductID = returnEventData.QuoteRequestLocationProductID;

            ServiceAvailabilityRequest _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = _quoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.RFQEasyQuote)
            };

            var requestId = await _diaRepository.SaveServiceAvailabilityRequest(_serviceRequest, msRequest.config);


            var requestBodyJson = JsonConvert.SerializeObject(msRequest);
            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

            var client = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };
            var request = new RestRequest("v2/rfqeasyquote", Method.Post).AddJsonBody(requestBodyJsonElement);

            _logger.LogInformation("calling: {0} ", _config.MasterStreamAPIUrl + "/v2/rfqeasyquote  " + requestBodyJson);

        MSPostCall: var responseMSPost = await client.ExecuteAsync(request);
            _logger.LogInformation("Response MasterStream Post Call : {0} " + responseMSPost.Content.ToString());

            if (responseMSPost.Content.ToString().Contains("Unauthorized use."))
            {
                _logger.LogInformation("Re-Trying MasterStream Post Call : {0} " + responseMSPost.Content.ToString());
                Thread.Sleep(1000);
                goto MSPostCall;
            }

            JObject resultObj = JsonConvert.DeserializeObject<JObject>(responseMSPost.Content.ToString());
            if (responseMSPost.Content.ToString().Contains("error"))
            {
                var _error = ((Newtonsoft.Json.Linq.JValue)resultObj["error"]).Value.ToString();
                //3 Save Response Error
                var responseErrorPartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(requestId, null, _error);

                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID,QuoteDetailStatus.RFQFail.ToString());


                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ" + _error;

                return (returnEventData, null);
            }
            else
            {
                msPostResponse = new MSPostResponse()
                {
                    rfqTrackNum = ((Newtonsoft.Json.Linq.JValue)resultObj["rfqTrackingNumber"]).Value.ToString(),
                    rfqId = Convert.ToInt32(((Newtonsoft.Json.Linq.JValue)resultObj["rfqId"]).Value.ToString()),
                    rfqNote = ((Newtonsoft.Json.Linq.JValue)resultObj["rfqNotes"]).Value.ToString(),
                    callRemaining = Convert.ToInt64(((Newtonsoft.Json.Linq.JValue)resultObj["callsRemaining"]).Value.ToString())
                };
                //3 Save Response
                var responsePartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(requestId, msPostResponse);

                return (returnEventData, msPostResponse);
            }



        }

        private async Task<(ServiceAvailabilityDIAResponseEvent, int)> CallMSGetRfq(ServiceAvailabilityDIAResponseEvent returnEventData, string _rfqTrackNum)
        {   
            int returnPartnerResponseId = -1;
            _logger.LogInformation("starting call to GET MS - DIA - RFQID: {0}", _rfqTrackNum);
            if(string.IsNullOrEmpty(_rfqTrackNum))
            {
                //error
                _logger.LogInformation("error RFQID not valid: {0}", _rfqTrackNum);
                throw new Exception("invalid RFQ ID sent into GET MS");
            }
            //1. Save Request
            var _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = returnEventData.QuoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.AllQuoteDetailsPlus)
            };
            var getRequestId = await _diaRepository.SaveServiceAvailabilityRequest(_serviceRequest, "", _rfqTrackNum.ToString());


            //TODO: implement retry logic - polling if needed.
            //Wait some seconds then retry
            var clientGetCall = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };

            var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);

        reTryMSGetCall:
            _logger.LogInformation("starting call to GET MS - DIA - before 20000 ms delay");
            _logger.LogInformation("calling: {0}", _useHardcodedAddress ? _localAddress + "/v2/allquotedetailsplus/" + _rfqTrackNum : _config.MasterStreamAPIUrl + "/v2/allquotedetailsplus/" + _rfqTrackNum);
            Thread.Sleep(20000);


            var responseGetCall = await clientGetCall.ExecuteAsync(requestGetCall);
            var strGetContent = responseGetCall.Content;

            returnPartnerResponseId = -1;
            if (strGetContent.Contains("error") || strGetContent.Contains("Unauthorized Access"))
            {
                //dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strContent);
                // JObject obj = JObject.Parse(dobj);
                _logger.LogInformation("starting call to GET MS - DIA - Error. Response --> " + strGetContent);
                goto reTryMSGetCall;
            }

            dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strGetContent);
            _logger.LogInformation("Response: " + strGetContent);
            if (dobj == null)
            {
                _logger.LogInformation("Invalid Response - null return");
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.GetQuoteDetailsFail.ToString());

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Invalid Response -null return ";
            }
            else
            {
                if ((string)dobj["rfqStatus"] == "Executing") //strContent.Contains("Executing"))
                {
                    _logger.LogInformation("Retry GET MS - DIA : rfqNum: " + _rfqTrackNum);
                    goto reTryMSGetCall;
                }
                else if ((string)dobj["rfqStatus"] == "Completed")
                {
                    if (strGetContent.Contains("No quotes returned."))
                    {
                        var _error = "No quotes returned.";
                        _logger.LogInformation("Completed call to GET MS DIA - No quotes Returned");

        }


    }

}