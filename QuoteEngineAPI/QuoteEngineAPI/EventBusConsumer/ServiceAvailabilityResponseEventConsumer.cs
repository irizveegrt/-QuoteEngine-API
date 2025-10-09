using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
    /// The ServiceAvailabilityResponseEventConsumer class is responsible for consuming the ServiceAvailabilityResponseEvent.
    /// It uses the IMapper interface to map objects and ILogger interface for logging.
    /// It also uses the QuoteAutoResponseService for handling auto responses related to quotes.
    /// </summary>
    public class ServiceAvailabilityResponseEventConsumer
        : IConsumer<ServiceAvailabilityResponseEvent>
    {
        /// <summary>
        /// The IMapper interface instance used for object-object mapping.
        /// </summary>
        private readonly IMapper _mapper;

        /// <summary>
        /// The ILogger interface instance used for logging.
        /// </summary>
        private readonly ILogger<ServiceAvailabilityResponseEventConsumer> _logger;

        /// <summary>
        /// The QuoteAutoResponseService instance used for handling auto responses related to quotes.
        /// </summary>
        private readonly QuoteAutoResponseService _quoteAutoResponseService;

        /// <summary>
        /// The Stopwatch instance used for measuring time intervals.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// The last call timestamp.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// The dictionary of dependencies.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        /// <summary>
        /// The ServerConfiguration instance used for server configurations.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Initializes a new instance of the ServiceAvailabilityResponseEventConsumer class.
        /// </summary>
        /// <param name="mapper">The IMapper instance.</param>
        /// <param name="config">The IOptionsMonitor instance for ServerConfiguration.</param>
        /// <param name="logger">The ILogger instance.</param>
        /// <param name="quoteAutoResponseService">The QuoteAutoResponseService instance.</param>
        /// <exception cref="ArgumentNullException">Thrown when mapper or logger is null.</exception>
        public ServiceAvailabilityResponseEventConsumer(
            IMapper mapper,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityResponseEventConsumer> logger,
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
        /// This is an asynchronous method that consumes a ServiceAvailabilityResponseEvent from a ConsumeContext.
        /// It checks and wakes up downstream APIs if they are not already awake.
        /// It also logs information about the context and the message it contains.
        /// </summary>
        /// <param name="context">The ConsumeContext that contains the ServiceAvailabilityResponseEvent to be consumed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This method is used in cases where the Queue for DIA is backlogged for 20+ minutes and the address API will fall asleep.
        /// It logs information about the context and the message it contains.
        /// If the context or the message is null, it logs this information and returns.
        /// If the context and the message are not null, it logs the start of the consumption process,
        /// checks and sends a quote response based on the QuoteRequestId in the message,
        /// and logs the successful consumption of the ServiceAvailabilityResponseEvent.
        /// </remarks>
        /// <exception cref="Exception">Thrown when an unhandled exception occurs during the execution of the method.</exception>
        public async Task Consume(ConsumeContext<ServiceAvailabilityResponseEvent> context)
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
                        context.Message.QuoteRequestLocationId
                    );

                    var result = await _quoteAutoResponseService.CheckAndSendQuoteResponse(
                        context.Message.QuoteRequestId,
                        context.Message.IsUpdateQuote
                    );

                    _logger.LogInformation(
                        "Service Availability Response Event consumed successfully :{0}",
                        context.Message.QuoteRequestLocationId
                    );

                    _logger.LogInformation($"({context.Message.QuoteRequestLocationId}) Quote Response Service Result: {result}");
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
            ILogger<ServiceAvailabilityResponseEventConsumer> _logger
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
        static void callHealthCheckAPIS(ILogger<ServiceAvailabilityResponseEventConsumer> _logger)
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
