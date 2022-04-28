//using System.Collections.Generic;
//using System.Threading.Tasks;
//using Microsoft.Extensions.Logging;
//using Microsoft.Extensions.Options;
//using MassTransit;
//using Domain.Configuration;
//using EventBus.Messages.Events;
//using EbondedCarrier.Services;
//using ServiceAvailabilityAPI.Repositories;
//using QE.Business.Entities;



//namespace ServiceAvailabilityAPI.EventBusConsumer
//{
//    public class ComcastConsumer : IConsumer<ConnectedToFiberBroadbandEvent>
//    {
//		private readonly ILogger _logger;
//		private readonly ServerConfiguration _config;
//		private readonly IPublishEndpoint _publishEndpoint;
//		private readonly EbondedCarrierService _EbondedCarrierService;

//		public ComcastConsumer(ILogger<ComcastConsumer> logger, IOptionsMonitor<ServerConfiguration> config, IPublishEndpoint publishEndpoint, EbondedCarrierService EbondedCarrierService)
//        {
//				_logger = logger; _config = config.CurrentValue; _EbondedCarrierService = EbondedCarrierService; _publishEndpoint = publishEndpoint; 
//		}

//        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandEvent> context)
//        {
//            _logger.LogInformation("EbondedCarrierEvent.Consume ENTER", context);

//            int quoteRequestLocationId = context.Message.QuoteRequestLocationId; 

//            var resultsComcast = await _EbondedCarrierService.QueryComcastPrequal(context.Message);

//            _logger.LogInformation("EbondedCarrierEvent.Consume EXIT", context);

//            // TODO: this is just to test connectivity - it should be removed in future or refactored.
//            await _publishEndpoint.Publish(new ConnectedToFiberBroadbandResponseEvent()
//            {
//                QuoteRequestLocationID = context.Message.QuoteRequestLocationId,
//                _carrierComcastResponse = resultsComcast
//            });

//            await context.RespondAsync<MessageAccepted>(new { Value = $"Received: {context.Message.Id}" });
//        }

//    }
//}
