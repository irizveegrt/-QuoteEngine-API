#region Using
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MassTransit;
using Domain.Configuration;
using ServiceAvailabilityAPI.Repositories;
using EventBus.Messages.Events;
using NetworkIntelligence.Services;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class NetworkIntelligenceConsumer : IConsumer<ConnectedToFiberBroadbandEvent>
    {
        public NetworkIntelligenceConsumer(ILogger<NetworkIntelligenceConsumer> logger, IOptionsMonitor<ServerConfiguration> config, IPublishEndpoint publishEndpoint, NetworkIntelligenceService networkIntelligenceService, NetworkIntelligenceRepository networkIntelligenceRepository)
        {
            _logger = logger; _config = config.CurrentValue; _publishEndpoint = publishEndpoint; _networkIntelligenceService = networkIntelligenceService;  _serviceAvailabilityRepository = networkIntelligenceRepository;
        }

        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandEvent> context)
        {
            string _quoteRequestLocationID = context.Message.QuoteRequestLocationId;
            var addresses = context.Message.Locations;

            await _networkIntelligenceService.QueryNetworkIntelligenceApi(context.Message);

            await context.RespondAsync<MessageAccepted>( new { Value = $"Received: {context.Message.Id}" } );
        }

        #region Fields
        private readonly ILogger _logger;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly NetworkIntelligenceRepository _serviceAvailabilityRepository;
        #endregion
    }
}
