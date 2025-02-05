using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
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
    /// DIAServiceEventConsumer class implements IConsumer interface for ServiceAvailabilityDIARequestEvent and ServiceAvailabilityDIARequestHPEvent,
    /// asynchronously processing incoming events, calling necessary APIs, and publishing responses to specified queues.
    /// </summary>
    /// <remarks>
    /// The class relies on DIAService for calling various APIs, processes incoming messages by generating appropriate responses,
    /// and ensures that downstream APIs are awake and responsive. It also handles exceptions and logs relevant information.
    /// </remarks>
    /// <seealso cref="DIAService"/>
    /// <seealso cref="ServiceAvailabilityDIARequestEvent"/>
    /// <seealso cref="ServiceAvailabilityDIARequestHPEvent"/>
    public class DIAServiceEventConsumer
        : IConsumer<ServiceAvailabilityDIARequestEvent>,
            IConsumer<ServiceAvailabilityDIARequestHPEvent>,
            IConsumer<ServiceAvailabilityDIARequestG360Event>,
            IConsumer<UpdateDIAEvent>
    {
        #region Fields
        /// <summary>
        /// Represents a type used to perform logging.
        /// </summary>
        private readonly ILogger<DIAServiceEventConsumer> _logger;

        /// <summary>
        /// Represents the server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Represents a type used to send messages to an endpoint.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// Represents the DIA service.
        /// </summary>
        private readonly DIAService _diaService;

        /// <summary>
        /// Represents the DIA service.
        /// </summary>
        private readonly CmsService _cmsService;

        /// <summary>
        /// PIM service variable
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// Represents a stopwatch that measures elapsed time for intervals.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// Represents a stopwatch that measures elapsed time for operations.
        /// </summary>
        private Stopwatch operationStopWatch;

        /// <summary>
        /// Represents the last call timestamp.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// Represents a collection of dependencies.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        /// <summary>
        /// Quote Repostiry, namely for updating statuses here
        /// </summary>
        private readonly QuoteRepository _quoteRepository;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="DIAServiceEventConsumer"/> class.
        /// </summary>
        /// <param name="config">The server configuration settings.</param>
        /// <param name="sendEndpointProvider">The send endpoint provider.</param>
        /// <param name="logger">The logger.</param>
        /// <param name="diaService">The DIA service.</param>
        /// <param name="pimService">The service for PIM</param>
        /// <param name="cmsService">The cost service</param>
        /// <param name="quoteRepository">The quote repo</param>
        /// <exception cref="ArgumentNullException">Thrown when the send endpoint provider is null.</exception>
        public DIAServiceEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<DIAServiceEventConsumer> logger,
            DIAService diaService,
            PimService pimService,
            CmsService cmsService,
            QuoteRepository quoteRepository
        )
        {
            _config = config.CurrentValue;
            _logger = logger;
            _diaService = diaService;
            _pimService = pimService;
            _cmsService = cmsService;
            _quoteRepository = quoteRepository;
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
        /// Asynchronously consumes the ServiceAvailabilityDIARequestEvent message from the message bus, processes the requests, and generates appropriate responses.
        /// </summary>
        /// <param name="context">The ConsumeContext contains the Message being consumed along with metadata related to the consumption.</param>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the entry and received event data
        /// 2. Creates a new ServiceAvailabilityDIAResponseEvent object and populates its necessary properties from the received message
        /// 3. Attempts to call the MS Post Rfq, MS Get Rfq and PIM API services sequentially, updating the response event object accordingly with the returned results
        /// 4. Ensures that downstream APIs are awake
        /// 5. Publishes the ServiceAvailabilityDIAResponseEvent to the ServiceResponseDIAQueue
        /// 6. Responds with a MessageAccepted object indicating the original message has been received and processed
        /// 7. Logs any exceptions that may have occurred during the processing and the exit event data
        /// </remarks>
        /// <exception cref="NullReferenceException">Throws if a NullReferenceException occurs during the processing of the event.</exception>
        /// <exception cref="Exception">Throws if an Exception occurs during the processing of the event.</exception>
        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestEvent> context)
        {
            var returnEventData = new ServiceAvailabilityDIAResponseEvent();
            var transaction = APM.getTransaction("DIA", ApiConstants.TypeRequest);

            try
            {
                transaction.SetLabel(
                    "Quote-Info",
                    $"QE ID: {context.Message.QuoteRequesttId} | QRL ID: {context.Message.QuoteRequestLocationId} | QLP ID: {context.Message.QuoteRequestLocationProductId}"
                );
                transaction.SetLabel("QE-ID", context.Message.QuoteRequesttId);
                transaction.SetLabel("QRL-ID", context.Message.QuoteRequestLocationId);
                transaction.SetLabel("QLP-ID", context.Message.QuoteRequestLocationProductId);
                transaction.SetLabel(
                    "Company",
                    $"{(string.IsNullOrEmpty(context.Message.CompanyID) ? "A3" : context.Message.CompanyID)}"
                );

                returnEventData.QuoteRequestLocationProductID = context
                    .Message
                    .QuoteRequestLocationProductId;
                returnEventData.QuoteRequestId = context.Message.QuoteRequesttId;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteCurrencyType = context.Message.QuoteCurrencyType;

                operationStopWatch = new Stopwatch();
                operationStopWatch.Start();

                _logger.LogInformation(
                    "DIAServiceEventConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                (
                    ServiceAvailabilityDIAResponseEvent returnEventData1,
                    MSPostResponse responseMSPost
                ) = await _diaService.CallMSPostRfq(
                    returnEventData,
                    context.Message,
                    operationStopWatch
                );

                returnEventData = returnEventData1;

                if (responseMSPost != null)
                {
                    //Get MS Calll
                    (
                        ServiceAvailabilityDIAResponseEvent returnEventData2,
                        int returnPartnerResponseId
                    ) = await _diaService.CallMSGetRfq(
                        returnEventData,
                        context.Message,
                        responseMSPost.rfqTrackNum,
                        operationStopWatch
                    );

                    returnEventData = returnEventData2;

                    if (returnPartnerResponseId > 0 && returnEventData._msResponse != null)
                    {
                        #region PIM Call
                        returnEventData = await _diaService.CallPIMAPI(
                            returnEventData,
                            returnPartnerResponseId,
                            context.Message.ProductType
                        );

                        returnEventData = await _diaService.CallPIMAPI(
                            returnEventData,
                            returnPartnerResponseId,
                            context.Message.ProductType
                        );

                        if (
                            returnEventData._pimResponse != null
                            && Shared.IsA3OrDev(context.Message.CompanyID)
                        )
                        {
                            if (!string.IsNullOrEmpty(context.Message.ProductDesc))
                            {
                                if (PimService.IsValidMNSService(context.Message.ProductDesc))
                                {
                                    await _cmsService.QueryCmsApiForEdgeboot(
                                        returnEventData.QuoteRequestLocationProductID
                                    );
                                }

                                if (
                                    context.Message.ProductDesc.Contains(
                                        "Managed Network Services",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                {
                                    await _cmsService.QueryCmsApiForGuardianDIAAddon(
                                        returnEventData.QuoteRequestLocationProductID
                                    );
                                }
                            }
                        }
                        #endregion
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled null ref exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (893a8d0e-2310-4f37-8954-88971464f853) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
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
                    $"{LoggingUtils.GetCallerName()} (d53dca2d-b474-4a84-9a22-9edafe823151) Unhandled Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                //check and wake up downstream APIs if not already awake.
                _logger.LogInformation(
                    "DIAServiceEventConsumer.Consume EXIT {0}",
                    JsonConvert.SerializeObject(context)
                );
                AwakeDownstreamAPIs(_logger);

                //publish the response.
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
        /// Asynchronously consumes a ServiceAvailabilityDIARequestHPEvent by processing the request, invoking necessary API calls,
        /// and publishing the response to a specified queue.
        /// </summary>
        /// <param name="context">The ConsumeContext object containing the ServiceAvailabilityDIARequestHPEvent message.</param>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Logs entry and initialization.
        /// 2. Creates a ServiceAvailabilityDIAResponseEvent object with required data from the context message.
        /// 3. Calls MS Post RFQ API and updates the returnEventData object.
        /// 4. If the response from MS Post is not null, calls MS Get RFQ API and updates the returnEventData object.
        /// 5. If the returnPartnerResponseId is valid and the _msResponse field is not null, calls the PIM API and updates the returnEventData object.
        /// 6. Wakes up downstream APIs if necessary.
        /// 7. Publishes the response to the ServiceResponseDIAQueue.
        /// 8. Responds to the context message with the "MessageAccepted" status.
        /// 9. Logs exceptions and errors, as well as function exit.
        /// </remarks>
        /// <exception cref="NullReferenceException">Throws if encountering an unhandled null reference exception.</exception>
        /// <exception cref="Exception">Throws if encountering any unhandled exceptions.</exception>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestHPEvent> context)
        {
            var returnEventData = new ServiceAvailabilityDIAResponseEvent();
            var transaction = APM.getTransaction("DIA", ApiConstants.TypeRequest);

            try
            {
                transaction.SetLabel(
                    "Quote-Info",
                    $"QE ID: {context.Message.QuoteRequesttId} | QRL ID: {context.Message.QuoteRequestLocationId} | QLP ID: {context.Message.QuoteRequestLocationProductId}"
                );
                transaction.SetLabel("QE-ID", context.Message.QuoteRequesttId);
                transaction.SetLabel("QRL-ID", context.Message.QuoteRequestLocationId);
                transaction.SetLabel("QLP-ID", context.Message.QuoteRequestLocationProductId);
                transaction.SetLabel(
                    "Company",
                    $"{(string.IsNullOrEmpty(context.Message.CompanyID) ? "A3" : context.Message.CompanyID)}"
                );

                returnEventData.QuoteRequestLocationProductID = context
                    .Message
                    .QuoteRequestLocationProductId;
                returnEventData.QuoteRequestId = context.Message.QuoteRequesttId;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteCurrencyType = context.Message.QuoteCurrencyType;

                operationStopWatch = new Stopwatch();
                operationStopWatch.Start();

                _logger.LogInformation(
                    "DIAServiceEventConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                (
                    ServiceAvailabilityDIAResponseEvent returnEventData1,
                    MSPostResponse responseMSPost
                ) = await _diaService.CallMSPostRfq(
                    returnEventData,
                    context.Message,
                    operationStopWatch
                );

                returnEventData = returnEventData1;

                if (responseMSPost != null)
                {
                    //Get MS Call
                    (
                        ServiceAvailabilityDIAResponseEvent returnEventData2,
                        int returnPartnerResponseId
                    ) = await _diaService.CallMSGetRfq(
                        returnEventData,
                        context.Message,
                        responseMSPost.rfqTrackNum,
                        operationStopWatch
                    );

                    returnEventData = returnEventData2;

                    if (returnPartnerResponseId > 0 && returnEventData._msResponse != null)
                    {
                        #region PIM Call
                        returnEventData = await _diaService.CallPIMAPI(
                            returnEventData,
                            returnPartnerResponseId,
                            context.Message.ProductType
                        );

                        if (
                            returnEventData._pimResponse != null
                            && Shared.IsA3OrDev(context.Message.CompanyID)
                        )
                        {
                            if (!string.IsNullOrEmpty(context.Message.ProductDesc))
                            {
                                if (PimService.IsValidMNSService(context.Message.ProductDesc))
                                {
                                    await _cmsService.QueryCmsApiForEdgeboot(
                                        returnEventData.QuoteRequestLocationProductID
                                    );
                                }

                                if (
                                    context.Message.ProductDesc.Contains(
                                        "Managed Network Services",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                {
                                    await _cmsService.QueryCmsApiForGuardianDIAAddon(
                                        returnEventData.QuoteRequestLocationProductID
                                    );
                                }
                            }
                        }
                        #endregion
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled null ref exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (682209f5-16fd-4248-b6c5-969c26832f51) Unhandled Null Reference Exception: {ex.Message}"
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
                    $"{LoggingUtils.GetCallerName()} (86b7678f-823c-43d2-abfc-73337340ca37) Unhandled Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                //check and wake up downstream APIs if not already awake.
                _logger.LogInformation(
                    "DIAServiceEventConsumer.Consume EXIT {0}",
                    JsonConvert.SerializeObject(context)
                );
                AwakeDownstreamAPIs(_logger);

                //publish the response.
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
        /// Asynchronously consumes a ServiceAvailabilityDIARequestG360Event by processing the request, invoking necessary API calls,
        /// and publishing the response to a specified queue.
        /// </summary>
        /// <param name="context">The ConsumeContext object containing the ServiceAvailabilityDIARequestG360Event message.</param>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Logs entry and initialization.
        /// 2. Creates a ServiceAvailabilityDIAResponseEvent object with required data from the context message.
        /// 3. Calls MS Post RFQ API and updates the returnEventData object.
        /// 4. If the response from MS Post is not null, calls MS Get RFQ API and updates the returnEventData object.
        /// 5. If the returnPartnerResponseId is valid and the _msResponse field is not null, calls the PIM API and updates the returnEventData object.
        /// 6. Wakes up downstream APIs if necessary.
        /// 7. Publishes the response to the ServiceResponseDIAQueue.
        /// 8. Responds to the context message with the "MessageAccepted" status.
        /// 9. Logs exceptions and errors, as well as function exit.
        /// </remarks>
        /// <exception cref="NullReferenceException">Throws if encountering an unhandled null reference exception.</exception>
        /// <exception cref="Exception">Throws if encountering any unhandled exceptions.</exception>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestG360Event> context)
        {
            var returnEventData = new ServiceAvailabilityDIAResponseEvent();
            var transaction = APM.getTransaction("G360-DIA", ApiConstants.TypeRequest);

            try
            {
                transaction.SetLabel(
                    "Quote-Info",
                    $"QE ID: {context.Message.QuoteRequesttId} | QRL ID: {context.Message.QuoteRequestLocationId} | QLP ID: {context.Message.QuoteRequestLocationProductId}"
                );
                transaction.SetLabel("QE-ID", context.Message.QuoteRequesttId);
                transaction.SetLabel("QRL-ID", context.Message.QuoteRequestLocationId);
                transaction.SetLabel("QLP-ID", context.Message.QuoteRequestLocationProductId);
                transaction.SetLabel("Company", "G360");

                returnEventData.QuoteRequestLocationProductID = context
                    .Message
                    .QuoteRequestLocationProductId;
                returnEventData.QuoteRequestId = context.Message.QuoteRequesttId;
                returnEventData.QuoteRequestLocationId = context.Message.QuoteRequestLocationId;
                returnEventData.CompanyID = context.Message.CompanyID;
                returnEventData.QuoteCurrencyType = context.Message.QuoteCurrencyType;

                operationStopWatch = new Stopwatch();
                operationStopWatch.Start();

                _logger.LogInformation(
                    "DIAServiceEventConsumer.Consume ENTER {0}",
                    JsonConvert.SerializeObject(context)
                );

                (
                    ServiceAvailabilityDIAResponseEvent returnEventData1,
                    MSPostResponse responseMSPost
                ) = await _diaService.CallMSPostRfq(
                    returnEventData,
                    context.Message,
                    operationStopWatch
                );

                returnEventData = returnEventData1;

                if (responseMSPost != null)
                {
                    //Get MS Calll
                    (
                        ServiceAvailabilityDIAResponseEvent returnEventData2,
                        int returnPartnerResponseId
                    ) = await _diaService.CallMSGetRfq(
                        returnEventData,
                        context.Message,
                        responseMSPost.rfqTrackNum,
                        operationStopWatch
                    );

                    returnEventData = returnEventData2;

                    if (returnPartnerResponseId > 0 && returnEventData._msResponse != null)
                    {
                        returnEventData = await _diaService.CallPIMAPI(
                            returnEventData,
                            returnPartnerResponseId,
                            context.Message.ProductType
                        );
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled null ref exception.
                APM.transactionCaptureException(transaction, ex);
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (e3e03cc7-e0a8-4278-9117-d447afc84b64) Unhandled Null Reference Exception: {ex.Message}"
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
                    $"{LoggingUtils.GetCallerName()} (c68ef763-26d8-4e46-a12d-5c7aacd0c304) Unhandled Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    context.Message.QuoteRequestLocationProductId,
                    QuoteDetailStatus.UnhandledException.ToString()
                );
            }
            finally
            {
                //check and wake up downstream APIs if not already awake.
                _logger.LogInformation(
                    "DIAServiceEventConsumer.Consume EXIT {0}",
                    JsonConvert.SerializeObject(context)
                );

                AwakeDownstreamAPIs(_logger);

                //publish the response.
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

        public async Task Consume(ConsumeContext<UpdateDIAEvent> context)
        {
            _logger.LogInformation(
                "DIAServiceEventConsumer.Consume ENTER {0}",
                JsonConvert.SerializeObject(context)
            );
            ITransaction transaction = APM.getTransaction("DIA-Update", ApiConstants.TypeRequest);
            var returnEventData = new ServiceAvailabilityResponseEvent()
            {
                QuoteRequestId = int.Parse(context.Message.QuoteRequestID),
                IsUpdateQuote = true,
            };

            try
            {
                #region PIM Call
                if (context.Message != null)
                {
                    foreach (var location in context.Message.QuoteRequestLocations)
                    {
                        foreach (var locationProduct in location.QuoteRequestLocationProducts)
                        {
                            var pimData = await _pimService.QueryForDIA(
                                int.Parse(locationProduct.QuoteLocationProductID),
                                0,
                                locationProduct.ProductType,
                                "USD",
                                true,
                                true,
                                locationProduct.Vendor,
                                decimal.Parse(
                                    locationProduct.DownloadSpeedInMbps.Split(
                                        " ",
                                        StringSplitOptions.TrimEntries
                                    )[0]
                                )
                            );
                        }
                    }
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                try
                {
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (bdf0e13a-7a9c-423a-9b74-a86b64ab2f3e) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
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
                        $"{LoggingUtils.GetCallerName()} (e82bf61f-4b09-4980-8859-18d943670675) Broadband Update could not parse Quote Location Product ID: {invalidExc.Message}"
                    );
                    APM.transactionCaptureException(transaction, ex);
                }
            }
            catch (Exception ex)
            {
                try
                {
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (ea1ed226-9438-4426-9484-1a137e0a19c6) Broadband Unhanlded Exception: {ex.Message}"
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
                        $"{LoggingUtils.GetCallerName()} (e7a3f6e3-6d5a-4fb7-af9f-b906891d140f) Broadband Update could not parse Quote Location Product ID: {invalidExc.Message}"
                    );
                    APM.transactionCaptureException(transaction, ex);
                }
            }
            finally
            {
                _logger.LogInformation(
                    "DIAServiceEventConsumer.Consume EXIT {0}",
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
        /// <param name="_logger">An ILogger instance for logging information related to MobilityEventServiceConsumer.</param>
        /// <remarks>
        /// This function serves to keep the downstream APIs alive and check their health regularly.
        /// If the last call timestamp is not set, it calls the health checking API.
        /// If more than 20 minutes have passed since the last API call, it resets the last call timestamp and restarts the stopwatch, then calls the health checking API.
        /// </remarks>
        public static void AwakeDownstreamAPIs(ILogger<DIAServiceEventConsumer> _logger)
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
        static void callHealthCheckAPIS(ILogger<DIAServiceEventConsumer> _logger)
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
                    $"{LoggingUtils.GetCallerName()} (bc67c218-6a2c-4088-b16f-22013c63f4c1) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (23a54426-9b7e-495a-958a-771014c007f1) Awaken Call Exception: {ex.Message}"
                );
            }
        }
    }
}
