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
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using Newtonsoft.Json;
using Polly;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using static NetworkIntelligence.Services.NetworkIntelligenceService;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    /// <summary>
    /// The consumer for the Epik Wireline Access Quotes
    /// </summary>
    public class EpikEventConsumer : IConsumer<EpikEvent>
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
        /// The stopwatch used to measure the time taken for operations.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// The timestamp of the last call made.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// The network intelligence service used to gather network intelligence data.
        /// </summary>
        private readonly NetworkIntelligenceService _networkIntelligenceService;

        /// <summary>
        /// Service for interacting with the Product Information Management (PIM) system.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// Service for interacting with the Content Management System (CMS).
        /// </summary>
        private readonly CmsService _cmsService;

        /// <summary>
        /// Field for Carrier Service to interact with Ebonded Carriers
        /// </summary>
        private readonly CarriersService _carriersService;

        /// <summary>
        /// Quote Repository, used for updating status
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// Broadband repo for DB Actions etc.
        /// </summary>
        private readonly BroadbandRepository _broadbandRepository;

        /// <summary>
        /// The dependencies used in this class.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        /// <summary>
        /// Constructor for the Epik Event consumer
        /// </summary>
        /// <param name="logger"></param>
        /// <param name="config"></param>
        /// <param name="sendEndpointProvider"></param>
        /// <param name="networkIntelligenceService">Network Intelligence service for Prequal</param>
        /// <param name="pimService">PIM service for Pricing etc</param>
        /// <param name="cmsService">CMS service for Cost</param>
        /// <param name="carriersService">Carrier Service for Ebonded Carriers</param>
        /// <param name="quoteRepository">Quote repo for updating quote status</param>
        /// <param name="broadbandRepository">The broadband repo</param>
        public EpikEventConsumer(
            ILogger<NetworkIntelligenceConsumer> logger,
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            NetworkIntelligenceService networkIntelligenceService,
            PimService pimService,
            CmsService cmsService,
            CarriersService carriersService,
            QuoteRepository quoteRepository,
            BroadbandRepository broadbandRepository
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _sendEndpointProvider = sendEndpointProvider;
            _networkIntelligenceService = networkIntelligenceService;
            _pimService = pimService;
            _cmsService = cmsService;
            _carriersService = carriersService;
            _quoteRepository = quoteRepository;
            _broadbandRepository = broadbandRepository;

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
        /// Consumes an <see cref="EpikEvent"/> message to process quoting information
        /// for broadband services and relays the necessary commands to various services
        /// and repositories to fulfill and respond to the quote request.
        /// </summary>
        /// <param name="context">The consume context with the message <see cref="EpikEvent"/>
        /// which contains information about the quote request and associated products.</param>
        /// <remarks>
        /// This method primarily checks if the access type specified in the message is "Granite Provided".
        /// If so, it queries the network intelligence API for broadband service availability at the provided locations.
        /// Depending on the response, this may lead to further calls to query building API, check carriers
        /// and vendors, and a decision on whether to invoke processing for broadband PIM/CMS or mobility PIM/CMS.
        ///
        /// Any unhandled exceptions during consumption, including null reference exceptions, are logged as critical.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when attempting to access a member on a null object reference.</exception>
        /// <exception cref="Exception">General exception thrown for unexpected errors during processing.</exception>
        public async Task Consume(ConsumeContext<EpikEvent> context)
        {
            ServiceAvailabilityResponseEvent saResponse = new ServiceAvailabilityResponseEvent();
            ITransaction transaction = APM.getTransaction("Epik", ApiConstants.TypeRequest);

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
                    "EpikEventConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                saResponse.QuoteRequestId = context.Message.QuoteRequestId;
                saResponse.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                saResponse.QuoteRequestLocationProductID = context
                    .Message
                    .QuoteRequestLocationProductId;
                saResponse.CompanyID = context.Message.CompanyID;

                if (
                    !string.IsNullOrEmpty(context.Message.AccessType)
                    && !string.IsNullOrEmpty(context.Message.ProductCodeDesc)
                    && context.Message.AccessType.Equals(
                        "Granite Provided",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                    && context.Message.ProductCodeDesc.Equals(
                        "Yes",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    var networkIntelResponse =
                        await _networkIntelligenceService.QueryNetworkIntelligenceApi(
                            context.Message.QuoteRequestId,
                            context.Message.QuoteRequestLocationId,
                            new List<int>(context.Message.QuoteRequestLocationProductId),
                            context.Message.Locations,
                            productType: "Broadband"
                        );

                    await _networkIntelligenceService.QueryBuildingSilverApi(
                        context.Message.QuoteRequestId,
                        context.Message.QuoteRequestLocationId,
                        new List<int>(context.Message.QuoteRequestLocationProductId),
                        context.Message.Locations,
                        "BROADBAND"
                    );

                    await _networkIntelligenceService.QueryBuildingSilverApi(
                        context.Message.QuoteRequestId,
                        context.Message.QuoteRequestLocationId,
                        new List<int>(context.Message.QuoteRequestLocationProductId),
                        context.Message.Locations,
                        "GRID-false"
                    );

                    await _carriersService.QueryEbondedVendors(
                        context.Message.QuoteRequestLocationId,
                        context.Message.Locations,
                        "EPIK"
                    );

                    var bbVendors = await _quoteRepository.GetBroadbandVendorsByLocation(
                        context.Message.QuoteRequestLocationId
                    );
                    bool isGrid = bbVendors.Any(x =>
                        x.GraniteVendor.Equals(
                            "Granite",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    );

                    bool isEpikBB =
                        bbVendors.Count() > 0
                        && bbVendors.Any(x =>
                            (
                                x.GraniteVendor.Contains(
                                    "Cox",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                || x.GraniteVendor.Contains(
                                    "Comcast",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                || x.GraniteVendor.Contains(
                                    "Spectrum",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                || x.GraniteVendor.Replace(" ", "")
                                    .Contains(
                                        "Altice - Suddenlink/Altice - Cablevision".Replace(" ", ""),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                            ) && !isGrid
                        );

                    string vendor = string.Empty;

                    if (bbVendors.FirstOrDefault() != null && isEpikBB)
                    {
                        bbVendors = bbVendors.Where(x =>
                            x.GraniteVendor.Contains(
                                "Cox",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            || x.GraniteVendor.Contains(
                                "Comcast",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            || x.GraniteVendor.Contains(
                                "Spectrum",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            || x.GraniteVendor.Replace(" ", "")
                                .Contains(
                                    "Altice - Suddenlink/Altice - Cablevision".Replace(" ", ""),
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                        );
                        vendor = bbVendors.FirstOrDefault().GraniteVendor ?? "";
                    }

                    await EpikBBPIMCMS(
                        context.Message.QuoteRequestLocationProductId,
                        context.Message.Term,
                        context.Message.QuoteBusinessUnit,
                        context.Message.QuoteCurrencyType,
                        context.Message.Locations.Zip,
                        context.Message.Locations.State,
                        context.Message.Locations.Country,
                        vendor,
                        isEpikBB,
                        isGrid,
                        isGrid ? context.Message.IpType : "",
                        isGrid ? context.Message.IpQuantity : 0,
                        bbVendors.ToList(),
                        companyId: context.Message.CompanyID
                    );
                }
                else
                {
                    await EpikMobilityPIMCMS(
                        context.Message.QuoteRequestLocationProductId,
                        context.Message.Term,
                        context.Message.QuoteBusinessUnit,
                        companyId: context.Message.CompanyID
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (2c91cad5-05cf-4594-b604-d7a1c1a16dbd) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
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
                    $"{LoggingUtils.GetCallerName()} (a93846cc-4986-4fb9-b844-5c0322ea4d35) Unhadled Exception: {ex.Message}"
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
                await provider.Send<ServiceAvailabilityResponseEvent>(saResponse);

                await context.RespondAsync<MessageAccepted>(
                    new { Value = $"Received: {context.Message.Id}" }
                );

                APM.endTransaction(transaction);
            }
        }

        /// <summary>
        /// Processes the Epik mobility Product Information Management (PIM) and Cost Management System (CMS)
        /// flow for a given quote request location product ID, term, and business unit.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID used to query the PIM service.</param>
        /// <param name="term">The term associated with the quote request for querying the PIM service.</param>
        /// <param name="quoteBusinessUnit">The business unit associated with the quote request for querying the PIM service.</param>
        /// <returns>
        /// A <see cref="Task{bool}"/> representing the asynchronous operation, with a value of <c>true</c> indicating
        /// the operation completed successfully.
        /// </returns>
        /// <remarks>
        /// This method asynchronously invokes the PIM service with the provided parameters, and if a response is returned,
        /// it proceeds to query the CMS API for Epik. The method assumes success and always returns true.
        /// </remarks>
        public async Task<bool> EpikMobilityPIMCMS(
            int quoteRequestLocationProductId,
            string term,
            string quoteBusinessUnit,
            string companyId = ""
        )
        {
            // Normal PIM Epik Flow
            var _pimResponse = await _pimService.QueryForEpik(
                quoteRequestLocationProductId,
                term,
                quoteBusinessUnit,
                companyId: companyId
            );

            if (_pimResponse != null && Shared.IsA3OrDev(companyId))
            {
                var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForEpik(
                    quoteRequestLocationProductId,
                    true
                );
            }
            return true;
        }

        /// <summary>
        /// Processes the Epik Broadband (BB) Product Information Management (PIM) flow given quote request details and carrier information.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The product ID of the quote request location used to query the PIM service.</param>
        /// <param name="term">The term associated with the quote request for querying the PIM service.</param>
        /// <param name="quoteBusinessUnit">The business unit associated with the quote request for querying the PIM service.</param>
        /// <param name="quoteCurrencyType">Currency type, CAD OR USD</param>
        /// <param name="zip">Zip code</param>
        /// <param name="carrier">The carrier associated with the broadband service for querying the PIM service.</param>
        /// <param name="country">US or Canada</param>
        /// <param name="stateCode">The state code associated with the location for querying the PIM service.</param>
        /// <param name="isEpikBB">Determing which PIM calls to do</param>
        /// <param name="isGrid">If it is the Grid Epik Wireline Access flow for PIM</param>
        /// <param name="ipType">Static or Dynamic</param>
        /// <param name="ipQuantity">The quantity if Static</param>
        /// <param name="epikVendors">Epik Vendors list that prequal</param>
        /// <param name="companyId">The Company for the quote</param>
        /// <returns>
        /// A <see cref="Task{bool}"/> representing the asynchronous operation, which upon completion,
        /// always returns <c>true</c> indicating that the operation is considered successful regardless of the PIM response.
        /// </returns>
        /// <remarks>
        /// This asynchronous method invokes the PIM service with specific parameters related to broadband offers
        /// including the quote request location product ID, term, business unit, carrier, and state code.
        /// The method is currently implemented to assume success without evaluating the PIM service response.
        /// </remarks>
        public async Task<bool> EpikBBPIMCMS(
            int quoteRequestLocationProductId,
            string term,
            string quoteBusinessUnit,
            string quoteCurrencyType,
            string zip,
            string stateCode,
            string country,
            string carrier,
            bool isEpikBB,
            bool isGrid,
            string ipType,
            float ipQuantity,
            List<VendorMappingDto> epikVendors,
            string companyId = ""
        )
        {
            if (isGrid)
            {
                var pimResponse = await _pimService.QueryForEpikGrid(
                    quoteRequestLocationProductId,
                    term,
                    quoteBusinessUnit,
                    quoteCurrencyType,
                    ipType,
                    ipQuantity
                );
            }
            else if (isEpikBB)
            {
                var pimResponse = await _pimService.QueryForEpikBB(
                    quoteRequestLocationProductId,
                    term,
                    quoteBusinessUnit,
                    quoteCurrencyType,
                    carrier,
                    stateCode,
                    country,
                    epikVendors: epikVendors
                );

                if (pimResponse != null && Shared.IsA3OrDev(companyId))
                {
                    await _cmsService.QueryCmsApiForEpikWireline(quoteRequestLocationProductId);
                }
            }
            else
            {
                var marketType = await QueryBBMarketType(zip, _broadbandRepository);
                var pimResponse = await _pimService.QueryForBB(
                    quoteBusinessUnit,
                    quoteCurrencyType,
                    quoteRequestLocationProductId,
                    marketType,
                    quoteType: Shared.QuoteType.Epik,
                    companyId: companyId
                );

                if (pimResponse != null)
                {
                    await _networkIntelligenceService.FindCheapestEpikProduct(
                        quoteRequestLocationProductId
                    );
                }
            }
            await EpikMobilityPIMCMS(
                quoteRequestLocationProductId,
                term,
                quoteBusinessUnit,
                companyId: companyId
            );

            return true;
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
        public static void AwakeDownstreamAPIs(ILogger<EpikEventConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<EpikEventConsumer> _logger)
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
                    $"{LoggingUtils.GetCallerName()} (a5299cec-8b26-4876-865a-ecee5819e183) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (856c5654-8188-45d0-876a-70167d5f691c) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
