using Domain.Model;
using DomainQE.Configuration;
using DomainQE.Models;
using DomainQE.Models.SpecialPricing;
using DomainQE.Repositories;
using Elastic.Apm.Api;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QE.Business.Entities;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;

namespace QuoteEngineAPI.Service
{
    /// <summary>
    /// Service for Special Pricing that applys Auto SP. Interacts with the CPS API receive SP Information.
    /// </summary>
    public class SpecialPricingService
    {
        /// <summary>
        /// An instance of the QuoteRepository class used to interact with the quote database.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// A logger instance used to log events or issues at different levels of the application.
        /// </summary>
        private readonly ILogger<SpecialPricingService> _logger;

        private string _configString;

        /// <summary>
        /// An instance of the ServerConfiguration class used to get the server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Constructor to setup repo, config and logger
        /// </summary>
        /// <param name="quoteRepository">Repo for saving Special Pricing details to the Database</param>
        /// <param name="config">For the CPS API url etc</param>
        /// <param name="logger">Basic logging</param>
        public SpecialPricingService(
            QuoteRepository quoteRepository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<SpecialPricingService> logger
        )
        {
            _quoteRepository = quoteRepository;
            _config = config.CurrentValue;

            if (Shared.StringHelper.CompareString(_config.ElasticAPMConfig?.Environment, "PROD", Shared.StringHelper.ComparisonType.Equals))
            {
                _configString = "f7YFKkjwN05WCkCu";
            }
            else if (
                Shared.StringHelper.CompareString(_config.ElasticAPMConfig?.Environment, "UAT", Shared.StringHelper.ComparisonType.Equals)
                || Shared.StringHelper.CompareString(_config.ElasticAPMConfig?.Environment, "SIT", Shared.StringHelper.ComparisonType.Equals)
            )
            {
                _configString = "Vo8<B1gLQKz0";
            }
            else if (Shared.StringHelper.CompareString(_config.ElasticAPMConfig?.Environment, "DEV", Shared.StringHelper.ComparisonType.Equals))
            {
                _configString = "ezsGc1LX4aEw7iPG";
            }

            _logger = logger;
        }

