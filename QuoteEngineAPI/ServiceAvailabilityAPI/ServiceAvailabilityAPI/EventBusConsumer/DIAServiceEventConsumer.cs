using Domain.Configuration;
using Domain.SAModel;
using Domain.SARepositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using RestSharp.Authenticators;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class DIAServiceEventConsumer : IConsumer<ServiceAvailabilityDIARequestEvent>
    {

        private readonly ILogger<DIAServiceEventConsumer> _logger;
        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly bool _useHardcodedAddress = true;
        private readonly string _localAddress = "https://mam1.salestreamsoft.com/api/rest";
        public DIAServiceEventConsumer(ServiceAvailabilityRepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
             IPublishEndpoint publishEndpoint,
            ILogger<DIAServiceEventConsumer> logger)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestEvent> context)
        {
            //try
            //{
            int _quoteRequestLocationID = context.Message.QuoteRequestLocationID;
            QE.Business.Entities.MSRequest msRequest = context.Message._msDiaRquest;
            //1. Create a Request and Save Request
            ServiceAvailabilityRequest _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = _quoteRequestLocationID,
                RequestTypeID = Convert.ToInt32(MSRequestType.RFQEasyQuote)
            };

            var requestId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, msRequest.config).Result;


            //2. CALL Master stream with msRequest[POST CALL]
            //var client = new RestClient(_config.PartnerAPILinkUrl);
            //client.AddDefaultHeader("Connection","true");
            //var partnerRequest = new RestRequest()
            //    .AddJsonBody(msRequest);
            //
            //var result = 
            //        await client.PostAsync<MSRequest>(partnerRequest);


            var requestBodyJson = JsonConvert.SerializeObject(msRequest);
            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;
      
            var client = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };
            var request = new RestRequest("v2/rfqeasyquote", Method.Post);
            //var request = new RestRequest("ms1", Method.Post);
            request.AddJsonBody(requestBodyJsonElement);
            _logger.LogInformation("calling: {0}", _config.MasterStreamAPIUrl + "/v2/rfqeasyquote  " + requestBodyJson);
            var response = client.ExecuteAsync(request);
            var result = response.Result;


            JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.Content.ToString());

            if (resultObj.ContainsKey("error"))
            {
                var _error = ((Newtonsoft.Json.Linq.JValue)resultObj["error"]).Value.ToString();
                //3 Save Response Error
                var responseErrorPartnerId = _serviceAvailabilityRepository.SaveRFQEasyQuoteResponse(requestId, null, null, null, null, _error).Result;

                return;
            }

            long _rfqTrackNum = Convert.ToInt64(((Newtonsoft.Json.Linq.JValue)resultObj["rfqTrackingNumber"]).Value.ToString());
            int _rfqId = Convert.ToInt32(((Newtonsoft.Json.Linq.JValue)resultObj["rfqId"]).Value.ToString());
            string _rfqNote = ((Newtonsoft.Json.Linq.JValue)resultObj["rfqNotes"]).Value.ToString();
            long _callRemaining = Convert.ToInt64(((Newtonsoft.Json.Linq.JValue)resultObj["callsRemaining"]).Value.ToString());

            //3 Save Response
            var responsePartnerId = _serviceAvailabilityRepository.SaveRFQEasyQuoteResponse(requestId, _rfqTrackNum, _rfqId, _rfqNote, _callRemaining).Result;


            #region // CALL Master stream with msRequest[GET CALL]
            //1. Save Request
            _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = _quoteRequestLocationID,
                RequestTypeID = Convert.ToInt32(MSRequestType.AllQuoteDetailsPlus)
            };

            var getRequestId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, "", _rfqTrackNum.ToString()).Result;


            //2. Get Response from MasterStream (via PartnerApi)
            //WAIT FOR A 1.5 second.
            int returnPartnerResponseId = -1;

            //TODO: implement retry logic - polling if needed.
            //wait 5 seconds then retry
            //WAIT FOR A 1.5 second.
            var clientGetCall = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };
            var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            //var requestGetCall = new RestRequest("ms2/" + _rfqTrackNum + "/", Method.Get);
        reTryIT:
            _logger.LogInformation("starting call to GET MS - DIA - before 20000 ms delay");
            _logger.LogInformation("calling: {0}", _useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl + "/v2/allquotedetailsplus/" + _rfqTrackNum);
            Thread.Sleep(20000);


            var responseGetCall = clientGetCall.ExecuteAsync(requestGetCall);
            var resultGetCall = responseGetCall.Result;
            var strContent = resultGetCall.Content;//.Replace("\\\"class", "\\\"_class");

            returnPartnerResponseId = -1;
            dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strContent);
            _logger.LogInformation("Response: " + strContent);
            if(dobj == null)
            {
                _logger.LogInformation("Invalid Response - null return");
                return;
            }
            if ((string)dobj["rfqStatus"] == "Executing") //strContent.Contains("Executing"))
            {
                _logger.LogInformation("Starting call to GET MS - DIA - ReTry");
                goto reTryIT;
            }
            else if (strContent.Contains("error"))
            {
                _logger.LogInformation("starting call to GET MS - DIA - Error");
                var _error = (string)dobj["error"];

                //3 Save Response- Error
                returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, _quoteRequestLocationID, null, _error).Result;
            }
            else if ((string)dobj["rfqStatus"] == "Completed")
            {
                if (strContent.Contains("No quotes returned."))
                {
                    var _error = "No quotes returned.";
                    _logger.LogInformation("Completed call to GET MS DIA - No quotes Returned");
                    //3 Save Response- Error
                    returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, _quoteRequestLocationID, null, _error).Result;
                    var returnData = new ServiceAvailabilityDIAResponseEvent();

                    returnData._msResponse = null;
                    returnData.QuoteRequestLocationID = _quoteRequestLocationID;
                    await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnData);
                }
                else
                {
                    strContent = strContent.Replace("\"class", "\"_class");
                    var rootobject = JsonConvert.DeserializeObject<Rootobject>(strContent);

                    _logger.LogInformation("Completed call to GET MS DIA - Success");

                    returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, _quoteRequestLocationID, rootobject).Result;

                    //publish the response.
                    //TODO: normalize data into event structure.
                    var returnData = new ServiceAvailabilityDIAResponseEvent();

                    returnData._msResponse = rootobject;
                    returnData.QuoteRequestLocationID = _quoteRequestLocationID;
                    await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnData);
                }
               

            }

            #endregion


            await context.RespondAsync<MessageAccepted>(new
            {
                Value = $"Received: {context.Message.Id}"
            });
            //}
            //catch (Exception ex)
            //{
            //    _logger.LogError("ProductChangedConsumerError", ex.Message.ToString());
            //}

        }
    }
}
