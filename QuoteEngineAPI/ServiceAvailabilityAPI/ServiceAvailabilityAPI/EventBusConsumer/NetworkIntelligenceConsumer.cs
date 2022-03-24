#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using MassTransit;
using RestSharp;
using RestSharp.Authenticators;
using Core;
using Domain.Configuration;
using Domain.SAModel;
using Domain.SARepositories;
using EventBus.Messages.Events;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Services;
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
            int _quoteRequestLocationID = context.Message.QuoteRequestLocationId;
            var addresses = context.Message.Addresses;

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
