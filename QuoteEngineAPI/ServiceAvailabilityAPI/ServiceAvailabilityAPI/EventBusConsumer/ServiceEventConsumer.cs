using Core;
using Domain.Configuration;
using Domain.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class ServiceEventConsumer : IConsumer<QuoteLocationProductEvent>
    {
        
        private readonly ILogger<ServiceEventConsumer> _logger;
        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
        private readonly ServerConfiguration _config;


        public ServiceEventConsumer(ServiceAvailabilityRepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceEventConsumer> logger)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
        }

        public async Task Consume(ConsumeContext<QuoteLocationProductEvent> context)
        {
            //try
            //{
                int _quoteRequestLocationID = context.Message.QuoteRequestLocationID;
                var msRequest = context.Message._msDiaRquest;

                //1. Create a Request and Save Request
                ServiceAvailabilityRequest _serviceRequest = new ServiceAvailabilityRequest()
                {  QuoteRequestLocationProductID = _quoteRequestLocationID,
                   RequestTypeID= Convert.ToInt32(MSRequestType.RFQEasyQuote)
                };

                var requestId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, msRequest.config).Result;


                //2. CALL Master stream with msRequest
                var client = new RestClient(_config.PartnerAPILinkUrl);
                
                var partnerRequest = new RestRequest()
                    .AddJsonBody(msRequest);

                var response = client.PostAsync<object>(partnerRequest);
                var result = response.Result;
                
                    JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());
                    long _rfqTrackNum = Convert.ToInt64(((Newtonsoft.Json.Linq.JValue)resultObj["rfqTrackingNumber"]).Value.ToString());
                    int _rfqId = Convert.ToInt32(((Newtonsoft.Json.Linq.JValue)resultObj["rfqId"]).Value.ToString());
                    string _rfqNote = ((Newtonsoft.Json.Linq.JValue)resultObj["rfqNotes"]).Value.ToString();
                    long _callRemaining = Convert.ToInt64(((Newtonsoft.Json.Linq.JValue)resultObj["callsRemaining"]).Value.ToString());

                    //3 Save Response
                    var responsePartnerId = _serviceAvailabilityRepository.SaveRFQEasyQuoteResponse(requestId, _rfqTrackNum, _rfqId, _rfqNote, _callRemaining).Result;


                    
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
