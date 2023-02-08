using Domain.Configuration;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RestSharp;
using ServiceAvailabilityAPI.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class VoipServiceConsumer : IConsumer<ServiceAvailabilityRequestEvent>
    {
        #region Fields
        private readonly ILogger<VoipServiceConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly PimService _pimService;
        private readonly CmsService _cmsService;

        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        public VoipServiceConsumer(
            IOptionsMonitor<ServerConfiguration> config,
             ISendEndpointProvider sendEndpointProvider,
            ILogger<VoipServiceConsumer> logger,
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
                _logger.LogInformation("VoIPConsumer.Consume ENTER { 0}", JsonConvert.SerializeObject(context));
                var returnEventData = new ServiceAvailabilityResponseEvent()
                {
                    QuoteRequestId = context.Message.QuoteRequestId,
                    QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
                    QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
                };

                _logger.LogInformation("calling PIM");

                var _pimResponse = context.Message.Product.ProductType.Equals("ePots", StringComparison.InvariantCultureIgnoreCase) ? await _pimService.QueryPIMApiForEPots(context.Message.QuoteRequestLocationProductId, context.Message.Product)
                    : context.Message.Product.ProductType.Equals("HPBX", StringComparison.InvariantCultureIgnoreCase) ? await _pimService.QueryPIMApiForHPBX(context.Message.QuoteRequestLocationProductId, context.Message.Product)
                    : context.Message.Product.ProductType.Equals("Business SIP", StringComparison.InvariantCultureIgnoreCase) ? await _pimService.QueryPIMApiForBusinessSIP(context.Message.QuoteRequestLocationProductId, context.Message.Product)
                    //Standalone
                    : ( context.Message.Product.ProductType.Equals("VOICEMAIL", StringComparison.InvariantCultureIgnoreCase)
                       || context.Message.Product.ProductType.Equals("VOICEMAIL", StringComparison.InvariantCultureIgnoreCase)
                       || context.Message.Product.ProductType.Equals("VOICEMAIL", StringComparison.InvariantCultureIgnoreCase)
                        )   ? await _pimService.QueryPIMApiForEPots(context.Message.QuoteRequestLocationProductId, context.Message.Product)

                    : null;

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
                _logger.LogCritical("Unhanlded Exception: . message:{0}", ex.Message);
            }
        }


        public static void AwakeDownstreamAPIs(ILogger<VoipServiceConsumer> _logger)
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

        static void callHealthCheckAPIS(ILogger<VoipServiceConsumer> _logger)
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
               _logger.LogCritical("Error with awaken call ", e.Message.ToString());

            }
        }


    }
}
