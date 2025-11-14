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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using Newtonsoft.Json;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services.PIM;
using static DomainQE.Models.Shared;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    /// <summary>
    /// GridConsumer is a class that implements the IConsumer interface for consuming ConnectedToFiberBroadbandEvent messages.
    /// This class is responsible for handling consumption of events related to fiber broadband connections with a GRID provider.
    /// Upon consumption of these events, it performs various operations such as logging, status updates, service queries, and
    /// sends appropriate response events. It also includes a mechanism to check the health of downstream APIs and keeps them awake.
    /// </summary>
    /// <remarks>
    /// This class contains the following key methods:
    /// - Consume: Consumes ConnectedToFiberBroadbandEvent messages from the context, and performs required operations.
    /// - AwakeDownstreamAPIs: Awakens and checks the health of downstream APIs.
    /// - callHealthCheckAPIS: Calls the health check API for specified endpoints and logs the results.
    /// </remarks>
    public class GridConsumer : IConsumer<ConnectedToFiberGridEvent>
    {
        /// <summary>
        /// Represents a private read-only instance of the QuoteRepository class.
        /// This instance is used to interact with the quote data in the database.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// Represents a private read-only instance of the PimService class.
        /// This instance is used to interact with the Price Information Management (PIM) service.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// Initializes a new instance of the GridConsumer class.
        /// </summary>
        /// <param name="logger">Provides a mechanism for logging diagnostic information.</param>
        /// <param name="config">Provides access to configuration data.</param>
        /// <param name="sendEndpointProvider">Provides a mechanism for sending messages to an endpoint.</param>
        /// <param name="networkIntelligenceService">Provides a mechanism for interacting with the network intelligence service.</param>
        /// <param name="quoteRepository">Provides a mechanism for interacting with the quote data in the database.</param>
        /// <param name="pimService">Provides a mechanism for interacting with the Product Information Management (PIM) service.</param>
        public GridConsumer(
            ILogger<NetworkIntelligenceConsumer> logger,
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            NetworkIntelligenceService networkIntelligenceService,
            QuoteRepository quoteRepository,
            PimService pimService
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _sendEndpointProvider = sendEndpointProvider;
            _networkIntelligenceService = networkIntelligenceService;
            _pimService = pimService;
            Dependencies = new Dictionary<string, string>() { { "QE_Service", _config.QEUrl } };
            _quoteRepository = quoteRepository;
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// Asynchronously consumes ConnectedToFiberBroadbandEvent messages from the context and processes them accordingly.
        /// This function checks if the connected fiber broadband is from a GRID provider and handles consumption events
        /// ranging from logging, updating status, querying services, and responding with the appropriate message status.
        /// </summary>
        /// <param name="context">ConsumeContext of ConnectedToFiberBroadbandEvent, containing the event message being consumed.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        /// <exception cref="NullReferenceException">Thrown when an unhandled null reference exception occurs.</exception>
        /// <exception cref="Exception">Thrown when any unhandled exception occurs.</exception>
        public async Task Consume(ConsumeContext<ConnectedToFiberGridEvent> context)
        {
            var SAresponse = new ConnectedToFiberBroadbandResponseEvent();
            ITransaction transaction = APM.getTransaction("Grid", ApiConstants.TypeRequest);

            try
            {
                StringBuilder sb = new StringBuilder();
                foreach (int item in context.Message.QuoteRequestLocationProductIds)
                {
                    sb.Append(item).Append(" ");
                }
                transaction.SetLabel(
                    "Quote-Info",
                    $"QE ID: {context.Message.QuoteRequestId} | QRL ID: {context.Message.QuoteRequestLocationId} | QLP ID: {sb}"
                );
                transaction.SetLabel("QE-ID", context.Message.QuoteRequestId);
                transaction.SetLabel("QRL-ID", context.Message.QuoteRequestLocationId);
                transaction.SetLabel("QLP-ID", sb.ToString());
                transaction.SetLabel(
                    "Company",
                    $"{(string.IsNullOrEmpty(context.Message.CompanyID) ? "A3" : context.Message.CompanyID)}"
                );

                _logger.LogInformation(
                    "GridConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                SAresponse.QuoteRequestId = context.Message.QuoteRequestId;
                SAresponse.CompanyID = context.Message.CompanyID;
                SAresponse.QuoteRequestLocationID = context.Message.QuoteRequestLocationId;

                var GridConsumeFlag = context.Message.GridConsumer.ToString().ToLower(); //false = default, true = if Not exists add Granite Tel provider forcefully
                var resultsBS = await _networkIntelligenceService.QueryBuildingSilverApi(
                    context.Message.QuoteRequestId,
                    context.Message.QuoteRequestLocationId,
                    context.Message.QuoteRequestLocationProductIds,
                    context.Message.Locations,
                    "GRID-" + GridConsumeFlag,
                    accessType:context.Message.AccessType,
                    oneIntake: context.Message.OneIntake
                );

                var isGrid = false;
                if (
                    resultsBS != null
                    && StringHelper.CompareString(
                        resultsBS.Status,
                        "success",
                        StringHelper.ComparisonType.Equals
                    )
                )
                {
                    foreach (var resultData in resultsBS.Body.results)
                    {
                        if (
                            resultData != null
                            && 
                            (
                                StringHelper.CompareString(resultData.provider, "GRANITE TELECOMMUNICATIONS LLC", StringHelper.ComparisonType.Equals)
                                || StringHelper.CompareString(resultData.provider, "Walmart", StringHelper.ComparisonType.Contains)
                            )
                        )
                        {
                            //success
                            _logger.LogInformation("GRID found");
                            isGrid = true;
                            break;
                        }
                    }
                }
              
                if (!isGrid && GridConsumeFlag == "false")
                {
                    // SET footprint failed status
                    _logger.LogInformation("GRID not found");

                    foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            productId,
                            QuoteDetailStatus.NotGridEligibleLocation.ToString()
                        );
                }
                else
                {
                    // PIM Call invocation: Granite Grid
                    foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                    {
                        _logger.LogInformation("calling PIM");

                        QuoteServicableDB quoteProduct =
                            await _quoteRepository.GetQuoteServiceByProductLocation(productId);
                        Product_DB product_grid = quoteProduct.product;

                        var _pimResponse = await _pimService.QueryForGRID(
                            context.Message,
                            productId,
                            product_grid
                        );
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (d7a5d143-96a3-49cb-825e-18762d4d77e4) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.transactionCaptureException(transaction, ex);
                foreach (int productId in context.Message.QuoteRequestLocationProductIds)
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        productId,
                        QuoteDetailStatus.UnhandledException.ToString()
                    );
                }
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (3bb8bcd0-1101-498e-bcf6-b6cf27440403) Unhandled Exception: {ex.Message}"
                );
                APM.transactionCaptureException(transaction, ex);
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
                    "GridConsumer.Consume EXIT {0}",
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

        #region Fields
        private readonly ILogger _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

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
            catch (NullReferenceException ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (86dfdfdd-9fd9-4b17-a296-bd1e73d60fa1) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (54864e41-5e43-4a37-91f7-f5de5a372e4f) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
