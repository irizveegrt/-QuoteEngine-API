using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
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
using Newtonsoft.Json;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using static DomainQE.Models.Shared;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    /// <summary>
    /// MobilityEventServiceConsumer class is responsible for consuming a ServiceAvailabilityRequestEvent and queries PIM and CMS APIs based on the product description.
    /// It then publishes a ServiceAvailabilityResponseEvent to the ServiceResponseQueue and responds with a MessageAccepted event.
    /// The class also handles awakening and checking the health of downstream APIs.
    /// </summary>
    /// <remarks>
    /// The MobilityEventServiceConsumer class implements the IConsumer interface for consuming ServiceAvailabilityRequestEvent messages.
    /// It initializes instances of ServerConfiguration, ILogger, PimService, and CmsService for further operations.
    /// Implements Consume method to process incoming messages and two methods to handle the health checking of APIs.
    /// </remarks>
    public class MobilityEventServiceConsumer : IConsumer<ServiceAvailabilityRequestEvent>
    {
        #region Fields
        private readonly ILogger<MobilityEventServiceConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly PimService _pimService;
        private readonly CmsService _cmsService;
        private readonly EbondedCarrierService _ebondedCarrierService;
        private readonly EbondedCarrierRepository _ebondedCarrierRepository;
        private readonly QuoteRepository _quoteRepository;
        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="MobilityEventServiceConsumer"/> class.
        /// </summary>
        /// <param name="config">An instance of <see cref="IOptionsMonitor{TOptions}"/> for accessing the current <see cref="ServerConfiguration"/> values.</param>
        /// <param name="sendEndpointProvider">An instance of <see cref="ISendEndpointProvider"/> for sending messages to message endpoints.</param>
        /// <param name="logger">An instance of <see cref="ILogger{TCategoryName}"/> for logging messages in the <see cref="MobilityEventServiceConsumer"/> class.</param>
        /// <param name="pimService">An instance of <see cref="PimService"/> for handling PIM (Product Information Management) service operations.</param>
        /// <param name="cmsService">An instance of <see cref="CmsService"/> for handling CMS (Content Management System) service operations.</param>
        /// <param name="ebondedCarrierRepository">An instance of <see cref="EbondedCarrierRepository"/></param>
        /// <param name="ebondedCarrierService">An instance of <see cref="EbondedCarrierService"/></param>
        /// <param name="quoteRepository">Quote Repo for updating Quote Status</param>
        /// <exception cref="ArgumentNullException">Thrown when the <paramref name="sendEndpointProvider"/> parameter is null.</exception>
        public MobilityEventServiceConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<MobilityEventServiceConsumer> logger,
            PimService pimService,
            CmsService cmsService,
            EbondedCarrierService ebondedCarrierService,
            EbondedCarrierRepository ebondedCarrierRepository,
            QuoteRepository quoteRepository
        )
        {
            _config = config.CurrentValue;
            _logger = logger;
            _pimService = pimService;
            _cmsService = cmsService;
            _ebondedCarrierService = ebondedCarrierService;
            _ebondedCarrierRepository = ebondedCarrierRepository;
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
        /// Asynchronously consumes a ServiceAvailabilityRequestEvent from the specified context and queries PIM and CMS APIs based on the product description.
        /// If the product matches specific descriptions (e.g., SMARTPHONE, BASICPHONE, TABLET, etc.), the QueryPIMApiForMobility method is called,
        /// else if the product is a SIM CARD, the QueryPIMApiForMobility_Accessory method is called.
        ///
        /// After retrieving the API response, publishes a ServiceAvailabilityResponseEvent to the ServiceResponseQueue and responds
        /// with a MessageAccepted event.
        /// </summary>
        /// <param name="context">ConsumeContext containing the ServiceAvailabilityRequestEvent to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <exception cref="Exception">Throws an unhandled exception in case of critical failures.</exception>
        public async Task Consume(ConsumeContext<ServiceAvailabilityRequestEvent> context)
        {
            var returnEventData = new ServiceAvailabilityResponseEvent();
            ITransaction transaction = APM.getTransaction("Mobility", ApiConstants.TypeRequest);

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
                    "MobilityConsumer.Consumer ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                returnEventData.QuoteRequestId = context.Message.QuoteRequestId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                returnEventData.QuoteRequestLocationProductID = context
                    .Message
                    .QuoteRequestLocationProductId;

                bool isQualified = true;

                bool isGraniteUnmatched = context.Message.Product.AccessType.Equals(
                    "Granite Unmatched",
                    StringComparison.InvariantCultureIgnoreCase
                );
                bool isGraniteUnmatchedRouterOrTablet =
                    isGraniteUnmatched
                    && (
                        StringHelper.CompareString(
                            context.Message.Product.ProductDesc,
                            "Router",
                            StringHelper.ComparisonType.Contains
                        )
                        || StringHelper.CompareString(
                            context.Message.Product.ProductDesc,
                            "Tablet",
                            StringHelper.ComparisonType.Contains
                        )
                    );

                /*if (
                    (
                        StringHelper.CompareString(context.Message.Product.SimCarrierName, "Verizon", StringHelper.ComparisonType.Contains) ||
                        StringHelper.CompareString(context.Message.Product.SecondarySIMCarrierName, "Verizon", StringHelper.ComparisonType.Contains)
                    )
                    &&
                    StringHelper.CompareString(context.Message.Product.AccessType, "Wireless Broadband", StringHelper.ComparisonType.Contains)
                )
                {
                    isQualified = await QueryMobilityPrequal(context.Message.QuoteRequestLocationProductId, "VZW");
                }*/

                _logger.LogInformation("Calling PIM for Mobility");
                PimResponse _pimResponse = null;

                if (isQualified)
                {
                    if (isGraniteUnmatched)
                    {
                        _pimResponse = await _pimService.QueryPIMApiForMobility_PlanOnly(
                            context.Message.QuoteRequestLocationProductId,
                            context.Message.Product
                        );
                    }
                    else if (
                        context
                            .Message.Product.ProductDesc.Replace(" ", "")
                            .Equals("SMARTPHONE", StringComparison.InvariantCultureIgnoreCase)
                        || context
                            .Message.Product.ProductDesc.Replace(" ", "")
                            .Equals("BASICPHONE", StringComparison.InvariantCultureIgnoreCase)
                        || context.Message.Product.ProductDesc.Equals(
                            "AIR CARD",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || context.Message.Product.ProductDesc.Contains(
                            "ROUTER",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || context.Message.Product.ProductDesc.Equals(
                            "MODEM",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || context.Message.Product.ProductDesc.Equals(
                            "TABLET",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || context
                            .Message.Product.ProductDesc.Replace(" ", "")
                            .Equals("HOTSPOT", StringComparison.InvariantCultureIgnoreCase)
                        || context
                            .Message.Product.ProductDesc.Replace(" ", "")
                            .Equals("NONE", StringComparison.InvariantCultureIgnoreCase)
                    )
                    {
                        _pimResponse = await _pimService.QueryPIMApiForMobility(
                            context.Message.QuoteBusinessUnit,
                            context.Message.QuoteRequestLocationProductId,
                            context.Message.Product,
                            companyId: context.Message.CompanyID
                        );
                    }
                    else if (
                        context.Message.Product.ProductDesc.Equals(
                            "SIM CARD",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    {
                        _pimResponse = await _pimService.QueryPIMApiForMobility_Accessory(
                            context.Message.QuoteRequestLocationProductId,
                            context.Message.Product
                        );
                    }
                }

                if (
                    _pimResponse != null
                    && Shared.IsA3OrDev(context.Message.CompanyID)
                    && (!isGraniteUnmatched || isGraniteUnmatchedRouterOrTablet)
                )
                {
                    var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForMobility(
                        quoteRequestLocationProductId: context
                            .Message
                            .QuoteRequestLocationProductId,
                        productDesc: context.Message.Product.ProductDesc.ToUpper(),
                        conversionType: context.Message.Product.ConversionType ?? null,
                        accessType: context.Message.Product.AccessType
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (298df952-4124-42ea-95ef-2c2cfe7087d5) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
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
                    $"{LoggingUtils.GetCallerName()} (719facc7-3ca0-4f1b-82eb-3c948cf072f4) Unhandled Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                _logger.LogInformation(
                    "MobilityConsumer.Consumer EXIT {0}",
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
        /// Queries the Mobility Gateway API (TBD) and the appriopriate Vendor Wireless BB API. VZW is the only implemented Wireless BB API currently
        /// </summary>
        /// <param name="quoteLocationProductId">The Quote Request Location Product ID</param>
        /// <param name="carrierKey">The 3-5 character carrier string, IE: VZW for Verizon</param>
        /// <returns>A bool representing if the task was successful</returns>
        protected async Task<bool> QueryMobilityPrequal(
            int quoteLocationProductId,
            string carrierKey
        )
        {
            // VZW implemented in Gateway API: Pending details on how to handle callbacks for VZW in Gateway API.
            //MobilityEbondedResponse mobilityResponse = await _ebondedCarrierService.QueryMobilityGateway(location, quoteLocationProductId, carrierKey);
            try
            {
                if (carrierKey == "VZW")
                {
                    VerizonFWAEbondedResponse verizonFWAResponse =
                        await _ebondedCarrierService.QueryVerizonFWA(quoteLocationProductId);
                    var verizonMappedResponse = _ebondedCarrierService.VerizonFWAResponseMapper(
                        verizonFWAResponse.PrequalResponse,
                        verizonFWAResponse.RequestId,
                        quoteLocationProductId
                    );
                    DataTable verizonFWADataTable = verizonMappedResponse.verizonTable;
                    bool isQualified = verizonMappedResponse.qualified;

                    await _ebondedCarrierRepository.SaveVerizonFWAResponse(verizonFWADataTable);

                    if (!isQualified)
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteLocationProductId,
                            QuoteDetailStatus.NoCarrierFound.ToString()
                        );
                    }

                    return isQualified;
                }
                return true;
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (e1ce22d1-ff5b-4d67-93d1-f3130cdd0a96) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (d5adb564-d3aa-4ea8-adbb-97055dfe964c) Exception: {ex.Message}"
                );
                return false;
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
        public static void AwakeDownstreamAPIs(ILogger<MobilityEventServiceConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<MobilityEventServiceConsumer> _logger)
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
                    $"{LoggingUtils.GetCallerName()} (1b3fe314-4de8-4502-9d4c-4911cf8cc5d8) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (c4bed42a-a05e-4287-8960-433dc67b9bee) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
