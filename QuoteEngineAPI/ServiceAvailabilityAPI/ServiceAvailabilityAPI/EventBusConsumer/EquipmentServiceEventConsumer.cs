using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RestSharp;
using ServiceAvailabilityAPI.Services;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class EquipmentServiceEventConsumer : IConsumer<ServiceAvailabilityRequestEvent>
    {
        #region Fields
        private readonly ILogger<EquipmentServiceEventConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly PimService _pimService;
        private readonly CmsService _cmsService;

        private static Stopwatch stopWatch = null;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        public EquipmentServiceEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
             ISendEndpointProvider sendEndpointProvider,
            ILogger<EquipmentServiceEventConsumer> logger,
            PimService pimService, CmsService cmsService )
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
            try { 
            _logger.LogInformation("EquipmentServiceEventConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

            var returnEventData = new ServiceAvailabilityResponseEvent()
            {
                QuoteRequestId = context.Message.QuoteRequestId,
                QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
                QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,

            };

                try
                {
                    QE.Business.Entities.PimResponse _pimResponse = null;

                    if (context.Message.Product.ProductType.ToUpper() == "EQUIPMENT")
                    {
                        _pimResponse = await _pimService.QueryPIMApiForEquipment(context.Message.QuoteRequestLocationProductId, context.Message.Product);

                        // CMS API invocation :
                        if (_pimResponse != null)
                        {
                            var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForEquipment(context.Message.QuoteRequestLocationProductId, true);
                        }
                    }
                    else if (context.Message.Product.ProductType.ToUpper() == "GUARDIAN")
                    {
                        _pimResponse = await _pimService.QueryPIMApiForGuardian(context.Message.QuoteRequestLocationProductId, context.Message.Product);
                        // CMS API invocation : 
                        if (_pimResponse != null)
                        {
                            var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForGuardian(context.Message.QuoteRequestLocationProductId, true);
                        }
                    }
                    else if (context.Message.Product.ProductType.ToUpper() == "EPIK")
                    {
                        _pimResponse = await _pimService.QueryPIMApiForEpik(context.Message.QuoteRequestLocationProductId, context.Message.Product, context.Message.QuoteBusinessUnit);

                        if (_pimResponse != null)
                        {
                            var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForEpik(context.Message.QuoteRequestLocationProductId, true);
                        }
                    }
                        


                    //publish the response.
                    var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseQueue));
                    await provider.Send<ServiceAvailabilityResponseEvent>(returnEventData);

                    await context.RespondAsync<MessageAccepted>(new
                    {
                        Value = $"Received: {context.Message.Id}"
                    });
                }
                catch (NullReferenceException ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (07f6ac49-b2eb-438b-9245-6cafc2f184ed) Null Reference Exception: {ex.Message} | {ex.StackTrace}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (12a97c8a-03fe-490b-b2a1-51eec7a601e6) Exception: {ex.Message}");
                }
                finally
                {
                    _logger.LogInformation("EquipmentServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (747fc4ca-9354-4688-9ae3-537210802714) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (cd8cf3aa-0467-4d12-b305-c86a342d18a5) Unhandled Exception: {ex.Message}");
            }
        }

        public static void AwakeDownstreamAPIs(ILogger<EquipmentServiceEventConsumer> _logger)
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

        static void callHealthCheckAPIS(ILogger<EquipmentServiceEventConsumer> _logger)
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
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (5239021a-9a1e-4590-a6a3-9e45d48f0b1e) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (4855b18b-9eca-4b0c-88e6-c6348740c139) Awaken Call Exception: {ex.Message}");
            }
        }

    }
}
