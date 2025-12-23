#region Using
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using DomainQE.Models;
using EbondedCarrier.Services;
using Elastic.Apm.Api;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using Newtonsoft.Json;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using ServiceAvailabilityAPI.Services.PIM;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    /// <summary>
    /// The VocConsumer class is responsible for consuming ConnectedToFiberBroadbandEvent messages, processing them, and sending ConnectedToFiberBroadbandResponseEvent messages.
    /// It also provides functionality for awakening and checking the health of downstream APIs.
    /// </summary>
    /// <remarks>
    /// The VocConsumer class implements the IConsumer interface for ConnectedToFiberBroadbandEvent messages.
    /// It contains several private fields for services and configurations, as well as a static Stopwatch, DateTime, and Dictionary for tracking API calls and dependencies.
    /// The constructor initializes these fields and sets up the Dependencies dictionary.
    /// The Consume method asynchronously processes ConnectedToFiberBroadbandEvent messages and sends ConnectedToFiberBroadbandResponseEvent messages.
    /// The AwakeDownstreamAPIs method checks if it's time to awaken downstream APIs and calls the health checking API if necessary.
    /// The callHealthCheckAPIS method iteratively checks the health of specified API endpoints and logs the results.
    /// </remarks>
    public class VocConsumer : IConsumer<ConnectedToFiberBroadbandEvent>
    {
        #region Fields
        /// <summary>
        /// Represents a mechanism for logging. This field is read-only.
        /// </summary>
        private readonly ILogger _logger;

        /// <summary>
        /// Represents the server configuration settings. This field is read-only.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Provides an endpoint for sending messages. This field is read-only.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// Represents a service for network intelligence. This field is read-only.
        /// </summary>
        private readonly NetworkIntelligenceService _networkIntelligenceService;

        /// <summary>
        /// Represents a service for managing carriers. This field is read-only.
        /// </summary>
        private readonly CarriersService _carrierService;

        /// <summary>
        /// Represents a repository for quotes. This field is read-only.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// Represents a service for managing PIM (Product Information Management). This field is read-only.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// Represents a service for managing CMS (Content Management System). This field is read-only.
        /// </summary>
        private readonly CmsService _cmsService;

        /// <summary>
        /// Represents a stopwatch for measuring time intervals.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// Represents the timestamp of the last call.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// Represents a collection of dependencies.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="VocConsumer"/> class.
        /// </summary>
        /// <param name="logger">The logger.</param>
        /// <param name="config">The server configuration.</param>
        /// <param name="sendEndpointProvider">The send endpoint provider.</param>
        /// <param name="networkIntelligenceService">The network intelligence service.</param>
        /// <param name="quoteRepository">The quote repository.</param>
        /// <param name="carrierService">The carrier service.</param>
        /// <param name="pimService">The PIM service.</param>
        /// <param name="cmsService">The CMS service.</param>
        public VocConsumer(
            ILogger<NetworkIntelligenceConsumer> logger,
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            NetworkIntelligenceService networkIntelligenceService,
            QuoteRepository quoteRepository,
            CarriersService carrierService,
            PimService pimService,
            CmsService cmsService
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _sendEndpointProvider = sendEndpointProvider;
            _networkIntelligenceService = networkIntelligenceService;
            _carrierService = carrierService;
            _pimService = pimService;
            _cmsService = cmsService;
            Dependencies = new Dictionary<string, string>() { { "QE_Service", _config.QEUrl } };
            _quoteRepository = quoteRepository;
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// Asynchronously consumes the ConnectedToFiberBroadbandEvent message from the context, processes it, and sends a ConnectedToFiberBroadbandResponseEvent message.
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ConnectedToFiberBroadbandEvent message.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Logs the entry of the function with the serialized context.
        /// 2. Creates a ConnectedToFiberBroadbandResponseEvent object and populates it with data from the context message.
        /// 3. Queries the Network Intelligence API and updates the response object with the results.
        /// 4. If the Network Intelligence API returns a success status, it queries the Ebonded Vendors and makes PIM and CMS API calls for each product.
        /// 5. Logs the exit of the function with the serialized context.
        /// 6. Sends the ConnectedToFiberBroadbandResponseEvent message to the ServiceResponseBBQueue.
        /// 7. Responds with a MessageAccepted object containing the received message ID.
        /// 8. If an exception occurs, logs the unhandled exception.
        /// </remarks>
        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandEvent> context)
        {
            var SAresponse = new ConnectedToFiberBroadbandResponseEvent();
            ITransaction transaction = APM.getTransaction("VOC", ApiConstants.TypeRequest);

            try
            {
                _logger.LogInformation(
                    "VOCConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                StringBuilder sb = new StringBuilder();
                foreach (int item in context.Message.QuoteRequestLocationProductIds)
                {
                    sb.Append(item).Append(" ");
                }
                transaction.SetLabel(
                    "Quote-Info",
                    $"QE ID: {context.Message.QuoteRequestId} | QRL ID: {context.Message.QuoteRequestLocationId} | QLP IDs: {sb}"
                );
                transaction.SetLabel("QE-ID", context.Message.QuoteRequestId);
                transaction.SetLabel("QRL-ID", context.Message.QuoteRequestLocationId);
                transaction.SetLabel("QLP-ID", sb.ToString());
                transaction.SetLabel(
                    "Company",
                    $"{(string.IsNullOrEmpty(context.Message.CompanyID) ? "A3" : context.Message.CompanyID)}"
                );

                SAresponse.QuoteRequestId = context.Message.QuoteRequestId;
                SAresponse.CompanyID = context.Message.CompanyID;
                SAresponse.QuoteRequestLocationID = context.Message.QuoteRequestLocationId;

                var resultsNI = await _networkIntelligenceService.QueryNetworkIntelligenceApi(
                    context.Message.QuoteRequestId,
                    context.Message.QuoteRequestLocationId,
                    context.Message.QuoteRequestLocationProductIds,
                    context.Message.Locations,
                    "VOC"
                );

                //User Story 57446: Serviceability provider: Call Ebonded Carrier based on Footprint -VOC   and  User Story 57508: Serviceability Provider: Get Product Details for VOC
                if (resultsNI.Status == "success")
                {
                    await _carrierService.QueryEbondedVendors(
                        context.Message.QuoteRequestLocationId,
                        context.Message.Locations,
                        "VOC"
                    );

                    #region PIM and CMS Call invocation for each Product

                    //PIM Call invocation: with Default Flag set with Cheapest product
                    foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                    {
                        QuoteServicableDB quoteProduct =
                            await _quoteRepository.GetQuoteServiceByProductLocation(productId);
                        Product_DB product_voc = quoteProduct.product;

                        var _pimResponse = await _pimService.QueryForVOC(
                            context.Message,
                            productId,
                            product_voc,
                            companyId: context.Message?.CompanyID
                        );
                        if (_pimResponse != null)
                        {
                            await _networkIntelligenceService.FindCheapestProduct(productId);
                            if (Shared.IsA3OrDev(context.Message.CompanyID))
                            {
                                var cmsWrapper = await _cmsService.QueryCmsApiForVOC(productId);
                            }
                        }
                    }
                    #endregion
                }
            }
            catch (Exception ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (2AC2E9DF-7C59-4A21-94CE-4A2112747BE0) Unhandled Exception: {ex.Message}"
                );
                foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        productId,
                        QuoteDetailStatus.UnhandledException.ToString()
                    );
                }
            }
            finally
            {
                _logger.LogInformation(
                    "VOCConsumer.Consume EXIT {0}",
                    JsonConvert.SerializeObject(context)
                );

                // return data- but mostly for status changes.
                var provider = await _sendEndpointProvider.GetSendEndpoint(
                    new Uri("queue:" + EventBusConstants.ServiceResponseBBQueue)
                );
                await provider.Send<ConnectedToFiberBroadbandResponseEvent>(SAresponse);

                await context.RespondAsync<MessageAccepted>(
                    new { Value = $"Received: {context.Message.Id}" }
                );

                APM.endTransaction(transaction);
            }
        }

        /// <summary>
        /// Awakens and checks the health of downstream APIs if last call timestamp is not set or if it has been more than 20 minutes since the last call.
        /// </summary>
        /// <param name="_logger">An ILogger instance for logging information related to MobilityEventServiceConsumer.</param>
        /// <remarks>
        /// This function serves to keep the downstream APIs alive and check their health regularly.
        /// If the last call timestamp is not set, it calls the health checking API.
        /// If more than 20 minutes have passed since the last API call, it resets the last call timestamp and restarts the stopwatch, then calls the health checking API.
        /// </remarks>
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

        /// <summary>
        /// Iteratively checks the health of specified API endpoints by calling their designated health check path and logs the results.
        /// </summary>
        /// <param name="_logger">An instance of ILogger used to log information, success or error messages.</param>
        /// <remarks>
        /// This method iterates through the dependencies stored in the Dependencies dictionary, which contains the API name as the key and the base URL as the value.
        /// For each dependency, it calls the "hc" health check path using a GET request and evaluates the RestResponse.
        /// If the response has a status code of OK (200), it logs a success message, indicating the dependency was successfully awakened.
        /// If not, it logs an error message with the respective dependency details.
        /// In case of a NullReferenceException or any other unhandled exception, it logs a critical error message with the exception details.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the health check process.</exception>
        /// <exception cref="Exception">Thrown when any unhandled exception occurs during the health check process.</exception>
        static void callHealthCheckAPIS(ILogger<NetworkIntelligenceConsumer> _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation(
                        "Starting call to awaken - " + key + " " + Dependencies[key]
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
                            "Error calling awaken - " + key + " " + Dependencies[key]
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (1C23A4C2-EBB2-47FB-A08E-572C562A4DF4) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
