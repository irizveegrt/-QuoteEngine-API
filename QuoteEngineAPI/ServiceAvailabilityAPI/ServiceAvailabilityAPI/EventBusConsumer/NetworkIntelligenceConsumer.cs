#region Using
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MassTransit;
using Domain.Configuration;
using ServiceAvailabilityAPI.Repositories;
using EventBus.Messages.Events;
using NetworkIntelligence.Models;
using NetworkIntelligence.Services;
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
            _logger.LogInformation("NetworkIntelligenceConsumer.Consume ENTER", context);


            int quoteRequestLocationId = context.Message.QuoteRequestLocationId;

            var results = await _networkIntelligenceService.QueryNetworkIntelligenceApi(context.Message);

            _logger.LogInformation("NetworkIntelligenceConsumer.Consume EXIT", results);

            // TODO: this is just to test connectivity - it should be removed in future or refactored.
            await _publishEndpoint.Publish(new ConnectedToFiberBroadbandResponseEvent()
            {
                QuoteRequestLocationID = context.Message.QuoteRequestLocationId,
                _networkIntelligenceResponse = results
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
