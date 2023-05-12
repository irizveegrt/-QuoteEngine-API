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
using Domain.Model;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class NetworkIntelligenceConsumer : IConsumer<ConnectedToFiberBroadbandEvent>, IConsumer<ConnectedToFiberBroadbandHPEvent>
    {
        public NetworkIntelligenceConsumer(ILogger<NetworkIntelligenceConsumer> logger, IOptionsMonitor<ServerConfiguration> config, ISendEndpointProvider sendEndpointProvider, 
            NetworkIntelligenceService networkIntelligenceService, CarriersService carrierService, PimService pimService, CmsService cmsService)
        {
            _logger = logger; 
            _config = config.CurrentValue; 
            _sendEndpointProvider = sendEndpointProvider; 
            _networkIntelligenceService = networkIntelligenceService;
            _carrierService = carrierService;
            _pimService = pimService;
            _cmsService = cmsService;


            Dependencies = new Dictionary<string, string>(){
                { "QE_Service", _config.QEUrl},
            };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandHPEvent> context)
        {
            try
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));
                var SAresponse = new ConnectedToFiberBroadbandResponseEvent()
                {
                    QuoteRequestId = context.Message.QuoteRequestId,
                    QuoteRequestLocationID = context.Message.QuoteRequestLocationId
                };

                var resultsNI = await _networkIntelligenceService.QueryNetworkIntelligenceApi(context.Message);
                SAresponse._networkIntelligenceResponse = resultsNI;

                var marketType = await _networkIntelligenceService.QueryBBMarketType(context.Message.Locations.Zip);

                if (resultsNI.Status == "success")
                {
                    var resultsBS = await _networkIntelligenceService.QueryBuildingSilverApi(context.Message, "BROADBAND");
                    SAresponse._buildingSilverResponse = resultsBS;

                    // No BS mapped still continue with ebonded carrier if (resultsBS.Status == "success")
                    {

                        await _carrierService.QueryEbondedVendors(context.Message);

                        #region pim - FindCheapeastProduct and cms invocation

                        //PIM Call invocation: with Default Flag set with Cheapest product 
                        foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                        {
                            var _pimResponse = await _pimService.QueryForBB(context.Message, productId, marketType);
                            if (_pimResponse != null)
                                await _networkIntelligenceService.FindCheapestProduct(productId);
                        }


                        // CMS API invocation : product Loop is inside QuerycmsApi
                        var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForBroadBand(context.Message, true);

                        #endregion


                    }
                }
                _logger.LogInformation("BroadbandServiceConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));


                // return data- but mostly for status changes.
                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseBBQueue));
                await provider.Send<ConnectedToFiberBroadbandResponseEvent>(SAresponse);

                await context.RespondAsync<MessageAccepted>(new { Value = $"Received: {context.Message.Id}" });
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (2f5dd8d9-58e8-44d5-8786-baac5a60daa9) Unhandled Null Reference Exception: {ex.Message} | Stack tace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (debcaeeb-c979-4bf1-955d-9822cc6541e4) Unhandled Exception: {ex.Message}");
            }
        }

        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandEvent> context)
        {
            try
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));
                var SAresponse = new ConnectedToFiberBroadbandResponseEvent()
                {
                    QuoteRequestId = context.Message.QuoteRequestId,
                    QuoteRequestLocationID = context.Message.QuoteRequestLocationId

                };

                var resultsNI = await _networkIntelligenceService.QueryNetworkIntelligenceApi(context.Message);
                SAresponse._networkIntelligenceResponse = resultsNI;


                var marketType = await _networkIntelligenceService.QueryBBMarketType(context.Message.Locations.Zip);

                if (resultsNI.Status == "success")
                {
                    var resultsBS = await _networkIntelligenceService.QueryBuildingSilverApi(context.Message, "BROADBAND");
                    SAresponse._buildingSilverResponse = resultsBS;

                    // No BS mapped still continue with ebonded carrier if (resultsBS.Status == "success")
                    {

                        await _carrierService.QueryEbondedVendors(context.Message);

                        #region pim - FindCheapeastProduct and cms invocation

                        //PIM Call invocation: with Default Flag set with Cheapest product 
                        foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                        {
                            var _pimResponse = await _pimService.QueryForBB(context.Message, productId, marketType);
                            if (_pimResponse != null)
                                await _networkIntelligenceService.FindCheapestProduct(productId);
                        }


                        // CMS API invocation : product Loop is inside QuerycmsApi
                        var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForBroadBand(context.Message, true);

                        #endregion
                    }
                }
                _logger.LogInformation("BroadbandServiceConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));


                // return data- but mostly for status changes.
                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseBBQueue));
                await provider.Send<ConnectedToFiberBroadbandResponseEvent>(SAresponse);


                await context.RespondAsync<MessageAccepted>(new { Value = $"Received: {context.Message.Id}" });
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (6661ffd5-f495-41f9-aa24-b8f41e56c97d) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (639c23a3-2f4a-47af-b4f8-609dccca06d2) Broadnad Unhanlded Exception: {ex.Message}");
            }
        }


        #region Fields
        private readonly ILogger _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly CarriersService _carrierService;
        private readonly PimService _pimService;
        private readonly CmsService _cmsService;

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
                    _logger.LogInformation("Starting call to awaken - " + key + " " + Dependencies[key]);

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
                        _logger.LogInformation("Error calling awaken - " + key + " " + Dependencies[key]);
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (9ed5b25c-305f-4aca-bf47-1cc4354b6460) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (eb8650e8-3903-47d8-b791-953735441547) Awaken Call Exception: {ex.Message}");
            }
        }
    }
}
