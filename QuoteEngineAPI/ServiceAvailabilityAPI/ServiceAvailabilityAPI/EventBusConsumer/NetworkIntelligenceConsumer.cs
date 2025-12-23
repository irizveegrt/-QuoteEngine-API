#region Using
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using EbondedCarrier.Services;
using Elastic.Apm.Api;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using Newtonsoft.Json;
using Polly;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    /// <summary>
    /// NetworkIntelligenceConsumer class implements IConsumer interfaces for ConnectedToFiberBroadbandEvent and ConnectedToFiberBroadbandHPEvent.
    /// It is responsible for consuming and processing ConnectedToFiberBroadbandEvent and ConnectedToFiberBroadbandHPEvent messages, and interacting with various services such as NetworkIntelligenceService.
    /// </summary>
    /// <remarks>
    /// The class contains the following methods:
    /// - Consume(ConsumeContext&lt;ConnectedToFiberBroadbandHPEvent&gt; context): Asynchronously consumes ConnectedToFiberBroadbandHPEvent messages, logs information about the event, processes the BroadBand, and sends a MessageAccepted response.
    /// - Consume(ConsumeContext&lt;ConnectedToFiberBroadbandEvent&gt; context): Asynchronously consumes and processes a ConnectedToFiberBroadbandEvent message, logs the entering and response of the function, and handles exceptions (NullReferenceException and generic Exception).
    /// - ProcessBroadBand(IBBRequest connectedToFiberBroadbandEvent): Processes the broadband event by location for NI, BS, and CarrierService. Once NI with carrier is there, PIM and CMS calls are performed by product-wise of that location. It also includes setting the ReadFlag (aka Default flag) to 't' among multiple existence of carriers.
    /// - AwakeDownstreamAPIs(ILogger&lt;NetworkIntelligenceConsumer&gt; _logger): Awakens and checks the health of downstream APIs if the last call timestamp is not set or if it has been more than 20 minutes since the last call.
    /// - callHealthCheckAPIS(ILogger&lt;NetworkIntelligenceConsumer&gt; _logger): Iteratively checks the health of specified API endpoints by calling their designated health check path and logs the results.
    /// </remarks>
    public class NetworkIntelligenceConsumer
        : IConsumer<ConnectedToFiberBroadbandEvent>,
            IConsumer<ConnectedToFiberBroadbandHPEvent>,
            IConsumer<ConnectedToFiberBroadbandG360Event>,
            IConsumer<UpdateBroadbandEvent>
    {
        #region Fields
        /// <summary>
        /// The logger used for logging events in this class.
        /// </summary>
        private readonly ILogger _logger;

        /// <summary>
        /// The server configuration used to configure the server.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The send endpoint provider used to send messages to the message bus.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// The network intelligence service used to gather network intelligence data.
        /// </summary>
        private readonly NetworkIntelligenceService _networkIntelligenceService;

        /// <summary>
        /// The stopwatch used to measure the time taken for operations.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// The timestamp of the last call made.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// The dependencies used in this class.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        /// <summary>
        /// The Quote Repo for updating quote statuses
        /// </summary>
        private readonly QuoteRepository _quoteRepository;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkIntelligenceConsumer"/> class.
        /// </summary>
        /// <param name="logger">The logger.</param>
        /// <param name="config">The server configuration.</param>
        /// <param name="sendEndpointProvider">The send endpoint provider.</param>
        /// <param name="networkIntelligenceService">The network intelligence service.</param>
        /// <param name="quoteRepository">Quote repo to update status in Database mainly here</param>
        public NetworkIntelligenceConsumer(
            ILogger<NetworkIntelligenceConsumer> logger,
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            NetworkIntelligenceService networkIntelligenceService,
            QuoteRepository quoteRepository
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _sendEndpointProvider = sendEndpointProvider;
            _networkIntelligenceService = networkIntelligenceService;
            _quoteRepository = quoteRepository;

            // Initialize the dependencies.
            Dependencies = new Dictionary<string, string>() { { "QE_Service", _config.QEUrl } };
            // Initialize the stopwatch.
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// Asynchronously consumes ConnectedToFiberBroadbandG360Event messages from ConsumeContext, logs information about the event, processes the BroadBand and sends a MessageAccepted response.
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ConnectedToFiberBroadbandG360Event message to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <exception cref="NullReferenceException">Thrown if a null reference is encountered while consuming the event.</exception>
        /// <exception cref="Exception">Thrown if any other unhandled exception occurs while consuming the event.</exception>
        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandG360Event> context)
        {
            var SAresponse = new ConnectedToFiberBroadbandResponseEvent();
            var transaction = APM.getTransaction("G360-Broadband", ApiConstants.TypeRequest);

            try
            {
                SAresponse.QuoteRequestId = context.Message.QuoteRequestId;
                SAresponse.CompanyID = context.Message.CompanyID;
                SAresponse.QuoteRequestLocationID = context.Message.QuoteRequestLocationId;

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
                transaction.SetLabel("Company", "G360");

                _logger.LogInformation(
                    "BroadbandServiceConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );
                
                await _networkIntelligenceService.ProcessBroadBand(context.Message);
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (bce715a6-1859-40ec-862f-7b1d4672d8d3) Unhandled Null Reference Exception: {ex.Message} | Stack tace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            catch (Exception ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (3449e0e3-04da-45e9-bf5d-4312fb536a29) Unhandled Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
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
        /// Asynchronously consumes ConnectedToFiberBroadbandHPEvent messages from ConsumeContext, logs information about the event, processes the BroadBand and sends a MessageAccepted response.
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ConnectedToFiberBroadbandHPEvent message to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <exception cref="NullReferenceException">Thrown if a null reference is encountered while consuming the event.</exception>
        /// <exception cref="Exception">Thrown if any other unhandled exception occurs while consuming the event.</exception>
        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandHPEvent> context)
        {
            var SAresponse = new ConnectedToFiberBroadbandResponseEvent();
            var transaction = APM.getTransaction("Broadband", ApiConstants.TypeRequest);

            try
            {
                SAresponse.QuoteRequestId = context.Message.QuoteRequestId;
                SAresponse.CompanyID = context.Message.CompanyID;
                SAresponse.QuoteRequestLocationID = context.Message.QuoteRequestLocationId;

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
                    "BroadbandServiceConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                await _networkIntelligenceService.ProcessBroadBand(context.Message);
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (2f5dd8d9-58e8-44d5-8786-baac5a60daa9) Unhandled Null Reference Exception: {ex.Message} | Stack tace: {ex.StackTrace}"
                );
                APM.transactionCaptureException(transaction, ex);
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (debcaeeb-c979-4bf1-955d-9822cc6541e4) Unhandled Exception: {ex.Message}"
                );
                APM.transactionCaptureException(transaction, ex);
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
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
        /// Asynchronously consumes and processes a ConnectedToFiberBroadbandEvent message.
        /// Logs the entering and response of the function, and handles exceptions (NullReferenceException and generic Exception).
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ConnectedToFiberBroadbandEvent message to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// The function logs an "Enter" message and performs the following steps:
        /// 1. Calls ProcessBroadBand with the event message.
        /// 2. Sends a response with the MessageAccepted event and the consumed message's Id.
        /// If a NullReferenceException occurs, logs a critical message with a specific error code and exception details.
        /// If any other exception occurs, logs a critical message with a different error code and the exception message.
        /// </remarks>
        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandEvent> context)
        {
            var SAresponse = new ConnectedToFiberBroadbandResponseEvent();
            var transaction = APM.getTransaction("Broadband", ApiConstants.TypeRequest);

            try
            {
                SAresponse.QuoteRequestId = context.Message.QuoteRequestId;
                SAresponse.CompanyID = context.Message.CompanyID;
                SAresponse.QuoteRequestLocationID = context.Message.QuoteRequestLocationId;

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
                    "BroadbandServiceConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                await _networkIntelligenceService.ProcessBroadBand(context.Message);
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (6661ffd5-f495-41f9-aa24-b8f41e56c97d) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            catch (Exception ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (639c23a3-2f4a-47af-b4f8-609dccca06d2) Broadband Unhanlded Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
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

        public async Task Consume(ConsumeContext<UpdateBroadbandEvent> context)
        {
            var returnEventData = new ServiceAvailabilityResponseEvent();
            ITransaction transaction = APM.getTransaction(
                "Broadband-Update",
                ApiConstants.TypeRequest
            );

            try
            {
                _logger.LogInformation(
                    $"Broadband Update Enter: {JsonConvert.SerializeObject(context.Message)}"
                );

                returnEventData.QuoteRequestId = int.Parse(context.Message.QuoteRequestID);
                returnEventData.IsUpdateQuote = true;

                transaction.SetLabel("Quote-Info", $"QE ID: {context.Message.QuoteRequestID}");
                transaction.SetLabel("Company", "A3");

                await _networkIntelligenceService.ProcessBroadbandUpdate(context.Message);
            }
            catch (NullReferenceException ex)
            {
                try
                {
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (27fb7576-7ddb-43d5-b2d8-f235c4205687) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                    );
                    APM.transactionCaptureException(transaction, ex);
                    List<int> quoteLocProdIds = context
                        .Message.QuoteRequestLocations.SelectMany(location =>
                            location.QuoteRequestLocationProducts
                        )
                        .Select(product =>
                        {
                            if (int.TryParse(product.QuoteLocationProductID, out int id))
                            {
                                return id;
                            }
                            else
                            {
                                // Handle the case where the conversion fails, e.g., log an error or throw an exception
                                throw new InvalidOperationException(
                                    $"Invalid QuoteLocationProductID: {product.QuoteLocationProductID}"
                                );
                            }
                        })
                        .ToList();
                    await _quoteRepository.UpdateQuoteDetailStatusList(
                        quoteLocProdIds,
                        QuoteDetailStatus.UnhandledException.ToString()
                    );
                }
                catch (InvalidOperationException invalidExc)
                {
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (31520a91-e28a-4e73-82c9-4fc2bee2f81d) Broadband Update could not parse Quote Location Product ID: {invalidExc.Message}"
                    );
                    APM.transactionCaptureException(transaction, ex);
                }
            }
            catch (Exception ex)
            {
                try
                {
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (81c06b14-ef3c-49d6-9a2a-f8265cbce961) Broadband Unhanlded Exception: {ex.Message}"
                    );
                    APM.transactionCaptureException(transaction, ex);
                    List<int> quoteLocProdIds = context
                        .Message.QuoteRequestLocations.SelectMany(location =>
                            location.QuoteRequestLocationProducts
                        )
                        .Select(product =>
                        {
                            if (int.TryParse(product.QuoteLocationProductID, out int id))
                            {
                                return id;
                            }
                            else
                            {
                                // Handle the case where the conversion fails, e.g., log an error or throw an exception
                                throw new InvalidOperationException(
                                    $"Invalid QuoteLocationProductID: {product.QuoteLocationProductID}"
                                );
                            }
                        })
                        .ToList();
                    await _quoteRepository.UpdateQuoteDetailStatusList(
                        quoteLocProdIds,
                        QuoteDetailStatus.UnhandledException.ToString()
                    );
                }
                catch (InvalidOperationException invalidExc)
                {
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (31520a91-e28a-4e73-82c9-4fc2bee2f81d) Broadband Update could not parse Quote Location Product ID: {invalidExc.Message}"
                    );
                    APM.transactionCaptureException(transaction, ex);
                }
            }
            finally
            {
                var provider = await _sendEndpointProvider.GetSendEndpoint(
                    new Uri("queue:" + EventBusConstants.ServiceResponseQueue)
                );
                await provider.Send<ServiceAvailabilityResponseEvent>(returnEventData);

                _logger.LogInformation(
                    $"Broadband Update Exit: {JsonConvert.SerializeObject(context.Message)}"
                );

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
            catch (NullReferenceException ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (9ed5b25c-305f-4aca-bf47-1cc4354b6460) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (eb8650e8-3903-47d8-b791-953735441547) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
