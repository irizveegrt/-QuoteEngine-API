using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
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

namespace QuoteEngineAPI.EventBusConsumer
{
    /// <summary>
    /// This class is responsible for consuming the ConnectedToFiberBroadbandResponseEvent. It is part of the Service Availability API and is used to check the availability of broadband services at a specific address.
    /// </summary>
    public class ServiceAvailabilityBBResponseEventConsumer
        : IConsumer<ConnectedToFiberBroadbandResponseEvent>
    {
        /// <summary>
        /// An instance of IMapper used to map objects.
        /// </summary>
        private readonly IMapper _mapper;

        /// <summary>
        /// An instance of ILogger used for logging.
        /// </summary>
        private readonly ILogger<ServiceAvailabilityBBResponseEventConsumer> _logger;

        /// <summary>
        /// An instance of QuoteAutoResponseService used to handle automatic responses for quotes.
        /// </summary>
        private readonly QuoteAutoResponseService _quoteAutoResponseService;

        /// <summary>
        /// A Stopwatch instance used to measure the time taken for operations.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// The timestamp of the last call made.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// A dictionary of dependencies required by the service.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        /// <summary>
        /// An instance of ServerConfiguration used to access server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Initializes a new instance of the ServiceAvailabilityBBResponseEventConsumer class.
        /// </summary>
        /// <param name="mapper">An instance of IMapper.</param>
        /// <param name="config">An instance of IOptionsMonitor&lt;ServerConfiguration&gt;.</param>
        /// <param name="logger">An instance of ILogger&lt;ServiceAvailabilityBBResponseEventConsumer&gt;.</param>
        /// <param name="quoteAutoResponseService">An instance of QuoteAutoResponseService.</param>
        /// <exception cref="ArgumentNullException">Thrown when mapper, logger or quoteAutoResponseService is null.</exception>
        public ServiceAvailabilityBBResponseEventConsumer(
            IMapper mapper,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityBBResponseEventConsumer> logger,
            QuoteAutoResponseService quoteAutoResponseService
        )
        {
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _quoteAutoResponseService = quoteAutoResponseService;
            _config = config.CurrentValue;
            Dependencies = new Dictionary<string, string>()
            {
                { "Address_Service", _config.AddressUrl },
                { "Service_Availability_Service", _config.ServiceAvailabilityUrl },
            };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// This method is used to consume the ConnectedToFiberBroadbandResponseEvent from the context. It checks if the downstream APIs are awake and if not, it wakes them up.
        /// It then logs the start of the consumption process, checks and sends the quote response, and logs the successful consumption of the response event.
        /// </summary>
        /// <param name="context">The context of the ConnectedToFiberBroadbandResponseEvent that is to be consumed.</param>
        /// <returns>
        /// This is an asynchronous method and returns a Task. The actual return type is void as nothing is returned by this method.
        /// </returns>
        /// <remarks>
        /// This method is used to handle the ConnectedToFiberBroadbandResponseEvent. It first checks if the downstream APIs are awake and if not, it wakes them up.
        /// It then checks if the context or the message in the context is null. If either is null, it logs the information and returns.
        /// If both are not null, it logs the start of the consumption process, checks and sends the quote response, and logs the successful consumption of the response event.
        /// </remarks>
        /// <exception cref="Exception">This method catches general exceptions and logs the message of the exception.</exception>
        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandResponseEvent> context)
        {
            try
            {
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
                        _logger.LogInformation(
                            "Service Availability Event RESPONSE context message empty"
                        );
                        return;
                    }

                    _logger.LogInformation(
                        "Service Availability Event RESPONSE consume started. {0}",
                        context.Message.QuoteRequestLocationID
                    );

                    var result = await _quoteAutoResponseService.CheckAndSendQuoteResponse(
                        context.Message.QuoteRequestId
                    );

                    _logger.LogInformation(
                        "Service Availability Response Event consumed successfully :{0}",
                        context.Message.QuoteRequestLocationID
                    );

                    _logger.LogInformation($"({context.Message.QuoteRequestLocationID}) Quote Response Service Result: {result}");
                });
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical("Unhandled Exception: . message:{0}", ex.Message);
            }
        }

        /// <summary>
        /// This static method is used to awaken downstream APIs if they have been idle for more than 20 minutes.
        /// </summary>
        /// <param name="_logger">An instance of ILogger used for logging any information or exceptions that occur during the execution of this method.</param>
        /// <remarks>
        /// The method first checks if the last call timestamp is null, if it is, it sets the last call timestamp to the current time and calls the health check APIs.
        /// If the last call timestamp is not null, it checks if the elapsed time since the last call is greater than 20 minutes. If it is, it resets the last call timestamp to the current time, restarts the stopwatch and calls the health check APIs.
        /// </remarks>
        public static void AwakeDownstreamAPIs(
            ILogger<ServiceAvailabilityBBResponseEventConsumer> _logger
        )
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

        /// <summary>
        /// This method is used to call the health check APIs for all dependencies. It logs the start of the call, makes a GET request to the health check endpoint of each dependency, and logs the result of the call.
        /// </summary>
        /// <param name="_logger">An instance of ILogger&lt;AddressResponseEventConsumer&gt; used for logging information and critical errors.</param>
        /// <remarks>
        /// This method iterates over all the keys in the Dependencies dictionary. For each key, it logs the start of the call, creates a RestClient with the URL of the dependency, and makes a GET request to the "hc" endpoint of the dependency. If the status code of the response is OK, it logs a success message. Otherwise, it logs an error message. If an exception is thrown during the process, it logs a critical error message with the exception message.
        /// </remarks>
        /// <exception cref="Exception">Thrown when there is an error making the GET request to the health check endpoint of a dependency.</exception>
        static void callHealthCheckAPIS(ILogger<ServiceAvailabilityBBResponseEventConsumer> _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation(
                        "Starting call to awaken- " + key + " " + Dependencies[key]
                    );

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
                        _logger.LogInformation(
                            "error calling awaken - " + key + " " + Dependencies[key]
                        );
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
