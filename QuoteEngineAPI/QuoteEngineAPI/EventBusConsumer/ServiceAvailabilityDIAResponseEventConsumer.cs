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
    /// The ServiceAvailabilityDIAResponseEventConsumer class is responsible for consuming the ServiceAvailabilityDIAResponseEvent.
    /// It is part of the Quoting Engine API and is used to check the availability of services from various carriers at a given address.
    /// </summary>
    public class ServiceAvailabilityDIAResponseEventConsumer
        : IConsumer<ServiceAvailabilityDIAResponseEvent>
    {
        // The IMapper interface is used to map one object to another. In this case, it is used to map the response from the service availability check to the appropriate format.
        private readonly IMapper _mapper;

        // The ILogger interface is used for logging any information, warnings, or errors that occur during the execution of the program.
        private readonly ILogger<ServiceAvailabilityDIAResponseEventConsumer> _logger;

        // The QuoteAutoResponseService is used to automatically generate a quote based on the service availability check.
        private readonly QuoteAutoResponseService _quoteAutoResponseService;

        // The Stopwatch is used to measure the time taken for the service availability check.
        private static Stopwatch stopWatch;

        // The lastCallTimeStamp is used to store the time of the last service availability check.
        private static DateTime? lastCallTimeStamp = null;

        // The Dependencies dictionary is used to store the URLs of the dependent services.
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        // The ServerConfiguration object is used to store the configuration settings of the server.
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The constructor for the ServiceAvailabilityDIAResponseEventConsumer class.
        /// </summary>
        /// <param name="mapper">An IMapper object used to map the response from the service availability check to the appropriate format.</param>
        /// <param name="config">An IOptionsMonitor object used to monitor changes in the ServerConfiguration.</param>
        /// <param name="logger">An ILogger object used for logging any information, warnings, or errors that occur during the execution of the program.</param>
        /// <param name="quoteAutoResponseService">A QuoteAutoResponseService object used to automatically generate a quote based on the service availability check.</param>
        public ServiceAvailabilityDIAResponseEventConsumer(
            IMapper mapper,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityDIAResponseEventConsumer> logger,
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
        /// This asynchronous method consumes the context of the ServiceAvailabilityDIAResponseEvent. It checks and wakes up downstream APIs if they are not already awake.
        /// It logs information about the context and the message it contains. If the context or the message is null, it logs this information and returns.
        /// If the context and the message are not null, it checks and sends a quote response. It logs the information about the successful consumption of the event and the response it contains.
        /// </summary>
        /// <param name="context">The context of the ServiceAvailabilityDIAResponseEvent that is to be consumed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This method is used to consume the context of the ServiceAvailabilityDIAResponseEvent. It is important to note that if the context or the message it contains is null, the method will log this information and return.
        /// If the context and the message are not null, the method will check and send a quote response. It will log the information about the successful consumption of the event and the response it contains.
        /// If an exception occurs during the execution of this method, it will be caught and logged as a critical error.
        /// </remarks>
        /// <exception cref="Exception">Thrown when an unhandled exception occurs during the execution of the method.</exception>
        public async Task Consume(ConsumeContext<ServiceAvailabilityDIAResponseEvent> context)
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
                        context.Message
                    );

                    var result = await _quoteAutoResponseService.CheckAndSendQuoteResponse(
                        context.Message.QuoteRequestId
                    );

                    if (context.Message != null && context.Message._msResponse != null)
                    {
                        _logger.LogInformation(
                            "Service Availability Response Event consumed successfully. ms response:{0}",
                            context.Message._msResponse
                        );

                        if (
                            context.Message != null
                            && context.Message._msResponse != null
                            && context.Message._msResponse.rfqNotes != null
                            && context.Message._msResponse.rfqStatus != null
                        )
                        {
                            _logger.LogInformation(
                                "Service Availability Response Event consumed successfully. notes:{0}, status:{1}",
                                context.Message._msResponse.rfqNotes,
                                context.Message._msResponse.rfqStatus
                            );
                        }
                    }
                    else
                    {
                        _logger.LogInformation(
                            "Service Availability Response Event consumed successfully. MS response is null "
                        );
                    }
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
            ILogger<ServiceAvailabilityDIAResponseEventConsumer> _logger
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
            ILogger<ServiceAvailabilityDIAResponseEventConsumer> _logger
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
