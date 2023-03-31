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
            try
            {
                _logger.LogInformation("GridConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));
                var SAresponse = new ConnectedToFiberBroadbandResponseEvent()
                {
                    QuoteRequestId = context.Message.QuoteRequestId,
                    QuoteRequestLocationID = context.Message.QuoteRequestLocationId
                };


                var resultsBS = await _networkIntelligenceService.QueryBuildingSilverApi(context.Message, "GRID");
                SAresponse._buildingSilverResponse = resultsBS;
                var isGrid = false;
                if (resultsBS != null && resultsBS.Status == "success")
                {
                    foreach (var resultData in resultsBS.Body.results)
                    {
                        if (resultData != null && resultData.provider == "GRANITE TELECOMMUNICATIONS LLC")
                        {
                            //success
                            _logger.LogInformation("GRID found");
                            isGrid = true;
                            break;
                        }
                    }
                }

                if (!isGrid)
                {
                    // SET footprint failed status
                    _logger.LogInformation("GRID not found");
                    
                    foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                        await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.NotGridEligibleLocation.ToString());
                }
                else
                {
                    // PIM Call invocation: Granite Grid
                    foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                    {
                        _logger.LogInformation("calling PIM");

                        QuoteServicableDB quoteProduct = await _quoteRepository.GetQuoteServiceByProductLocation(productId);
                        Product_DB product_grid = quoteProduct.product;

                        var _pimResponse = await _pimService.QueryPIMApiForGRID(context.Message, productId, product_grid);
                    }
                }


                _logger.LogInformation("GridConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));


                // return data- but mostly for status changes.
                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseBBQueue));
                await provider.Send<ConnectedToFiberBroadbandResponseEvent>(SAresponse);

                await context.RespondAsync<MessageAccepted>(new { Value = $"Received: {context.Message.Id}" });
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (d7a5d143-96a3-49cb-825e-18762d4d77e4) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (3bb8bcd0-1101-498e-bcf6-b6cf27440403) Unhandled Exception: {ex.Message}");
            }
        }

        #region Fields
        private readonly ILogger _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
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
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (86dfdfdd-9fd9-4b17-a296-bd1e73d60fa1) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (54864e41-5e43-4a37-91f7-f5de5a372e4f) Awaken Call Exception: {ex.Message}");
            }
        }
    }
}
