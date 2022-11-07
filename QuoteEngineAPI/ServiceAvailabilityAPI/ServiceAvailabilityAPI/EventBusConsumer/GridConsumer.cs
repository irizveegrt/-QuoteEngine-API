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
using System.Diagnostics;
using System;
using RestSharp;
using EventBus.Messages.Core;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class GridConsumer : IConsumer<ConnectedToFiberBroadbandEvent>
    {
        private readonly QuoteRepository _quoteRepository;
        private readonly PimService _pimService;
        public GridConsumer(ILogger<NetworkIntelligenceConsumer> logger, IOptionsMonitor<ServerConfiguration> config, ISendEndpointProvider sendEndpointProvider,
            NetworkIntelligenceService networkIntelligenceService, QuoteRepository quoteRepository, PimService pimService)
        {
            _logger = logger; _config = config.CurrentValue; _sendEndpointProvider = sendEndpointProvider; _networkIntelligenceService = networkIntelligenceService; _pimService = pimService;
            Dependencies = new Dictionary<string, string>(){
                { "QE_Service", _config.QEUrl},
            };
            _quoteRepository = quoteRepository;
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandEvent> context)
        {
            _logger.LogInformation("GridConsumer.Consume ENTER { 0}", JsonConvert.SerializeObject(context));
            var SAresponse = new ConnectedToFiberBroadbandResponseEvent()
            {
                QuoteRequestId = context.Message.QuoteRequestId,
                QuoteRequestLocationID = context.Message.QuoteRequestLocationId
            };
        
            //var resultsNI =await _networkIntelligenceService.QueryNetworkIntelligenceApi(context.Message);
            //SAresponse._networkIntelligenceResponse = resultsNI;

            //if (resultsNI.Status=="success")
            //{
                var resultsBS = await _networkIntelligenceService.QueryBuildingSilverApi(context.Message);
                SAresponse._buildingSilverResponse = resultsBS;
            var isGrid = false;
                if(resultsBS != null && resultsBS.Status == "success")
            {
                foreach(var resultData in resultsBS.Body.results)
                {
                    if(resultData != null && resultData.provider == "GRANITE TELECOMMUNICATIONS LLC")
                    {
                        //success
                        _logger.LogInformation("GRID found");
                       isGrid = true;
                        break;
                    }
                }
            }
            // No BS mapped still continue with ebonded carrier if (resultsBS.Status == "success")
            //{

            //    await _carrierService.QueryEbondedVendors(context.Message);

            //}
            //}
            if (!isGrid)
            {
                // SET footprint failed status
                _logger.LogInformation("GRID not found");
                var productQuoteLocationId = context.Message.QuoteRequestLocationProductIds[0];
                await _quoteRepository.UpdateQuoteDetailStatus(productQuoteLocationId, QuoteDetailStatus.NotGridEligibleLocation.ToString());
            }
            else
            {
                // call PIM
                // PIM Call invocation: with Default Flag set with Cheapest product
                foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                {
                    _logger.LogInformation("calling PIM");
                    var _pimResponse = await _pimService.QueryPIMApiForGRID(context.Message, productId);
                    // 
                    //if (_pimResponse != null)
                    //    await _networkIntelligenceService.FindCheapestProduct(productId);
                }
            }
            //if (isGrid)
            //{

            //    //PIM Call invocation: with Default Flag set with Cheapest product 
            //    foreach (int productId in ebondedCarrierEvent.QuoteRequestLocationProductIds)
            //    {
            //        var _pimResponse = await _pimService.QueryPIMApiForBB(productId, marketType);
            //        if (_pimResponse != null)
            //            await _networkIntelligenceService.FindCheapestProduct(productId);
            //    }
            //}

            _logger.LogInformation("GridConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));


            // return data- but mostly for status changes.
            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseBBQueue));
            await provider.Send<ConnectedToFiberBroadbandResponseEvent>(SAresponse);

            await context.RespondAsync<MessageAccepted>( new { Value = $"Received: {context.Message.Id}" } );
        }

        #region Fields
        private readonly ILogger _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly CarriersService _carrierService;
        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        public static void AwakeDownstreamAPIs(ILogger<NetworkIntelligenceConsumer> _logger)
        {
            if (lastCallTimeStamp == null)
            {
                lastCallTimeStamp = DateTime.Now;
                callHealthCheckAPIS(_logger);
            }
            // great than 20 min  awaken APIs
            // _logger.LogInformation("Stop Watch Elapsed MS - " + stopWatch.ElapsedMilliseconds);
            // 60*1000 = 60000 ms = 1 min * 20 = 20 minutes.
            if (stopWatch.ElapsedMilliseconds > ((20) * (1000) * (60)))
            {
                lastCallTimeStamp = DateTime.Now;
                stopWatch.Restart();
                callHealthCheckAPIS(_logger);
            }
        }

        static void callHealthCheckAPIS(ILogger<NetworkIntelligenceConsumer> _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation("Starting call to awaken- " + key + " " + Dependencies[key]);

                    var client = new RestClient(Dependencies[key]);
                    var restRequest = new RestRequest("hc", Method.Get);

                    var restResponse = client.ExecuteAsync(restRequest);
                    var restResult = restResponse.Result;

                    if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        //success waking worked
                        _logger.LogInformation("Success awaken - " + key + " " + Dependencies[key]);
                    }
                    else
                    {
                        _logger.LogInformation("error calling awaken - " + key + " " + Dependencies[key]);
                    }
                }


            }
            catch (Exception e)
            {
                _logger.LogInformation("Error with awaken call ", e.Message.ToString());

            }
        }
    }
}
