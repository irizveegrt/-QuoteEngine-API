using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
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
    /// ManagedStarlinkEventServiceConsumer class is responsible for consuming a ServiceAvailabilityRequestEvent and queries PIM and CMS APIs based on the product description.
    /// It then publishes a ServiceAvailabilityResponseEvent to the ServiceResponseQueue and responds with a MessageAccepted event.
    /// The class also handles awakening and checking the health of downstream APIs.
    /// </summary>
    /// <remarks>
    /// The ManagedStarlinkEventServiceConsumer class implements the IConsumer interface for consuming ServiceAvailabilityRequestEvent messages.
    /// It initializes instances of ServerConfiguration, ILogger, PimService, and CmsService for further operations.
    /// Implements Consume method to process incoming messages and two methods to handle the health checking of APIs.
    /// </remarks>
    public class ManagedStarlinkEventServiceConsumer : IConsumer<ServiceAvailabilityRequestEvent>
    {
        #region Fields
        private readonly ILogger<ManagedStarlinkEventServiceConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly PimService _pimService;
        private readonly CmsService _cmsService;
        private readonly QuoteRepository _quoteRepository;
        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ManagedStarlinkEventServiceConsumer"/> class.
        /// </summary>
        /// <param name="config">An instance of <see cref="IOptionsMonitor{TOptions}"/> for accessing the current <see cref="ServerConfiguration"/> values.</param>
        /// <param name="sendEndpointProvider">An instance of <see cref="ISendEndpointProvider"/> for sending messages to message endpoints.</param>
        /// <param name="logger">An instance of <see cref="ILogger{TCategoryName}"/> for logging messages in the <see cref="ManagedStarlinkEventServiceConsumer"/> class.</param>
        /// <param name="pimService">An instance of <see cref="PimService"/> for handling PIM (Product Information Management) service operations.</param>
        /// <param name="cmsService">An instance of <see cref="CmsService"/> for handling CMS (Content Management System) service operations.</param>
        /// <param name="quoteRepository">Quote Repo for updating Quote Status</param>
        /// <exception cref="ArgumentNullException">Thrown when the <paramref name="sendEndpointProvider"/> parameter is null.</exception>
        public ManagedStarlinkEventServiceConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<ManagedStarlinkEventServiceConsumer> logger,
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
        /// Asynchronously consumes a ServiceAvailabilityRequestEvent from the specified context and queries PIM API based on the product description.
        /// After retrieving the API response, publishes a ServiceAvailabilityResponseEvent to the ServiceResponseQueue and responds
        /// with a MessageAccepted event.
        /// </summary>
        /// <param name="context">ConsumeContext containing the ServiceAvailabilityRequestEvent to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <exception cref="Exception">Throws an unhandled exception in case of critical failures.</exception>
        public async Task Consume(ConsumeContext<ServiceAvailabilityRequestEvent> context)
        {
            //check and wake up downstream APIs if not already awake. - this is case where Queue for DIA is backlogged for 20+ min address API will fall asleep.
            AwakeDownstreamAPIs(_logger);

            var returnEventData = new ServiceAvailabilityResponseEvent();
            ITransaction transaction = APM.getTransaction(
                "ManagedStarlink",
                ApiConstants.TypeRequest
            );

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
                    "ManagedStarlinkConsumer.Consumer ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                returnEventData.QuoteRequestId = context.Message.QuoteRequestId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                returnEventData.QuoteRequestLocationProductID = context
                    .Message
                    .QuoteRequestLocationProductId;

                _logger.LogInformation("Calling PIM for ManagedStarlink");
                PimResponse _pimResponse = null;

                _pimResponse = await _pimService.QueryPIMApiForManagedStarlink(
                    context.Message.QuoteBusinessUnit,
                    context.Message.QuoteRequestLocationProductId,
                    context.Message.Product,
                    companyId: context.Message.CompanyID
                );
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (72ad0846-4ff7-4f99-b7c5-5b7b9719efea) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            catch (Exception ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (32b087e1-66e1-49b5-a27f-3802f6ad7d9f) Unhandled Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                _logger.LogInformation(
                    "ManagedStarlinkConsumer.Consumer EXIT {0}",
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
        /// <param name="_logger">An ILogger instance for logging information related to ManagedStarlinkEventServiceConsumer.</param>
        /// <remarks>
        /// This function serves to keep the downstream APIs alive and check their health regularly.
        /// If the last call timestamp is not set, it calls the health checking API.
        /// If more than 20 minutes have passed since the last API call, it resets the last call timestamp and restarts the stopwatch, then calls the health checking API.
        /// </remarks>
        public static void AwakeDownstreamAPIs(ILogger<ManagedStarlinkEventServiceConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<ManagedStarlinkEventServiceConsumer> _logger)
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
                    $"{LoggingUtils.GetCallerName()} (b25f9de1-98d1-4f0b-bdbd-27b84ad77928) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (f07b801b-3745-44da-b42c-3c1a0b6f2d7b) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
