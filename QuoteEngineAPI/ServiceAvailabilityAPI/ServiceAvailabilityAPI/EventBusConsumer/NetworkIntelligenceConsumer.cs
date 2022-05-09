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
<<<<<<< HEAD
                    //Process Ebonded Carriers
                    var carrier = _ebondedCarrierService.GetBroadbandResponseVendors();
                    var status = "";
                    //TODO: refactor to use dynamic logic
                    // CALL comcast and if pass continue otherwise fail out
                    if (carrier == "Comcast")
                    {
                        _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Comcast");
                        var cc_result = await _ebondedCarrierService.QueryComcastPrequal(context.Message);
                        SAresponse._carrierResponse = cc_result.PrequalResponse;
                        status = cc_result.Status;
                    }
                    else if (carrier == "Verizon")
                    {
                        _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Verizon");
                        var cc_result = await _ebondedCarrierService.QueryVerzionPrequal(context.Message);
                        SAresponse._carrierResponse = cc_result.PrequalResponse;
                        status = cc_result.Status;
                    }
                    else
                    {
                        _logger.LogInformation("BroadbandServiceConsumer.Consume No Carrier Calling PIM");
                        await _networkIntelligenceService.QueryPIMApi(context.Message);
                    }                             

                    if(SAresponse._carrierResponse != null)
                    {
                        _logger.LogInformation("BroadbandServiceConsumer.Consume Carrier call was  SUCCESS result: {0} ", status);
                        await _networkIntelligenceService.QueryPIMApi(context.Message);
                    }
                    else
                    {
                        _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Comcast Failed");
                    }
=======
                    await _carrierService.QueryEbondedVendors(context.Message);

>>>>>>> origin/SIT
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
