using Core;
using Domain.Configuration;
using Domain.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
            try
            {
                int _quoteRequestLocationID = context.Message.QuoteRequestLocationID;
                var locationProduct = context.Message._msDiaRquest;

                //Create a Request and Save Request
                ServiceAvailabilityRequest _serviceRequest = new ServiceAvailabilityRequest()
                {  QuoteRequestLocationProductID = _quoteRequestLocationID };

                var requestId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, locationProduct.config).Result;


                //CALL Master stream.
                var client = new RestClient(_config.PartnerAPILinkUrl);
                MSRequest requestMS = new MSRequest();
                var partnerRequest = new RestRequest()
                    .AddJsonBody(requestMS);

                var response = client.PostAsync<object>(partnerRequest);
                var result = response.Result;

                var rfqId = result.ToString();


                // await productService.Publish(product);

                await context.RespondAsync<MessageAccepted>(new
                {
                    Value = $"Received: {context.Message.Id}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError("ProductChangedConsumerError", ex);
            }
        }
    }
}
