using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using DomainQE.Models;
using Elastic.Apm.Api;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using ServiceAvailabilityAPI.Services.PIM;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    /// <summary>
    /// The EdgebootEventServiceConsumer class is responsible for consuming ServiceAvailabilityRequestEvent messages, processing them, and sending ServiceAvailabilityResponseEvent messages.
    /// </summary>
    /// <remarks>
    /// This class implements the IConsumer interface and contains methods for consuming ServiceAvailabilityRequestEvent messages, processing them, and sending ServiceAvailabilityResponseEvent messages.
    /// It also contains methods for awakening and checking the health of downstream APIs.
    /// </remarks>
    public class EdgebootEventServiceConsumer : IConsumer<ServiceAvailabilityRequestEvent>
    {
        #region Fields
        /// <summary>
        /// The logger used to log events, errors, or messages related to the EdgebootEventServiceConsumer.
        /// </summary>
        private readonly ILogger<EdgebootEventServiceConsumer> _logger;

        /// <summary>
        /// The configuration settings for the server.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The provider for sending messages to an endpoint.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// The service used to interact with the Product Information Management (PIM) system.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// The service used to interact with the Content Management System (CMS).
        /// </summary>
        private readonly CmsService _cmsService;

        /// <summary>
        /// Repository for Quotes, primarily used for Updating Status
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// A stopwatch for tracking the duration of operations.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// The timestamp of the last call made.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// A dictionary to store dependencies.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion


        /// <summary>
        /// Initializes a new instance of the <see cref="EdgebootEventServiceConsumer"/> class.
        /// </summary>
        /// <param name="config">The configuration settings for the server.</param>
        /// <param name="sendEndpointProvider">The provider for sending messages to an endpoint.</param>
        /// <param name="logger">The logger used to log events, errors, or messages related to the EdgebootEventServiceConsumer.</param>
        /// <param name="pimService">The service used to interact with the Product Information Management (PIM) system.</param>
        /// <param name="cmsService">The service used to interact with the Content Management System (CMS).</param>
        /// <param name="quoteRepository">Quote Repo for unhandled exceptions</param>
        /// <exception cref="ArgumentNullException">Thrown when the sendEndpointProvider is null.</exception>
        public EdgebootEventServiceConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<EdgebootEventServiceConsumer> logger,
            PimService pimService,
            CmsService cmsService,
            QuoteRepository quoteRepository
        )
        {
            _config = config.CurrentValue;
            _logger = logger;
            _pimService = pimService;
            _cmsService = cmsService;
            _quoteRepository = quoteRepository;
            _sendEndpointProvider =
                sendEndpointProvider
                ?? throw new ArgumentNullException(nameof(sendEndpointProvider));

            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// Asynchronously consumes the ServiceAvailabilityRequestEvent from the message queue, processes it, and sends a ServiceAvailabilityResponseEvent.
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ServiceAvailabilityRequestEvent message.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the received context.
        /// 2. Creates a new ServiceAvailabilityResponseEvent object with the required data from the context.
        /// 3. Calls the PIM service with the QuoteRequestLocationProductId and Product from the context.
        /// 4. Sends the ServiceAvailabilityResponseEvent to the ServiceResponseQueue.
        /// 5. Responds with a MessageAccepted object containing the received message ID.
        /// 6. Handles NullReferenceException and other exceptions by logging critical errors with appropriate error codes.
        /// </remarks>
        public async Task Consume(ConsumeContext<ServiceAvailabilityRequestEvent> context)
        {
            var returnEventData = new ServiceAvailabilityResponseEvent();
            ITransaction transaction = APM.getTransaction("Edgeboot", ApiConstants.TypeRequest);

            try
            {
                transaction.SetLabel(
                    "Quote-Info",
                    $"QE ID: {context.Message.QuoteRequestId} | QRL ID: {context.Message.QuoteRequestLocationId} | QLP ID: {context.Message.QuoteRequestLocationProductId}"
                );
                transaction.SetLabel("QE-ID", context.Message.QuoteRequestId);
                transaction.SetLabel("QRL-ID", context.Message.QuoteRequestLocationId);
                transaction.SetLabel("QLP-ID", context.Message.QuoteRequestLocationProductId);
                transaction.SetLabel(
                    "Company",
                    $"{(string.IsNullOrEmpty(context.Message.CompanyID) ? "A3" : context.Message.CompanyID)}"
                );

                _logger.LogInformation(
                    "EdgebootConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                returnEventData.QuoteRequestId = context.Message.QuoteRequestId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                returnEventData.QuoteRequestLocationProductID = context
                    .Message
                    .QuoteRequestLocationProductId;

                _logger.LogInformation("Calling PIM");

                var _pimResponse = await _pimService.QueryPIMApiForEdgeboot(
                    context.Message.QuoteRequestLocationProductId,
                    context.Message.Product,
                    companyId: context.Message.CompanyID
                );

                if (_pimResponse != null && Shared.IsA3OrDev(context.Message.CompanyID))
                {
                    var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForEdgeboot(
                        context.Message.QuoteRequestLocationProductId,
                        false
                    );

                    if (Shared.StringHelper.CompareString(context.Message.Product.AccessType, "pro", Shared.StringHelper.ComparisonType.Contains))
                    {
                        var cmsMobility = await _cmsService.QueryCmsApiForMobility(
                            context.Message.QuoteRequestLocationProductId,
                            "Data",
                            "New",
                            "M2M/IoT"
                        );
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (1060e460-60de-4097-9345-30fddd4dd554) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.transactionCaptureException(transaction, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (a957fb9a-8fe0-4830-aa6a-746cf8d586b9) Unhandled Exception: {ex.Message}"
                );
                APM.transactionCaptureException(transaction, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                _logger.LogInformation(
                    "EdgebootConsumer EXIT {0}",
                    JsonConvert.SerializeObject(context)
                );
                var provider = await _sendEndpointProvider.GetSendEndpoint(
                    new Uri("queue:" + EventBusConstants.ServiceResponseQueue)
                );
                await provider.Send<ServiceAvailabilityResponseEvent>(returnEventData);

                await context.RespondAsync<MessageAccepted>(
                    new { Value = $"Received: {context.Message.Id}" }
                );

                APM.endTransaction(transaction);
            }
        }

        /// <summary>
        /// Awakens and checks the health of downstream APIs if last call timestamp is not set or if it has been more than 20 minutes since the last call.
        /// </summary>
        /// <param name="_logger">An ILogger instance for logging information related to EdgebootEventServiceConsumer.</param>
        /// <remarks>
        /// This function serves to keep the downstream APIs alive and check their health regularly.
        /// If the last call timestamp is not set, it calls the health checking API.
        /// If more than 20 minutes have passed since the last API call, it resets the last call timestamp and restarts the stopwatch, then calls the health checking API.
        /// </remarks>
        public static void AwakeDownstreamAPIs(ILogger<EdgebootEventServiceConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<EdgebootEventServiceConsumer> _logger)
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
                    $"{LoggingUtils.GetCallerName()} (7b1491d3-e47e-406a-818a-127b9430d388) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (a27733a7-860c-49aa-a4bb-c13e0cf0c1ef) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
