using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using DomainQE.Configuration;
using DomainQE.Models;
using DomainQE.Repositories;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QE.Business.Entities;
using RestSharp;

namespace QuoteEngineAPI.EventBusConsumer
{
    /// <summary>
    /// The ResumableQuoteEventConsumer class is responsible for consuming events related to resumable quotes. It implements the IConsumer interface for ResumableQuoteEventList.
    /// </summary>
    public class ResumableQuoteEventConsumer : IConsumer<ResumableQuoteEventList>
    {
        /// <summary>
        /// The IMapper instance used for object-object mapping.
        /// </summary>
        private readonly IMapper _mapper;

        /// <summary>
        /// The ILogger instance used for logging.
        /// </summary>
        private readonly ILogger<ResumableQuoteEventConsumer> _logger;

        /// <summary>
        /// The QuoteRepository instance used for interacting with the quote repository.
        /// </summary>
        private readonly QuoteRepository _repository;

        /// <summary>
        /// The ISendEndpointProvider instance used for sending messages to an endpoint.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// The ServerConfiguration instance used for server configuration.
        /// </summary>
        private readonly ServerConfiguration _config;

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
        /// Initializes a new instance of the ResumableQuoteEventConsumer class.
        /// </summary>
        /// <param name="mapper">The IMapper instance.</param>
        /// <param name="config">The IOptionsMonitor instance for ServerConfiguration.</param>
        /// <param name="logger">The ILogger instance.</param>
        /// <param name="repository">The QuoteRepository instance.</param>
        /// <param name="sendEndpointProvider">The ISendEndpointProvider instance.</param>
        /// <exception cref="ArgumentNullException">Thrown when mapper, logger, repository, or sendEndpointProvider is null.</exception>
        public ResumableQuoteEventConsumer(
            IMapper mapper,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ResumableQuoteEventConsumer> logger,
            QuoteRepository repository,
            ISendEndpointProvider sendEndpointProvider
        )
        {
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _repository = repository;
            _sendEndpointProvider = sendEndpointProvider;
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
        /// This is an asynchronous method that consumes a list of ResumableQuoteEvent objects from a context. It processes each event in the list,
        /// retrieves related quote services from the repository, filters for DIA product type, and sends a ServiceAvailabilityDIARequestEvent for each DIA product.
        /// </summary>
        /// <param name="context">The context containing the list of ResumableQuoteEvent objects to be consumed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This method is used to process a list of ResumableQuoteEvent objects. It first wakes up downstream APIs if they are not already awake.
        /// Then, for each event in the list, it retrieves related quote services from the repository and filters for DIA product type.
        /// For each DIA product, it creates a ServiceAvailabilityDIARequestEvent and sends it to the DIAResumableQueue.
        /// If an exception occurs during the process, it is logged as a critical error.
        /// </remarks>
        /// <exception cref="Exception">Thrown when an unhandled exception occurs during the process.</exception>
        public async Task Consume(ConsumeContext<ResumableQuoteEventList> context)
        {
            try
            {
                _logger.LogInformation(
                    "Resumable Quote Event RESPONSE consume started. {0}",
                    context.Message
                );

                //check and wake up downstream APIs if not already awake. - this is case where Queue for addresses is backlogged for 20+ min address API will fall asleep.
                AwakeDownstreamAPIs(_logger);
                var _list = context.Message.eventlist;

                foreach (var e in _list)
                {
                    // _logger.LogInformation("event data: {1}", e.QuoteID);

                    string quoteRequestID = e.QuoteID;

                    //1. Get LocationQuotes
                    var quoteServicableDbContext = _repository
                        .GetQuoteService(Convert.ToInt32(quoteRequestID))
                        .Result.ToList();

                    //2.1 Add Filter to get DIA
                    #region DIA Process
                    var quoteServicableDbContext_DIA = quoteServicableDbContext
                        .Where(p =>
                            p.product.ProductType.ToUpper() == "DIA"
                            && (
                                p.product.QuoteLocationProductStatus == "PendingRFQ"
                                || p.product.QuoteLocationProductStatus == "RFQUnavailable"
                            )
                        )
                        .ToList();

                    foreach (var item_DIA in quoteServicableDbContext_DIA)
                    {
                        //3. Publish

                        ServiceAvailabilityDIARequestEvent _objPublishDIA =
                            new ServiceAvailabilityDIARequestEvent()
                            {
                                QuoteRequesttId = item_DIA.QuoteRequestID,
                                QuoteRequestLocationId = item_DIA.location.QuoteRequestLocationID,
                                QuoteRequestLocationProductId = item_DIA
                                    .product
                                    .QuoteRequestLocationProductId,
                                QuoteBusinessUnit = item_DIA.QuoteBusinessUnit,
                                productFamily = item_DIA.product.ProductFamily,
                                ProductType = item_DIA.product.ProductType,
                                AccessType = item_DIA.product.AccessType,
                                SpeedInMbps = item_DIA.product.DisplaySpeed,

                                _msDiaRquest = new MSRequest()
                                {
                                    customerInfo = new customerInfo()
                                    {
                                        company = item_DIA.customerInfo.company,
                                        contact = item_DIA.customerInfo.contact,
                                        email = item_DIA.customerInfo.email,
                                        phone = item_DIA.customerInfo.phone,
                                    },
                                    locations = new List<LocationService>
                                    {
                                        new LocationService()
                                        {
                                            location_name = item_DIA.location.location_name,
                                            npanxx =
                                                item_DIA.location.npanxx == null
                                                    ? ""
                                                    : item_DIA.location.npanxx.Substring(0, 6),
                                            street = item_DIA.location.street,
                                            city = item_DIA.location.city,
                                            state = item_DIA.location.state,
                                            zip = item_DIA.location.zip,
                                        },
                                    },

                                    terms = item_DIA.product.Term,
                                },
                            };
                        var provider = await _sendEndpointProvider.GetSendEndpoint(
                            new Uri("queue:" + EventBusConstants.DIAResumableQueue)
                        );
                        await provider.Send<ServiceAvailabilityDIARequestEvent>(_objPublishDIA);

                        //await _repository.UpdateQuoteStatus(item_DIA.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                    }
                    #endregion
                }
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
        public static void AwakeDownstreamAPIs(ILogger<ResumableQuoteEventConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<ResumableQuoteEventConsumer> _logger)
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
