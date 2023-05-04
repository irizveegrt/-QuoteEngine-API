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
using DomainQE.Models;
using Domain.Model;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class VocConsumer : IConsumer<ConnectedToFiberBroadbandEvent>
    {
        #region Fields
        private readonly ILogger _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly CarriersService _carrierService;
        private readonly QuoteRepository _quoteRepository;
        private readonly PimService _pimService;

        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        
        public VocConsumer(ILogger<NetworkIntelligenceConsumer> logger, IOptionsMonitor<ServerConfiguration> config, ISendEndpointProvider sendEndpointProvider,
            NetworkIntelligenceService networkIntelligenceService, QuoteRepository quoteRepository, CarriersService carrierService,PimService pimService)
        {
            _logger = logger; _config = config.CurrentValue; _sendEndpointProvider = sendEndpointProvider; _networkIntelligenceService = networkIntelligenceService;
            _carrierService = carrierService; _pimService = pimService;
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
            try
            {
                _logger.LogInformation("VOCConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));
                var SAresponse = new ConnectedToFiberBroadbandResponseEvent()
                {
                    QuoteRequestId = context.Message.QuoteRequestId,
                    QuoteRequestLocationID = context.Message.QuoteRequestLocationId
                };


                var resultsNI = await _networkIntelligenceService.QueryNetworkIntelligenceApi(context.Message);
                SAresponse._networkIntelligenceResponse = resultsNI;

                var isVoc = false;
                if (resultsNI.Status == "success")
                {
                    //foreach (var resultData in resultsNI.Body.Data.Broadband)
                    //{
                    //    if (resultData != null && resultData.provider == "GRANITE TELECOMMUNICATIONS LLC")
                    //    {
                    //        //success
                    //        _logger.LogInformation("GRID found");
                    //        isGrid = true;
                    //        break;
                    //    }
                    //}
                }

                if (!isVoc)
                {
                    // SET footprint failed status
                    _logger.LogInformation("VOC not found");

                    foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                        await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.NotVOCEligibleLocation.ToString());
                }
                else
                {
                    //Ebonded Carrier Service Call
                    await _carrierService.QueryEbondedVendors(context.Message);

                    #region pim - FindCheapeastProduct and cms invocation

                    //PIM Call invocation: with Default Flag set with Cheapest product 
                    foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                    {
                        QuoteServicableDB quoteProduct = await _quoteRepository.GetQuoteServiceByProductLocation(productId);
                        Product_DB product_voc = quoteProduct.product;

                        var _pimResponse = await _pimService.QueryForVOC(context.Message, productId, product_voc);
                        
                    }

                    // Todo: CMS API invocation : product Loop is inside QuerycmsApi
                    //var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForBroadBand(context.Message, true);

                    #endregion

                }


                _logger.LogInformation("VOCConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));


                // return data- but mostly for status changes.
                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseBBQueue));
                await provider.Send<ConnectedToFiberBroadbandResponseEvent>(SAresponse);

                await context.RespondAsync<MessageAccepted>(new { Value = $"Received: {context.Message.Id}" });
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (2AC2E9DF-7C59-4A21-94CE-4A2112747BE0) Unhandled Exception: {ex.Message}");
            }
        }

        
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
            catch (Exception ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (1C23A4C2-EBB2-47FB-A08E-572C562A4DF4) Awaken Call Exception: {ex.Message}");

            }
        }
    }
}