        /// <summary>
        /// Main Special Pricing Function and only public call available. Orchestrator for applying Auto SP.
        /// </summary>
        /// <param name="quoteRequestID">The QE ID</param>
        /// <param name="outputBatch">The A3 Output Batch and records</param>
        /// <returns>The modified A3 Output batch with Auto SP applied were appropriate</returns>
        public async Task<List<A3Output>> ApplySpecialPricing(int quoteRequestID, List<A3Output> outputBatch)
        {
            ISpan childSpan = APM.getChildSpan("SpecialPricing", "CPS");
            if (outputBatch != null && outputBatch.Count > 0 && outputBatch[0]?.records.Count > 0)
            {
                List<CPSUtilitiesRequest> listOfUtilitiesRequests = new List<CPSUtilitiesRequest>();
                List<CPSCircuitRequest> listOfCircuitRequests = new List<CPSCircuitRequest>();
                List<CPSVocRequest> listOfVocRequests = new List<CPSVocRequest>();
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
                                    || Shared.StringHelper.CompareString(a3Record.ProductDetail1, "EUCL", Shared.StringHelper.ComparisonType.Equals)
                                )
                                &&
                                Shared.StringHelper.CompareString(a3Record.ContractTerm, "N/A", Shared.StringHelper.ComparisonType.Equals)
                            )
                        )
                        {
                            var termSplit = a3Record?.ContractTerm.Split(" ");
                            var splitDownload = a3Record?.DownloadSpeedInKbps?.Split(" ", StringSplitOptions.TrimEntries);
                            float downloadSpeed = 0;

                            if (splitDownload != null && splitDownload?.Length == 2 && float.TryParse(splitDownload[0], out downloadSpeed)) ;

                            if (
                                Shared.StringHelper.CompareString(a3Record.ProductFamily, "Access", Shared.StringHelper.ComparisonType.Equals)
                                && downloadSpeed > 0
                                && !Shared.StringHelper.CompareString(a3Record.ProductType, "Equipment", Shared.StringHelper.ComparisonType.Equals)
                                && !Shared.StringHelper.CompareString(a3Record.ProductType, "Software", Shared.StringHelper.ComparisonType.Equals)
                            )
                            {
                                // Circuit Speed Request
                                CPSCircuitRequest circuitRequest = new CPSCircuitRequest();

                                if (termSplit.Length > 0)
                                {
                                    if (!string.IsNullOrEmpty(a3Record.SalesforceCompanyID))
                                    {
                                        circuitRequest.SalesforceCompanyID = a3Record.SalesforceCompanyID;

                                        if (!string.IsNullOrEmpty(a3Record.ChildMacnum) && !Shared.StringHelper.CompareString(a3Record.ChildMacnum, "multiple", Shared.StringHelper.ComparisonType.Equals))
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

                                        if (!string.IsNullOrEmpty(a3Record.StandardizedState))
                                        {
                                            circuitRequest.StateCode = a3Record.StandardizedState;
                                        }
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
                                    else if (Shared.StringHelper.CompareString(a3Record.ProductDesc, "PIP", Shared.StringHelper.ComparisonType.Equals))
                                    {
                                        circuitRequest.ServiceType = a3Record.ProductDesc;
                                    }
                                    else
                                    {
                                        circuitRequest.ServiceType = "DIA";

                                        if (!string.IsNullOrEmpty(a3Record.StandardizedState))
                                        {
                                            circuitRequest.StateCode = a3Record.StandardizedState;
                                        }
                                    }
                                }

                                if (
                                    !listOfCircuitRequests.Any(x =>
                                        Shared.StringHelper.CompareString(x.SalesforceCompanyID, circuitRequest.SalesforceCompanyID, Shared.StringHelper.ComparisonType.Equals)
                                        && (!string.IsNullOrEmpty(x.Macnum) && !string.IsNullOrEmpty(circuitRequest.Macnum) ? Shared.StringHelper.CompareString(x.Macnum, circuitRequest.Macnum, Shared.StringHelper.ComparisonType.Equals) : true)
                                        && (!string.IsNullOrEmpty(x.StateCode) && !string.IsNullOrEmpty(circuitRequest.StateCode) ? Shared.StringHelper.CompareString(x.StateCode, circuitRequest.StateCode, Shared.StringHelper.ComparisonType.Equals) : true)
                                        && Shared.StringHelper.CompareString(x.PimProductPricingID, circuitRequest.PimProductPricingID, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(x.CircuitSpeed, circuitRequest.CircuitSpeed, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(x.CircuitSpeedUnit, circuitRequest.CircuitSpeedUnit, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(x.Term, circuitRequest.Term, Shared.StringHelper.ComparisonType.Equals)
                                    )
                                )
                                {
                                    listOfCircuitRequests.Add(circuitRequest);
                                }
                            }
                            else if (
                                Shared.StringHelper.CompareString(a3Record.ProductFamily, "VoIP", Shared.StringHelper.ComparisonType.Equals)
                                && Shared.StringHelper.CompareString(a3Record.ProductDesc, "VOICE OVER CABLE", Shared.StringHelper.ComparisonType.Equals)
                                && 
                                (
                                    Shared.StringHelper.CompareString(a3Record.ProductDetail1, "Subscriber", Shared.StringHelper.ComparisonType.Equals)
                                    || Shared.StringHelper.CompareString(a3Record.ProductDetail1, "LNP", Shared.StringHelper.ComparisonType.Equals)
                                    || Shared.StringHelper.CompareString(a3Record.ProductDetail1, "ARC", Shared.StringHelper.ComparisonType.Equals)
                                    || Shared.StringHelper.CompareString(a3Record.ProductDetail1, "EUCL", Shared.StringHelper.ComparisonType.Equals)
                                )
                            )
                            {
                                CPSVocRequest vocRequest = new CPSVocRequest();
                                vocRequest.SalesforceCompanyID = a3Record.SalesforceCompanyID;
                                vocRequest.Carrier = a3Record.VendorName;

                                if (!string.IsNullOrEmpty(a3Record?.ChildMacnum))
                                {
                                    vocRequest.Macnum = a3Record.ChildMacnum;
                                }

                                if (termSplit.Length > 0 && !Shared.StringHelper.CompareString(termSplit[0], "N/A", Shared.StringHelper.ComparisonType.Equals)) 
                                {
                                    vocRequest.Term = termSplit[0];
                                }

                                vocRequest.Category = Shared.StringHelper.CompareString(a3Record.ProductDetail1, "Subscriber", Shared.StringHelper.ComparisonType.Equals) ? "VOC" : a3Record.ProductDetail1;

                                if (
                                    !string.IsNullOrEmpty(vocRequest.SalesforceCompanyID)
                                    && !listOfVocRequests.Any(x =>
                                        Shared.StringHelper.CompareString(x.SalesforceCompanyID, vocRequest.SalesforceCompanyID, Shared.StringHelper.ComparisonType.Equals)
                                        && (!string.IsNullOrEmpty(x.Macnum) && !string.IsNullOrEmpty(vocRequest.Macnum) ? Shared.StringHelper.CompareString(x.Macnum, vocRequest.Macnum, Shared.StringHelper.ComparisonType.Equals) : true)
                                        && Shared.StringHelper.CompareString(x.Term, vocRequest.Term, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(x.Carrier, vocRequest.Carrier, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(x.Category, vocRequest.Category, Shared.StringHelper.ComparisonType.Equals)
                                    )
                                )
                                {
                                    listOfVocRequests.Add(vocRequest);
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

                                    if (!string.IsNullOrEmpty(a3Record.ChildMacnum) && !Shared.StringHelper.CompareString(a3Record.ChildMacnum, "multiple", Shared.StringHelper.ComparisonType.Equals))
                                    {
                                        utilitiesRequest.Macnum = a3Record.ChildMacnum;
                                    }
                                }

                                utilitiesRequest.UtilitiesID = int.Parse(a3Record?.MCU_Utilities_ID);

                                if (Shared.StringHelper.CompareString(a3Record.ProductFamily, "Broadband", Shared.StringHelper.ComparisonType.Equals) && !string.IsNullOrEmpty(a3Record.StandardizedState))
                                {
                                    utilitiesRequest.StateCode = a3Record.StandardizedState;
                                }

                                if (
                                    !string.IsNullOrEmpty(utilitiesRequest.SalesforceCompanyID)
                                    && utilitiesRequest.UtilitiesID != 0
                                    && !listOfUtilitiesRequests.Any(x =>
                                        Shared.StringHelper.CompareString(x.SalesforceCompanyID, utilitiesRequest.SalesforceCompanyID, Shared.StringHelper.ComparisonType.Equals)
                                        && (!string.IsNullOrEmpty(x.Macnum) && !string.IsNullOrEmpty(utilitiesRequest.Macnum) ? Shared.StringHelper.CompareString(x.Macnum, utilitiesRequest.Macnum, Shared.StringHelper.ComparisonType.Equals) : true)
                                        && (!string.IsNullOrEmpty(x.StateCode) && !string.IsNullOrEmpty(utilitiesRequest.StateCode) ? Shared.StringHelper.CompareString(x.StateCode, utilitiesRequest.StateCode, Shared.StringHelper.ComparisonType.Equals) : true)
                                        && Shared.StringHelper.CompareString(x.UtilitiesID, utilitiesRequest.UtilitiesID, Shared.StringHelper.ComparisonType.Equals)
                                        && Shared.StringHelper.CompareString(x.Term, utilitiesRequest.Term, Shared.StringHelper.ComparisonType.Equals)
                                    )
                                )
                                {
                                    listOfUtilitiesRequests.Add(utilitiesRequest);
                                }
                            }

                        }
                    }
                }

                Task<List<CPSCircuitResponse>> circuitTask = null;
                Task<List<CPSVoCResponse>> vocTask = null;
                Task<List<CPSUtilitiesResponse>> utilitiesIdTask = null;

                List<CPSCircuitResponse> cpsCircuitResponse = null;
                List<CPSVoCResponse> cpsVoCResponse = null;
                List<CPSUtilitiesResponse> cpsUtilitiesResponse = null;

                // All Requests
                if (listOfCircuitRequests.Count > 0)
                {
                    circuitTask = QueryCpsByCircuitSpeed(listOfCircuitRequests, quoteRequestID, childSpan);
                }
                else
                {
                    circuitTask = Task.Run(() =>
                    {
                        List<CPSCircuitResponse> result = null;
                        return result;
                    });
                }

                if (listOfVocRequests.Count > 0)
                {
                    vocTask = QueryCpsForVoC(listOfVocRequests, quoteRequestID, childSpan);
                }
                else
                {
                    vocTask = Task.Run(() =>
                    {
                        List<CPSVoCResponse> result = null;
                        return result;
                    });
                }


                if (listOfUtilitiesRequests.Count > 0)
                {
                    utilitiesIdTask = QueryCpsByUtilityID(listOfUtilitiesRequests, quoteRequestID, childSpan);
                }
                else
                {
                    utilitiesIdTask = Task.Run(() =>
                    {
                        List<CPSUtilitiesResponse> result = null;
                        return result;
                    });
                }

                // All Responses
                await Task.WhenAll(circuitTask, vocTask, utilitiesIdTask);

                cpsCircuitResponse = circuitTask.Result;
                cpsVoCResponse = vocTask.Result;
                cpsUtilitiesResponse = utilitiesIdTask.Result;

                if (cpsCircuitResponse != null)
                {
                    recordsToSave.AddRange(ProcessCircuitResponse(ref outputBatch, cpsCircuitResponse, quoteRequestID));
                }

                if (cpsVoCResponse != null)
                {
                    recordsToSave.AddRange(ProcessVoCResponse(ref outputBatch, cpsVoCResponse, quoteRequestID));
                }

                if (cpsUtilitiesResponse != null)
                {
                    recordsToSave.AddRange(ProcessUtilitiesResponse(ref outputBatch, cpsUtilitiesResponse, quoteRequestID));
                }

                // Save to DB
                if (recordsToSave.Count > 0)
                {
                    await _quoteRepository.SaveSpecialPricingDetails(recordsToSave);
                }
            }

            APM.endSpan(childSpan);
            return outputBatch;
        }

        /// <summary>
        /// Responsible for Query the CPS Circuit Speed Endpoint
        /// </summary>
        /// <param name="circuitRequests">List of Requests to the Endpoint</param>
        /// <param name="quoteRequestID">The QE ID</param>
        /// <param name="childSpan">Elastic APM Child Span for Performance tracking</param>
        /// <returns>List of CPS Circuit Responses</returns>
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
                        $"QE - CPS Circuit Speed Request: {circuitRequests.Count()} | Payload: {cpsCircuitRawRequestData}"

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
                        .AddHeader("Authorization", $"Bearer {_configString}")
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

                                    if (circuitRequest?.StateCode != null && !string.IsNullOrEmpty(circuitRequest.StateCode))
                                    {
                                        cpsCircuitResponse[i].StateCode = circuitRequest.StateCode;
                                    }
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

        /// <summary>
        /// Responsible for Query the CPS VoC Endpoint
        /// </summary>
        /// <param name="vocRequests">List of Requests to the Endpoint</param>
        /// <param name="quoteRequestID">The QE ID</param>
        /// <param name="childSpan">Elastic APM Child Span for Performance tracking</param>
        /// <returns>List of CPS Circuit Responses</returns>
        protected async Task<List<CPSVoCResponse>> QueryCpsForVoC(List<CPSVocRequest> vocRequests, int quoteRequestID, ISpan childSpan)
        {
            List<CPSVoCResponse> cpsVoCResponse = null;
            string cpsVoCRawRequestData = string.Empty;
            string cpsVoCRawResponseData = string.Empty;
            int cpsVoCHttpCallCount = 0;
            bool cpsVoCResult = false;
            while (cpsVoCResult == false && cpsVoCHttpCallCount < 5)
            {
                try
                {
                    cpsVoCHttpCallCount++;
                    cpsVoCRawRequestData = JsonConvert.SerializeObject(vocRequests);
                    _logger.LogInformation(
                        $"QE - CPS VoC Request: {vocRequests.Count()} | Payload: {cpsVoCRawRequestData}"

                    );
                    using JsonDocument _cpsRequestJsonDoc = JsonDocument.Parse(
                        cpsVoCRawRequestData
                    );

                    var restOptions = new RestClientOptions(_config.CPSAPIConfig.BaseUrl)
                    {
                        FollowRedirects = true
                    };
                    var client = new RestClient(restOptions);
                    var cpsRestRequest = new RestRequest(_config.CPSAPIConfig.VoCRoute, Method.Post)
                        .AddHeader("Content-Type", "application/json")
                        .AddHeader("Authorization", $"Bearer {_configString}")
                        .AddJsonBody(_cpsRequestJsonDoc);

                    var httpCpsResponseObj = await client.PostAsync(cpsRestRequest);

                    if (httpCpsResponseObj.StatusCode == HttpStatusCode.OK)
                    {
                        cpsVoCRawResponseData = httpCpsResponseObj.Content;

                        if (!string.IsNullOrEmpty(cpsVoCRawResponseData))
                        {
                            if (_config.CPSAPIConfig.SaveRequestResponse == true)
                            {
                                await _quoteRepository.SaveCPSApiRequestResponse(quoteRequestID, cpsVoCRawRequestData, cpsVoCRawResponseData);
                            }

                            cpsVoCResponse = JsonConvert.DeserializeObject<List<CPSVoCResponse>>(cpsVoCRawResponseData);
                            cpsVoCResult = true;
                        }
                    }
                    else if (httpCpsResponseObj.StatusCode == HttpStatusCode.BadRequest)
                    {
                        // Escape out, the request won't change the next loop. Set to high number to escape.
                        cpsVoCHttpCallCount = 10;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (450ff5df-5a0d-4ce4-b501-4bafeb45bf67): Error making request to CPS: {ex.Message}");
                    APM.spanCaptureException(childSpan, ex);
                    cpsVoCResponse = null;
                    cpsVoCResult = false;
                }
            }

            return cpsVoCResponse;
        }

        /// <summary>
        /// Responsible for Query the CPS Utility ID Endpoint
        /// </summary>
        /// <param name="utilitiesRequests">List of Requests to the Endpoint</param>
        /// <param name="quoteRequestID">The QE ID</param>
        /// <param name="childSpan">Elastic APM Child Span for Performance tracking</param>
        /// <returns>List of CPS Utility ID Responses</returns>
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
                        $"QE - CPS Utilities ID Request: {utilitiesRequests.Count()} | Payload: {cpsUtilitiesRawRequestData}"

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
                        .AddHeader("Authorization", $"Bearer {_configString}")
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

                            for (int i = 0; i < cpsUtilitiesResponse.Count; i++)
                            {
                                var utilityRequest = utilitiesRequests.ElementAt(i);

                                if (utilityRequest != null)
                                {
                                    cpsUtilitiesResponse[i].UtilityID = utilityRequest.UtilitiesID.ToString();

                                    if (utilityRequest?.StateCode != null && !string.IsNullOrEmpty(utilityRequest.StateCode))
                                    {
                                        cpsUtilitiesResponse[i].StateCode = utilityRequest.StateCode;
                                    }
                                }
                            }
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

        /// <summary>
        /// Process the Circuit Speed response and applies to the Special Pricing were required
        /// </summary>
        /// <param name="outputBatch">The A3 Output Batch</param>
        /// <param name="cpsCircuitResponse">The CPS Circuit endpoint response to process</param>
        /// <param name="quoteRequestID">The QE ID</param>
        /// <returns>The modified A3 Output batch with SP applied were appropriate</returns>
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
                            decimal parsedRate = 0.0M;
                            if (string.IsNullOrEmpty(cpsChildMacnum))
                            {
                                foreach (var record in a3Update.records.Where(x =>
                                    Shared.StringHelper.CompareString(x.SalesforceCompanyID, spItem.sfcompanyid, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.PimProductPricingID, response.PimProductPricingID, Shared.StringHelper.ComparisonType.Equals)
                                    && decimal.TryParse(x.Rate, out parsedRate)
                                    && parsedRate != spItem.rate
                                    && string.IsNullOrEmpty(x.SpecialRateStatus)
                                    && (
                                        response?.StateCode != null && !string.IsNullOrEmpty(response.StateCode) ? (
                                            Shared.StringHelper.CompareString(x.StandardizedState, response.StateCode, Shared.StringHelper.ComparisonType.Equals)
                                        ) : true
                                    )
                                ))
                                {
                                    var toSaveCPSRate = spItem.rate;
                                    // TODO: Discount logic
                                    if (spItem.rate != null && spItem.rate < 0)
                                    {
                                        if (
                                                Shared.StringHelper.CompareString(record.ProductFamily, "Wireless Mobility", Shared.StringHelper.ComparisonType.Equals)
                                            )
                                        {
                                            if (
                                                Shared.StringHelper.CompareString(record.ProductType, "Equipment", Shared.StringHelper.ComparisonType.Equals)
                                                && Shared.StringHelper.CompareString(record.ProductDetail1, "Device", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ProductDesc, "SIM CARD", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ProductDesc, "Epik Edge", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ContractTerm, "N/A", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ContractTerm, "MTM", Shared.StringHelper.ComparisonType.Equals)
                                                && int.TryParse(record.ContractTerm, out int parsedTerm)
                                                && parsedTerm > 0
                                            )
                                            {
                                                // Amortized  Discount = PIM Rate - (CPS Rate/Quote Term in Months)
                                                // Use PIM term until time to switch to quote term
                                                int termMonths = parsedTerm * 12;

                                                toSaveCPSRate = parsedRate - (Math.Abs(spItem.rate) / termMonths);
                                                record.SpecialRate = toSaveCPSRate.ToString();
                                            }
                                            else
                                            {
                                                // Flat Discount
                                                toSaveCPSRate = parsedRate - Math.Abs(spItem.rate);
                                                record.SpecialRate = toSaveCPSRate.ToString();
                                            }
                                        }
                                        else if (spItem.rate >= -1)
                                        {
                                            // % Discount
                                            toSaveCPSRate = parsedRate * (1 - Math.Abs(spItem.rate));
                                            record.SpecialRate = toSaveCPSRate.ToString();

                                        }
                                        else if (spItem.rate < -1)
                                        {
                                            // Flat Discount
                                            toSaveCPSRate = parsedRate - Math.Abs(spItem.rate);
                                            record.SpecialRate = toSaveCPSRate.ToString();
                                        }
                                    }
                                    else
                                    {
                                        // No Discount
                                        record.SpecialRate = spItem.rate.ToString();
                                    }

                                    record.SpecialRateApplied = true;
                                    Surcharge foundSurcharge = null;

                                    if (
                                        Shared.StringHelper.CompareString(spItem.service_type, "DIA", Shared.StringHelper.ComparisonType.Equals)
                                        || Shared.StringHelper.CompareString(spItem.service_type, "Grid", Shared.StringHelper.ComparisonType.Contains)
                                        || Shared.StringHelper.CompareString(spItem.service_type, "Tenant", Shared.StringHelper.ComparisonType.Contains)
                                    )
                                    {
                                        (record.SurchargePercentage, record.SurchargeValue, foundSurcharge) = GetSpecialPricingSurcharge(response.surcharges, record);
                                    }

                                    record.SpecialRateStatus = !spItem.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                    if (
                                        foundSurcharge != null
                                        && !spItem.has_multiple_prices
                                        && foundSurcharge.has_multiple_prices
                                    )
                                    {
                                        // When SP has no flag but the IAR SP does
                                        record.SpecialRateStatus = SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();
                                    }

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
                                            SPRate = toSaveCPSRate,
                                            SPEffectiveStartDate = spItem.effective_start_date,
                                            SPStatus = record.SpecialRateStatus,
                                            Surcharge = foundSurcharge != null ? record.SurchargeValue : null,
                                            SurchargeDesc = foundSurcharge != null ? foundSurcharge.term_type_desc : null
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
                                    && decimal.TryParse(x.Rate, out parsedRate)
                                    && parsedRate != spItem.rate
                                    && string.IsNullOrEmpty(x.SpecialRateStatus)
                                    && (
                                        response?.StateCode != null && !string.IsNullOrEmpty(response.StateCode) ? (
                                            Shared.StringHelper.CompareString(x.StandardizedState, response.StateCode, Shared.StringHelper.ComparisonType.Equals)
                                        ) : true
                                    )
                                ))
                                {
                                    var toSaveCPSRate = spItem.rate;
                                    // TODO: Discount logic
                                    if (spItem.rate != null && spItem.rate < 0)
                                    {
                                        if (
                                                Shared.StringHelper.CompareString(record.ProductFamily, "Wireless Mobility", Shared.StringHelper.ComparisonType.Equals)
                                            )
                                        {
                                            if (
                                                Shared.StringHelper.CompareString(record.ProductType, "Equipment", Shared.StringHelper.ComparisonType.Equals)
                                                && Shared.StringHelper.CompareString(record.ProductDetail1, "Device", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ProductDesc, "SIM CARD", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ProductDesc, "Epik Edge", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ContractTerm, "N/A", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ContractTerm, "MTM", Shared.StringHelper.ComparisonType.Equals)
                                                && int.TryParse(record.ContractTerm, out int parsedTerm)
                                                && parsedTerm > 0
                                            )
                                            {
                                                // Amortized  Discount = PIM Rate - (CPS Rate/Quote Term in Months)
                                                // Use PIM term until time to switch to quote term
                                                int termMonths = parsedTerm * 12;

                                                toSaveCPSRate = parsedRate - (Math.Abs(spItem.rate) / termMonths);
                                                record.SpecialRate = toSaveCPSRate.ToString();
                                            }
                                            else
                                            {
                                                // Flat Discount
                                                toSaveCPSRate = parsedRate - Math.Abs(spItem.rate);
                                                record.SpecialRate = toSaveCPSRate.ToString();
                                            }
                                        }
                                        else if (spItem.rate >= -1)
                                        {
                                            // % Discount
                                            toSaveCPSRate = parsedRate * (1 - Math.Abs(spItem.rate));
                                            record.SpecialRate = toSaveCPSRate.ToString();

                                        }
                                        else if (spItem.rate < -1)
                                        {
                                            // Flat Discount
                                            toSaveCPSRate = parsedRate - Math.Abs(spItem.rate);
                                            record.SpecialRate = toSaveCPSRate.ToString();
                                        }
                                    }
                                    else
                                    {
                                        // No Discount
                                        record.SpecialRate = spItem.rate.ToString();
                                    }

                                    record.SpecialRateApplied = true;
                                    Surcharge foundSurcharge = null;

                                    if (
                                        Shared.StringHelper.CompareString(spItem.service_type, "DIA", Shared.StringHelper.ComparisonType.Equals)
                                        || Shared.StringHelper.CompareString(spItem.service_type, "Grid", Shared.StringHelper.ComparisonType.Contains)
                                        || Shared.StringHelper.CompareString(spItem.service_type, "Tenant", Shared.StringHelper.ComparisonType.Contains)
                                    )
                                    {
                                        (record.SurchargePercentage, record.SurchargeValue, foundSurcharge) = GetSpecialPricingSurcharge(response.surcharges, record);
                                    }

                                    record.SpecialRateStatus = !spItem.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                    if (
                                        foundSurcharge != null
                                        && !spItem.has_multiple_prices
                                        && foundSurcharge.has_multiple_prices
                                    )
                                    {
                                        // When SP has no flag but the IAR SP does
                                        record.SpecialRateStatus = SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();
                                    }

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
                                            SPRate = toSaveCPSRate,
                                            SPEffectiveStartDate = spItem.effective_start_date,
                                            SPStatus = record.SpecialRateStatus,
                                            Surcharge = foundSurcharge != null ? record.SurchargeValue : null,
                                            SurchargeDesc = foundSurcharge != null ? foundSurcharge.term_type_desc : null
                                        }
                                    );
                                }
                            }
                        }
                    }
                }
                else if (Shared.StringHelper.CompareString(response.status, "not_found", Shared.StringHelper.ComparisonType.Equals))
                {
                    // Just surcharge
                    foreach (var a3Update in outputBatch)
                    {
                        foreach (var record in a3Update.records.Where(x =>
                            Shared.StringHelper.CompareString(x.PimProductPricingID, response.PimProductPricingID, Shared.StringHelper.ComparisonType.Equals)
                            && (
                                response?.StateCode != null && !string.IsNullOrEmpty(response.StateCode) ? (
                                    Shared.StringHelper.CompareString(x.StandardizedState, response.StateCode, Shared.StringHelper.ComparisonType.Equals)
                                ) : true
                            )
                        ))
                        {
                            Surcharge foundSurcharge = null;

                            if (
                                Shared.StringHelper.CompareString(record.ProductAlias, "Grid", Shared.StringHelper.ComparisonType.Contains)
                                || Shared.StringHelper.CompareString(record.ProductAlias, "Tenant", Shared.StringHelper.ComparisonType.Contains)
                                || Shared.StringHelper.CompareString(record.ProductGroup, "GSE", Shared.StringHelper.ComparisonType.Equals)
                                || Shared.StringHelper.CompareString(record.ProductDesc, "PIP", Shared.StringHelper.ComparisonType.Contains)
                                || Shared.StringHelper.CompareString(record.ProductFamily, "Access", Shared.StringHelper.ComparisonType.Equals)
                            )
                            {
                                (record.SurchargePercentage, record.SurchargeValue, foundSurcharge) = GetSpecialPricingSurcharge(response.surcharges, record);
                            }

                            if (foundSurcharge != null)
                            {
                                record.SpecialRateApplied = true;
                                record.SpecialRateStatus = !foundSurcharge.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                recordsToSave.Add(
                                    new CPSDatabaseRecord()
                                    {
                                        QuoteRequestID = quoteRequestID,
                                        QuoteRequestLocationID = int.Parse(record.QuoteRequestLocationID),
                                        QuoteRequestLocationProductID = int.Parse(record.QuoteRequestLocationProductId),
                                        PIMProductPricingID = int.Parse(record.PimProductPricingID),
                                        UtilitiesID = int.Parse(record.MCU_Utilities_ID),
                                        SPItemID = null,
                                        SalesforceCompanyID = record.SalesforceCompanyID,
                                        SPParentMacnum = foundSurcharge.parent.ToString(),
                                        SPChildMacnum = "",
                                        SPTerm = "",
                                        SPTermID = foundSurcharge.term_id,
                                        SPTermWeight = null,
                                        SPRate = null,
                                        SPEffectiveStartDate = foundSurcharge.effective_start_date.ToString(),
                                        SPStatus = record.SpecialRateStatus,
                                        Surcharge = record.SurchargeValue,
                                        SurchargeDesc = foundSurcharge.term_type_desc
                                    }
                                );
                            }
                        }
                    }
                }
            }

            return recordsToSave;
        }

        /// <summary>
        /// Gets the Special Surcharge Amount if Applicable and Available
        /// </summary>
        /// <param name="spItem">The Special Pricing Item, which has a list of Surcharges</param>
        /// <param name="record">The A3 Record with all info, price, etc</param>
        /// <returns>The decimal tuple of (surcharge percentage, surcharge value)</returns>
        protected (decimal?, decimal?, Surcharge?) GetSpecialPricingSurcharge(List<Surcharge>? surcharges, A3Record record)
        {
            Surcharge foundSurcharge = null;

            if (
                !string.IsNullOrEmpty(record?.StandardizedState)
                &&
                (
                    (record?.SurchargeValue != null && record.SurchargeValue > 0)
                    ||
                    (record?.SurchargePercentage != null && record.SurchargePercentage > 0)
                )
                && surcharges != null
                && surcharges?.Count > 0
            )
            {
                if (surcharges.Count > 1)
                {
                    surcharges = surcharges.OrderByDescending(s => s.effective_start_date).ToList();
                }

                var standardizedState = record.StandardizedState;
                var stateSurchargeRecord = surcharges.Where(x => Shared.StringHelper.CompareString(x.state_code, standardizedState, Shared.StringHelper.ComparisonType.Equals)).FirstOrDefault();

                if (stateSurchargeRecord != null)
                {
                    record.SurchargePercentage = null;
                    record.SurchargeValue = stateSurchargeRecord.fixed_discount_amount;
                    foundSurcharge = stateSurchargeRecord;
                }
                else
                {
                    var allSurchargeRecord = surcharges.Where(x => Shared.StringHelper.CompareString(x.state_code, "all", Shared.StringHelper.ComparisonType.Equals)).FirstOrDefault();

                    if (allSurchargeRecord != null)
                    {
                        record.SurchargePercentage = null;
                        record.SurchargeValue = allSurchargeRecord.fixed_discount_amount;
                        foundSurcharge = allSurchargeRecord;
                    }
                }
            }

            return (record.SurchargePercentage, record.SurchargeValue, foundSurcharge);
        }

        protected List<CPSDatabaseRecord> ProcessVoCResponse(ref List<A3Output> outputBatch, List<CPSVoCResponse> cpsVoCResponse, int quoteRequestID)
        {
            List<CPSDatabaseRecord> recordsToSave = new List<CPSDatabaseRecord>();

            foreach (var response in cpsVoCResponse)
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
                            decimal parsedRate;
                            if (string.IsNullOrEmpty(cpsChildMacnum))
                            {
                                foreach (var record in a3Update.records.Where(x =>
                                    Shared.StringHelper.CompareString(x.SalesforceCompanyID, spItem.sfcompanyid, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.ProductFamily, "VoIP", Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.ProductDesc, "VOICE OVER CABLE", Shared.StringHelper.ComparisonType.Equals)
                                    && 
                                    (
                                        Shared.StringHelper.CompareString(x.VendorName, spItem.carrier, Shared.StringHelper.ComparisonType.Equals)
                                        || Shared.StringHelper.CompareString(spItem.carrier, "All", Shared.StringHelper.ComparisonType.Equals)
                                    )
                                    && 
                                    (
                                        Shared.StringHelper.CompareString(x.ProductDetail1, spItem.category, Shared.StringHelper.ComparisonType.Equals)
                                        ||
                                        (
                                            Shared.StringHelper.CompareString(x.ProductDetail1, "Subscriber", Shared.StringHelper.ComparisonType.Equals)
                                            && Shared.StringHelper.CompareString(spItem.category, "VOC", Shared.StringHelper.ComparisonType.Equals)
                                        )
                                    )
                                    && decimal.TryParse(x.Rate, out parsedRate)
                                    && parsedRate != spItem.rate
                                    && string.IsNullOrEmpty(x.SpecialRateStatus)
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
                                            SPStatus = record.SpecialRateStatus,
                                            Surcharge = null,
                                            SurchargeDesc = null
                                        }
                                    );
                                }
                            }
                            else
                            {
                                foreach (var record in a3Update.records.Where(x =>
                                    Shared.StringHelper.CompareString(x.SalesforceCompanyID, spItem.sfcompanyid, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.ChildMacnum, cpsChildMacnum, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.ProductFamily, "VoIP", Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.ProductDesc, "VOICE OVER CABLE", Shared.StringHelper.ComparisonType.Equals)
                                    &&
                                    (
                                        Shared.StringHelper.CompareString(x.VendorName, spItem.carrier, Shared.StringHelper.ComparisonType.Equals)
                                        || Shared.StringHelper.CompareString(spItem.carrier, "All", Shared.StringHelper.ComparisonType.Equals)
                                    )
                                    &&
                                    (
                                        Shared.StringHelper.CompareString(x.ProductDetail1, spItem.category, Shared.StringHelper.ComparisonType.Equals)
                                        ||
                                        (
                                            Shared.StringHelper.CompareString(x.ProductDetail1, "Subscriber", Shared.StringHelper.ComparisonType.Equals)
                                            && Shared.StringHelper.CompareString(spItem.category, "VOC", Shared.StringHelper.ComparisonType.Equals)
                                        )
                                    )
                                    && decimal.TryParse(x.Rate, out parsedRate)
                                    && parsedRate != spItem.rate
                                    && string.IsNullOrEmpty(x.SpecialRateStatus)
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
                                            SPStatus = record.SpecialRateStatus,
                                            Surcharge = null,
                                            SurchargeDesc = null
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
        /// Process the Utility ID response and applies to the Special Pricing were required
        /// </summary>
        /// <param name="outputBatch">The A3 Output Batch</param>
        /// <param name="cpsUtilitiesResponse">The CPS Utility ID endpoint response to process</param>
        /// <param name="quoteRequestID">The QE ID</param>
        /// <returns>The modified A3 Output batch with SP applied were appropriate</returns>
        protected List<CPSDatabaseRecord> ProcessUtilitiesResponse(ref List<A3Output> outputBatch, List<CPSUtilitiesResponse> cpsUtilitiesResponse, int quoteRequestID)
        {
            List<CPSDatabaseRecord> recordsToSave = new List<CPSDatabaseRecord>();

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
                            decimal parsedRate = 0.0M;
                            if (string.IsNullOrEmpty(cpsChildMacnum))
                            {
                                foreach (var record in a3Update.records.Where(x =>
                                    Shared.StringHelper.CompareString(x.SalesforceCompanyID, spItem.sfcompanyid, Shared.StringHelper.ComparisonType.Equals)
                                    && Shared.StringHelper.CompareString(x.MCU_Utilities_ID, spItem.utilities_id, Shared.StringHelper.ComparisonType.Equals)
                                    && decimal.TryParse(x.Rate, out parsedRate)
                                    && parsedRate != spItem.rate
                                    && string.IsNullOrEmpty(x.SpecialRateStatus)
                                    && (
                                        response?.StateCode != null && !string.IsNullOrEmpty(response.StateCode) ? (
                                            Shared.StringHelper.CompareString(x.StandardizedState, response.StateCode, Shared.StringHelper.ComparisonType.Equals)
                                        ) : true
                                    )
                                ))
                                {
                                    var toSaveCPSRate = spItem.rate;
                                    // TODO: Discount logic
                                    if (spItem.rate != null && spItem.rate < 0)
                                    {
                                        if (
                                                Shared.StringHelper.CompareString(record.ProductFamily, "Wireless Mobility", Shared.StringHelper.ComparisonType.Equals)
                                            )
                                        {
                                            if (
                                                Shared.StringHelper.CompareString(record.ProductType, "Equipment", Shared.StringHelper.ComparisonType.Equals)
                                                && Shared.StringHelper.CompareString(record.ProductDetail1, "Device", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ProductDesc, "SIM CARD", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ProductDesc, "Epik Edge", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ContractTerm, "N/A", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ContractTerm, "MTM", Shared.StringHelper.ComparisonType.Equals)
                                                && int.TryParse(record.ContractTerm, out int parsedTerm)
                                                && parsedTerm > 0
                                            )
                                            {
                                                // Amortized  Discount = PIM Rate - (CPS Rate/Quote Term in Months)
                                                // Use PIM term until time to switch to quote term
                                                int termMonths = parsedTerm * 12;

                                                toSaveCPSRate = parsedRate - (Math.Abs(spItem.rate) / termMonths);
                                                record.SpecialRate = toSaveCPSRate.ToString();
                                            }
                                            else
                                            {
                                                // Flat Discount
                                                toSaveCPSRate = parsedRate - Math.Abs(spItem.rate);
                                                record.SpecialRate = toSaveCPSRate.ToString();
                                            }
                                        }
                                        else if (spItem.rate >= -1)
                                        {
                                            // % Discount
                                            toSaveCPSRate = parsedRate * (1 - Math.Abs(spItem.rate));
                                            record.SpecialRate = toSaveCPSRate.ToString();

                                        }
                                        else if (spItem.rate < -1)
                                        {
                                            // Flat Discount
                                            toSaveCPSRate = parsedRate - Math.Abs(spItem.rate);
                                            record.SpecialRate = toSaveCPSRate.ToString();
                                        }
                                    }
                                    else
                                    {
                                        // No Discount
                                        record.SpecialRate = spItem.rate.ToString();
                                    }

                                    record.SpecialRateApplied = true;
                                    Surcharge foundSurcharge = null;

                                    if (Shared.StringHelper.CompareString(record.ProductFamily, "Broadband", Shared.StringHelper.ComparisonType.Equals))
                                    {
                                        (record.SurchargePercentage, record.SurchargeValue, foundSurcharge) = GetSpecialPricingSurcharge(response.surcharges, record);
                                    }

                                    record.SpecialRateStatus = !spItem.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                    if (
                                        foundSurcharge != null
                                        && !spItem.has_multiple_prices
                                        && foundSurcharge.has_multiple_prices
                                    )
                                    {
                                        // When SP has no flag but the IAR SP does
                                        record.SpecialRateStatus = SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();
                                    }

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
                                            SPRate = toSaveCPSRate,
                                            SPEffectiveStartDate = spItem.effective_start_date,
                                            SPStatus = record.SpecialRateStatus,
                                            Surcharge = foundSurcharge != null ? record.SurchargeValue : null,
                                            SurchargeDesc = foundSurcharge != null ? foundSurcharge.term_type_desc : null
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
                                    && decimal.TryParse(x.Rate, out parsedRate)
                                    && parsedRate != spItem.rate
                                    && string.IsNullOrEmpty(x.SpecialRateStatus)
                                    && (
                                        response?.StateCode != null && !string.IsNullOrEmpty(response.StateCode) ? (
                                            Shared.StringHelper.CompareString(x.StandardizedState, response.StateCode, Shared.StringHelper.ComparisonType.Equals)
                                        ) : true
                                    )
                                ))
                                {
                                    var toSaveCPSRate = spItem.rate;
                                    // TODO: Discount logic
                                    if (spItem.rate != null && spItem.rate < 0)
                                    {
                                        if (
                                                Shared.StringHelper.CompareString(record.ProductFamily, "Wireless Mobility", Shared.StringHelper.ComparisonType.Equals)
                                            )
                                        {
                                            if (
                                                Shared.StringHelper.CompareString(record.ProductType, "Equipment", Shared.StringHelper.ComparisonType.Equals)
                                                && Shared.StringHelper.CompareString(record.ProductDetail1, "Device", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ProductDesc, "SIM CARD", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ProductDesc, "Epik Edge", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ContractTerm, "N/A", Shared.StringHelper.ComparisonType.Equals)
                                                && !Shared.StringHelper.CompareString(record.ContractTerm, "MTM", Shared.StringHelper.ComparisonType.Equals)
                                                && int.TryParse(record.ContractTerm, out int parsedTerm)
                                                && parsedTerm > 0
                                            )
                                            {
                                                // Amortized  Discount = PIM Rate - (CPS Rate/Quote Term in Months)
                                                // Use PIM term until time to switch to quote term
                                                int termMonths = parsedTerm * 12;

                                                toSaveCPSRate = parsedRate - (Math.Abs(spItem.rate) / termMonths);
                                                record.SpecialRate = toSaveCPSRate.ToString();
                                            }
                                            else
                                            {
                                                // Flat Discount
                                                toSaveCPSRate = parsedRate - Math.Abs(spItem.rate);
                                                record.SpecialRate = toSaveCPSRate.ToString();
                                            }
                                        }
                                        else if (spItem.rate >= -1)
                                        {
                                            // % Discount
                                            toSaveCPSRate = parsedRate * (1 - Math.Abs(spItem.rate));
                                            record.SpecialRate = toSaveCPSRate.ToString();

                                        }
                                        else if (spItem.rate < -1)
                                        {
                                            // Flat Discount
                                            toSaveCPSRate = parsedRate - Math.Abs(spItem.rate);
                                            record.SpecialRate = toSaveCPSRate.ToString();
                                        }
                                    }
                                    else
                                    {
                                        // No Discount
                                        record.SpecialRate = spItem.rate.ToString();
                                    }

                                    record.SpecialRateApplied = true;
                                    Surcharge foundSurcharge = null;

                                    if (Shared.StringHelper.CompareString(record.ProductFamily, "Broadband", Shared.StringHelper.ComparisonType.Equals))
                                    {
                                        (record.SurchargePercentage, record.SurchargeValue, foundSurcharge) = GetSpecialPricingSurcharge(response.surcharges, record);
                                    }

                                    record.SpecialRateStatus = !spItem.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                    if (
                                        foundSurcharge != null
                                        && !spItem.has_multiple_prices
                                        && foundSurcharge.has_multiple_prices
                                    )
                                    {
                                        // When SP has no flag but the IAR SP does
                                        record.SpecialRateStatus = SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();
                                    }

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
                                            SPRate = toSaveCPSRate,
                                            SPEffectiveStartDate = spItem.effective_start_date,
                                            SPStatus = record.SpecialRateStatus,
                                            Surcharge = foundSurcharge != null ? record.SurchargeValue : null,
                                            SurchargeDesc = foundSurcharge != null ? foundSurcharge.term_type_desc : null
                                        }
                                    );
                                }
                            }
                        }
                    }
                }
                else if (Shared.StringHelper.CompareString(response.status, "not_found", Shared.StringHelper.ComparisonType.Equals)) 
                {
                    // Potentially: Surcharge only
                    foreach (var a3Update in outputBatch)
                    {
                        foreach (var record in a3Update.records.Where(x =>
                            Shared.StringHelper.CompareString(x.MCU_Utilities_ID, response.UtilityID, Shared.StringHelper.ComparisonType.Equals)
                            && (
                                response?.StateCode != null && !string.IsNullOrEmpty(response.StateCode) ? (
                                    Shared.StringHelper.CompareString(x.StandardizedState, response.StateCode, Shared.StringHelper.ComparisonType.Equals)
                                ) : true
                            )
                        ))
                        {
                            Surcharge foundSurcharge = null;

                            if (Shared.StringHelper.CompareString(record.ProductFamily, "Broadband", Shared.StringHelper.ComparisonType.Equals))
                            {
                                (record.SurchargePercentage, record.SurchargeValue, foundSurcharge) = GetSpecialPricingSurcharge(response.surcharges, record);
                            }

                            if (foundSurcharge != null)
                            {
                                record.SpecialRateApplied = true;
                                record.SpecialRateStatus = !foundSurcharge.has_multiple_prices ? SpecialPriceStatus.SpecialPriceApplied.ToString() : SpecialPriceStatus.ManualSpecialPricingReviewRequired.ToString();

                                recordsToSave.Add(
                                    new CPSDatabaseRecord()
                                    {
                                        QuoteRequestID = quoteRequestID,
                                        QuoteRequestLocationID = int.Parse(record.QuoteRequestLocationID),
                                        QuoteRequestLocationProductID = int.Parse(record.QuoteRequestLocationProductId),
                                        PIMProductPricingID = int.Parse(record.PimProductPricingID),
                                        UtilitiesID = int.Parse(record.MCU_Utilities_ID),
                                        SPItemID = null,
                                        SalesforceCompanyID = record.SalesforceCompanyID,
                                        SPParentMacnum = foundSurcharge.parent.ToString(),
                                        SPChildMacnum = "",
                                        SPTerm = "",
                                        SPTermID = foundSurcharge.term_id,
                                        SPTermWeight = null,
                                        SPRate = null,
                                        SPEffectiveStartDate = foundSurcharge.effective_start_date.ToString(),
                                        SPStatus = record.SpecialRateStatus,
                                        Surcharge = record.SurchargeValue,
                                        SurchargeDesc = foundSurcharge.term_type_desc
                                    }
                                );
                            }
                        }
                    }
                }
            }

            return recordsToSave;
        }
    }
}
