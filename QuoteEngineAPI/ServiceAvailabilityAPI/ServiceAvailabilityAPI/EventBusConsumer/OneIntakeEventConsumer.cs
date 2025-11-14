using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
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
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using ServiceAvailabilityAPI.Services.PIM;
using static DomainQE.Models.Shared;
using static NetworkIntelligence.Services.NetworkIntelligenceService;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class OneIntakeEventConsumer : IConsumer<OneIntakeBroadbandEvent>, IConsumer<OneIntakeDIAEvent>, IConsumer<OneIntakeEpikEvent>
    {
        #region Fields
        /// <summary>
        /// The logger used to log events, errors, or messages related to the OneIntakeEventConsumer.
        /// </summary>
        private readonly ILogger<OneIntakeEventConsumer> _logger;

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

        private readonly BroadbandRepository _broadbandRepository;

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
        /// Initializes a new instance of the <see cref="OneIntakeEventConsumer"/> class.
        /// </summary>
        /// <param name="config">The configuration settings for the server.</param>
        /// <param name="sendEndpointProvider">The provider for sending messages to an endpoint.</param>
        /// <param name="logger">The logger used to log events, errors, or messages related to the OneIntakeEventConsumer.</param>
        /// <param name="pimService">The service used to interact with the Product Information Management (PIM) system.</param>
        /// <param name="cmsService">The service used to interact with the Content Management System (CMS).</param>
        /// <param name="quoteRepository">Quote Repo for unhandled exceptions</param>
        /// <param name="broadbandRepository">Broadband repository for DB</param>
        /// <exception cref="ArgumentNullException">Thrown when the sendEndpointProvider is null.</exception>
        public OneIntakeEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<OneIntakeEventConsumer> logger,
            PimService pimService,
            CmsService cmsService,
            QuoteRepository quoteRepository,
            BroadbandRepository broadbandRepository
        )
        {
            _config = config.CurrentValue;
            _logger = logger;
            _pimService = pimService;
            _cmsService = cmsService;
            _quoteRepository = quoteRepository;
            _broadbandRepository = broadbandRepository;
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
        public async Task Consume(ConsumeContext<OneIntakeBroadbandEvent> context)
        {
            var returnEventData = new ConnectedToFiberBroadbandResponseEvent();
            ITransaction transaction = APM.getTransaction("OneIntake-BB", ApiConstants.TypeRequest);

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
                    "OneIntakeEventConsumer.Consume Broadband ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                returnEventData.QuoteRequestId = context.Message.QuoteRequestId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteRequestLocationID = context.Message.QuoteRequestLocationId;

                List<Task<bool>> updateFlagTasks = new List<Task<bool>>();

                #region pim - FindCheapeastProduct and cms invocation

                //PIM Call invocation: with Default Flag set with Cheapest product and CMS API call
                foreach (var productLocation in context.Message.Locations)
                {
                    _logger.LogInformation($"Calling PIM for {productLocation.QuoteRequestLocationProductId}");

                    var marketType = await QueryBBMarketType(
                        productLocation.Zip,
                        _broadbandRepository
                    );

                    BBPimDetails bBPimDetails = new BBPimDetails();
                    bBPimDetails.vendor = productLocation.vendor;
                    bBPimDetails.download = new GraniteSpeedAndUnit(
                        productLocation.DownloadCircuitSpeedinMbps,
                        "MBPS"
                    );
                    bBPimDetails.upload = new GraniteSpeedAndUnit(
                        productLocation.UploadCircuitSpeedinMbps,
                        "MBPS"
                    );

                    var _pimResponse = await _pimService.QueryForBB(
                        context.Message.QuoteBusinessUnit,
                        context.Message.QuoteCurrencyType,
                        productLocation.QuoteRequestLocationProductId,
                        marketType,
                        quoteType: QuoteType.OneIntake,
                        companyId: context.Message.CompanyID,
                        bBPimDetailsByVendor: bBPimDetails
                    );

                    if (_pimResponse != null)
                    {
                        if (
                            !_pimResponse.data.Any(x =>
                                StringHelper.CompareString(
                                    x.productCodeDesc,
                                    "Granite Unmatched Router",
                                    StringHelper.ComparisonType.Equals
                                )
                            ) && Shared.IsA3OrDev(context.Message.CompanyID)
                        )
                        {
                            await _cmsService.QueryCmsApiForBroadBandByProduct(
                                productLocation.QuoteRequestLocationProductId,
                                context.Message.QuoteCurrencyType,
                                QuoteType.OneIntake
                            );
                        }
                    }
                    else
                    {
                        await _quoteRepository.UpdateQuoteDetailStatusList(
                            context.Message.QuoteRequestLocationProductIds,
                            QuoteDetailStatus.NoPIMProductFound.ToString()
                        );
                    }
                }

                foreach (var id in context.Message.QuoteRequestLocationProductIds)
                {
                    updateFlagTasks.Add(
                        Task.Run(
                            () => _broadbandRepository.OneIntakeBBUpdateDefaultFlag(id)    
                        )    
                    );
                }

                await Task.WhenAll(updateFlagTasks);
                #endregion
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (0f5a3600-2aa3-4468-9b58-ef443d1d4da9) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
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
                    $"{LoggingUtils.GetCallerName()} (2c27e52f-b02a-4033-b574-8c4377a05dd0) Unhandled Exception: {ex.Message}"
                );
                APM.transactionCaptureException(transaction, ex);
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                _logger.LogInformation(
                    "OneIntakeEventConsumer Broadband EXIT {0}",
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
        /// Consumer for DIA Products that are OneIntake Force Prequalification
        /// </summary>
        /// <param name="context"></param>
        /// <returns>Sends the response message back through the DIA Service Response Queue</returns>
        public async Task Consume(ConsumeContext<OneIntakeDIAEvent> context)
        {
            var returnEventData = new ServiceAvailabilityDIAResponseEvent();
            ITransaction transaction = APM.getTransaction("OneIntake-DIA", ApiConstants.TypeRequest);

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
                    "OneIntakeEventConsumer.Consume DIA ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                returnEventData.QuoteRequestId = context.Message.QuoteRequestId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;

                foreach (var productLocation in context.Message.Locations)
                {
                    _logger.LogInformation($"Calling PIM for {productLocation.QuoteRequestLocationProductId}");

                    var pimResponse = await _pimService.QueryForDIA(
                        productLocation.QuoteRequestLocationProductId,
                        0,
                        productLocation.ProductType,
                        quoteType: QuoteType.OneIntake,
                        exactVendorRequested: productLocation.vendor,
                        exactSpeedRequested: decimal.Parse(productLocation.DownloadCircuitSpeedinMbps)
                    );

                    if (
                           pimResponse != null
                            && Shared.IsA3OrDev(context.Message.CompanyID)
                        )
                    {
                        if (!string.IsNullOrEmpty(productLocation.ProductDesc))
                        {
                            if (PimService.IsValidMNSService(productLocation.ProductDesc))
                            {
                                await _cmsService.QueryCmsApiForEdgeboot(
                                    productLocation.QuoteRequestLocationProductId
                                );
                            }

                            if (
                                StringHelper.CompareString(
                                        productLocation.ProductDesc,
                                        "Managed Network Services",
                                        StringHelper.ComparisonType.Contains
                                )
                            )
                            {
                                await _cmsService.QueryCmsApiForGuardianDIAAddon(
                                    productLocation.QuoteRequestLocationProductId
                                );
                            }
                        }
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (cde99942-657e-4f92-9866-f829a1877635) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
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
                    $"{LoggingUtils.GetCallerName()} (d3709905-bf58-4524-ae44-23df56fefdeb) Unhandled Exception: {ex.Message}"
                );
                APM.transactionCaptureException(transaction, ex);
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                _logger.LogInformation(
                    "OneIntakeEventConsumer DIA EXIT {0}",
                    JsonConvert.SerializeObject(context)
                );
                var provider = await _sendEndpointProvider.GetSendEndpoint(
                    new Uri("queue:" + EventBusConstants.ServiceResponseDIAQueue)
                );
                await provider.Send<ServiceAvailabilityDIAResponseEvent>(returnEventData);

                await context.RespondAsync<MessageAccepted>(
                    new { Value = $"Received: {context.Message.Id}" }
                );

                APM.endTransaction(transaction);
            }
        }

        /// <summary>
        /// Event Consumer for OneIntake Epik Quotes
        /// </summary>
        /// <param name="context"></param>
        /// <returns>Sends the message back through the BB response Queue</returns>
        public async Task Consume(ConsumeContext<OneIntakeEpikEvent> context)
        {
            var returnEventData = new ConnectedToFiberBroadbandResponseEvent();
            ITransaction transaction = APM.getTransaction("OneIntake-Epik", ApiConstants.TypeRequest);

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
                    "OneIntakeEventConsumer.Consume Epik ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                returnEventData.QuoteRequestId = context.Message.QuoteRequestId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteRequestLocationID = context.Message.QuoteRequestLocationId;

                #region pim - FindCheapeastProduct and cms invocation

                //PIM Call invocation: with Default Flag set with Cheapest product and CMS API call
                foreach (var productLocation in context.Message.Locations)
                {
                    _logger.LogInformation($"Calling PIM for {productLocation.QuoteRequestLocationProductId}");

                    if (StringHelper.CompareString(productLocation.AccessType, "Granite Provided", StringHelper.ComparisonType.Equals)
                        && StringHelper.CompareString(productLocation.ProductCodeDesc, "Yes", StringHelper.ComparisonType.Equals)    
                    )
                    {
                        #region Epik BB

                        decimal dlSpeed;
                        decimal ulSpeed;
                        PimResponse _pimResponseEpikBB = null;
                        PimResponse _pimResponseBB = null;

                        if (
                                decimal.TryParse(productLocation.DownloadCircuitSpeedinMbps, out dlSpeed) 
                                && decimal.TryParse(productLocation.UploadCircuitSpeedinMbps, out ulSpeed) 
                                && (
                                    dlSpeed > 10M
                                    || ulSpeed > 5M
                                )
                            )
                        {
                            var marketType = await QueryBBMarketType(
                                productLocation.Zip,
                                _broadbandRepository
                            );

                            BBPimDetails bBPimDetails = new BBPimDetails();
                            bBPimDetails.vendor = productLocation.vendor;
                            bBPimDetails.download = new GraniteSpeedAndUnit(
                                productLocation.DownloadCircuitSpeedinMbps,
                                "MBPS"
                            );
                            bBPimDetails.upload = new GraniteSpeedAndUnit(
                                productLocation.UploadCircuitSpeedinMbps,
                                "MBPS"
                            );

                            _pimResponseBB = await _pimService.QueryForBB(
                                context.Message.QuoteBusinessUnit,
                                context.Message.QuoteCurrencyType,
                                productLocation.QuoteRequestLocationProductId,
                                marketType,
                                quoteType: QuoteType.OneIntake,
                                companyId: context.Message.CompanyID,
                                bBPimDetailsByVendor: bBPimDetails
                            );

                            if (_pimResponseBB != null)
                            {
                                if (
                                    !_pimResponseBB.data.Any(x =>
                                        StringHelper.CompareString(
                                            x.productCodeDesc,
                                            "Granite Unmatched Router",
                                            StringHelper.ComparisonType.Equals
                                        )
                                    ) && Shared.IsA3OrDev(context.Message.CompanyID)
                                )
                                {
                                    await _cmsService.QueryCmsApiForBroadBandByProduct(
                                        productLocation.QuoteRequestLocationProductId,
                                        context.Message.QuoteCurrencyType,
                                        QuoteType.OneIntake
                                    );
                                }
                            }
                            else
                            {
                                await _quoteRepository.UpdateQuoteDetailStatusList(
                                    context.Message.QuoteRequestLocationProductIds,
                                    QuoteDetailStatus.NoPIMProductFound.ToString()
                                );
                            }
                        }
                        else
                        {
                            _pimResponseEpikBB = await _pimService.QueryForEpikBB(
                               productLocation.QuoteRequestLocationProductId,
                               productLocation.Term,
                               context.Message.QuoteBusinessUnit,
                               context.Message.QuoteCurrencyType,
                               productLocation.vendor,
                               productLocation.State,
                               productLocation.Country,
                               new List<VendorMappingDto>(),
                               QuoteType.OneIntake
                           );

                            if (_pimResponseEpikBB != null && Shared.IsA3OrDev(context.Message.CompanyID))
                            {
                                await _cmsService.QueryCmsApiForEpikWireline(productLocation.QuoteRequestLocationProductId);
                            }
                            else
                            {
                                await _quoteRepository.UpdateQuoteDetailStatusList(
                                    context.Message.QuoteRequestLocationProductIds,
                                    QuoteDetailStatus.NoPIMProductFound.ToString()
                                );
                            }
                        }

                        #endregion
                    }

                    #region Epik Edge

                    var _pimResponseEpikEdge = await _pimService.QueryForEpik(
                        productLocation.QuoteRequestLocationProductId,
                        productLocation.Term,
                        context.Message.QuoteBusinessUnit,
                        context.Message.CompanyID
                    );

                    if (_pimResponseEpikEdge != null && Shared.IsA3OrDev(context.Message.CompanyID))
                    {
                        await _cmsService.QueryCmsApiForEpik(productLocation.QuoteRequestLocationProductId);
                    }

                    #endregion
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (a50fa1dc-6bd5-45db-b274-7f3e28842fa0) ({context.Message.QuoteRequestId}) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.transactionCaptureException(transaction, ex);
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (bf2a80c2-ac89-4d32-b155-1ed6bd7c18cd) ({context.Message.QuoteRequestId}) Exception: {ex.Message}"
                );
                APM.transactionCaptureException(transaction, ex);
                await _quoteRepository.UpdateQuoteDetailStatusList(
                    context.Message.QuoteRequestLocationProductIds,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                _logger.LogInformation(
                    "OneIntakeEventConsumer Epik EXIT {0}",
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
        /// <param name="_logger">An ILogger instance for logging information related to OneIntakeEventConsumer.</param>
        /// <remarks>
        /// This function serves to keep the downstream APIs alive and check their health regularly.
        /// If the last call timestamp is not set, it calls the health checking API.
        /// If more than 20 minutes have passed since the last API call, it resets the last call timestamp and restarts the stopwatch, then calls the health checking API.
        /// </remarks>
        public static void AwakeDownstreamAPIs(ILogger<OneIntakeEventConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<OneIntakeEventConsumer> _logger)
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
                    $"{LoggingUtils.GetCallerName()} (594ed3eb-84f3-41ac-827d-4895c4a895b3) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (a1ee5561-5f73-4954-8588-c3cc17ac49b8) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
