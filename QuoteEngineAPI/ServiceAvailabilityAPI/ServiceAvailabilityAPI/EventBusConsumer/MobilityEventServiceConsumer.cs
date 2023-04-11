using Domain.Configuration;
using Domain.Model;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using DomainQE.Repositories;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class MobilityEventServiceConsumer : IConsumer<ServiceAvailabilityRequestEvent>
    {
        #region Fields
        private readonly ILogger<MobilityEventServiceConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly PimService _pimService;
        private readonly CmsService _cmsService;
        private readonly QuoteRepository _quoteRepository;
        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        public MobilityEventServiceConsumer(
            IOptionsMonitor<ServerConfiguration> config,
             ISendEndpointProvider sendEndpointProvider,
            ILogger<MobilityEventServiceConsumer> logger,
            PimService pimService, CmsService cmsService)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _pimService = pimService;
            _cmsService = cmsService;
            _sendEndpointProvider = sendEndpointProvider ?? throw new ArgumentNullException(nameof(sendEndpointProvider));

            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityRequestEvent> context)
        {
            try
            {
                _logger.LogInformation("MobilityConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));
                var returnEventData = new ServiceAvailabilityResponseEvent()
                {
                    QuoteRequestId = context.Message.QuoteRequestId,
                    QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
                    QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
                };

                _logger.LogInformation("Calling PIM");

                var _pimResponse =
                    ( context.Message.Product.ProductDesc.Replace(" ", "").Equals("SMARTPHONE", StringComparison.InvariantCultureIgnoreCase)
                         || context.Message.Product.ProductDesc.Replace(" ", "").Equals("BASICPHONE", StringComparison.InvariantCultureIgnoreCase)
                         || context.Message.Product.ProductDesc.Equals("AIR CARD", StringComparison.InvariantCultureIgnoreCase)
                         || context.Message.Product.ProductDesc.Contains("ROUTER", StringComparison.InvariantCultureIgnoreCase)
                         || context.Message.Product.ProductDesc.Equals("MODEM", StringComparison.InvariantCultureIgnoreCase)
                         || context.Message.Product.ProductDesc.Equals("TABLET", StringComparison.InvariantCultureIgnoreCase)
                        || context.Message.Product.ProductDesc.Replace(" ", "").Equals("HOTSPOT", StringComparison.InvariantCultureIgnoreCase)
                        || context.Message.Product.ProductDesc.Replace(" ", "").Equals("NONE", StringComparison.InvariantCultureIgnoreCase))
                     ? await _pimService.QueryPIMApiForMobility(context.Message.QuoteRequestLocationProductId, context.Message.Product)
                    : context.Message.Product.ProductDesc.Equals("SIM CARD", StringComparison.InvariantCultureIgnoreCase)
                    ? await _pimService.QueryPIMApiForMobility_Accessory(context.Message.QuoteRequestLocationProductId, context.Message.Product)
                    : null;

                if (_pimResponse != null && (context.Message.Product.ProductDesc.Replace(" ", "").Equals("SMARTPHONE", StringComparison.InvariantCultureIgnoreCase)
                         || context.Message.Product.ProductDesc.Replace(" ", "").Equals("BASICPHONE", StringComparison.InvariantCultureIgnoreCase)
                         || context.Message.Product.ProductDesc.Contains("WIRELESS ROUTER", StringComparison.InvariantCultureIgnoreCase)
                         || context.Message.Product.AccessType.Contains("WIRELESS BROADBAND", StringComparison.InvariantCultureIgnoreCase)
                         || context.Message.Product.ProductDesc.Equals("TABLET", StringComparison.InvariantCultureIgnoreCase)
                         ))
                {
                    var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForMobility(context.Message.QuoteRequestLocationProductId);
                } 
                else if (_pimResponse != null)
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(context.Message.QuoteRequestLocationProductId, QuoteDetailStatus.CompletedPIM.ToString());
                }


                #region 
                //publish the response.
                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseQueue));
                await provider.Send<ServiceAvailabilityResponseEvent>(returnEventData);

                await context.RespondAsync<MessageAccepted>(new
                {
                    Value = $"Received: {context.Message.Id}"
                });
                #endregion
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (719facc7-3ca0-4f1b-82eb-3c948cf072f4) Unhandled Exception: {ex.Message}");
            }
        }


        public static void AwakeDownstreamAPIs(ILogger<MobilityEventServiceConsumer> _logger)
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

        static void callHealthCheckAPIS(ILogger<MobilityEventServiceConsumer> _logger)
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
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (c4bed42a-a05e-4287-8960-433dc67b9bee) Awaken Call Exception: {ex.Message}");

            }
        }


    }
}
