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
    /// The ServiceAvailabilityPOTSResponseEventConsumer class is responsible for consuming the ServiceAvailabilityPOTSResponseEvent.
    /// It uses the Mediator design pattern to handle requests and responses.
    /// It also uses the AutoMapper library to map between objects, and the ILogger interface for logging.
    /// </summary>
    public class ServiceAvailabilityPOTSResponseEventConsumer
        : IConsumer<ServiceAvailabilityPOTSResponseEvent>
    {
        /// <summary>
        /// The AutoMapper instance used for object-object mapping.
        /// </summary>
        private readonly IMapper _mapper;

        /// <summary>
        /// The ILogger instance used for logging.
        /// </summary>
        private readonly ILogger<ServiceAvailabilityPOTSResponseEventConsumer> _logger;

        /// <summary>
        /// The QuoteAutoResponseService instance used for handling quote auto responses.
        /// </summary>
        private readonly QuoteAutoResponseService _quoteAutoResponseService;

        /// <summary>
        /// The Stopwatch instance used for timing operations.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// The last call timestamp.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// The dependencies dictionary.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        /// <summary>
        /// The server configuration instance.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Initializes a new instance of the ServiceAvailabilityPOTSResponseEventConsumer class.
        /// </summary>
        /// <param name="mapper">The AutoMapper instance.</param>
        /// <param name="config">The IOptionsMonitor instance for server configuration.</param>
        /// <param name="logger">The ILogger instance.</param>
        /// <param name="quoteAutoResponseService">The QuoteAutoResponseService instance.</param>
        /// <exception cref="ArgumentNullException">Thrown when mapper or logger is null.</exception>
        public ServiceAvailabilityPOTSResponseEventConsumer(
            IMapper mapper,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityPOTSResponseEventConsumer> logger,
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
        /// This is an asynchronous method that consumes a message from the context of the ServiceAvailabilityPOTSResponseEvent.
        /// </summary>
        /// <param name="context">The context of the ServiceAvailabilityPOTSResponseEvent that contains the message to be consumed.</param>
        /// <returns>
        /// This is an asynchronous operation and returns a Task that represents the asynchronous operation.
        /// </returns>
        /// <remarks>
        /// This method first checks and wakes up downstream APIs if they are not already awake. This is a case where the Queue for DIA is backlogged for 20+ min and the address API will fall asleep.
        /// It then logs information about the context and the message it contains. If the context or the message is null, it logs the information and returns.
        /// If the context and the message are not null, it logs the information about the start of the consumption of the Service Availability Event RESPONSE and then checks and sends a quote response using the _quoteAutoResponseService.
        /// After the quote response is sent, it logs the information about the successful consumption of the Service Availability Response Event.
        /// </remarks>
        /// <exception cref="Exception">This method catches and logs any unhandled exceptions that occur during the execution of the method.</exception>
        public async Task Consume(ConsumeContext<ServiceAvailabilityPOTSResponseEvent> context)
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
                        context.Message.QuoteRequestId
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
            ILogger<ServiceAvailabilityPOTSResponseEventConsumer> _logger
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
        static void callHealthCheckAPIS(
            ILogger<ServiceAvailabilityPOTSResponseEventConsumer> _logger
        )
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
