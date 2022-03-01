using Domain.Configuration;
using Domain.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
                int quoteRequestLocationID = context.Message.QuoteRequestLocationID;

                var locationProduct = context.Message._msDiaRquest;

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
