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
using EbondedCarrier.Services;
using System.Linq;
using ServiceAvailabilityAPI.Services;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class NetworkIntelligenceConsumer : IConsumer<ConnectedToFiberBroadbandEvent>
    {
        public NetworkIntelligenceConsumer(ILogger<NetworkIntelligenceConsumer> logger, IOptionsMonitor<ServerConfiguration> config, IPublishEndpoint publishEndpoint, 
            NetworkIntelligenceService networkIntelligenceService, CarriersService carrierService)
        {
            _logger = logger; _config = config.CurrentValue; _publishEndpoint = publishEndpoint; _networkIntelligenceService = networkIntelligenceService;
            _carrierService = carrierService;
        }

        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandEvent> context)
        {
            _logger.LogInformation("BroadbandServiceConsumer.Consume ENTER { 0}", JsonConvert.SerializeObject(context));
            var SAresponse = new ConnectedToFiberBroadbandResponseEvent()
            {
                QuoteRequestId = context.Message.QuoteRequestId,
                QuoteRequestLocationID = context.Message.QuoteRequestLocationId
            };
        
            var resultsNI =await _networkIntelligenceService.QueryNetworkIntelligenceApi(context.Message);
            SAresponse._networkIntelligenceResponse = resultsNI;

            if (resultsNI.Status=="success")
            {
                var resultsBS = await _networkIntelligenceService.QueryBuildingSilverApi(context.Message);
                SAresponse._buildingSilverResponse = resultsBS;

                // No BS mapped still continue with ebonded carrier if (resultsBS.Status == "success")
                {

                    await _carrierService.QueryEbondedVendors(context.Message);

                }
            }
            _logger.LogInformation("BroadbandServiceConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));


            // return data- but mostly for status changes.
            await _publishEndpoint.Publish(SAresponse);

            await context.RespondAsync<MessageAccepted>( new { Value = $"Received: {context.Message.Id}" } );
        }

        #region Fields
        private readonly ILogger _logger;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly CarriersService _carrierService;
        #endregion
    }
}
