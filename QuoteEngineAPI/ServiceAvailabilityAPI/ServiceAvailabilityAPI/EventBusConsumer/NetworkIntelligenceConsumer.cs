#region Using
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MassTransit;
using Domain.Configuration;
using EventBus.Messages.Events;
using NetworkIntelligence.Services;
using ServiceAvailabilityAPI.Repositories;
using QE.Business.Entities;
using Newtonsoft.Json;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class NetworkIntelligenceConsumer : IConsumer<ConnectedToFiberBroadbandEvent>
    {
        public NetworkIntelligenceConsumer(ILogger<NetworkIntelligenceConsumer> logger, IOptionsMonitor<ServerConfiguration> config, IPublishEndpoint publishEndpoint, NetworkIntelligenceService networkIntelligenceService)
        {
            _logger = logger; _config = config.CurrentValue; _publishEndpoint = publishEndpoint; _networkIntelligenceService = networkIntelligenceService;
        }

        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandEvent> context)
        {
            _logger.LogInformation("BroadbandServiceConsumer.Consume ENTER { 0}", JsonConvert.SerializeObject(context));

            int quoteRequestLocationId = context.Message.QuoteRequestLocationId; 

            var resultsNI =await _networkIntelligenceService.QueryNetworkIntelligenceApi(context.Message);
            if (resultsNI.Status=="success")
            {
                var resultsBS = await _networkIntelligenceService.QueryBuildingSilverApi(context.Message);
                if (resultsBS.Status == "success")
                {
                    await _networkIntelligenceService.QueryPIMApi(context.Message);
                }
            }
            _logger.LogInformation("BroadbandServiceConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));

            // TODO: this is just to test connectivity - it should be removed in future or refactored.
            await _publishEndpoint.Publish(new ConnectedToFiberBroadbandResponseEvent()
            {
                QuoteRequestLocationID = context.Message.QuoteRequestLocationId,
                QuoteRequestId = context.Message.QuoteRequestId,
                _networkIntelligenceResponse = resultsNI
            });

            await context.RespondAsync<MessageAccepted>( new { Value = $"Received: {context.Message.Id}" } );
        }

        #region Fields
        private readonly ILogger _logger;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        #endregion
    }
}
