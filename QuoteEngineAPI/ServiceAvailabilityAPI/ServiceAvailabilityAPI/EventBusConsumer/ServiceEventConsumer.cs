using Core;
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
    public class ServiceEventConsumer : IConsumer<QuoteLocationProductEvent>
    {

        private readonly ILogger<ServiceEventConsumer> _logger;
        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;

        public ServiceEventConsumer(ServiceAvailabilityRepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
             IPublishEndpoint publishEndpoint,
            ILogger<ServiceEventConsumer> logger)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
        }

        public async Task Consume(ConsumeContext<QuoteLocationProductEvent> context)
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

            var client = new RestClient(_config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };
            var request = new RestRequest("v2/rfqeasyquote", Method.Post);
            request.AddJsonBody(requestBodyJsonElement);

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
            _logger.LogInformation("starting call to GET MS - DIA - before 1500 ms delay");
            Thread.Sleep(1500);
            //// var clientG = new RestClient(_config.PartnerAPILinkUrl);//+"?rfq_num="+_rfqTrackNum); 
            ////var partnerGetRequest = new RestRequest()
            ////        .AddParameter("rfq_num", _rfqTrackNum.ToString());

            ////var responseGet = client.ExecuteAsync(partnerGetRequest);

            ////var resultGet = responseGet.Result;
            
            var clientGetCall = new RestClient(_config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };

            var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);

            var responseGetCall = clientGetCall.ExecuteAsync(requestGetCall);
            var resultGetCall = responseGetCall.Result;
            string strContent = resultGetCall.Content;
            //strContent= strContent.Replace("\\\"class", "\\\"_class");
            strContent = strContent.Replace("\"class", "\"_class");
           

            int returnPartnerResponseId = -1;
            if (strContent.Contains("error"))
            {
                dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strContent);
                JObject obj = JObject.Parse(dobj);
                _logger.LogInformation("starting call to GET MS - DIA - error one first call");
                var _error = (string)obj["error"];
                returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, null, _error).Result;
            }
            else
            {
                //Rootobject rootobject = JsonConvert.DeserializeObject<Rootobject>(dobj);
                Rootobject rootobject = JsonConvert.DeserializeObject<Rootobject>(strContent);
                //3 Save Response
                if (rootobject.rfqStatus == "Completed")
                {
                    _logger.LogInformation("starting call to GET MS - DIA -sucess one first call");
                    returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, rootobject).Result;
                    //publish the response.
                    //TODO: normalize data into event structure.
                    await _publishEndpoint.Publish<QuoteLocationProductEvent>(rootobject);
                }
                else //Try again using Retry Patter via Polly framework
                {
                    //TODO: implement retry logic - polling if needed.
                    //wait 5 seconds then retry
                    //WAIT FOR A 1.5 second.
                    _logger.LogInformation("starting call to GET MS - DIA - before 5000 ms delay");
                    Thread.Sleep(5000);
                    // var clientG = new RestClient(_config.PartnerAPILinkUrl);//+"?rfq_num="+_rfqTrackNum); 
                    //partnerGetRequest = new RestRequest()
                    //        .AddParameter("rfq_num", _rfqTrackNum.ToString());

                    responseGetCall = clientGetCall.ExecuteAsync(requestGetCall);
                    resultGetCall = responseGetCall.Result;
                    strContent = resultGetCall.Content;//.Replace("\\\"class", "\\\"_class");
                    strContent = strContent.Replace("\"class", "\"_class");
                    

                    returnPartnerResponseId = -1;
                    if (strContent.Contains("error"))
                    {
                        dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strContent);
                        JObject obj = JObject.Parse(dobj);
                        _logger.LogInformation("starting call to GET second time MS - DIA - error");
                        var _error = (string)obj["error"];
                        returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, null, _error).Result;
                    }
                    else
                    {
                        rootobject = JsonConvert.DeserializeObject<Rootobject>(strContent);
                        //3 Save Response
                        if (rootobject.rfqStatus == "Completed")
                        {
                            _logger.LogInformation("starting call to GET MS second time - DIA - success");
                            returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, rootobject).Result;
                            //publish the response.
                            //TODO: normalize data into event structure.
                            await _publishEndpoint.Publish<QuoteLocationProductEvent>(rootobject);
                        }
                        else //return error - how to do this?
                        {
                            //return error
                            _logger.LogInformation("starting call to GET MS - DIA - error after second call");
                        }
                    }
                }
                #endregion
                //  await _publishEndpoint.Publish<QuoteLocationProductEvent>(_objPublish);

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
}
