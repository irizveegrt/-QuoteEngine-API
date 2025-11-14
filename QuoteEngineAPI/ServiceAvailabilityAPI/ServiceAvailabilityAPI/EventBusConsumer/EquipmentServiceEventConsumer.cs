using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
    /// The EquipmentServiceEventConsumer class is responsible for consuming ServiceAvailabilityRequestEvent events and processing them depending on the product type.
    /// It communicates with the PIM service and CMS service to process requests and generates a ServiceAvailabilityResponseEvent to be published in the response queue.
    /// </summary>
    /// <remarks>
    /// This class consists of the following methods:
    /// - Construct method: Initializes variables, starts the stopwatch for tracking time between health checkcalls, and prepares dependencies.
    /// - Consume: Responsible for consuming the ServiceAvailabilityRequestEvent and processing it depending on the product type. It interfaces with the PIM service and CMS service, and generates a ServiceAvailabilityResponseEvent to be published in the response queue.
    /// - AwakeDownstreamAPIs: Responsible for checking the health of downstream APIs and keeping them alive. It calls the health checking API if the last call timestamp is not set or if more than 20 minutes have passed since the last API call.
    /// - callHealthCheckAPIS: Iteratively checks the health of specified API endpoints by calling their health check path and logs the result.
    /// </remarks>
    public class EquipmentServiceEventConsumer : IConsumer<ServiceAvailabilityRequestEvent>
    {
        #region Fields
        /// <summary>
        /// Logger instance for logging events in the EquipmentServiceEventConsumer class.
        /// </summary>
        private readonly ILogger<EquipmentServiceEventConsumer> _logger;

        /// <summary>
        /// Configuration settings for the server.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Provider for sending messages to an endpoint.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// Service for interacting with the Product Information Management (PIM) system.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// Service for interacting with the Content Management System (CMS).
        /// </summary>
        private readonly CmsService _cmsService;

        /// <summary>
        /// Quote Repository, used for updating status
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// Stopwatch for tracking the duration of operations.
        /// </summary>
        private static Stopwatch stopWatch = null;

        /// <summary>
        /// Timestamp of the last call made.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// Dictionary for storing dependencies.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="EquipmentServiceEventConsumer"/> class.
        /// </summary>
        /// <param name="config">The server configuration settings.</param>
        /// <param name="sendEndpointProvider">The provider for sending messages to an endpoint.</param>
        /// <param name="logger">The logger instance for logging events.</param>
        /// <param name="pimService">The service for interacting with the PIM system.</param>
        /// <param name="cmsService">The service for interacting with the CMS.</param>
        /// <param name="quoteRepository">Quote repo for updating quote status</param>
        /// <exception cref="ArgumentNullException">Thrown when the sendEndpointProvider is null.</exception>
        public EquipmentServiceEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<EquipmentServiceEventConsumer> logger,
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
        /// Consumes the ServiceAvailabilityRequestEvent and processes it based on the provided Product type.
        /// For each product type, the function interfaces with the PIM service and CMS service.
        /// Once processed, the function publishes a ServiceAvailabilityResponseEvent to the response queue and sends an acknowledgment of MessageAccepted.
        /// </summary>
        /// <param name="context">The ConsumeContext object containing the ServiceAvailabilityRequestEvent message.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <exception cref="NullReferenceException">Thrown when an instance of a reference type is null and an attempt is made to access a property or method on it.</exception>
        /// <exception cref="Exception">Thrown when an unhandled exception occurs during processing of the message.</exception>
        public async Task Consume(ConsumeContext<ServiceAvailabilityRequestEvent> context)
        {
            var returnEventData = new ServiceAvailabilityResponseEvent();
            ITransaction transaction = APM.getTransaction(
                "Equipment-Guardian",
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
                    "EquipmentServiceEventConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                returnEventData.QuoteRequestId = context.Message.QuoteRequestId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                returnEventData.QuoteRequestLocationProductID = context
                    .Message
                    .QuoteRequestLocationProductId;

                QE.Business.Entities.PimResponse _pimResponse = null;

                if (Shared.StringHelper.CompareString(context.Message.Product.ProductType, "EQUIPMENT", Shared.StringHelper.ComparisonType.Equals))
                {
                    ISpan equipSpan = APM.getSpan("Equipment", "custom");
                    _pimResponse = await _pimService.QueryForEquipment(
                        context.Message.QuoteRequestLocationProductId,
                        context.Message.Product,
                        companyId: context.Message.CompanyID
                    );

                    // CMS API invocation :
                    if (_pimResponse != null && Shared.IsA3OrDev(context.Message.CompanyID))
                    {
                        var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForEquipment(
                            context.Message.QuoteRequestLocationProductId,
                            true
                        );
                    }
                    APM.endSpan(equipSpan);
                }
                else if (Shared.StringHelper.CompareString(context.Message.Product.ProductType, "GUARDIAN", Shared.StringHelper.ComparisonType.Equals))
                {
                    ISpan gdnSpan = APM.getSpan("Guardian", "custom");
                    _pimResponse = await _pimService.QueryForGuardian(
                        context.Message.QuoteRequestLocationProductId,
                        context.Message.Product,
                        companyId: context.Message.CompanyID
                    );
                    // CMS API invocation :
                    if (_pimResponse != null && Shared.IsA3OrDev(context.Message.CompanyID))
                    {
                        var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForGuardian(
                            context.Message.QuoteRequestLocationProductId,
                            true
                        );
                    }
                    APM.endSpan(gdnSpan);
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (747fc4ca-9354-4688-9ae3-537210802714) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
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
                    $"{LoggingUtils.GetCallerName()} (cd8cf3aa-0467-4d12-b305-c86a342d18a5) Unhandled Exception: {ex.Message}"
                );
                APM.transactionCaptureException(transaction, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                //publish the response.
                var provider = await _sendEndpointProvider.GetSendEndpoint(
                    new Uri("queue:" + EventBusConstants.ServiceResponseQueue)
                );
                await provider.Send<ServiceAvailabilityResponseEvent>(returnEventData);

                await context.RespondAsync<MessageAccepted>(
                    new { Value = $"Received: {context.Message.Id}" }
                );

                _logger.LogInformation(
                    "EquipmentServiceEventConsumer.Consume EXIT {0}",
                    JsonConvert.SerializeObject(context)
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
        public static void AwakeDownstreamAPIs(ILogger<EquipmentServiceEventConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<EquipmentServiceEventConsumer> _logger)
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
                    $"{LoggingUtils.GetCallerName()} (5239021a-9a1e-4590-a6a3-9e45d48f0b1e) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (4855b18b-9eca-4b0c-88e6-c6348740c139) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
