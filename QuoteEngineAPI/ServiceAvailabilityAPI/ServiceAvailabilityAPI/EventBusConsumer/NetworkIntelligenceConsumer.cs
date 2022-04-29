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
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class NetworkIntelligenceConsumer : IConsumer<ConnectedToFiberBroadbandEvent>
    {
        public NetworkIntelligenceConsumer(ILogger<NetworkIntelligenceConsumer> logger, IOptionsMonitor<ServerConfiguration> config, IPublishEndpoint publishEndpoint, NetworkIntelligenceService networkIntelligenceService, EbondedCarrierService ebondedCarrierService)
        {
            _logger = logger; _config = config.CurrentValue; _publishEndpoint = publishEndpoint; _networkIntelligenceService = networkIntelligenceService;
            _ebondedCarrierService = ebondedCarrierService;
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
                    //Process Ebonded Carriers

                    //TODO: refactor to use dynamic logic
                    // CALL comcast and if pass continue otherwise fail out
                    _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Comcast");
                    var cc_result = await _ebondedCarrierService.QueryComcastPrequal(context.Message);
                    SAresponse._carrierComcastResponse = cc_result.PrequalResponse;

                   // var comcastData = cc_result?.ToList();
                    if(cc_result != null)// && comcastData.Count > 0)
                    {
                        _logger.LogInformation("BroadbandServiceConsumer.Consume  Comcast call was  SUCCESS result: {0} ",cc_result.Status);
                        await _networkIntelligenceService.QueryPIMApi(context.Message);
                    }
                    else
                    {
                        _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Comcast Failed");
                    }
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
        private readonly EbondedCarrierService _ebondedCarrierService;
        #endregion
    }
}
