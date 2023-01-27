using AutoMapper;
using DomainQE.Configuration;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QE.Business.Entities;
using QuoteEngineAPI.Service;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace QuoteEngineAPI.EventBusConsumer
{
    public class ServiceAvailabilityBBResponseEventConsumer : IConsumer<ConnectedToFiberBroadbandResponseEvent>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<ServiceAvailabilityBBResponseEventConsumer> _logger;

        
        private readonly QuoteAutoResponseService _quoteAutoResponseService;

        // private readonly ServerConfiguration _config;
        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        private readonly ServerConfiguration _config;

        public ServiceAvailabilityBBResponseEventConsumer(IMapper mapper, IOptionsMonitor<ServerConfiguration> config, ILogger<ServiceAvailabilityBBResponseEventConsumer> logger,
            QuoteAutoResponseService quoteAutoResponseService
            )
        {
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _quoteAutoResponseService = quoteAutoResponseService;
            _config = config.CurrentValue;
            // _config = config.CurrentValue;
            Dependencies = new Dictionary<string, string>(){
                { "Address_Service", _config.AddressUrl},
            { "Service_Availability_Service", _config.ServiceAvailabilityUrl}
            };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandResponseEvent> context)
        {
            try { 
            //check and wake up downstream APIs if not already awake. - this is case where Queue for DIA is backlogged for 20+ min address API will fall asleep.
            AwakeDownstreamAPIs(_logger);

            await Task.Run(async () =>
            {
                if (context == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE context null");
                    return;
                }
                if (context.Message == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE context message empty");
                    return;
                }

                _logger.LogInformation("Service Availability Event RESPONSE consume started. {0}", context.Message.QuoteRequestLocationID);

                var result = await _quoteAutoResponseService.CheckAndSendQuoteResponse(context.Message.QuoteRequestId);


                _logger.LogInformation("Service Availability Response Event consumed successfully :{0}",
                                    context.Message.QuoteRequestLocationID);

                

            });
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical("Unhandled Exception: . message:{0}", ex.Message);
            }
        }

        public static void AwakeDownstreamAPIs(ILogger<ServiceAvailabilityBBResponseEventConsumer> _logger)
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

        static void callHealthCheckAPIS(ILogger<ServiceAvailabilityBBResponseEventConsumer> _logger)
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
