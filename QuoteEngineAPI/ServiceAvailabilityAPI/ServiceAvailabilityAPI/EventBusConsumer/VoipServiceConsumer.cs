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
    /// Represents a consumer class for VoIP services that implements the IConsumer interface for ServiceAvailabilityRequestEvent.
    /// </summary>
    /// <remarks>
    /// The VoipServiceConsumer class is responsible for consuming ServiceAvailabilityRequestEvent messages, processing them, and sending a ServiceAvailabilityResponseEvent.
    /// It also provides methods for awakening and checking the health of downstream APIs.
    /// </remarks>
    public class VoipServiceConsumer : IConsumer<ServiceAvailabilityRequestEvent>
    {
        #region Fields
        /// <summary>
        /// Provides a mechanism for logging events and errors in the VoipServiceConsumer class.
        /// </summary>
        private readonly ILogger<VoipServiceConsumer> _logger;

        /// <summary>
        /// Holds the server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Provides a mechanism for sending messages to an endpoint.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// Provides access to the PIM (Product Information Management) service.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// Provides access to the CMS (Content Management System) service.
        /// </summary>
        private readonly CmsService _cmsService;

        /// <summary>
        /// Quote Repository, primarily for Updating Status
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// Stopwatch to measure the time taken for operations.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// Holds the timestamp of the last call made.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// Dictionary to hold dependencies.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="VoipServiceConsumer"/> class.
        /// </summary>
        /// <param name="config">The server configuration settings.</param>
        /// <param name="sendEndpointProvider">The mechanism for sending messages to an endpoint.</param>
        /// <param name="logger">The mechanism for logging events and errors.</param>
        /// <param name="pimService">The PIM (Product Information Management) service.</param>
        /// <param name="cmsService">The CMS (Content Management System) service.</param>
        /// <param name="quoteRepository">Quote Repo for updating Quote Status</param>
        /// <exception cref="ArgumentNullException">Thrown when the sendEndpointProvider is null.</exception>
        public VoipServiceConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<VoipServiceConsumer> logger,
            PimService pimService,
            CmsService cmsService,
            QuoteRepository quoteRepository
        )
        {
            _config = config.CurrentValue;
            _logger = logger;
            _pimService = pimService;
            _cmsService = cmsService;
            _sendEndpointProvider =
                sendEndpointProvider
                ?? throw new ArgumentNullException(nameof(sendEndpointProvider));
            _quoteRepository = quoteRepository;
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// Asynchronously consumes a ServiceAvailabilityRequestEvent from the context, processes the request, and sends a ServiceAvailabilityResponseEvent.
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ServiceAvailabilityRequestEvent to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the entry of the method with the serialized context.
        /// 2. Creates a new ServiceAvailabilityResponseEvent object and populates it with data from the context.
        /// 3. Logs the call to the PIM service.
        /// 4. Calls the appropriate PIM API based on the ProductType in the context.
        /// 5. If the PIM response is not null, calls the CMS API for all VOIPs.
        /// 6. Publishes the response to the ServiceResponseQueue.
        /// 7. Sends a MessageAccepted response to the context.
        /// 8. Handles NullReferenceException and general Exception cases by logging critical errors.
        /// </remarks>
        public async Task Consume(ConsumeContext<ServiceAvailabilityRequestEvent> context)
        {
            ITransaction transaction = APM.getTransaction("VOIP", ApiConstants.TypeRequest);
            var returnEventData = new ServiceAvailabilityResponseEvent();

            try
            {
                _logger.LogInformation(
                    "VoIPConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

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

                returnEventData.QuoteRequestId = context.Message.QuoteRequestId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                returnEventData.QuoteRequestLocationProductID = context
                    .Message
                    .QuoteRequestLocationProductId;

                _logger.LogInformation("Calling PIM");

                if (!string.IsNullOrEmpty(context.Message.Product.ProductType))
                {
                    var _pimResponse =
                        context.Message.Product.ProductType.Equals(
                            "ePots",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                            ? await _pimService.QueryPIMApiForEPots(
                                context.Message.QuoteRequestLocationProductId,
                                context.Message.Product,
                                companyId: context.Message.CompanyID
                            )
                        : context.Message.Product.ProductType.Equals(
                            "HPBX",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                            ? await _pimService.QueryPIMApiForHPBX(
                                context.Message.QuoteRequestLocationProductId,
                                context.Message.Product,
                                companyId: context.Message.CompanyID
                            )
                        : context.Message.Product.ProductType.Equals(
                            "Business SIP",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                            ? await _pimService.QueryPIMApiForBusinessSIP(
                                context.Message.QuoteRequestLocationProductId,
                                context.Message.Product,
                                companyId: context.Message.CompanyID
                            )
                        : context.Message.Product.ProductType.Equals(
                            "Operator Connect for Microsoft Teams",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                            ? await _pimService.QueryPIMApiFor_OCMSTEAMS(
                                quoteBusinessUnit: context.Message.QuoteBusinessUnit,
                                context.Message.QuoteRequestLocationProductId,
                                context.Message.Product
                            )
                        //Standalone
                        //: ( context.Message.Product.ProductType.Equals("VOICEMAIL", StringComparison.InvariantCultureIgnoreCase)
                        //    )   ?
                        : await _pimService.QueryPIMApiForVoip_Standalones(
                            context.Message.QuoteRequestLocationProductId,
                            context.Message.Product
                        );

                    //CMS INVOCATION
                    if (_pimResponse != null && Shared.IsA3OrDev(context.Message.CompanyID))
                    {
                        var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForAllVOIPs(
                            context.Message.QuoteRequestLocationProductId,
                            true
                        );
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (16e954d6-c567-40a0-9365-18bd2ee10904) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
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
                    $"{LoggingUtils.GetCallerName()} (6a365449-611a-4c86-a9e4-d422964119a1) Unhandled Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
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
        /// <param name="_logger">An ILogger instance for logging information related to MobilityEventServiceConsumer.</param>
        /// <remarks>
        /// This function serves to keep the downstream APIs alive and check their health regularly.
        /// If the last call timestamp is not set, it calls the health checking API.
        /// If more than 20 minutes have passed since the last API call, it resets the last call timestamp and restarts the stopwatch, then calls the health checking API.
        /// </remarks>
        public static void AwakeDownstreamAPIs(ILogger<VoipServiceConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<VoipServiceConsumer> _logger)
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
                    $"{LoggingUtils.GetCallerName()} (f033d0bc-85ff-43a4-80eb-80644c2f32d2) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (282041d1-f228-4947-b0fe-07d75c015e79) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
