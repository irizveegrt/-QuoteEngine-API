using AutoMapper;
using Domain.Model;
using DomainQE.Configuration;
using DomainQE.Models;
using DomainQE.Models.SpecialPricing;
using DomainQE.Repositories;
using Elastic.Apm.Api;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace QuoteEngineAPI.Service
{
    /// <summary>
    /// The QuoteAutoResponseService class is responsible for handling the automatic response of quotes. It checks the status of a quote and sends a response based on the status.
    /// </summary>
    public class QuoteAutoResponseService
    {
        /// <summary>
        /// A logger instance used to log events or issues at different levels of the application.
        /// </summary>
        private readonly ILogger<QuoteAutoResponseService> _logger;

        /// <summary>
        /// An instance of the QuoteRepository class used to interact with the quote database.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// An instance of the ServerConfiguration class used to get the server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The environment in which the application is running.
        /// </summary>
        private string _environment;

        /// <summary>
        /// A boolean value indicating whether the application is running in the SIT environment.
        /// </summary>
        private bool _isSIT = false;

        /// <summary>
        /// A boolean value indicating whether to use a custom environment.
        /// </summary>
        private bool _useCustomEnv = false;

        /// <summary>
        /// The base URL of the environment.
        /// </summary>
        private string Env_BaseUrl = "";

        /// <summary>
        /// The username used to authenticate with the environment.
        /// </summary>
        private string Env_Username = "";

        /// <summary>
        /// The password used to authenticate with the environment.
        /// </summary>
        private string Env_Password = "";

        /// <summary>
        /// The client ID used to authenticate with the environment.
        /// </summary>
        private string Env_ClientID = "";

        /// <summary>
        /// The client secret used to authenticate with the environment.
        /// </summary>
        private string Env_ClientSecret = "";

        /// <summary>
        /// Lock for A3 Token to get one at a time
        /// </summary>
        private static SemaphoreSlim _a3TokenLock = new SemaphoreSlim(1, 1);

        /// <summary>
        /// An instance of IMemoryCache used for caching data.
        /// </summary>
        private readonly IMemoryCache _memoryCache;

        /// <summary>
        /// Initializes a new instance of the QuoteAutoResponseService class with the specified logger, configuration, and quote repository.
        /// </summary>
        /// <param name="logger">The logger to be used by the service.</param>
        /// <param name="config">The configuration to be used by the service.</param>
        /// <param name="quoteRepository">The quote repository to be used by the service.</param>
        /// <param name="memoryCache">The memory cache used for caching data.</param>
        public QuoteAutoResponseService(
            ILogger<QuoteAutoResponseService> logger,
            IOptionsMonitor<ServerConfiguration> config,
            QuoteRepository quoteRepository,
            IMemoryCache memoryCache
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _quoteRepository = quoteRepository;
            _isSIT = _config?.AddressUrl == "https://qeadsvsit.granitenet.com";
            _useCustomEnv = false;
            _memoryCache = memoryCache;
        }

        /// <summary>
        /// This asynchronous method checks the status of a quote and sends a response based on the status.
        /// </summary>
        /// <param name="quoteId">The unique identifier of the quote to be checked.</param>
        /// <param name="isUpdateQuote">Optional flag if it is an Update Quote or Not (Normal Quote)</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a string that indicates the status of the quote:
        /// "SentToA3" if the quote has been sent to A3,
        /// "SendingtoA3Error" if there was an error while sending the quote to A3,
        /// "ReadyButError" if the quote is ready but an error occurred,
        /// "NotReadyYet" if the quote is not ready yet.
        /// </returns>
        /// <remarks>
        /// This method first retrieves the quote from the database using the provided quoteId. It then checks if all products associated with the quote have a status of "CompletedPIM".
        /// If not, it checks if any product has a status that indicates it is pending. If all products are "CompletedPIM" or none are pending, the quote is added to the QuoteEngineAPI service.
        /// If the quote is successfully added, the method updates the quote status based on the product statuses. If all products are "CompletedPIM", the quote status is updated to "CompletedPricing".
        /// If not, the method removes all products of type "VOC" from the quote and checks if there are any products left. If there are no products left, the quote status is updated to "CompletedPricing".
        /// If there are products left, the quote status is updated to "ManualReviewNeeded". The method then attempts to get a response from A3 for the quote. If a response is received, the quote status is updated to "SentToA3" and "SentToA3" is returned.
        /// If no response is received, "SendingtoA3Error" is returned. If an error occurs at any point during this process, "ReadyButError" is returned. If the quote is not ready to be added to the QuoteEngineAPI service, "NotReadyYet" is returned.
        /// </remarks>
        /// <exception cref="Exception">Thrown when an error occurs during the process of checking the quote status and sending a response.</exception>
        public async Task<string> CheckAndSendQuoteResponse(int quoteId, bool isUpdateQuote = false)
        {
            ITransaction transaction = APM.getTransaction(
                "ResponseService-CheckAndSend",
                ApiConstants.TypeRequest
            );
            transaction.SetLabel("QE-ID", quoteId);
            transaction.SetLabel("UpdateQuote", isUpdateQuote);

            var rawResult = await _quoteRepository.GetQuoteService(quoteId);
            var quoteDbContext = rawResult.ToList();
            bool IsAllPimCallDone = quoteDbContext.All(lp =>
                lp.product.QuoteLocationProductStatus == QuoteDetailStatus.CompletedPIM.ToString()
            );

            bool IsAnyPending = (
                quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus == QuoteDetailStatus.Initiated.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.AddressStdPending.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.AddressStdSuccess.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingRFQ.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.PendingGetQuoteDetails.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.ProductandPricingPending.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.PendingNetworkIntelligence.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.PendingBuildingSilver.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.NoProviderMappingFound.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.PendingDirectCarrier.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.FootprintFailed.ToString()
                ) //ebonded carriers
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.EbondedCarrierFailed.ToString()
                )
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.PendingNPANXX.ToString()
                ) //POTS
                || quoteDbContext.Any(lp =>
                    lp.product.QuoteLocationProductStatus
                    == QuoteDetailStatus.SaveInternalPOTSResponse.ToString()
                )
            );

            if (IsAllPimCallDone || IsAnyPending == false)
            {
                bool firstSubmission = QuoteEngineAPI.Service.tempQuote.AddQuote(quoteId);
                if (firstSubmission || isUpdateQuote) //Only send Quote Requests Once - Quote Updates as many as requested
                    try
                    {
                        if (IsAllPimCallDone)
                            await _quoteRepository.UpdateQuoteStatus(
                                quoteId,
                                QuoteLevelStatus.CompletedPricing.ToString()
                            );
                        else
                        {
                            #region Considering VOC NOT to count for ManualReview and Mark it as CompletedPricing (clean)
                            quoteDbContext.RemoveAll(lp => lp.product.ProductType == "VOC");
                            if (quoteDbContext.Count() == 0)
                            {
                                await _quoteRepository.UpdateQuoteStatus(
                                    quoteId,
                                    QuoteLevelStatus.CompletedPricing.ToString()
                                );
                            }
                            #endregion
                            else
                                await _quoteRepository.UpdateQuoteStatus(
                                    quoteId,
                                    QuoteLevelStatus.ManualReviewNeeded.ToString()
                                );
                        }

                        #region Auto Push to A3

                        if (quoteDbContext.All(x => string.IsNullOrEmpty(x.CompanyID)))
                        {
                            transaction.SetLabel("Company", "A3");

                            var result = await GetQuoteA3Response(quoteId, isUpdateQuote);
                            if (result != null)
                            {
                                await _quoteRepository.UpdateQuoteStatus(
                                    quoteId,
                                    QuoteLevelStatus.SentToA3.ToString()
                                );

                                APM.endTransaction(transaction);

                                return "SentToA3";
                            }
                            else
                            {
                                APM.endTransaction(transaction);

                                return "SendingtoA3Error";
                            }
                        }
                        else
                        {
                            var firstItem = quoteDbContext.FirstOrDefault();

                            if (firstItem != null && !string.IsNullOrEmpty(firstItem.CompanyID))
                            {
                                transaction.SetLabel(
                                    "Company",
                                    $"{(Shared.StringHelper.CompareString(firstItem.CompanyID, "g360", Shared.StringHelper.ComparisonType.Contains) ? "G360" : firstItem.CompanyID)}"
                                );
                            }
                        }

                        #endregion
                    }
                    catch (Exception ex)
                    {
                        APM.transactionCaptureException(transaction, ex);
                        APM.endTransaction(transaction);

                        return "ReadyButError";
                    }
            }

            APM.endTransaction(transaction);

            return "NotReadyYet";
        }

        protected async Task<List<A3Output>> ApplySpecialPricing(int quoteRequestID, List<A3Output> outputBatch)
        {
            ISpan childSpan = APM.getChildSpan("SpecialPricing", "CPS");
            if (outputBatch != null && outputBatch.Count > 0 && outputBatch[0]?.records.Count > 0)
            {
                List<CPSUtilitiesRequest> listOfUtilitiesRequests = new List<CPSUtilitiesRequest>();
                List<CPSCircuitRequest> listOfCircuitRequests = new List<CPSCircuitRequest>();
                List<CPSDatabaseRecord> recordsToSave = new List<CPSDatabaseRecord>();

                foreach (A3Output output in outputBatch)
                {
                    foreach (A3Record a3Record in output.records)
                    {
                        if (
                            !string.IsNullOrEmpty(a3Record.SalesforceCompanyID)
                            && !string.IsNullOrEmpty(a3Record.MCU_Utilities_ID)
                            && 
                            (
                                Shared.StringHelper.CompareString(a3Record.ContractTerm, "1 YR", Shared.StringHelper.ComparisonType.Equals)
                                || Shared.StringHelper.CompareString(a3Record.ContractTerm, "2 YR", Shared.StringHelper.ComparisonType.Equals)
                                || Shared.StringHelper.CompareString(a3Record.ContractTerm, "3 YR", Shared.StringHelper.ComparisonType.Equals)
                                || Shared.StringHelper.CompareString(a3Record.ContractTerm, "4 YR", Shared.StringHelper.ComparisonType.Equals)
                                || Shared.StringHelper.CompareString(a3Record.ContractTerm, "5 YR", Shared.StringHelper.ComparisonType.Equals)
                                || Shared.StringHelper.CompareString(a3Record.ContractTerm, "MTM", Shared.StringHelper.ComparisonType.Equals)
                            )
                            || 
                            (
                                (
                                    Shared.StringHelper.CompareString(a3Record.ProductType, "Equipment", Shared.StringHelper.ComparisonType.Equals)
                                    || Shared.StringHelper.CompareString(a3Record.ProductType, "Software", Shared.StringHelper.ComparisonType.Equals)
                                )
                                &&
                                Shared.StringHelper.CompareString(a3Record.ContractTerm, "N/A", Shared.StringHelper.ComparisonType.Equals)
                            )
                        )
                        {
                            if (
                                Shared.StringHelper.CompareString(a3Record.ChildMacnum, "multiple", Shared.StringHelper.ComparisonType.Equals)
                            )
                            {
                                a3Record.SpecialRateStatus = SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();
                            }
                            else
                            {
                                var termSplit = a3Record?.ContractTerm.Split(" ");
                                decimal dowloadSpeed = 0.0M;

                                if (a3Record?.DownloadSpeedInKbps != null && !string.IsNullOrEmpty(a3Record.DownloadSpeedInKbps) && decimal.TryParse(a3Record.DownloadSpeedInKbps, out dowloadSpeed)) ;

                                if (
                                    Shared.StringHelper.CompareString(a3Record.ProductFamily, "Access", Shared.StringHelper.ComparisonType.Equals)
                                    && dowloadSpeed > 0
                                    && !Shared.StringHelper.CompareString(a3Record.ProductType, "Equipment", Shared.StringHelper.ComparisonType.Equals)
                                    && !Shared.StringHelper.CompareString(a3Record.ProductType, "Software", Shared.StringHelper.ComparisonType.Equals)
                                )
                                {
                                    // Circuit Speed Request
                                    CPSCircuitRequest circuitRequest = new CPSCircuitRequest();
                                    var splitDownload = a3Record.DownloadSpeedInKbps.Split(" ", StringSplitOptions.TrimEntries);

                                    if (termSplit.Length > 0 && splitDownload.Length == 2 && float.TryParse(splitDownload[0], out float downloadSpeed))
                                    {
                                        if (!string.IsNullOrEmpty(a3Record.SalesforceCompanyID))
                                        {
                                            circuitRequest.SalesforceCompanyID = a3Record.SalesforceCompanyID;

                                            if (!string.IsNullOrEmpty(a3Record.ChildMacnum))
                                            {
                                                circuitRequest.Macnum = a3Record.ChildMacnum;
                                            }
                                        }

                                        circuitRequest.PimProductPricingID = a3Record.PimProductPricingID;
                                        circuitRequest.CircuitSpeed = downloadSpeed;
                                        circuitRequest.CircuitSpeedUnit = splitDownload[1];
                                        circuitRequest.Carrier = a3Record.VendorName;
                                        circuitRequest.Term = termSplit[0];

                                        if ( 
                                            Shared.StringHelper.CompareString(a3Record.ProductAlias, "Grid", Shared.StringHelper.ComparisonType.Contains)
                                            || Shared.StringHelper.CompareString(a3Record.ProductAlias, "Tenant", Shared.StringHelper.ComparisonType.Contains)
                                        )
                                        {
                                            circuitRequest.ServiceType = a3Record.ProductAlias;
                                        }
                                        else if (Shared.StringHelper.CompareString(a3Record.ProductGroup, "GSE", Shared.StringHelper.ComparisonType.Equals))
                                        {
                                            if (
                                                Shared.StringHelper.CompareString(a3Record.ProductDesc, "POINT", Shared.StringHelper.ComparisonType.Contains)
                                            )
                                            {
                                                circuitRequest.ServiceType = a3Record.ProductDesc;
                                            }
                                            else
                                            {
                                                circuitRequest.ServiceType = a3Record.ProductGroup;
                                            }                                                
                                        }
                                        else if (Shared.StringHelper.CompareString(a3Record.ProductDesc, "PIP", Shared.StringHelper.ComparisonType.Contains))
                                        {
                                            circuitRequest.ServiceType = a3Record.ProductGroup;
                                        }
                                        else
                                        {
                                            circuitRequest.ServiceType = "DIA";
                                        }
                                    }

                                    if (!listOfCircuitRequests.Any(x =>
                                        Shared.StringHelper.CompareString(x.SalesforceCompanyID, circuitRequest.SalesforceCompanyID, Shared.StringHelper.ComparisonType.Equals)
                                        && (!string.IsNullOrEmpty(x.Macnum) && !string.IsNullOrEmpty(circuitRequest.Macnum) ? Shared.StringHelper.CompareString(x.Macnum, circuitRequest.Macnum, Shared.StringHelper.ComparisonType.Equals) : true)
                                        && Shared.StringHelper.CompareString(x.PimProductPricingID, circuitRequest.PimProductPricingID, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(x.CircuitSpeed, circuitRequest.CircuitSpeed, Shared.StringHelper.ComparisonType.Equals)                                        
                                        && Shared.StringHelper.CompareString(x.CircuitSpeedUnit, circuitRequest.CircuitSpeedUnit, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(x.Term, circuitRequest.Term, Shared.StringHelper.ComparisonType.Equals)
                                    ))
                                    {
                                        listOfCircuitRequests.Add(circuitRequest);
                                    }
                                }
                                else
                                {
                                    // Utilities ID Request
                                    CPSUtilitiesRequest utilitiesRequest = new CPSUtilitiesRequest();
                                    
                                    if (
                                        !Shared.StringHelper.CompareString(a3Record.ProductType, "Equipment", Shared.StringHelper.ComparisonType.Equals)
                                        && !Shared.StringHelper.CompareString(a3Record.ProductType, "Software", Shared.StringHelper.ComparisonType.Equals)
                                        && !Shared.StringHelper.CompareString(a3Record.ContractTerm, "N/A", Shared.StringHelper.ComparisonType.Equals)
                                        && termSplit.Length > 0
                                    )
                                    {
                                        utilitiesRequest.Term = termSplit[0];
                                    }

                                    if (!string.IsNullOrEmpty(a3Record.SalesforceCompanyID))
                                    {
                                        utilitiesRequest.SalesforceCompanyID = a3Record.SalesforceCompanyID;

                                        if (!string.IsNullOrEmpty(a3Record.ChildMacnum))
                                        {
                                            utilitiesRequest.Macnum = a3Record.ChildMacnum;
                                        }
                                    }

                                    utilitiesRequest.UtilitiesID = int.Parse(a3Record?.MCU_Utilities_ID);

                                    if (
                                        !string.IsNullOrEmpty(utilitiesRequest.SalesforceCompanyID)
                                        && utilitiesRequest.UtilitiesID != 0
                                        && !listOfUtilitiesRequests.Any(x =>
                                        Shared.StringHelper.CompareString(x.SalesforceCompanyID, utilitiesRequest.SalesforceCompanyID, Shared.StringHelper.ComparisonType.Equals)
                                        && (!string.IsNullOrEmpty(x.Macnum) && !string.IsNullOrEmpty(utilitiesRequest.Macnum) ? Shared.StringHelper.CompareString(x.Macnum, utilitiesRequest.Macnum, Shared.StringHelper.ComparisonType.Equals) : true)
                                        && Shared.StringHelper.CompareString(x.UtilitiesID, utilitiesRequest.UtilitiesID, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(x.Term, utilitiesRequest.Term, Shared.StringHelper.ComparisonType.Equals)
                                    ))
                                    {
                                        listOfUtilitiesRequests.Add(utilitiesRequest);
                                    }
                                }                                
                            }
                        }
                    }
                }

                if (listOfCircuitRequests.Count > 0)
                {
                    List<CPSCircuitResponse> cpsCircuitResponse = await QueryCpsByCircuitSpeed(listOfCircuitRequests, quoteRequestID, childSpan);

                    if (cpsCircuitResponse != null)
                    {
                        recordsToSave.AddRange(ProcessCircuitResponse(ref outputBatch, cpsCircuitResponse, quoteRequestID));
                    }
                }

                if (listOfUtilitiesRequests.Count > 0)
                {
                    List<CPSUtilitiesResponse> cpsUtilitiesResponse = await QueryCpsByUtilityID(listOfUtilitiesRequests, quoteRequestID, childSpan);
                    
                    if (cpsUtilitiesResponse != null)
                    {
                        recordsToSave.AddRange(ProcessUtilitiesResponse(ref outputBatch, cpsUtilitiesResponse, quoteRequestID));                        
                    }
                }

                if (recordsToSave.Count > 0)
                {
                    await _quoteRepository.SaveSpecialPricingDetails(recordsToSave);
                }
            }

            APM.endSpan(childSpan);
            return outputBatch;
        }

        protected async Task<List<CPSCircuitResponse>> QueryCpsByCircuitSpeed(List<CPSCircuitRequest> circuitRequests, int quoteRequestID, ISpan childSpan)
        {
            List<CPSCircuitResponse> cpsCircuitResponse = null;
            string cpsCircuitRawRequestData = string.Empty;
            string cpsCircuitRawResponseData = string.Empty;
            int cpsCircuitHttpCallCount = 0;
            bool cpsCircuitResult = false;
            while (cpsCircuitResult == false && cpsCircuitHttpCallCount < 5)
            {
                try
                {
                    cpsCircuitHttpCallCount++;
                    cpsCircuitRawRequestData = JsonConvert.SerializeObject(circuitRequests);
                    _logger.LogInformation(
                        $"QE- CPS Request: {circuitRequests.Count()} | Payload: {cpsCircuitRawRequestData}"

                    );
                    using JsonDocument _cpsRequestJsonDoc = JsonDocument.Parse(
                        cpsCircuitRawRequestData
                    );

                    var restOptions = new RestClientOptions(_config.CPSAPIConfig.BaseUrl)
                    {
                        FollowRedirects = true
                    };
                    var client = new RestClient(restOptions);
                    var cpsRestRequest = new RestRequest(_config.CPSAPIConfig.CircuitSpeedRoute, Method.Post)
                        .AddHeader("Content-Type", "application/json")
                        .AddHeader("Authorization", "Bearer ezsGc1LX4aEw7iPG")
                        .AddJsonBody(_cpsRequestJsonDoc);

                    var httpCpsResponseObj = await client.PostAsync(cpsRestRequest);

                    if (httpCpsResponseObj.StatusCode == HttpStatusCode.OK)
                    {
                        cpsCircuitRawResponseData = httpCpsResponseObj.Content;

                        if (!string.IsNullOrEmpty(cpsCircuitRawResponseData))
                        {
                            if (_config.CPSAPIConfig.SaveRequestResponse == true)
                            {
                                await _quoteRepository.SaveCPSApiRequestResponse(quoteRequestID, cpsCircuitRawRequestData, cpsCircuitRawResponseData);
                            }

                            cpsCircuitResponse = JsonConvert.DeserializeObject<List<CPSCircuitResponse>>(cpsCircuitRawResponseData);
                            cpsCircuitResult = true;

                            for (int i = 0; i < cpsCircuitResponse.Count; i++)
                            {
                                var circuitRequest = circuitRequests.ElementAt(i);

                                if (circuitRequest != null)
                                {
                                    cpsCircuitResponse[i].PimProductPricingID = circuitRequest.PimProductPricingID;
                                }
                            }
                        }
                    }
                    else if (httpCpsResponseObj.StatusCode == HttpStatusCode.BadRequest)
                    {
                        // Escape out, the request won't change the next loop. Set to high number to escape.
                        cpsCircuitHttpCallCount = 10;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (450ff5df-5a0d-4ce4-b501-4bafeb45bf67): Error making request to CPS: {ex.Message}");
                    APM.spanCaptureException(childSpan, ex);
                    cpsCircuitResponse = null;
                    cpsCircuitResult = false;
                }
            }

            return cpsCircuitResponse;
        }

        protected async Task<List<CPSUtilitiesResponse>> QueryCpsByUtilityID(List<CPSUtilitiesRequest> utilitiesRequests, int quoteRequestID, ISpan childSpan)
        {
            List<CPSUtilitiesResponse> cpsUtilitiesResponse = null;
            string cpsUtilitiesRawRequestData = string.Empty;
            string cpsUtilitiesRawResponseData = string.Empty;
            int cpsUtilitiesHttpCallCount = 0;
            bool cpsUtilitiesResult = false;
            while (cpsUtilitiesResult == false && cpsUtilitiesHttpCallCount < 5)
            {
                try
                {
                    cpsUtilitiesHttpCallCount++;
                    cpsUtilitiesRawRequestData = JsonConvert.SerializeObject(utilitiesRequests);
                    _logger.LogInformation(
                        $"QE- CPS Request: {utilitiesRequests.Count()} | Payload: {cpsUtilitiesRawRequestData}"

                    );
                    using JsonDocument _cpsRequestJsonDoc = JsonDocument.Parse(
                        cpsUtilitiesRawRequestData
                    );

                    var restOptions = new RestClientOptions(_config.CPSAPIConfig.BaseUrl)
                    {
                        FollowRedirects = true
                    };
                    var client = new RestClient(restOptions);
                    var cpsRestRequest = new RestRequest(_config.CPSAPIConfig.UtilitiesRoute, Method.Post)
                        .AddHeader("Content-Type", "application/json")
                        .AddHeader("Authorization", "Bearer ezsGc1LX4aEw7iPG")
                        .AddJsonBody(_cpsRequestJsonDoc);

                    var httpCpsResponseObj = await client.PostAsync(cpsRestRequest);

                    if (httpCpsResponseObj.StatusCode == HttpStatusCode.OK)
                    {
                        cpsUtilitiesRawResponseData = httpCpsResponseObj.Content;

                        if (!string.IsNullOrEmpty(cpsUtilitiesRawResponseData))
                        {
                            if (_config.CPSAPIConfig.SaveRequestResponse == true)
                            {
                                await _quoteRepository.SaveCPSApiRequestResponse(quoteRequestID, cpsUtilitiesRawRequestData, cpsUtilitiesRawResponseData);
                            }

                            cpsUtilitiesResponse = JsonConvert.DeserializeObject<List<CPSUtilitiesResponse>>(cpsUtilitiesRawResponseData);
                            cpsUtilitiesResult = true;
                        }
                    }
                    else if (httpCpsResponseObj.StatusCode == HttpStatusCode.BadRequest)
                    {
                        // Escape out, the request won't change the next loop. Set to high number to escape.
                        cpsUtilitiesHttpCallCount = 10;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (450ff5df-5a0d-4ce4-b501-4bafeb45bf67): Error making request to CPS: {ex.Message}");
                    APM.spanCaptureException(childSpan, ex);
                    cpsUtilitiesResponse = null;
                    cpsUtilitiesResult = false;
                }
            }

            return cpsUtilitiesResponse;
        }

        protected List<CPSDatabaseRecord> ProcessCircuitResponse(ref List<A3Output> outputBatch, List<CPSCircuitResponse> cpsCircuitResponse, int quoteRequestID)
        {
            List<CPSDatabaseRecord> recordsToSave = new List<CPSDatabaseRecord>();

            foreach (var response in cpsCircuitResponse)
            {
                if (Shared.StringHelper.CompareString(response.status, "success", Shared.StringHelper.ComparisonType.Equals) && response?.data != null)
                {
                    var spItem = response.data;
                    string cpsChildMacnum = string.Empty;

                    if (spItem.macnum != null && !Shared.StringHelper.CompareString(spItem.macnum, "0", Shared.StringHelper.ComparisonType.Equals))
                    {
                        if (spItem.macnum.ToString().Length == 7)
                        {
                            cpsChildMacnum = $"0{spItem.macnum}";
                        }
                        else
                        {
                            cpsChildMacnum = spItem.macnum.ToString();
                        }
                    }

                    if (!string.IsNullOrEmpty(spItem.sfcompanyid))
                    {
                        foreach (var a3Update in outputBatch)
                        {
                            if (string.IsNullOrEmpty(cpsChildMacnum))
                            {
                                foreach (var record in a3Update.records.Where(x =>
                                    Shared.StringHelper.CompareString(x.SalesforceCompanyID, spItem.sfcompanyid, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.PimProductPricingID, response.PimProductPricingID, Shared.StringHelper.ComparisonType.Equals)
                                ))
                                {
                                    record.SpecialRate = spItem.rate.ToString();
                                    record.SpecialRateApplied = true;
                                    record.SpecialRateStatus = !spItem.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                    recordsToSave.Add(
                                        new CPSDatabaseRecord()
                                        {
                                            QuoteRequestID = quoteRequestID,
                                            QuoteRequestLocationID = int.Parse(record.QuoteRequestLocationID),
                                            QuoteRequestLocationProductID = int.Parse(record.QuoteRequestLocationProductId),
                                            PIMProductPricingID = int.Parse(record.PimProductPricingID),
                                            UtilitiesID = int.Parse(record.MCU_Utilities_ID),
                                            SPItemID = spItem.id,
                                            SalesforceCompanyID = spItem.sfcompanyid,
                                            SPParentMacnum = spItem.parent.ToString(),
                                            SPChildMacnum = cpsChildMacnum,
                                            SPTerm = spItem.term,
                                            SPTermID = spItem.term_id,
                                            SPTermWeight = spItem.term_weight,
                                            SPRate = spItem.rate,
                                            SPEffectiveStartDate = spItem.effective_start_date,
                                            SPStatus = record.SpecialRateStatus
                                        }
                                    );
                                }
                            }
                            else
                            {
                                foreach (var record in a3Update.records.Where(x =>
                                    Shared.StringHelper.CompareString(x.SalesforceCompanyID, spItem.sfcompanyid, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.ChildMacnum, cpsChildMacnum, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.PimProductPricingID, response.PimProductPricingID, Shared.StringHelper.ComparisonType.Equals)
                                ))
                                {
                                    record.SpecialRate = spItem.rate.ToString();
                                    record.SpecialRateApplied = true;
                                    record.SpecialRateStatus = !spItem.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                    recordsToSave.Add(
                                        new CPSDatabaseRecord()
                                        {
                                            QuoteRequestID = quoteRequestID,
                                            QuoteRequestLocationID = int.Parse(record.QuoteRequestLocationID),
                                            QuoteRequestLocationProductID = int.Parse(record.QuoteRequestLocationProductId),
                                            PIMProductPricingID = int.Parse(record.PimProductPricingID),
                                            UtilitiesID = int.Parse(record.MCU_Utilities_ID),
                                            SPItemID = spItem.id,
                                            SalesforceCompanyID = spItem.sfcompanyid,
                                            SPParentMacnum = spItem.parent.ToString(),
                                            SPChildMacnum = cpsChildMacnum,
                                            SPTerm = spItem.term,
                                            SPTermID = spItem.term_id,
                                            SPTermWeight = spItem.term_weight,
                                            SPRate = spItem.rate,
                                            SPEffectiveStartDate = spItem.effective_start_date,
                                            SPStatus = record.SpecialRateStatus
                                        }
                                    );
                                }
                            }
                        }
                    }
                }
            }

            return recordsToSave;
        }

        protected List<CPSDatabaseRecord> ProcessUtilitiesResponse(ref List<A3Output> outputBatch, List<CPSUtilitiesResponse> cpsUtilitiesResponse, int quoteRequestID)
        {
            List<CPSDatabaseRecord> recordsToSave = new List<CPSDatabaseRecord> ();

            foreach (var response in cpsUtilitiesResponse)
            {
                if (Shared.StringHelper.CompareString(response.status, "success", Shared.StringHelper.ComparisonType.Equals) && response?.data != null)
                {
                    var spItem = response.data;
                    string cpsChildMacnum = string.Empty;

                    if (spItem.macnum != null && !Shared.StringHelper.CompareString(spItem.macnum, "0", Shared.StringHelper.ComparisonType.Equals))
                    {
                        if (spItem.macnum.ToString().Length == 7)
                        {
                            cpsChildMacnum = $"0{spItem.macnum}";
                        }
                        else
                        {
                            cpsChildMacnum = spItem.macnum.ToString();
                        }
                    }

                    if (!string.IsNullOrEmpty(spItem.sfcompanyid))
                    {
                        foreach (var a3Update in outputBatch)
                        {
                            if (string.IsNullOrEmpty(cpsChildMacnum))
                            {
                                foreach (var record in a3Update.records.Where(x =>
                                    Shared.StringHelper.CompareString(x.SalesforceCompanyID, spItem.sfcompanyid, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.MCU_Utilities_ID, spItem.utilities_id, Shared.StringHelper.ComparisonType.Equals)
                                ))
                                {
                                    record.SpecialRate = spItem.rate.ToString();
                                    record.SpecialRateApplied = true;
                                    record.SpecialRateStatus = !spItem.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                    recordsToSave.Add(
                                        new CPSDatabaseRecord()
                                        {
                                            QuoteRequestID = quoteRequestID,
                                            QuoteRequestLocationID = int.Parse(record.QuoteRequestLocationID),
                                            QuoteRequestLocationProductID = int.Parse(record.QuoteRequestLocationProductId),
                                            PIMProductPricingID = int.Parse(record.PimProductPricingID),
                                            UtilitiesID = int.Parse(record.MCU_Utilities_ID),
                                            SPItemID = spItem.id,
                                            SalesforceCompanyID = spItem.sfcompanyid,
                                            SPParentMacnum = spItem.parent.ToString(),
                                            SPChildMacnum = cpsChildMacnum,
                                            SPTerm = spItem.term,
                                            SPTermID = spItem.term_id,
                                            SPTermWeight = spItem.term_weight,
                                            SPRate = spItem.rate,
                                            SPEffectiveStartDate = spItem.effective_start_date,
                                            SPStatus = record.SpecialRateStatus
                                        }
                                    );
                                }
                            }
                            else
                            {
                                foreach (var record in a3Update.records.Where(x =>
                                    Shared.StringHelper.CompareString(x.SalesforceCompanyID, spItem.sfcompanyid, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.ChildMacnum, cpsChildMacnum, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.MCU_Utilities_ID, spItem.utilities_id, Shared.StringHelper.ComparisonType.Equals)
                                ))
                                {
                                    record.SpecialRate = spItem.rate.ToString();
                                    record.SpecialRateApplied = true;
                                    record.SpecialRateStatus = !spItem.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                    recordsToSave.Add(
                                        new CPSDatabaseRecord()
                                        {
                                            QuoteRequestID = quoteRequestID,
                                            QuoteRequestLocationID = int.Parse(record.QuoteRequestLocationID),
                                            QuoteRequestLocationProductID = int.Parse(record.QuoteRequestLocationProductId),
                                            PIMProductPricingID = int.Parse(record.PimProductPricingID),
                                            UtilitiesID = int.Parse(record.MCU_Utilities_ID),
                                            SPItemID = spItem.id,
                                            SalesforceCompanyID = spItem.sfcompanyid,
                                            SPParentMacnum = spItem.parent.ToString(),
                                            SPChildMacnum = cpsChildMacnum,
                                            SPTerm = spItem.term,
                                            SPTermID = spItem.term_id,
                                            SPTermWeight = spItem.term_weight,
                                            SPRate = spItem.rate,
                                            SPEffectiveStartDate = spItem.effective_start_date,
                                            SPStatus = record.SpecialRateStatus
                                        }
                                    );
                                }
                            }
                        }
                    }
                }
            }

            return recordsToSave;
        }

        /// <summary>
        /// This asynchronous method is used to get the A3 response for a given quote. It first logs the request, then attempts to retrieve the quote output from the repository.
        /// If the quote output is found, it builds a list of A3 requests from the quote output and retrieves an A3 token.
        /// If the token is not null or empty, it serializes each A3 request to JSON, logs the payload, and sends a POST request to the A3 service with the serialized request in the body.
        /// It then deserializes the response, logs the response content, and adds the response content to a list.
        /// If any A3 responses were received, it returns the list of response contents; otherwise, it returns null.
        /// If an exception is thrown at any point, it logs the error and returns null.
        /// </summary>
        /// <param name="quoteId">The ID of the quote for which to get the A3 response.</param>
        /// <returns>A task that represents the asynchronous operation. The task result is a list of A3 response contents if any were received, or null otherwise.</returns>
        /// <remarks>
        /// This method uses the Newtonsoft.Json library to serialize and deserialize JSON, and the RestSharp library to send HTTP requests.
        /// It also uses the Microsoft.Extensions.Logging library to log information and errors.
        /// </remarks>
        /// <exception cref="Exception">Thrown when an error occurs while retrieving the quote output, building the A3 request list, retrieving the A3 token, serializing the A3 request, sending the POST request, or deserializing the response.</exception>
        public async Task<object> GetQuoteA3Response(int quoteId, bool isUpdateQuote = false)
        {
            _logger.LogInformation("QE- A3 Data Submission Requested quoteId:{0} ", quoteId);
            ISpan span = APM.getSpan("GetQuoteA3Response", "Output");

            try
            {
                var result = !isUpdateQuote
                    ? await _quoteRepository.GetQuoteOutput(quoteId)
                    : await _quoteRepository.GetQuoteUpdateOutput(quoteId); //.Result;
                if (result != null && result.Count() > 0)
                {
                    List<string> contentReturned = new();
                    List<A3Output> a3RequestBatch = BuildQuoteResponseList(result, isUpdateQuote);
                    var totalRecords = 0;
                    a3RequestBatch =  await ApplySpecialPricing(quoteId, a3RequestBatch);
                    string baseUrl = SetDataSubmissionURL(
                        ((dynamic)result.FirstOrDefault()).Environment?.ToString(),
                        quoteId
                    );
                    var access_token = await GetA3Token();

                    if (!string.IsNullOrEmpty(access_token))
                    {
                        foreach (A3Output a3Request in a3RequestBatch)
                        {
                            totalRecords += a3Request.records.Count();
                            var _a3RequestJson = JsonConvert.SerializeObject(a3Request);
                            _logger.LogInformation(
                                $"QE- A3 Data Submission Length: {_a3RequestJson.Count()} | Payload: {_a3RequestJson}"
                                
                            );
                            using JsonDocument _a3RequestJsonDoc = JsonDocument.Parse(
                                _a3RequestJson
                            );
                            var _a3RequestBodyJsonElement = _a3RequestJsonDoc;

                            var client = new RestClient(baseUrl);
                            var a3RestRequest = new RestRequest(_config.ServiceRoute, Method.Post)
                                .AddHeader("Authorization", "Bearer " + access_token)
                                .AddHeader("Content-Type", "application/json")
                                .AddHeader(
                                    "Origin",
                                    _config.SFOrigin == null ? " " : _config.SFOrigin
                                )
                                .AddJsonBody(_a3RequestBodyJsonElement);

                            _logger.LogInformation(
                                "QE- A3 Data Submission calling: BaseUrl:{0} ---- ServiceRoute:{1} ",
                                baseUrl.ToString(),
                                _config.ServiceRoute
                            );

                            //var a3Response = await client.PostAsync<dynamic>(a3RestRequest);
                            var a3Response = await client.PostAsync(a3RestRequest);

                            _logger.LogInformation(
                                $"A3 Response Status: {a3Response.StatusCode} - {a3Response.StatusDescription} | Error: {a3Response.ErrorMessage} | Content: {a3Response.Content}"
                            );

                            contentReturned.Add(a3Response.Content);

                            access_token = await GetA3Token();
                        }

                        // After all A3 Batches have finished sending and looping, send the status update
                        var clientStatus = new RestClient(baseUrl);
                        var a3StatusUpdate = new RestRequest(
                            $"{_config.QuoteStatusRoute}/{quoteId}",
                            Method.Patch
                        )
                            .AddHeader("Authorization", "Bearer " + access_token)
                            .AddHeader("Content-Type", "application/json")
                            .AddHeader("Origin", _config.SFOrigin == null ? " " : _config.SFOrigin)
                            .AddJsonBody(
                                new
                                {
                                    Status__c = "Load Complete",
                                    Number_of_Records_to_Process__c = totalRecords,
                                }
                            );

                        _logger.LogInformation(
                            $"QE- A3 Status Submission calling: BaseUrl:{baseUrl} ---- StatusRoute:{_config.QuoteStatusRoute}/{quoteId}"
                        );
                        var statusResponse = await clientStatus.PatchAsync(a3StatusUpdate);

                        _logger.LogInformation(
                            "A3 Status Response Content: {0}",
                            statusResponse.Content.ToString()
                        );

                        return contentReturned.Count > 0 ? contentReturned : null;
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogError(
                    "Error Submitting Quote to A3 :"
                        + quoteId
                        + " Exception - "
                        + e.Message.ToString()
                );

                APM.spanCaptureException(span, e);
            }
            finally
            {
                APM.endSpan(span);
            }

            return null; // new { Error = "Requested Quote Response Failed", hasError = true };
        }

        #region Additional

        /// <summary>
        /// A3 Token Wrapper that will get the A3 token from the cache if available, otherwise, it will get it from Salesforce and cache it.
        /// </summary>
        /// <returns>A3 Token in string format</returns>
        async Task<string> GetA3Token()
        {
            string token = string.Empty;
            if (!_memoryCache.TryGetValue("A3Token", out token))
            {
                await _a3TokenLock.WaitAsync();

                try
                {
                    token = await FetchA3Token();

                    if (!string.IsNullOrEmpty(token))
                    {
                        var cacheOptions = new MemoryCacheEntryOptions().SetSlidingExpiration(
                            TimeSpan.FromMinutes(59)
                        );

                        _memoryCache.Set("A3Token", token, cacheOptions);
                    }
                }
                finally
                {
                    _a3TokenLock.Release();
                }                
            }
            
            return token;             
        }

        /// <summary>
        /// This method is used to get an A3 token from a remote server. It sends a POST request to the server with necessary parameters and retrieves the token.
        /// </summary>
        /// <returns>
        /// Returns a string that represents the A3 token. If the request fails or an exception occurs, it returns an empty string.
        /// </returns>
        /// <remarks>
        /// The method uses RestSharp library to send HTTP requests and Newtonsoft.Json library to parse the JSON response.
        /// The necessary parameters for the request are taken from the _config object.
        /// The method is asynchronous and uses the async/await pattern.
        /// </remarks>
        /// <exception cref="Exception">
        /// Logs any exception that occurs during the execution of the method and returns an empty string.
        /// </exception>
        async Task<string> FetchA3Token()
        {
            ISpan tokenSpan = APM.getChildSpan("A3Token", ApiConstants.SubtypeHttp);
            int maxRetries = 5;
            int retryCount = 0;

            string baseUrl;
            string userName;
            string password;
            string clientId;
            string clientSecret;

            try
            {
                if (_isSIT && _useCustomEnv)
                {
                    baseUrl = Env_BaseUrl;
                    userName = Env_Username;
                    password = Env_Password;
                    clientId = Env_ClientID;
                    clientSecret = Env_ClientSecret;
                }
                else //Using default SFConfig _config
                {
                    baseUrl = _config.BaseUrl;
                    userName = _config.Username;
                    password = _config.Password;
                    clientId = _config.ClientID;
                    clientSecret = _config.ClientSecret;
                }

                while (retryCount < maxRetries)
                {
                    try
                    {
                        var client = new RestClient(baseUrl);
                        var restRequest = new RestRequest(_config.AuthRoute, Method.Post)
                            .AddParameter("grant_type", _config.GrantType)
                            .AddParameter("client_id", clientId)
                            .AddParameter("client_secret", clientSecret)
                            .AddParameter("username", userName)
                            .AddParameter("password", password);

                        var restResponse = await client.ExecuteAsync(restRequest);

                        if (restResponse.StatusCode == HttpStatusCode.OK)
                        {
                            var tokenResponse = JsonConvert.DeserializeObject<JObject>(
                                restResponse.Content.ToString()
                            );
                            var token = tokenResponse["access_token"].ToString();
                            return token; // tokenResponse["access_token"].toString();
                        }

                        //Retry logic
                        retryCount++;
                        if (retryCount >= maxRetries)
                        {
                            throw new Exception(
                                $"All {maxRetries} retry attempts failed for A3 token."
                            );
                        }
                    }
                    catch (Exception ex)
                    {
                        APM.spanCaptureException(tokenSpan, ex);
                        _logger.LogError(
                            $"A3 Token Failure (e11c2c19-f125-4f5d-9516-0436d511446b): {ex.Message}"
                        );
                        retryCount++;
                        if (retryCount >= maxRetries)
                        {
                            throw new Exception(
                                $"All {maxRetries} retry attempts failed for A3 token. A3 Token failed."
                            );
                        }
                        else
                        {
                            continue;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                APM.spanCaptureException(tokenSpan, e);
                _logger.LogInformation(
                    $"Bad Connection A3 token access failed | Error: {e.Message}"
                );
            }
            finally
            {
                APM.endSpan(tokenSpan);
            }

            //Already retried above if still empty
            return string.Empty;
        }

        /// <summary>
        /// This method is used to build a list of A3Output objects from a given list of dynamic objects (_quoteList).
        /// Each dynamic object in the list is converted into an A3Record object and added to a temporary list (_request).
        /// Once the temporary list reaches a size of 200, it is converted into an A3Output object and added to the final list (a3RequestBatch).
        /// This process is repeated until all dynamic objects in the input list have been processed.
        /// Any remaining A3Record objects in the temporary list are also converted into an A3Output object and added to the final list.
        /// </summary>
        /// <param name="_quoteList">An IEnumerable of dynamic objects to be converted into A3Output objects.</param>
        /// <returns>A list of A3Output objects built from the input list of dynamic objects.</returns>
        /// <remarks>
        /// The method assumes that the dynamic objects in the input list have all the necessary properties to create an A3Record object.
        /// If a property is missing or null, the corresponding property in the A3Record object will be set to null.
        /// The method uses the RandomString function to generate a random string for the referenceId property of the A3Attributes object in each A3Record.
        /// The method batches the A3Record objects into groups of 200 before converting them into A3Output objects.
        /// This is done to limit the size of each A3Output object and improve performance.
        /// </remarks>
        List<A3Output> BuildQuoteResponseList(IEnumerable<dynamic> _quoteList, bool isUpdateQuote)
        {
            List<A3Output> a3RequestBatch = new();

            List<A3Record> _request = new List<A3Record>();
            for (var i = 0; i < _quoteList.Count(); i++)
            {
                var currentElement = _quoteList.ElementAt(i);
                try
                {
                    _request.Add(
                        new A3Record()
                        {
                            attributes = new A3Attributes()
                            {
                                type = "Quote_Request_Rates__c",
                                url =
                                    "/services/data/v53.0/sobjects/Quote_Request_Rates__c/a9D0m0000004jC8EAI",
                                referenceId = RandomString(5),
                            },
                            QuoteLocationOption =
                                currentElement.graniteQuoteLocationProductID == null ? "" : currentElement.graniteQuoteLocationProductID.ToString(),
                            QuoteOptionItem = currentElement.QuoteOptionItem == null ? "" : currentElement.QuoteOptionItem,
                            QuoteRequestID = currentElement.QuoteRequestID.ToString(),
                            QuoteRequestStatus = currentElement.QuoteRequestStatus == null ? "" : currentElement.QuoteRequestStatus,
                            ExternalQuoteID = currentElement.ExternalQuoteID == null ? "" : currentElement.ExternalQuoteID.ToString(),
                            QuoteRequestLocationID = currentElement.QuoteRequestLocationID == null ? "" : currentElement.QuoteRequestLocationID.ToString(),
                            StandardizedAddress = currentElement.StandardizedAddress == null ? "" : currentElement.StandardizedAddress,
                            StandardizedAddress2 = currentElement.StandardizedAddress2 == null ? "" : currentElement.StandardizedAddress2,
                            StandardizedCity = currentElement.StandardizedCity == null ? "" : currentElement.StandardizedCity,
                            StandardizedState = currentElement.StandardizedState == null ? "" : currentElement.StandardizedState,
                            StandardizedZip = currentElement.StandardizedZip == null ? "" : currentElement.StandardizedZip,
                            MelissaDataAddressKey = currentElement.MelissaDataAddressKey == null ? "" : currentElement.MelissaDataAddressKey,
                            GraniteQuoteLocationProductID =
                                currentElement.graniteQuoteLocationProductID == null ? "" : currentElement.graniteQuoteLocationProductID.ToString(),
                            QuoteRequestLocationProductId =
                                currentElement.QuoteRequestLocationProductId == null ? "" : currentElement.QuoteRequestLocationProductId.ToString(),
                            QuoteRecordStatus = currentElement.QuoteRecordStatus == null ? "" : currentElement.QuoteRecordStatus,
                            RecordErrorInfo = currentElement.RecordErrorInfo == null ? "" : currentElement.RecordErrorInfo,
                            ReadFlag = (currentElement.ReadFlag == "t" ? true : false),
                            CheapestProduct = (currentElement.ReadFlag == "t" ? true : false),
                            FastestPreferredReadFlag = (currentElement.FastestPreferredReadFlag == "t" ? true : false),
                            AccessPreferredReadFlag = (currentElement.AccessPreferredReadFlag == "t" ? true : false),
                            RFQNumber = currentElement.RFQNumber == null ? "" : currentElement.RFQNumber,
                            PimProductPricingID =
                                currentElement.PimProductPricingID == null
                                    ? null
                                    : currentElement.PimProductPricingID.ToString(),
                            CMSCostItemID =
                                currentElement.CMSCostItemID == null
                                    ? null
                                    : currentElement.CMSCostItemID.ToString(),
                            ProductFamily = currentElement.ProductFamily == null ? "" : currentElement.ProductFamily,
                            ProductType = currentElement.ProductType == null ? "" : currentElement.ProductType,
                            AccessType = currentElement.AccessType == null ? "" : currentElement.AccessType,
                            ProductDesc = currentElement.ProductDesc == null ? "" : currentElement.ProductDesc,
                            ProductGroup = currentElement.ProductGroup == null ? "" : currentElement.ProductGroup,
                            VendorName = currentElement.VendorName == null ? "" : currentElement.VendorName,
                            Frequency = currentElement.Frequency == null ? "" : currentElement.Frequency,

                            QECost =
                                currentElement.Cost == null ? null : currentElement.Cost.ToString(),
                            Rate = currentElement.Rate == null ? null : currentElement.Rate.ToString(),

                            ProductDetail1 = currentElement.ProductDetail1 ?? "",
                            ProductDetail2 = currentElement.ProductDetail2 ?? "",
                            ProductDetail3 = currentElement.ProductDetail3 ?? "",
                            ProductRateType = currentElement.ProductRateType,
                            ProductGrouping =
                                currentElement.ProductGrouping == null
                                    ? null
                                    : currentElement.ProductGrouping.ToString(),
                            DownloadSpeedInKbps =
                                currentElement.DownloadSpeedInKbps == null
                                || currentElement.DownloadSpeedInKbps == "N/A"
                                    ? null
                                    : currentElement.DownloadSpeedInKbps.ToString(),
                            UploadSpeedInKbps =
                                currentElement.UploadSpeedInKbps == null
                                || currentElement.UploadSpeedInKbps == "N/A"
                                    ? null
                                    : currentElement.UploadSpeedInKbps.ToString(),
                            IpQuantity =
                                currentElement.IpQuantity == null
                                    ? null
                                    : Convert.ToInt32(currentElement.IpQuantity),
                            ContractTerm = currentElement.ContractTerm,
                            Market = currentElement.Market == null ? "" : currentElement.Market,
                            MCU_Utilities_ID = currentElement.MCU_Utilities_ID?.ToString(),
                            CMSVendorTerm = currentElement.CMSVendorTerm == null ? "" : currentElement.CMSVendorTerm,
                            CarrierAddress = currentElement.CarrierAddress == null ? "" : currentElement.CarrierAddress,
                            CarrierCity = currentElement.CarrierCity == null ? "" : currentElement.CarrierCity,
                            CarrierState = currentElement.CarrierState == null ? "" : currentElement.CarrierState,
                            CarrierZip = currentElement.CarrierZip == null ? "" : currentElement.CarrierZip,
                            BuildingStatus = currentElement.BuildingStatus == null ? "" : (string.Equals((currentElement.ProductDesc as string)?.Trim(), "DIA", StringComparison.OrdinalIgnoreCase) ? 
                                                                                          GetBuildingStatus(currentElement.VendorName, currentElement.BuildingStatus) : currentElement.BuildingStatus),
                            PrequalResults = currentElement.PrequalResults == null ? "" : currentElement.PrequalResults,
                            PrequalStatus = currentElement.PrequalStatus == null ? "" : currentElement.PrequalStatus,
                            HouseNumber = currentElement.houseNumber == null ? "" : currentElement.houseNumber,
                            HouseNumberSuffix = currentElement.houseNumberSuffix == null ? "" : currentElement.houseNumberSuffix,
                            StreetPrefix = currentElement.streetPrefix == null ? "" : currentElement.streetPrefix,
                            StreetName = currentElement.streetName == null ? "" : currentElement.streetName,
                            StreetSuffix = currentElement.streetSuffix == null ? "" : currentElement.streetSuffix,
                            ThoroughFare = currentElement.Thoroughfare == null ? "" : currentElement.Thoroughfare,
                            UnitType = currentElement.unitType == null ? "" : currentElement.unitType,
                            UnitValue = currentElement.unitValue == null ? "" : currentElement.unitValue,
                            ElevationType = currentElement.elevationType == null ? "" : currentElement.elevationType,
                            ElevationValue = currentElement.elevationValue == null ? "" : currentElement.elevationValue,
                            StructureType = currentElement.structureType == null ? "" : currentElement.structureType,
                            StructureValue = currentElement.structureValue == null ? "" : currentElement.structureValue,
                            RangeStartNumber = currentElement.rangeStartNumber == null ? "" : currentElement.rangeStartNumber,
                            RangeEndNumber = currentElement.rangeEndNumber == null ? "" : currentElement.rangeEndNumber,
                            RangeSideType = currentElement.rangeSideType == null ? "" : currentElement.rangeSideType,

                            AddressHouseNumber = currentElement.AddressHouseNumber == null ? "" : currentElement.AddressHouseNumber,
                            AddressStreetName = currentElement.AddressStreetName == null ? "" : currentElement.AddressStreetName,
                            AddressStreetSuffix = currentElement.AddressStreetSuffix == null ? "" : currentElement.AddressStreetSuffix,
                            AddressSuite = currentElement.AddressSuite == null ? "" : currentElement.AddressSuite,
                            AddressSuiteName = currentElement.AddressSuiteName == null ? "" : currentElement.AddressSuiteName,
                            AddressSuiteNumber = currentElement.AddressSuiteNumber == null ? "" : currentElement.AddressSuiteNumber,
                            AddressPreDirection = currentElement.AddressPreDirection == null ? "" : currentElement.AddressPreDirection,
                            AddressPostDirection = currentElement.AddressPostDirection == null ? "" : currentElement.AddressPostDirection,
                            AddressExtras = currentElement.AddressExtras == null ? "" : currentElement.AddressExtras,
                            AddressValidation = currentElement.AddressValidation == null ? "" : currentElement.AddressValidation,
                            ErrorCode = currentElement.ErrorCode == null ? "" : currentElement.ErrorCode,

                            SurchargePercentage = currentElement.SurchargePercentage == null ? null : currentElement.SurchargePercentage,
                            SurchargeValue = currentElement.SurchargeValue == null ? null : currentElement.SurchargeValue,
                            CarrierMaxDownloadSpeed = isUpdateQuote
                                ? 0
                                : currentElement.CarrierMaxDownloadSpeed,
                            CarrierMaxUploadSpeed = isUpdateQuote
                                ? 0
                                : currentElement.CarrierMaxUploadSpeed,
                            BuildingName = currentElement.BuildingName == null ? "" : currentElement.BuildingName,
                            SalesforceCompanyID = currentElement.SalesforceCompanyID == null ? "" : currentElement.SalesforceCompanyID,
                            GrandparentMacnum = currentElement.GrandparentMacnum == null ? "" : currentElement.GrandparentMacnum,
                            ParentMacnum = currentElement.ParentMacnum == null ? "" : currentElement.ParentMacnum,
                            ChildMacnum = currentElement.ChildMacnum == null ? "" : currentElement.ChildMacnum,
                            ProductAlias = currentElement.ProductAlias == null ? "" : currentElement.ProductAlias,
                        }
                    );
                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} Error mapping DB Output to A3Record Class with Exception: {ex.Message}");
                }
                

                //Batch by 200
                if (_request.Count == 200)
                {
                    /* Address Batching Together logic
                    // Check if not at end of quoteList
                    // If not at end, check next record AND if it is the same address as current.
                    // Then remove all these from the current request, move them to a temp holding variable
                    // IE: 200 -> 198. With 2 in holding
                    // Add 198 to request batches
                    // Clear request
                    // Add 2 in holding to newly cleared request and proceed
                     */

                    List<A3Record> tempRecords = new List<A3Record>();
                    if (i != _quoteList.Count())
                    {
                        try
                        {
                            var nextElement = _quoteList.ElementAt(i + 1);

                            if (
                                nextElement != null
                                && Shared.StringHelper.CompareString(currentElement.StandardizedAddress, nextElement.StandardizedAddress, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(currentElement.StandardizedAddress2, nextElement.StandardizedAddress2, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(currentElement.StandardizedCity, nextElement.StandardizedCity, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(currentElement.StandardizedState, nextElement.StandardizedState, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(currentElement.StandardizedZip, nextElement.StandardizedZip, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(currentElement.MelissaDataAddressKey, nextElement.MelissaDataAddressKey, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(currentElement.QuoteRequestLocationProductId, nextElement.QuoteRequestLocationProductId, Shared.StringHelper.ComparisonType.Equals)
                            )
                            {
                                tempRecords = _request
                                    .Where(x =>
                                        Shared.StringHelper.CompareString(currentElement.StandardizedAddress, x.StandardizedAddress, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(currentElement.StandardizedAddress2, x.StandardizedAddress2, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(currentElement.StandardizedCity, x.StandardizedCity, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(currentElement.StandardizedState, x.StandardizedState, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(currentElement.StandardizedZip, x.StandardizedZip, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(currentElement.MelissaDataAddressKey, x.MelissaDataAddressKey, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(currentElement.QuoteRequestLocationProductId, x.QuoteRequestLocationProductId, Shared.StringHelper.ComparisonType.Equals)
                                    )
                                    .ToList();

                                _request.RemoveAll(x => tempRecords.Contains(x));
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(
                                $"{LoggingUtils.GetCallerName()}: (a369fbae-d34e-4f4c-9aec-1b9979c8e045) No next element to process"
                            );
                        }
                    }

                    A3Output a3Request = new A3Output();
                    a3Request.records = _request.ToList();
                    a3RequestBatch.Add(a3Request);

                    //clear for next batch
                    _request.Clear();

                    if (tempRecords.Count != 0)
                    {
                        _request.AddRange(tempRecords);
                    }
                }
            }

            //Batch remainings now
            if (_request.Any())
            {
                // Redo address + product batching logic
                if (a3RequestBatch.Count > 0)
                {
                    var firstNextRecord = _request.FirstOrDefault();
                    var lastRecord = a3RequestBatch[a3RequestBatch.Count - 1].records?.LastOrDefault();
                    List<A3Record> tempHoldRecords = new List<A3Record>();

                    if (
                        firstNextRecord != null
                        && lastRecord != null
                        && Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress, lastRecord.StandardizedAddress, Shared.StringHelper.ComparisonType.Equals)
                        && Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress2, lastRecord.StandardizedAddress2, Shared.StringHelper.ComparisonType.Equals)
                        && Shared.StringHelper.CompareString(firstNextRecord.StandardizedCity, lastRecord.StandardizedCity, Shared.StringHelper.ComparisonType.Equals)
                        && Shared.StringHelper.CompareString(firstNextRecord.StandardizedState, lastRecord.StandardizedState, Shared.StringHelper.ComparisonType.Equals)
                        && Shared.StringHelper.CompareString(firstNextRecord.StandardizedZip, lastRecord.StandardizedZip, Shared.StringHelper.ComparisonType.Equals)
                        && Shared.StringHelper.CompareString(firstNextRecord.MelissaDataAddressKey, lastRecord.MelissaDataAddressKey, Shared.StringHelper.ComparisonType.Equals)
                        && Shared.StringHelper.CompareString(firstNextRecord.QuoteRequestLocationProductId, lastRecord.QuoteRequestLocationProductId, Shared.StringHelper.ComparisonType.Equals)
                    )
                    {
                        tempHoldRecords = a3RequestBatch[a3RequestBatch.Count - 1].records.Where(x =>
                            Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress, x.StandardizedAddress, Shared.StringHelper.ComparisonType.Equals)
                            && Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress2, x.StandardizedAddress2, Shared.StringHelper.ComparisonType.Equals)
                            && Shared.StringHelper.CompareString(firstNextRecord.StandardizedCity, x.StandardizedCity, Shared.StringHelper.ComparisonType.Equals)
                            && Shared.StringHelper.CompareString(firstNextRecord.StandardizedState, x.StandardizedState, Shared.StringHelper.ComparisonType.Equals)
                            && Shared.StringHelper.CompareString(firstNextRecord.StandardizedZip, x.StandardizedZip, Shared.StringHelper.ComparisonType.Equals)
                            && Shared.StringHelper.CompareString(firstNextRecord.MelissaDataAddressKey, x.MelissaDataAddressKey, Shared.StringHelper.ComparisonType.Equals)
                            && Shared.StringHelper.CompareString(firstNextRecord.QuoteRequestLocationProductId, x.QuoteRequestLocationProductId, Shared.StringHelper.ComparisonType.Equals)
                        ).ToList();

                        if (tempHoldRecords.Count > 0)
                        {
                            if (tempHoldRecords.Count + _request.Count <= 200)
                            {
                                tempHoldRecords.Reverse();
                                foreach (var record in tempHoldRecords)
                                {
                                    _request.Prepend(record);
                                }

                                tempHoldRecords.Clear();
                            }
                            else
                            {
                                tempHoldRecords.AddRange(
                                    _request.Where(x =>
                                        Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress, x.StandardizedAddress, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress2, x.StandardizedAddress2, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(firstNextRecord.StandardizedCity, x.StandardizedCity, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(firstNextRecord.StandardizedState, x.StandardizedState, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(firstNextRecord.StandardizedZip, x.StandardizedZip, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(firstNextRecord.MelissaDataAddressKey, x.MelissaDataAddressKey, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(firstNextRecord.QuoteRequestLocationProductId, x.QuoteRequestLocationProductId, Shared.StringHelper.ComparisonType.Equals)
                                    ).ToList()
                                );

                                _request.RemoveAll(x =>
                                    Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress, x.StandardizedAddress, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress2, x.StandardizedAddress2, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(firstNextRecord.StandardizedCity, x.StandardizedCity, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(firstNextRecord.StandardizedState, x.StandardizedState, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(firstNextRecord.StandardizedZip, x.StandardizedZip, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(firstNextRecord.MelissaDataAddressKey, x.MelissaDataAddressKey, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(firstNextRecord.QuoteRequestLocationProductId, x.QuoteRequestLocationProductId, Shared.StringHelper.ComparisonType.Equals)
                                );
                            }

                            a3RequestBatch[a3RequestBatch.Count - 1].records.RemoveAll(x =>
                                Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress, x.StandardizedAddress, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(firstNextRecord.StandardizedAddress2, x.StandardizedAddress2, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(firstNextRecord.StandardizedCity, x.StandardizedCity, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(firstNextRecord.StandardizedState, x.StandardizedState, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(firstNextRecord.StandardizedZip, x.StandardizedZip, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(firstNextRecord.MelissaDataAddressKey, x.MelissaDataAddressKey, Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(firstNextRecord.QuoteRequestLocationProductId, x.QuoteRequestLocationProductId, Shared.StringHelper.ComparisonType.Equals)
                            );

                            A3Output a3Request = new A3Output();
                            a3Request.records = _request.ToList();
                            a3RequestBatch.Add(a3Request);

                            if (tempHoldRecords.Count > 0)
                            {
                                A3Output a3HoldRecordsRequest = new A3Output();
                                a3HoldRecordsRequest.records = tempHoldRecords.ToList();
                                a3RequestBatch.Add(a3HoldRecordsRequest);
                            }
                        }
                        else
                        {
                            A3Output a3Request = new A3Output();
                            a3Request.records = _request.ToList();
                            a3RequestBatch.Add(a3Request);
                        }
                    }
                    else
                    {
                        A3Output a3Request = new A3Output();
                        a3Request.records = _request.ToList();
                        a3RequestBatch.Add(a3Request);
                    }
                }
                else
                {
                    A3Output a3Request = new A3Output();
                    a3Request.records = _request.ToList();
                    a3RequestBatch.Add(a3Request);
                }
            }

            return a3RequestBatch;
        }

        #region Random Generate
        private static Random random = new Random((int)DateTime.Now.Ticks);

        /// <summary>
        /// Generates a random string of a specified length.
        /// </summary>
        /// <param name="size">The length of the string to be generated.</param>
        /// <returns>A random string of the specified length.</returns>
        /// <remarks>
        /// The generated string can contain any character from the following pool: "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".
        /// The method uses the System.Random class to generate random indexes for selecting characters from the pool.
        /// The System.Text.StringBuilder class is used for efficient string concatenation.
        /// </remarks>
        private string RandomString(int size)
        {
            const string pool = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var builder = new StringBuilder();

            for (var i = 0; i < size; i++)
            {
                var c = pool[random.Next(0, pool.Length)];
                builder.Append(c);
            }

            return builder.ToString();
        }

        /// <summary>
        /// Determines the building status based on the vendor name - US# 189098
        /// </summary>
        /// <param name="vendorName">The name of the vendor to check.</param>
        /// <param name="buildingStatus">The default building status if the vendor is not recognized.</param>
        /// <returns>
        /// Returns "Yes" if the vendor is in the On-Net Yes list, 
        /// "No" if the vendor is in the On-Net No list, 
        /// otherwise returns the provided <paramref name="buildingStatus"/>.
        /// </returns>
        private string GetBuildingStatus(string vendorName, string buildingStatus)
        {
            string normalizedVendor = vendorName?.Trim().ToLower().Replace(" ","");

            var onNetYesVendors = new HashSet<string> {"Alta Fiber",
                                                       "Altice",
                                                       "Arvig",
                                                       "AT&T - ASE (API)",
                                                       "AT&T - ASE (TCW)",
                                                       "Bell Canada",
                                                       "C Spire",
                                                       "Comcast Fiber",
                                                       "Comcast HFC",
                                                       "Consolidated Legacy",
                                                       "Cox",
                                                       "Cox HFC",
                                                       "Crown Castle",
                                                       "Everstream",
                                                       "FiberLight",
                                                       "FirstLight",
                                                       "Frontier - EPATH",
                                                       "Granite Fiber",
                                                       "Granite Grid",
                                                       "Granite Promo 1",
                                                       "Hargray",
                                                       "Horizon",
                                                       "IndaTel",
                                                       "Level 3 (TWT)",
                                                       "Lightpath",
                                                       "Logix",
                                                       "LS Networks",
                                                       "Mediacom",
                                                       "MetroNet",
                                                       "Mid-Atlantic",
                                                       "Midco",
                                                       "Midco HFC",
                                                       "Pilot Fiber",
                                                       "Segra",
                                                       "Shaw - EoD",
                                                       "Shentel",
                                                       "Sparklight",
                                                       "Spectrum",
                                                       "Telus",
                                                       "Uniti",
                                                       "Verizon - TLS (API)",
                                                       "Vyve",
                                                       "Walmart Access",
                                                       "Walmart ISP",
                                                       "Wave",
                                                       "Windstream - API",
                                                       "WOW!",
                                                       "Zayo - API",
                                                       "Ziply - EPATH"
                                                       }.Select(v => v.Trim().Replace(" ","").ToLower());


            var onNetNoVendors = new HashSet<string> {"123Net",
                                                      "2pifi",
                                                      "Accelecom",
                                                      "Alabama Fiber Network",
                                                      "Alaska Communications",
                                                      "Allo",
                                                      "Allo Communications (DIA)",
                                                      "Altafiber (DIA)",
                                                      "Armstrong",
                                                      "AT&T ADI",
                                                      "AT&T ADI Promo",
                                                      "Aurora ",
                                                      "Beyond Reach",
                                                      "BlueBird",
                                                      "Bluepeak",
                                                      "Breezeline",
                                                      "Brightspeed",
                                                      "Celito",
                                                      "Claro",
                                                      "Cogent",
                                                      "Comcast EDI",
                                                      "Consolidated - DIA",
                                                      "Conterra",
                                                      "COX DIA Essentials",
                                                      "Dobson",
                                                      "DQE Communications",
                                                      "Earthlink",
                                                      "Everfast Fiber",
                                                      "Frontier",
                                                      "GCI",
                                                      "Great Plains",
                                                      "Hunter Communications",
                                                      "Level 3 (Legacy)",
                                                      "Liberty",
                                                      "McDonough Telco",
                                                      "Nex-Tech",
                                                      "Paxio",
                                                      "PenTel",
                                                      "Range Telecom",
                                                      "Ritter",
                                                      "Salish Networks",
                                                      "Shaw",
                                                      "Skywire",
                                                      "Spectrum FIA",
                                                      "Summit",
                                                      "Syringa Networks",
                                                      "TPx Communications",
                                                      "Uniti DIA",
                                                      "Verizon - IDE (API)",
                                                      "Verizon - IDE Essentials (API)",
                                                      "Ziply - EIA"
                                                      }.Select(v => v.Trim().Replace(" ", "").ToLower());


            if (onNetYesVendors.Contains(normalizedVendor))
            {
                return "Yes";
            }
            else if (onNetNoVendors.Contains(normalizedVendor))
            {
                return "No";
            }
            else
            {
                return buildingStatus;
            }
        }
        #endregion

        string SetDataSubmissionURL(string _environment, int quoteId)
        {
            _logger.LogInformation("IsSIT -- {0}", _isSIT.ToString());
            try
            {
                if (!_isSIT || string.IsNullOrEmpty(_environment))
                {
                    return _config.BaseUrl;
                }
                else //   // if SIT env
                {
                    if (!string.IsNullOrEmpty(_environment))
                    {
                        string defaultSitUrl = _config.BaseUrl;
                        if (!_environment.Equals(defaultSitUrl)) // Checks if it's Original SIT or additional SIT A3 sandbox
                        {
                            _useCustomEnv = true;
                            _logger.LogInformation(
                                "Environment 1- _config.Env1_BaseUrl -- {0}",
                                _config.Env1_BaseUrl.ToString()
                            );
                            _logger.LogInformation(
                                "Environments 2- _environment -- {0}",
                                _environment.ToString()
                            );

                            var envConfigs = new[]
                            {
                                new
                                {
                                    BaseUrl = _config.Env1_BaseUrl,
                                    ClientID = _config.Env1_ClientID,
                                    ClientSecret = _config.Env1_ClientSecret,
                                    Username = _config.Env1_Username,
                                    Password = _config.Env1_Password,
                                },
                                new
                                {
                                    BaseUrl = _config.Env2_BaseUrl,
                                    ClientID = _config.Env2_ClientID,
                                    ClientSecret = _config.Env2_ClientSecret,
                                    Username = _config.Env2_Username,
                                    Password = _config.Env2_Password,
                                },
                                new
                                {
                                    BaseUrl = _config.Env3_BaseUrl,
                                    ClientID = _config.Env3_ClientID,
                                    ClientSecret = _config.Env3_ClientSecret,
                                    Username = _config.Env3_Username,
                                    Password = _config.Env3_Password,
                                },
                                new
                                {
                                    BaseUrl = _config.Env4_BaseUrl,
                                    ClientID = _config.Env4_ClientID,
                                    ClientSecret = _config.Env4_ClientSecret,
                                    Username = _config.Env4_Username,
                                    Password = _config.Env4_Password,
                                },
                            };

                            foreach (var envConfig in envConfigs)
                            {
                                if (
                                    !string.IsNullOrEmpty(envConfig.BaseUrl)
                                    && envConfig.BaseUrl.StartsWith(_environment)
                                )
                                {
                                    _logger.LogInformation(
                                        "QE- A3 Data Submission to use dyn env quoteId:{0} env:{1} ",
                                        quoteId,
                                        _environment
                                    );

                                    _useCustomEnv = true;
                                    Env_BaseUrl = envConfig.BaseUrl;
                                    Env_ClientID = envConfig.ClientID;
                                    Env_ClientSecret = envConfig.ClientSecret;
                                    Env_Username = envConfig.Username;
                                    Env_Password = envConfig.Password;

                                    break;
                                }
                            }

                            //Not found any environemnt that matched to config: use to default
                            if (String.IsNullOrEmpty(Env_BaseUrl))
                            {
                                _logger.LogInformation(
                                    "QE- A3 Data Submission to use dyn env Not found quoteId:{0} env:{1} ",
                                    quoteId,
                                    _environment
                                );
                                _useCustomEnv = false;
                            }
                            else
                                return Env_BaseUrl;
                        }
                        else
                        {
                            _logger.LogInformation(
                                "QE- A3 Data Submission quoteId:{0} env:{1} ",
                                quoteId,
                                _environment
                            );
                            _useCustomEnv = false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation(
                    "QE- A3 Data Submission Error trying to use dyn env quoteId:{0} error:{1} stack:{2} ",
                    quoteId,
                    ex.Message,
                    ex.StackTrace
                );
                _useCustomEnv = false; //revert to default
            }

            return _config.BaseUrl; //Only for _useCustomEnv = false
        }
        #endregion
    }

    /// <summary>
    /// The tempQuote class is a static class that manages a list of quote IDs. It provides a method to add a quote ID to the list.
    /// </summary>
    /// <remarks>
    /// This class is static and cannot be instantiated. All members of the class are also static.
    /// </remarks>
    public static class tempQuote
    {
        /// <summary>
        /// A private static list of integers that holds the quote IDs.
        /// </summary>
        private static List<int> ListQuoteID = new List<int>();

        /// <summary>
        /// Adds a quote ID to the ListQuoteID list.
        /// </summary>
        /// <param name="quoteid">The quote ID to be added to the list.</param>
        /// <returns>
        /// Returns true if the quote ID was successfully added to the list, false if the quote ID already exists in the list.
        /// </returns>
        /// <remarks>
        /// This method first checks if the quote ID already exists in the list. If it does, it returns false. If it doesn't, it adds the quote ID to the list and returns true.
        /// </remarks>
        public static bool AddQuote(int quoteid)
        {
            if (ListQuoteID.Contains(quoteid))
                return false;
            else
            {
                ListQuoteID.Add(quoteid);
                return true;
            }
        }
    }
}
