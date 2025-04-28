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

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    /// <summary>
    /// The POTSServiceEventConsumer class is responsible for consuming ServiceAvailabilityPOTSRequestEvent messages and processing them.
    /// It performs the following steps:
    /// 1. Logs the received context.
    /// 2. Creates a new ServiceAvailabilityPOTSResponseEvent object and populates it with data from the context.
    /// 3. Validates the phone number and proceeds with further processing if it's valid.
    /// 4. Calls the NPANXXInfo service and checks if the carrier and state are not null.
    /// 5. Saves the internal POTS response and calls the PIM API if the save operation is successful.
    /// 6. Invokes the CMS API for POTS.
    /// 7. Wakes up downstream APIs if not already awake.
    /// 8. Publishes the response to the ServiceResponsePOTSQueue.
    /// 9. Responds with a MessageAccepted object.
    /// In case of any exceptions, appropriate error logging is done and the method continues with the next steps.
    /// </summary>
    public class POTSServiceEventConsumer : IConsumer<ServiceAvailabilityPOTSRequestEvent>
    {
        #region Fields
        /// <summary>
        /// Provides a mechanism for logging events and errors.
        /// </summary>
        private readonly ILogger<POTSServiceEventConsumer> _logger;

        /// <summary>
        /// Contains the server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Provides a mechanism for sending messages to an endpoint.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// Represents the POTSService which provides services related to the Plain Old Telephone System.
        /// </summary>
        private readonly POTSService _potsService;

        /// <summary>
        /// Represents the repository for managing quotes.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// Represents a stopwatch for measuring time intervals.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// Represents a stopwatch for measuring operation time intervals.
        /// </summary>
        private Stopwatch operationStopWatch;

        /// <summary>
        /// Represents the timestamp of the last call.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// Represents a collection of dependencies.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        /// <summary>
        /// Represents the CMS service.
        /// </summary>
        private readonly CmsService _cmsService;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="POTSServiceEventConsumer"/> class.
        /// </summary>
        /// <param name="config">The server configuration settings.</param>
        /// <param name="sendEndpointProvider">The mechanism for sending messages to an endpoint.</param>
        /// <param name="logger">The mechanism for logging events and errors.</param>
        /// <param name="potsService">The POTSService which provides services related to the Plain Old Telephone System.</param>
        /// <param name="quoteRepository">The repository for managing quotes.</param>
        /// <param name="cmsService">The CMS service.</param>
        /// <exception cref="ArgumentNullException">Thrown when the sendEndpointProvider is null.</exception>
        public POTSServiceEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<POTSServiceEventConsumer> logger,
            POTSService potsService,
            QuoteRepository quoteRepository,
            CmsService cmsService
        )
        {
            _config = config.CurrentValue;
            _logger = logger;
            _potsService = potsService;
            _quoteRepository = quoteRepository;
            _cmsService = cmsService;

            _sendEndpointProvider =
                sendEndpointProvider
                ?? throw new ArgumentNullException(nameof(sendEndpointProvider));
            Dependencies = new Dictionary<string, string>() { { "QE_Service", _config.QEUrl } };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// Asynchronously consumes the ServiceAvailabilityPOTSRequestEvent message from the context and processes it.
        /// This method performs the following steps:
        /// 1. Logs the received context.
        /// 2. Creates a new ServiceAvailabilityPOTSResponseEvent object and populates it with data from the context.
        /// 3. Validates the phone number and proceeds with further processing if it's valid.
        /// 4. Calls the NPANXXInfo service and checks if the carrier and state are not null.
        /// 5. Saves the internal POTS response and calls the PIM API if the save operation is successful.
        /// 6. Invokes the CMS API for POTS.
        /// 7. Wakes up downstream APIs if not already awake.
        /// 8. Publishes the response to the ServiceResponsePOTSQueue.
        /// 9. Responds with a MessageAccepted object.
        /// In case of any exceptions, appropriate error logging is done and the method continues with the next steps.
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ServiceAvailabilityPOTSRequestEvent message.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public async Task Consume(ConsumeContext<ServiceAvailabilityPOTSRequestEvent> context)
        {
            var returnEventData = new ServiceAvailabilityPOTSResponseEvent();
            ITransaction transaction = APM.getTransaction("POTS", ApiConstants.TypeRequest);

            try
            {
                transaction.SetLabel(
                    "Quote-Info",
                    $"QE ID: {context.Message.QuoteRequestId} | QRL ID: {context.Message.QuoteRequestLocationId} | QLP ID: {context.Message.QuoteRequestLocationProductId} | TN: {context.Message.QuoteRequestLocationPhoneNumber}"
                );
                transaction.SetLabel("QE-ID", context.Message.QuoteRequestId);
                transaction.SetLabel("QRL-ID", context.Message.QuoteRequestLocationId);
                transaction.SetLabel("QLP-ID", context.Message.QuoteRequestLocationProductId);
                transaction.SetLabel(
                    "Company",
                    $"{(string.IsNullOrEmpty(context.Message.CompanyID) ? "A3" : context.Message.CompanyID)}"
                );

                operationStopWatch = new Stopwatch();
                operationStopWatch.Start();

                _logger.LogInformation(
                    "POTSServiceEventConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                returnEventData.QuoteRequestLocationProductId = context
                    .Message
                    .QuoteRequestLocationProductId;
                returnEventData.QuoteRequestId = context.Message.QuoteRequestId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                returnEventData.QuoteRequestLocationPhoneNumber = context
                    .Message
                    .QuoteRequestLocationPhoneNumber;
                returnEventData.QuoteLocationState = context.Message.QuoteLocationState;
                returnEventData.QuoteCurrencyType = context.Message.QuoteCurrencyType;

                List<string> canadaStates = new List<string>(
                    new string[]
                    {
                        "BC",
                        "ON",
                        "QC",
                        "SK",
                        "NL",
                        "PE",
                        "NS",
                        "NB",
                        "MB",
                        "AB",
                        "YT",
                        "NT",
                        "NU",
                    }
                );
                bool isCanada = canadaStates
                    .Where(x => x.Contains(context.Message.QuoteLocationState.ToUpper()))
                    .Any();
                ISpan potsPrequalSpan = APM.getSpan("POTS-Prequal", "custom");
                var isTelephoneNum = CheckTelephone(
                    returnEventData.QuoteRequestLocationPhoneNumber
                );
                if (isTelephoneNum)
                {
                    NPANXXResponse returnEventData1 = new NPANXXResponse();
                    returnEventData1 = await _potsService.CallNPANXXInfo(
                        returnEventData,
                        operationStopWatch,
                        isCanada
                    );

                    // Checking whether the state and the carrier are null
                    //LEC is NOT NULL and State is null : take A3 send state
                    if (
                        !string.IsNullOrEmpty(returnEventData1.Carrier)
                        && (
                            !string.IsNullOrEmpty(returnEventData1.StateCode)
                            || (!string.IsNullOrEmpty(context.Message.QuoteLocationState))
                        )
                    )
                    {
                        // Calling the Save Proc to save the Internal response

                        PotsResponse pots = new PotsResponse();

                        var postPOTSdata = new PotsResponse()
                        {
                            QuoteRequestLocationProductID = returnEventData1.QuotelocationProductId,
                            GraniteProductDescription = context.Message.productDescription,
                            GraniteProductGroup = context.Message.productGroup,
                            GraniteProductFamily = context.Message.productFamily,
                            GraniteVendor = returnEventData1.Carrier,
                            State = string.IsNullOrEmpty(returnEventData1.StateCode)
                                ? context.Message.QuoteLocationState
                                : returnEventData1.StateCode,
                            UsageGroup = returnEventData1.UsageGroup,
                            RateGroup = returnEventData1.RateGroup,
                            GraniteProductType = context.Message.ProductType,
                            term = context.Message.term,
                            Vendor = context.Message.vendor,
                        };

                        int result = await _potsService.SaveInternalPOTSResponse(
                            postPOTSdata,
                            operationStopWatch
                        );
                        APM.endSpan(potsPrequalSpan);

                        if (result == 0)
                        {
                            returnEventData = await _potsService.CallPIMAPI(
                                context.Message.QuoteBusinessUnit,
                                context.Message.QuoteCurrencyType,
                                returnEventData,
                                postPOTSdata,
                                context.Message.CompanyID
                            );
                        }

                        //CMS POTS
                        // CMS API invocation :
                        if (returnEventData != null && Shared.IsA3OrDev(context.Message.CompanyID))
                        {
                            var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForPOTS(
                                returnEventData,
                                context.Message.QuoteCurrencyType,
                                true
                            );
                        }
                    }
                    else
                    {
                        // EPIK PIM Call
                        returnEventData = await _potsService.CallPIMAPI(
                            context.Message.QuoteBusinessUnit,
                            context.Message.QuoteCurrencyType,
                            returnEventData,
                            null,
                            context.Message.CompanyID,
                            callEpikPIM: true
                        );

                        // EPIK CMS Call
                        if (Shared.IsA3OrDev(context.Message.CompanyID))
                        {
                            var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForEpik(
                                returnEventData.QuoteRequestLocationProductId
                            );
                        }
                    }
                }
                else
                {
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (f9bbb10b-543b-4c9a-8d97-31817502ded0) Exception: TelephoneNum for Location is Null"
                    );
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        returnEventData.QuoteRequestLocationProductId,
                        QuoteDetailStatus.PotsValidationError.ToString()
                    );
                    APM.endSpan(potsPrequalSpan);
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (606287e7-1451-4209-97d8-6c98360f590c) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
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
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1cc09544-11ec-4bc5-a21d-8fa615b236d8) Unhandled Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                _logger.LogInformation(
                    "POTSServiceEventConsumer.Consume EXIT {0}",
                    JsonConvert.SerializeObject(context)
                );

                //check and wake up downstream APIs if not already awake.
                AwakeDownstreamAPIs(_logger);

                //publish the response.
                var provider = await _sendEndpointProvider.GetSendEndpoint(
                    new Uri("queue:" + EventBusConstants.ServiceResponsePOTSQueue)
                );
                await provider.Send<ServiceAvailabilityPOTSResponseEvent>(returnEventData);

                await context.RespondAsync<MessageAccepted>(
                    new { Value = $"Received: {context.Message.Id}" }
                );

                APM.endTransaction(transaction);
            }
        }

        /// <summary>
        /// Checks if the given telephone number is valid or not.
        /// </summary>
        /// <param name="telephoneNum">The telephone number to be checked as a string.</param>
        /// <returns>Returns true if the telephone number is not null or empty, otherwise returns false.</returns>
        public bool CheckTelephone(string telephoneNum)
        {
            bool isSuccess = true;
            if (string.IsNullOrEmpty(telephoneNum))
            {
                isSuccess = false;
            }
            return isSuccess;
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
        public static void AwakeDownstreamAPIs(ILogger<POTSServiceEventConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<POTSServiceEventConsumer> _logger)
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
                    $"{LoggingUtils.GetCallerName()} (a6205b9d-9121-4da3-a6ad-7727e9cfb035) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (70aec7cc-a93f-4119-9198-7d4d77acf2cd) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
