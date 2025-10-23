using Domain.Configuration;
using Domain.Model;
using Domain.Repositories;
using DomainQE.Models;
using Elastic.Apm.Api;
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SqlServer.Server;
using MoreLinq;
using Newtonsoft.Json;
using Polly;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Model;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static DomainQE.Models.Shared;

namespace ServiceAvailabilityAPI.Services
{
    /// <summary>
    /// The PimService class provides methods to query the PIM (Product Information Management) API for various product types and process the responses.
    /// </summary>
    /// <remarks>
    /// This class contains methods for querying the PIM API for DIA, GSE, PIP, Broadband,
    /// Direct Products (Equipment, Guardian, Epik), POTS, Grid, VoIP (ePots, HPBX, Business SIP), Mobility, and VOC products.
    /// Each method typically follows a similar process:
    /// 1. Update the quote detail status to ProductandPricingPending.
    /// 2. Construct a list of PimSearch objects based on the product details.
    /// 3. Save the internal service request to the database.
    /// 4. Connect to the PIM API and retrieve the response.
    /// 5. Process the PIM API response and update the quote detail status accordingly.
    /// 6. If successful, save the internal service response to the database and continue with the CMS invocation.
    /// 7. If unsuccessful, update the quote detail status to ErrorPIM and log the error.
    /// </remarks>
    public class PimService
    {
        #region Fields
        /// <summary>
        /// The logger used to log information, warnings, and errors.
        /// </summary>
        private readonly ILogger<PimService> _logger;

        /// <summary>
        /// The configuration settings for the server.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The repository used to manage and access quote data.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// The repository used to get currency exchange values.
        /// </summary>
        private readonly CurrencyRespository _currencyRepository;

        /// <summary>
        /// The repository used to manage and access DIA (Dedicated Internet Access) data.
        /// </summary>
        private readonly DIARepository _diaRepository;

        /// <summary>
        /// The repository used to manage and access broadband data.
        /// </summary>
        private readonly BroadbandRepository _broadbandRepository;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PimService"/> class.
        /// </summary>
        /// <param name="logger">The logger to use for logging.</param>
        /// <param name="config">The configuration settings for the server.</param>
        /// <param name="quoteRepository">The repository to use for managing and accessing quote data.</param>
        /// <param name="diaRepository">The repository to use for managing and accessing DIA (Dedicated Internet Access) data.</param>
        /// <param name="broadbandRepository">The repository to use for managing and accessing broadband data.</param>
        public PimService(
            ILogger<PimService> logger,
            IOptionsMonitor<ServerConfiguration> config,
            QuoteRepository quoteRepository,
            DIARepository diaRepository,
            BroadbandRepository broadbandRepository,
            CurrencyRespository currencyRespository
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _quoteRepository = quoteRepository;
            _diaRepository = diaRepository;
            _broadbandRepository = broadbandRepository;
            _currencyRepository = currencyRespository;
        }

        #region Helper
        /// /// <summary>
        /// Converts the given speed in Mbps to Kbps for PIM lookups using download_speed_in_kbps from PIM.
        /// </summary>
        /// <param name="strSpeedInMbps">The speed in Mbps as a string.</param>
        /// <param name="unit">The unit of the converted speed, which is always "KBPS".</param>
        /// <returns>The converted speed in Kbps as a string.</returns>
        /// <remarks>
        /// This method is used in the Quoting Engine to convert the speed of internet service from Mbps to Kbps.
        /// </remarks>
        public string ConvertToKBPS(string strSpeedInMbps)
        {
            if (Convert.ToDecimal(strSpeedInMbps) > 1000)
            {
                // For 1250 MBPS or 1.25 GBPS = 1310720 KBPS
                strSpeedInMbps = (
                    (Convert.ToDecimal(strSpeedInMbps) / 1000) * 1024 * 1024
                ).ToString();
            }
            else
            {
                strSpeedInMbps = (Convert.ToDecimal(strSpeedInMbps) * 1024).ToString();
            }

            return strSpeedInMbps;
        }

        #endregion

        /// <summary>
        /// Connects to the PIM API and retrieves the PIM response for the given list of PimSearch objects.
        /// </summary>
        /// <param name="_pimSearchList">A list of PimSearch objects containing the search criteria for the PIM API.</param>
        /// <param name="filterByAvailability">Optional flag to filter the PIM Response based on the System Availability Fields</param>
        /// <param name="businessUnit">The Business Unit used in the Filtering by Availability</param>
        /// <returns>A Task that represents the asynchronous operation, containing the PimResponse object with the API results.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the start of the PIM token retrieval process.
        /// 2. Retrieves the PIM access token using the PIMHandler.GetToken method.
        /// 3. Logs the receipt of the PIM token and the start of the batch process.
        /// 4. Serializes the list of PimSearch objects into a JSON string and parses it into a JsonDocument.
        /// 5. Creates a RestClient object with the PIM API base URL and sets up a RestRequest with the required headers and JSON body.
        /// 6. Sets the request timeout to 120000 milliseconds (2 minutes).
        /// 7. Sends the request to the PIM API and awaits the response, which is deserialized into a PimResponse object.
        /// 8. Logs the PIM request JSON.
        /// 9. Returns the PimResponse object.
        /// </remarks>
        protected async Task<PimResponse> ConnectPIMApi(
            List<PimSearch> _pimSearchList,
            bool filterByAvailability = false,
            string businessUnit = ""
        )
        {
            PimResponse pimResponse = null;

            ISpan childSpan = APM.getChildSpan("PIM-API", "PIM");

            try
            {
                // PIM API call
                _logger.LogInformation("Get PIM Token");
                var access_token = PIMHandler.GetToken(
                    _config.PIMAPIConfig.PimAuthUrl,
                    _config.PIMAPIConfig.PimClientID,
                    _config.PIMAPIConfig.PimClientSecret
                );

                StringBuilder sb = new StringBuilder();

                foreach (var request in _pimSearchList)
                {
                    sb.Append(request.CallerQueryId).Append(" ");
                }

                childSpan.SetLabel("CallerQueryID", sb.ToString());
                _logger.LogInformation("Received PIM Token And Do Batch");
                var _pimRequestBodyJson = JsonConvert.SerializeObject(_pimSearchList.ToArray());
                using JsonDocument _pimRequestJsonDoc = JsonDocument.Parse(_pimRequestBodyJson);
                var _pimRequestBodyJsonElement = _pimRequestJsonDoc;

                _logger.LogInformation(
                    "Pim Request JSON  {0}",
                    _pimRequestBodyJsonElement.RootElement.ToString()
                );

                var pimClient = new RestClient(_config.PIMAPIConfig.PimBaseUrl);
                var pimRequest = new RestRequest()
                    .AddHeader("Authorization", "Bearer " + access_token)
                    .AddHeader("Content-Type", "application/json")
                    .AddJsonBody(_pimRequestBodyJsonElement);
                pimRequest.Timeout = TimeSpan.FromSeconds(120);
                pimResponse = await pimClient.PostAsync<PimResponse>(pimRequest);

                if (filterByAvailability && !string.IsNullOrEmpty(businessUnit))
                {
                    pimResponse.data = FilterPimByAvailability(pimResponse.data, businessUnit);
                }
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(childSpan, ex);

                throw;
            }
            finally
            {
                APM.endSpan(childSpan);
            }

            return pimResponse;
        }

        /// <summary>
        /// Function to filter the PIM Response based on either Standard or Wholesale System_Availability based on the Business Unit
        /// </summary>
        /// <param name="pimProducts">Array of Pim Products</param>
        /// <param name="businessUnit">String representing the Business Unit: Standard or Wholesale supported</param>
        /// <returns>All Pim Products that have Quoting in either the Standard or Wholesale System_Availability fields</returns>
        protected PimProduct[] FilterPimByAvailability(
            PimProduct[] pimProducts,
            string businessUnit
        )
        {
            if (
                StringHelper.CompareString(
                    businessUnit,
                    "Standard",
                    StringHelper.ComparisonType.Equals
                )
            )
            {
                pimProducts = Array.FindAll(
                    pimProducts,
                    x =>
                        StringHelper.CompareString(
                            x.std_system_availability,
                            "Quoting",
                            StringHelper.ComparisonType.Contains
                        )
                );
            }
            else if (
                StringHelper.CompareString(
                    businessUnit,
                    "Wholesale",
                    StringHelper.ComparisonType.Equals
                )
            )
            {
                pimProducts = Array.FindAll(
                    pimProducts,
                    x =>
                        StringHelper.CompareString(
                            x.whsl_system_availability,
                            "Quoting",
                            StringHelper.ComparisonType.Contains
                        )
                );
            }
            return pimProducts;
        }

        #region DIA Access

        /// <summary>
        /// Queries the PIM API for DIA, GSE, or PIP product types and processes the response.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID.</param>
        /// <param name="partnerResponseId">The partner response ID.</param>
        /// <param name="productType">The product type to query for (DIA, GSE, or PIP).</param>
        /// <param name="quoteCurrencyType">The type of currency on the quote, either USD or CAD</param>
        /// <param name="IsCallFromController">Optional flag to indicate if the call is from a controller. Default is false.</param>
        /// <param name="quoteType">Optional ENUM to dictate if the request type. Namely for Update Quotes and OneIntake Quotes</param>
        /// <param name="exactVendorRequested">If it is an update quote request, the vendor is sent for the specific update</param>
        /// <param name="exactSpeedRequested">The requested speed if an update quote request</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the PimResponse object.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Updates the quote detail status to ProductandPricingPending if not called from a controller.
        /// 2. Retrieves the serviceability response and Granite default rate and cost list.
        /// 3. Calls the appropriate method to get the PIM search record based on the product type.
        /// 4. Saves the internal service request to the database.
        /// 5. Connects to the PIM API and processes the response.
        /// 6. Filters the response based on the product type and updates the quote detail status.
        /// 7. Returns the PimResponse object.
        /// </remarks>
        public async Task<PimResponse> QueryForDIA(
            int quoteRequestLocationProductId,
            int partnerResponseId,
            string productType,
            string quoteCurrencyType = "USD",
            bool IsCallFromController = false,
            QuoteType quoteType = QuoteType.A3,
            string exactVendorRequested = "",
            decimal exactSpeedRequested = 0.0M
        )
        {
            ISpan span = APM.getSpan("DIA-PIM", "PIM");

            _logger.LogInformation(
                "QueryPIMApiDIA for ACCESS QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );

            PimResponse _pimResponse = null;
            string status = string.Empty;

            try
            {
                int count;
                List<DIAPimDetails> _searchList = new List<DIAPimDetails>() { };
                List<GraniteDefaultRateAndCost> graniteDefaultRateAndCostList =
                    new List<GraniteDefaultRateAndCost>();
                List<PimSearch> _pimSearchList = null;
                GraniteDefaultRateAndCost _graniteDefaultRateAndCost = null;
                List<(string ProviderName, string GraniteAccessType)> _vendorsList = null;
                bool isManagedNetworkService = false;
                bool isRequiredIpQuantity = false;

                if (!IsCallFromController)
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ProductandPricingPending.ToString()
                    );
                }

                if (quoteType == QuoteType.QuoteUpdate || quoteType == QuoteType.OneIntake)
                {
                    (count, _searchList, graniteDefaultRateAndCostList) =
                        await _diaRepository.GetDIAUpdateDetails(
                            quoteRequestLocationProductId,
                            exactVendorRequested,
                            exactSpeedRequested
                        );
                }
                else
                {
                    (count, _searchList, graniteDefaultRateAndCostList) =
                        await _diaRepository.GetServiceabilityResponse(partnerResponseId);
                }

                if (productType == "DIA")
                {
                    (_pimSearchList, _graniteDefaultRateAndCost, _vendorsList) =
                        await QueryForDIA_GetPIMSearchRecord_DIA(
                            _searchList,
                            graniteDefaultRateAndCostList
                        );
                }
                else if (productType == "GSE")
                {
                    _pimSearchList = await QueryForDIA_GetPIMSearchRecord_GSE(
                        _searchList,
                        productType
                    );
                }
                else if (productType == "PIP")
                {
                    _pimSearchList = await QueryForDIA_GetPIMSearchRecord_PIP(
                        _searchList,
                        productType
                    );
                }
                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _logger.LogInformation(
                    "Pim Request JSON of QuoteRequestLocationProductID {0}",
                    quoteRequestLocationProductId.ToString()
                );

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();
                    pimResponseData.RemoveAll(z =>
                        StringHelper.CompareString(
                            z.productAlias,
                            "Epik Wireline Access",
                            StringHelper.ComparisonType.Equals
                        )
                        ||
                        (
                            StringHelper.CompareString(z.productDetail1, "SERVICE ACTIVATION", StringHelper.ComparisonType.Equals)
                            && StringHelper.CompareString(z.CostCode, "WALMART DIA", StringHelper.ComparisonType.Equals)
                        )
                    );
                    // If no Tenant Access on Request - Remove all Tenant Access
                    if (
                        !_pimSearchList.Any(x =>
                            StringHelper.CompareString(
                                x.ProductDetail1,
                                "Monthly Service",
                                StringHelper.ComparisonType.Equals
                            )
                            && StringHelper.CompareString(
                                x.ProductAlias,
                                "Tenant Ethernet Access",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                    )
                    {
                        pimResponseData.RemoveAll(x =>
                            StringHelper.CompareString(
                                x.productAlias,
                                "Tenant Ethernet Access",
                                StringHelper.ComparisonType.Equals
                            )
                        );
                    }
                    bool isWalmartISP = false;
                    string walmartCallerId = string.Empty;
                    // If no Tenant Access on Request - Remove all Tenant Access
                    if (
                        !_pimSearchList.Any(x =>
                            StringHelper.CompareString(
                                x.ProductDetail1,
                                "Monthly Service",
                                StringHelper.ComparisonType.Equals
                            )
                            && StringHelper.CompareString(
                                x.ProductAlias,
                                "Walmart DIA",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                    )
                    {
                        pimResponseData.RemoveAll(x =>
                            StringHelper.CompareString(
                                x.productAlias,
                                "Walmart DIA",
                                StringHelper.ComparisonType.Equals
                            )
                        );
                    }
                    else
                    {
                        isWalmartISP = true;

                        var walmartSearchRecord = _pimSearchList.Where(x => 
                            StringHelper.CompareString(x.ProductAlias, "Walmart DIA", StringHelper.ComparisonType.Equals)
                        ).FirstOrDefault();

                        if (walmartSearchRecord != null)
                        {
                            var splitCallerId = walmartSearchRecord.CallerQueryId.Split("-", StringSplitOptions.TrimEntries);

                            if (splitCallerId.Length > 1)
                            {
                                walmartCallerId = splitCallerId[0];

                                pimResponseData.RemoveAll(z => 
                                    StringHelper.CompareString(z.productAlias, "Walmart DIA", StringHelper.ComparisonType.Equals)
                                     && !StringHelper.CompareString(z.callerQueryId, walmartCallerId, StringHelper.ComparisonType.Contains)
                                );
                            }
                        }
                    }

                    #region Response Filter - DIA
                    if (productType == "DIA")
                    {
                        List<PimProduct> _multipleRecordsIPBlock = new List<PimProduct>() { };

                        if (isWalmartISP)
                        {
                            _multipleRecordsIPBlock = pimResponseData
                            .Where(r =>
                                StringHelper.CompareString(r.productType, "FEATURE", StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(r.productDetail2, "IP BLOCK", StringHelper.ComparisonType.Equals)
                                && 
                                (
                                    StringHelper.CompareString(r.productAlias, "N/A", StringHelper.ComparisonType.Equals)
                                    || StringHelper.CompareString(r.productAlias, "Walmart DIA", StringHelper.ComparisonType.Equals)
                                )
                                && r.hasErrors == false
                            )
                            .ToList();

                            //First Remove irrelevant records
                            pimResponseData.RemoveAll(s =>
                                StringHelper.CompareString(s.productType, "FEATURE", StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(s.productDetail2, "IP BLOCK", StringHelper.ComparisonType.Equals)
                                && !StringHelper.CompareString(s.productAlias, "N/A", StringHelper.ComparisonType.Equals)
                                && !StringHelper.CompareString(s.productAlias, "Walmart DIA", StringHelper.ComparisonType.Equals)
                                && s.hasErrors == false
                            );
                        }
                        else
                        {
                            //1. Find IP Block  : ProductAlias should be N/A[null]
                            _multipleRecordsIPBlock = pimResponseData
                            .Where(r =>
                                StringHelper.CompareString(r.productType, "FEATURE", StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(r.productDetail2, "IP BLOCK", StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(r.productAlias, "N/A", StringHelper.ComparisonType.Equals)
                                && r.hasErrors == false
                            )
                            .ToList();

                            //First Remove irrelevant records
                            pimResponseData.RemoveAll(s =>
                                StringHelper.CompareString(s.productType, "FEATURE", StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(s.productDetail2, "IP BLOCK", StringHelper.ComparisonType.Equals)
                                && !StringHelper.CompareString(s.productAlias, "N/A", StringHelper.ComparisonType.Equals)
                                && s.hasErrors == false
                            );
                        }

                        //Granite Grid: Find IP Block IPQuantity - lower than or equal
                        int? A3ipQuantity = _searchList.FirstOrDefault().A3IpQuantity;
                        List<PimProduct> ipBlockRecords = new List<PimProduct>();
                        List<PimProduct> activationRecords = new List<PimProduct>();
                        foreach (
                            (string ProviderName, string GraniteAccessType) in _vendorsList
                        )
                        {
                            string mrcCalleryQueryId = string.Empty;
                            string nrcCalleryQueryId = string.Empty;

                            var masterstreamMrcData = _searchList.Where(x => 
                                StringHelper.CompareString(x.ProviderName, ProviderName, StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(x.GraniteAccessType, GraniteAccessType, StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(x.AmountType, "MRC", StringHelper.ComparisonType.Equals)
                            ).FirstOrDefault();

                            var masterstreamNrcData = _searchList.Where(x =>
                                StringHelper.CompareString(x.ProviderName, ProviderName, StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(x.GraniteAccessType, GraniteAccessType, StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(x.AmountType, "NRC", StringHelper.ComparisonType.Equals)
                            ).FirstOrDefault();

                            if (masterstreamMrcData != null)
                            {
                                mrcCalleryQueryId = masterstreamMrcData.PartnerResponseLocationProductID.ToString();
                            }
                            if (masterstreamNrcData != null)
                            {
                                nrcCalleryQueryId = masterstreamNrcData.PartnerResponseLocationProductID.ToString();
                            }

                            string ipAccessType = "N/A";

                            if (
                                StringHelper.CompareString(
                                    ProviderName,
                                    "Granite Grid",
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                            {
                                ipAccessType = GraniteAccessType;
                            }
                            else if (
                                StringHelper.CompareString(
                                    ProviderName,
                                    "Walmart Access",
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                            {
                                ipAccessType = "GE TAIL";
                            }
                            PimProduct _ipBlockRecord = null;

                            if (StringHelper.CompareString(ProviderName, "Walmart ISP", StringHelper.ComparisonType.Equals))
                            {
                                _ipBlockRecord = _multipleRecordsIPBlock
                                .Where(i =>
                                    StringHelper.CompareString(i.callerQueryId, walmartCallerId, StringHelper.ComparisonType.Contains)
                                    && StringHelper.CompareString(i.vendorName, "GRANITE", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(i.accessType, ipAccessType, StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(i.productAlias, "Walmart DIA", StringHelper.ComparisonType.Equals)
                                    && i.ipQuantity <= A3ipQuantity
                                )
                                .OrderByDescending(or => or.ipQuantity)
                                .FirstOrDefault();
                            }
                            else
                            {
                                if (string.IsNullOrEmpty(mrcCalleryQueryId)) 
                                {
                                    _ipBlockRecord = _multipleRecordsIPBlock
                                    .Where(i =>
                                        StringHelper.CompareString(i.vendorName, "GRANITE", StringHelper.ComparisonType.Equals)
                                        && StringHelper.CompareString(i.accessType, ipAccessType, StringHelper.ComparisonType.Equals)
                                        && i.ipQuantity <= A3ipQuantity
                                    )
                                    .OrderByDescending(or => or.ipQuantity)
                                    .FirstOrDefault();
                                }
                                else
                                {
                                    _ipBlockRecord = _multipleRecordsIPBlock
                                    .Where(i =>
                                        StringHelper.CompareString(i.vendorName, "GRANITE", StringHelper.ComparisonType.Equals)
                                        && StringHelper.CompareString(i.accessType, ipAccessType, StringHelper.ComparisonType.Equals)
                                        && i.ipQuantity <= A3ipQuantity
                                        && StringHelper.CompareString(i.callerQueryId, mrcCalleryQueryId, StringHelper.ComparisonType.Contains)
                                    )
                                    .OrderByDescending(or => or.ipQuantity)
                                    .FirstOrDefault();
                                }
                            }

                            if (_ipBlockRecord != null)
                            {
                                _ipBlockRecord.vendorName = ProviderName;
                                ipBlockRecords.Add(_ipBlockRecord);
                            }

                            PimProduct mrc = null;

                            if (StringHelper.CompareString(ProviderName, "Walmart ISP", StringHelper.ComparisonType.Equals))
                            {
                                mrc = pimResponseData
                                .Where(i =>
                                    StringHelper.CompareString(i.callerQueryId, walmartCallerId, StringHelper.ComparisonType.Contains)
                                    && StringHelper.CompareString(i.vendorName, "GRANITE", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(i.productDetail1, "MONTHLY SERVICE", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(i.accessType, GraniteAccessType, StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(i.productAlias, "Walmart DIA", StringHelper.ComparisonType.Equals)
                                ).FirstOrDefault();

                                var walmartISPModem = pimResponseData.Where(z =>
                                    StringHelper.CompareString(z.callerQueryId, walmartCallerId, StringHelper.ComparisonType.Contains)
                                    && StringHelper.CompareString(z.productType, "Equipment", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(z.productDetail1, "Device", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(z.productCode, "GFLEX-EPIK-4P-LTE", StringHelper.ComparisonType.Equals)
                                ).FirstOrDefault();

                                if (walmartISPModem != null)
                                {
                                    walmartISPModem.vendorName = ProviderName;
                                }
                            }
                            else if (StringHelper.CompareString(ProviderName, "Walmart Access", StringHelper.ComparisonType.Equals))
                            {
                                mrc = pimResponseData
                                .Where(i =>
                                    StringHelper.CompareString(i.vendorName, "GRANITE", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(i.productDetail1, "MONTHLY SERVICE", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(i.accessType, "GE TAIL", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(i.productAlias, "Tenant Ethernet Access", StringHelper.ComparisonType.Equals)
                                ).FirstOrDefault();
                            }
                            else
                            {
                                if (string.IsNullOrEmpty(mrcCalleryQueryId)) 
                                {
                                    mrc = pimResponseData
                                     .Where(i =>
                                         StringHelper.CompareString(i.vendorName, "GRANITE", StringHelper.ComparisonType.Equals)
                                         && StringHelper.CompareString(i.productDetail1, "MONTHLY SERVICE", StringHelper.ComparisonType.Equals)
                                         && StringHelper.CompareString(i.accessType, GraniteAccessType, StringHelper.ComparisonType.Equals)
                                     ).FirstOrDefault();
                                }
                                else
                                {
                                    mrc = pimResponseData
                                     .Where(i =>
                                         StringHelper.CompareString(i.vendorName, "GRANITE", StringHelper.ComparisonType.Equals)
                                         && StringHelper.CompareString(i.productDetail1, "MONTHLY SERVICE", StringHelper.ComparisonType.Equals)
                                         && StringHelper.CompareString(i.accessType, GraniteAccessType, StringHelper.ComparisonType.Equals)
                                         && StringHelper.CompareString(i.callerQueryId, mrcCalleryQueryId, StringHelper.ComparisonType.Contains)
                                     ).FirstOrDefault();
                                }
                            }

                            if (mrc != null)
                            {
                                mrc.vendorName = ProviderName;
                            }

                            if (!StringHelper.CompareString(ProviderName, "Walmart ISP", StringHelper.ComparisonType.Equals))
                            {
                                PimProduct activation = null;

                                if (string.IsNullOrEmpty(nrcCalleryQueryId)) 
                                {
                                    activation = pimResponseData
                                    .Where(i =>
                                        i.vendorName.ToUpper() == "GRANITE"
                                        && StringHelper.CompareString(
                                            i.productDetail1,
                                            "SERVICE ACTIVATION",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && !string.IsNullOrEmpty(i.accessType)
                                        && i.accessType.Equals(
                                            GraniteAccessType,
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                    .FirstOrDefault();
                                }
                                else
                                {
                                    activation = pimResponseData
                                    .Where(i =>
                                        i.vendorName.ToUpper() == "GRANITE"
                                        && StringHelper.CompareString(
                                            i.productDetail1,
                                            "SERVICE ACTIVATION",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && !string.IsNullOrEmpty(i.accessType)
                                        && i.accessType.Equals(
                                            GraniteAccessType,
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                        && StringHelper.CompareString(i.callerQueryId, nrcCalleryQueryId, StringHelper.ComparisonType.Contains)
                                    )
                                    .FirstOrDefault();
                                }

                                if (activation != null)
                                {
                                    activation.vendorName = ProviderName;
                                    activationRecords.Add(activation);
                                }
                            }
                        }

                        if (ipBlockRecords.Count > 0)
                        {
                            var ipToRemove = pimResponseData
                                .Where(s =>
                                    !string.IsNullOrEmpty(s.productType)
                                    && s.productType.ToUpper() == "FEATURE"
                                    && s.productDetail2 == "IP BLOCK"
                                    && s.vendorName.ToUpper() == "GRANITE"
                                    && s.hasErrors == false
                                )
                                .Except(ipBlockRecords)
                                .ToList();
                            foreach (var ipRecord in ipToRemove)
                            {
                                pimResponseData.Remove(ipRecord);
                            }
                        }

                        if (activationRecords.Count > 0)
                        {
                            var activationToRemove = pimResponseData
                                .Where(s =>
                                    StringHelper.CompareString(s.productDesc, "DIA", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(s.productType, "Service", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(s.productGroup, "Layer 3", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(s.productDetail1, "Service Activation", StringHelper.ComparisonType.Equals)
                                    && StringHelper.CompareString(s.productCodeDesc, "Activation", StringHelper.ComparisonType.Equals)
                                    && s.hasErrors == false
                                )
                                .Except(activationRecords)
                                .ToList();
                            foreach (var act in activationToRemove)
                            {
                                pimResponseData.Remove(act);
                            }
                        }

                        var _firstItem = _searchList.FirstOrDefault();
                        string[] _optionalServicesArray = !string.IsNullOrEmpty(
                            _firstItem.ProductDesc
                        )
                            ? (
                                (string[])
                                    ((dynamic)_firstItem)
                                        .ProductDesc.ToString()
                                        .Split(",", StringSplitOptions.TrimEntries)
                            )
                            : System.Array.Empty<string>();

                        var productDescArray =
                            _optionalServicesArray.Length > 0
                                ? _optionalServicesArray[0]
                                    .Split("||", StringSplitOptions.TrimEntries)
                                    .ToList()
                                : new List<string>();
                        isManagedNetworkService =
                            productDescArray.Count > 0
                            && StringHelper.CompareString(
                                productDescArray[0].Replace(" ", ""),
                                "ManagedNetworkServices-Enhanced",
                                StringHelper.ComparisonType.Equals
                            );

                        //US # 123242 - MNS Standalone - MNS Enhanced (edgeboot) - return port rate if >2 other wise zero out charges
                        var ipQuantity =
                            (
                                productDescArray.Count > 1
                                && int.TryParse(productDescArray[1], out var temp)
                                && temp >= 0
                            )
                                ? temp
                                : 0;
                        isRequiredIpQuantity = !(ipQuantity > 2);

                        #region EdgeBoot Bundle : DIA
                        var _edgeBootDIA = pimResponseData
                            .Where(c =>
                                c.productDesc != null
                                && c.productDesc.Equals(
                                    "Managed PDU",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .ToList();
                        var _edgeBootArray = _optionalServicesArray
                            .Where(x => IsValidMNSService(x))
                            .FirstOrDefault();

                        if (_edgeBootDIA.Count > 0 && _edgeBootArray != null)
                        {
                            var _edgeBootProductID = _edgeBootArray
                                .ToString()
                                .Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();

                            if (_edgeBootProductID != null)
                            {
                                _edgeBootDIA.ForEach(i =>
                                    i.externalQuoteLocationProductID = _edgeBootProductID
                                );
                            }
                        }
                        #endregion

                        #region Gdn Bundle : DIA

                        string service =
                            _optionalServicesArray // E.g. "productDesc": "Managed Network Services - Enhanced||b9MD20000008yMbmao"
                                .Where(x => IsValidMNSService(x))
                                .FirstOrDefault()
                                ?.Split("||", StringSplitOptions.TrimEntries)
                                .ToList()[0] ?? "";

                        var _gdnDIA = pimResponseData
                            .Where(c =>
                                c.productCodeDesc != null
                                && c.productCodeDesc.Equals(
                                    service,
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .ToList();
                        var _gdnArray = _optionalServicesArray
                            .Where(x =>
                                x.Contains(
                                    "Managed Network Services",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .FirstOrDefault();

                        if (_gdnDIA.Count > 0 && _gdnArray != null)
                        {
                            var _installArray = pimResponseData
                                .Where(x =>
                                    x.callerQueryId.Contains(
                                        "MNS-Install",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                .ToList();
                            var _gdnProductID = _gdnArray
                                .ToString()
                                .Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();

                            if (_gdnProductID != null)
                            {
                                _gdnDIA.ForEach(i =>
                                    i.externalQuoteLocationProductID = _gdnProductID
                                );

                                if (_installArray.Count > 0)
                                {
                                    _installArray.ForEach(i =>
                                        i.externalQuoteLocationProductID = _gdnProductID
                                    );
                                }
                            }
                        }
                        #endregion
                    }

                    if (productType == "GSE" || productType == "PIP") //COS FILTER APPLY with nearest speed
                    {
                        decimal? A3SpeedInKbps = Convert.ToDecimal(
                            _searchList.FirstOrDefault().GraniteSpeed
                        );

                        var distinctPimResponseId = pimResponseData
                            .Select(x => x.callerQueryId)
                            .Distinct()
                            .ToList();
                        foreach (var id in distinctPimResponseId)
                        {
                            var _multipleRecords = pimResponseData
                                .Where(r =>
                                    r.callerQueryId == id
                                    && r.productDetail1 == "CLASS OF SERVICE"
                                    && r.hasErrors == false
                                )
                                .ToList();

                            if (_multipleRecords != null && _multipleRecords.Count > 1)
                            {
                                var _recordFilteredBySpeed = _multipleRecords
                                    .Where(r =>
                                        r.downloadSpeedInKbps >= A3SpeedInKbps
                                        && r.accessType == "N/A"
                                    )
                                    .OrderBy(dw => dw.downloadSpeedInKbps)
                                    .ThenBy(c => c.price)
                                    .GroupBy(data => data.callerQueryId)
                                    .Select(x => x.FirstOrDefault())
                                    .ToList()
                                    .FirstOrDefault();

                                if (_recordFilteredBySpeed == null)
                                {
                                    _recordFilteredBySpeed = _multipleRecords
                                        .Where(r =>
                                            r.downloadSpeedInKbps >= A3SpeedInKbps
                                            && r.accessType == "N/A"
                                        )
                                        .OrderBy(c => c.price)
                                        .FirstOrDefault();

                                    if (_recordFilteredBySpeed == null) //still null
                                        _recordFilteredBySpeed = _multipleRecords
                                            .Where(r => r.accessType == "N/A")
                                            .OrderBy(c => c.price)
                                            .FirstOrDefault();
                                }

                                if (_recordFilteredBySpeed != null)
                                    pimResponseData.RemoveAll(s =>
                                        s.callerQueryId == id
                                        && s.productDetail1 == "CLASS OF SERVICE"
                                        && s.hasErrors == false
                                        && s.index != _recordFilteredBySpeed.index
                                    );
                            }
                            else
                            {
                                var item = pimResponseData
                                    .Where(s => s.callerQueryId == id)
                                    .OrderBy(c => c.price)
                                    .FirstOrDefault();
                                if (pimResponseData.Where(s => s.callerQueryId == id).Count() > 1)
                                    pimResponseData.RemoveAll(s =>
                                        s.callerQueryId == id && s.index != item.index
                                    );
                            }
                        }
                    }
                    #endregion

                    #region Zero out charges of Edgeboot & Edgeboot Port(based on IpQuantity) records.

                    var edgebootRecords = pimResponseData
                        .Where(item =>
                            !string.IsNullOrEmpty(item.productCodeDesc)
                            && StringHelper.CompareString(
                                item.productCodeDesc,
                                "edgeboot",
                                StringHelper.ComparisonType.Contains
                            )
                        )
                        .ToList();

                    if (edgebootRecords.Any())
                    {
                        foreach (var item in edgebootRecords)
                        {
                            bool isEdgebootRecord =
                                StringHelper.CompareString(
                                    item.productCodeDesc,
                                    "edgeboot",
                                    StringHelper.ComparisonType.Equals
                                )
                                || StringHelper.CompareString(
                                    item.productCodeDesc,
                                    "edgeboot+",
                                    StringHelper.ComparisonType.Equals
                                );
                            bool isEdgebootPortRecord = StringHelper.CompareString(
                                item.productCodeDesc,
                                "edgeboot Port",
                                StringHelper.ComparisonType.Equals
                            );

                            if (
                                isEdgebootRecord
                                || (
                                    isEdgebootPortRecord
                                    && isManagedNetworkService
                                    && isRequiredIpQuantity
                                )
                            )
                            {
                                if (HelperClass.NotNull(item.price) && item.price.Value > 0)
                                {
                                    item.price = 0;
                                }

                                if (
                                    HelperClass.NotNull(item.price_wholesale)
                                    && item.price_wholesale.Value > 0
                                )
                                {
                                    item.price_wholesale = 0;
                                }

                                if (
                                    HelperClass.NotNull(item.price_Channel_Rate)
                                    && item.price_Channel_Rate.Value > 0
                                )
                                {
                                    item.price_Channel_Rate = 0;
                                }
                            }
                        }
                    }

                    #endregion
                    if (quoteType == QuoteType.OneIntake)
                    {
                        foreach (var pimResp in pimResponseData)
                        {
                            pimResp.productDetail3 = _diaRepository.DoMapVendorToGrtNewtork(
                                _diaRepository.DoMapVendor(pimResp.vendorName, productType)
                            );
                        }
                    }

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            _graniteDefaultRateAndCost,
                            HasPartnerResponse: quoteType != QuoteType.QuoteUpdate ? true : false
                        )
                    );

                    //Update status
                    status = "success";
                }
                else
                {
                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );

                    //Update status
                    status = "error";
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8b008bf4-414f-41dc-83ee-fdc87f2b1f17) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.spanCaptureException(span, ex);

                status = "error";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (7a3426b4-abec-4dae-9090-bbde91e7b8ca) Exception: {ex.Message}"
                );
                APM.spanCaptureException(span, ex);

                status = "error";
            }
            finally
            {
                //Update status
                if (!IsCallFromController)
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        String.IsNullOrEmpty(status) || status == "error"
                            ? QuoteDetailStatus.ErrorPIM.ToString()
                            : QuoteDetailStatus.CompletedPIM.ToString()
                    );

                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Return Search request resultset with addition records and Also return GraniteDefaultRateAndCost to overwrite PartnerResponse cost
        /// //Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
        /// Includes Acess Type T1 Condition
        /// </summary>
        /// <param name="_searchList"></param>
        /// <param name="graniteDefaultRateAndCost"></param>
        /// <returns></returns>
        public async Task<(
            List<PimSearch>,
            GraniteDefaultRateAndCost,
            List<(string ProviderName, string GraniteAccessType)>
        )> QueryForDIA_GetPIMSearchRecord_DIA(
            List<DIAPimDetails> _searchList,
            List<GraniteDefaultRateAndCost> graniteDefaultRateAndCost
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();
            GraniteDefaultRateAndCost selGraniteCost = new GraniteDefaultRateAndCost();
            List<(string ProviderName, string GraniteAccessType)> vendorsList =
                new List<(string ProviderName, string GraniteAccessType)>();

            var distinctVendors = _searchList
                .Select(x =>
                    (
                        ProviderName: CheckIfWalmartTenantAccess(x.ProviderName, x.GraniteVendor),
                        GraniteAccessType: (string)x.GraniteAccessType
                    )
                )
                .Distinct()
                .ToList();

            string CheckIfWalmartTenantAccess(string providerName, string graniteVendor)
            {
                if (
                    StringHelper.CompareString(
                        providerName,
                        "Walmart Tenant Access",
                        StringHelper.ComparisonType.Equals
                    )
                    || StringHelper.CompareString(
                        graniteVendor,
                        "Walmart Tenant Access",
                        StringHelper.ComparisonType.Equals
                    )
                )
                    return "Walmart Tenant Access";
                else
                    return providerName;
            }

            vendorsList.AddRange(distinctVendors);

            int countMrc = 0;
            foreach (var item in _searchList)
            {
                if (
                    StringHelper.CompareString(item.AmountType, "NRC", StringHelper.ComparisonType.Equals) 
                    && !StringHelper.CompareString(item.GraniteVendor, "Granite", StringHelper.ComparisonType.Equals)
                    && !StringHelper.CompareString(item.GraniteVendor, "Walmart ISP", StringHelper.ComparisonType.Equals)
                    && !StringHelper.CompareString(item.ProviderName, "Walmart ISP", StringHelper.ComparisonType.Equals)
                ) 
                {
                    // Default DIA NRC Installation
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = item.PartnerResponseLocationProductID.ToString(),
                            ProductFamily = "ACCESS",
                            ProductType = "SERVICE",
                            ProductGroup = "LAYER 3",
                            AccessType = item.GraniteAccessType,
                            ProductDesc = "DIA",
                            ProductDetail1 = "SERVICE ACTIVATION",
                            ProductCodeDesc = "ACTIVATION",
                            ContractTerm = string.Concat(
                                Convert.ToInt32(item.TermMonth) / 12,
                                " YR"
                            ),
                        }
                    );
                }
                else if (
                    StringHelper.CompareString(item.AmountType, "NRC", StringHelper.ComparisonType.Equals)
                    && StringHelper.CompareString(item.GraniteVendor, "Granite", StringHelper.ComparisonType.Equals)
                    && !StringHelper.CompareString(item.GraniteVendor, "Walmart ISP", StringHelper.ComparisonType.Equals)
                    && !StringHelper.CompareString(item.ProviderName, "Walmart ISP", StringHelper.ComparisonType.Equals)                    
                ) 
                {
                    // Granite Grid NRC Installation
                    listPimSearch.Add(
                        GetPIMSearchRecord_GridActivation(
                            item.PartnerResponseLocationProductID.ToString(),
                            _A3Term: string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                            _A3AccessType: item.GraniteAccessType.ToString(),
                            countPimCallId: ++countMrc,
                            productDesc: "DIA"
                        )
                    );
                }
                else if (
                    StringHelper.CompareString(
                        item.AmountType,
                        "MRC",
                        StringHelper.ComparisonType.Equals
                    )
                    && (
                        StringHelper.CompareString(
                            item.GraniteVendor,
                            "Granite",
                            StringHelper.ComparisonType.Equals
                        )
                        || StringHelper.CompareString(
                            item.GraniteVendor,
                            "Walmart",
                            StringHelper.ComparisonType.Contains
                        )
                        || StringHelper.CompareString(
                            item.ProviderName,
                            "Walmart",
                            StringHelper.ComparisonType.Contains
                        )
                    )
                )
                {
                    if (
                        StringHelper.CompareString(
                            item.GraniteVendor,
                            "Walmart",
                            StringHelper.ComparisonType.Contains
                        )
                        || StringHelper.CompareString(
                            item.ProviderName,
                            "Walmart",
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    {
                        // Walmart ISP || Access Flow
                        listPimSearch.Add(
                            GetPIMSearchRecord_WalmartMonthlyService(
                                item.PartnerResponseLocationProductID.ToString(),
                                string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                                ++countMrc,
                                item.ProviderName,
                                "DIA",
                                speed: Convert.ToDecimal(item.GraniteSpeed)
                            )
                        );
                        PimSearch ipSearch = null;
                        if (StringHelper.CompareString(item.IpType, "Static", StringHelper.ComparisonType.Equals))
                        {
                            ipSearch = GetPIMSearchRecord_GridIPBlock(
                                item.PartnerResponseLocationProductID.ToString(),
                                string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                                StringHelper.CompareString(
                                    item.GraniteVendor,
                                    "Walmart ISP",
                                    StringHelper.ComparisonType.Equals
                                )
                                    ? "N/A"
                                    : "GE TAIL",
                                "STATIC",
                                countPimCallId: ++countMrc
                            );
                            listPimSearch.Add(
                                ipSearch
                            );
                        }                        

                        if (
                            StringHelper.CompareString(
                                item.GraniteVendor,
                                "Walmart ISP",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        {
                            listPimSearch.Add(
                                new PimSearch
                                {
                                    CallerQueryId =
                                        $"{item.PartnerResponseLocationProductID}-{++countMrc}",
                                    ProductFamily = "Access",
                                    ProductType = "Equipment",
                                    ProductGroup = "Rental",
                                    AccessType = "N/A",
                                    ProductDesc = "UCPE",
                                    ProductDetail1 = "Device",
                                    ProductCode = "GFLEX-EPIK-4P-LTE",
                                }
                            );

                            if (ipSearch != null)
                            {
                                ipSearch.ProductAlias = "Walmart DIA";
                            }
                        }
                    }
                    else
                    {
                        // Granite Grid
                        //1.Circuit
                        listPimSearch.Add(
                            GetPIMSearchRecord_GridMonthlyService(
                                item.PartnerResponseLocationProductID.ToString(),
                                _A3Term: string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                                _A3AccessType: item.GraniteAccessType.ToString(),
                                _A3DownSpeedInKbps: Convert.ToDecimal(item.GraniteSpeed), // : is in Kbps
                                _A3UpSpeedInKbps: null,
                                countPimCallId: ++countMrc
                            )
                        );                      

                        //2.IP Block
                        if (StringHelper.CompareString(item.IpType, "Static", StringHelper.ComparisonType.Equals))
                        {
                            listPimSearch.Add(
                                GetPIMSearchRecord_GridIPBlock(
                                    item.PartnerResponseLocationProductID.ToString(),
                                    _A3Term: string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                                    _A3AccessType: item.GraniteAccessType,
                                    _IPType: "STATIC",
                                    countPimCallId: ++countMrc
                                )
                            );
                        }                            
                    }                    
                }
                else if (item.AmountType == "MRC")
                {
                    // Default DIA Flow
                    //1.Circuit
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countMrc)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "SERVICE",
                            ProductGroup = "LAYER 3",
                            AccessType = item.GraniteAccessType,
                            ProductDesc = "DIA",
                            ProductDetail1 = "MONTHLY SERVICE",
                            VendorName = "Granite",
                            ContractTerm = string.Concat(
                                Convert.ToInt32(item.TermMonth) / 12,
                                " YR"
                            ),
                            DownloadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), // : is in Kbps,
                            UploadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), // : is in Kbps
                        }
                    );

                    //2. DIA IP Block : Case where Granite Grid then use AcessType(FE Tail or GE Tail)
                    if (StringHelper.CompareString(item.IpType, "Static", StringHelper.ComparisonType.Equals) && item.A3IpQuantity >= 4)
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "FEATURE",
                                ProductGroup = "LAYER 3",
                                AccessType =
                                    item.GraniteVendor == "Granite" ? item.GraniteAccessType : null,
                                ProductDetail1 = "STATIC", // IP type = "STATIC" / dynamic
                                ProductDetail2 = "IP BLOCK",
                                ProductAlias = "N/A", //not WAN
                                VendorName = "Granite",
                                ContractTerm = string.Concat(
                                    Convert.ToInt32(item.TermMonth) / 12,
                                    " YR"
                                ),
                                IpQuantity = item.A3IpQuantity,
                            }
                        );

                        //Filter IP Block Cost
                        var IpQty = listPimSearch
                            .Where(s => s.IpQuantity > 0)
                            .FirstOrDefault<PimSearch>()
                            .IpQuantity;
                        selGraniteCost = graniteDefaultRateAndCost
                            .Where(r =>
                                r.IPBlock.Contains(string.Format(" - {0} IP Addresses", IpQty))
                            )
                            .FirstOrDefault();
                    }
                }

                //4. Router/Equipment
                if (item.AmountType == "MRC" && Convert.ToBoolean(item.RouterRequested))
                {
                    if (item.GraniteAccessType == "T1")
                    {
                        // #+1 If AccessType= T1, Add Default Router and Port
                        #region AccessType =T1
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "EQUIPMENT",
                                ProductGroup = "RENTAL",
                                ProductDesc = "ROUTER",
                                ProductDetail1 = "DEVICE",
                                ProductCode = item.RouterPartNumber, // "ISR4221/K9"
                            }
                        );

                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "EQUIPMENT",
                                ProductGroup = "RENTAL",
                                ProductDesc = "ROUTER",
                                ProductDetail1 = "PORT CARD",
                                ProductCode = "NIM-1MFT-T1/E1=",
                            }
                        );
                        #endregion
                    }
                    else
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "EQUIPMENT",
                                ProductGroup = "RENTAL",
                                ProductDesc = "UCPE",
                                ProductDetail1 = "DEVICE",
                                ProductCode = item.RouterPartNumber,
                            }
                        );
                    }
                }

                string productDesc = item.ProductDesc?.ToString();

                if (
                    item.AmountType == "MRC"
                    && item.ReadFlag == "t"
                    && item.ProductDesc != null
                    && item.ProductDesc.ToString()
                        .Contains(
                            "Managed Network Services",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                )
                {
                    string defaultProductDesc =
                        productDesc
                            .Replace("(false)", "")
                            .Split("||", StringSplitOptions.TrimEntries)
                            .FirstOrDefault() ?? "";

                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countMrc)
                            ),
                            ProductFamily = "Access",
                            AccessType = "ACCESS REMEDIATION",
                            ProductCodeDesc =
                                productDesc
                                    .ToString() // E.g. "productDesc": "Managed Network Services - Enhanced||b9MD20000008yMbmao"
                                    .Split(",", StringSplitOptions.TrimEntries)
                                    .Where(x => IsValidMNSService(x))
                                    .FirstOrDefault()
                                    ?.Split("||", StringSplitOptions.TrimEntries)
                                    .ToList()[0] ?? defaultProductDesc,
                            ContractTerm = string.Concat(
                                Convert.ToInt32(item.TermMonth) / 12,
                                " YR"
                            ),
                        }
                    );
                }
                else if (
                    !string.IsNullOrEmpty(item.ProductDesc)
                    && item.ProductDesc.ToString()
                        .Contains(
                            "Managed Network Services",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    && !string.IsNullOrEmpty(item.ProductServiceLevelTier)
                    && item.ProductServiceLevelTier.ToString()
                        .Equals("Yes", StringComparison.InvariantCultureIgnoreCase)
                    && item.ReadFlag == "t"
                )
                {
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}-MNS-Install",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countMrc)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "SERVICE",
                            AccessType = "FE TAIL",
                            ProductDesc = "DIA",
                            ProductCodeDesc = "ACTIVATION",
                            ProductDetail1 = "SERVICE ACTIVATION",
                            ContractTerm = "3 YR",
                        }
                    );
                }

                #region EdgeBoot Bundle : DIA ReadFlag = true. Add By Default - MNS Edgeboot
                string[] optionalServicesArray = !string.IsNullOrEmpty(item.ProductDesc)
                    ? (
                        (string[])
                            ((dynamic)item)
                                .ProductDesc.ToString()
                                .Split(",", StringSplitOptions.TrimEntries)
                    )
                    : System.Array.Empty<string>();
                if (
                    item.AmountType == "MRC"
                    && item.ReadFlag == "t"
                    && item.ProductDesc != null
                    && IsValidMNSService(item.ProductDesc)
                )
                {
                    //5. Main Service (Default)
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countMrc)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "Professional Service",
                            ProductGroup = "MANAGED SERVICE",
                            AccessType = "ACCESS REMEDIATION",
                            ProductDesc = "Managed PDU",
                            ProductDetail1 = "MANAGED SERVICES",
                            ProductCodeDesc = "EDGEBOOT",
                            ContractTerm = "3 YR",
                        }
                    );

                    //6. Equipment (Default)
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countMrc)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "EQUIPMENT",
                            ProductGroup = "RENTAL",
                            AccessType = "N/A",
                            ProductDesc = "Managed PDU",
                            ProductDetail1 = "DEVICE",
                            ProductCode = "EDGEBOOT",
                        }
                    );

                    //7. Port Service(Default) :  ProductDesc : Managed Network Services - Essentials||Qty||ID = Managed Network Services - Essentials||2||a126378yasd
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countMrc)
                            ),
                            ProductFamily = "Access",
                            ProductType = "Professional Service",
                            ProductGroup = "MANAGED SERVICE",
                            AccessType = "ACCESS REMEDIATION",
                            ProductDesc = "Managed PDU",
                            ProductDetail1 = "MANAGED SERVICES",
                            ProductCodeDesc = "EDGEBOOT PORT",
                            ContractTerm = "3 YR",
                        }
                    );

                    //8. Edgeboot Plus - ProductDesc => Managed Network Services - Essentials||Qty||ID = Managed Network Services - Essentials||5||a9MKQ0000008um62AA
                    if (AddEdgebootPlus(item.ProductDesc))
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "EQUIPMENT",
                                ProductGroup = "RENTAL",
                                AccessType = "N/A",
                                ProductDesc = "Managed PDU",
                                ProductDetail1 = "DEVICE",
                                ProductCodeDesc = "EDGEBOOT+",
                            }
                        );
                    }
                }
                #endregion
            }

            return (listPimSearch, selGraniteCost, vendorsList);
        }

        /// <summary>
        /// Asynchronously retrieves a list of PIM search records for GSE products.
        /// </summary>
        /// <param name="_searchList">An enumerable collection of dynamic objects containing search criteria.</param>
        /// <param name="productType">A string representing the product type.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a list of PimSearch objects.</returns>
        /// <remarks>
        /// This method processes the input search list and creates PimSearch objects based on the criteria provided.
        /// It supports both NRC (Non-Recurring Cost) and MRC (Monthly Recurring Cost) amount types.
        /// For each item in the search list, it creates PimSearch objects with relevant properties set, such as ProductFamily, ProductType, ProductGroup, AccessType, ProductDesc, ProductDetail1, VendorName, ContractTerm, DownloadSpeedInKbps, UploadSpeedInKbps, and ServiceLevelTier.
        /// </remarks>
        public async Task<List<PimSearch>> QueryForDIA_GetPIMSearchRecord_GSE(
            IEnumerable<dynamic> _searchList,
            string productType
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();
            GraniteDefaultRateAndCost selGraniteCost = new GraniteDefaultRateAndCost();
            await Task.Run(() =>
            {
                int countMrc = 0;
                foreach (var item in _searchList)
                {
                    string _term = string.Empty;

                    if (int.TryParse(item.TermMonth.ToString(), out int intTerm))
                    {
                        _term = $"{intTerm / 12} YR";
                    }
                    else if (!string.IsNullOrEmpty(item.TermMonth))
                    {
                        _term = "MTM";
                    }

                    if (item.AmountType == "NRC") //NRC Installation
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = item.PartnerResponseLocationProductID.ToString(),
                                ProductFamily = "ACCESS",
                                ProductType = "SERVICE",
                                ProductGroup = "GSE",
                                AccessType = item.GraniteAccessType,
                                ProductDesc = item.ProductDesc, //POINT-TO-POINT/MULTIPOINT-TO-MULTIPOINT ?
                                ProductDetail1 = "SERVICE ACTIVATION",
                                VendorName = "Granite",
                                ContractTerm = _term,
                            }
                        );
                    }
                    else if (item.AmountType == "MRC")
                    {
                        //1.Circuit
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "SERVICE",
                                ProductGroup = "GSE",
                                AccessType = item.GraniteAccessType,
                                ProductDesc = item.ProductDesc, //POINT-TO-POINT/MULTIPOINT-TO-MULTIPOINT" ?
                                ProductDetail1 = "MONTHLY SERVICE",
                                VendorName = "Granite",
                                ContractTerm = _term,
                                DownloadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), // : is in Kbps
                                UploadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), //: is in Kbps
                            }
                        );

                        //2. CLASS OF SERVICE : GSE
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "FEATURE",
                                ProductGroup = "GSE",
                                ProductDesc = item.ProductDesc, //POINT-TO-POINT/MULTIPOINT-TO-MULTIPOINT" ?
                                ProductDetail1 = "CLASS OF SERVICE",
                                VendorName = "Granite", //item.GraniteVendor,
                                ContractTerm = _term,
                                ServiceLevelTier =
                                    item.ProductServiceLevelTier //Silver/Bronze/Gold/Platinum
                                ,

                                //apply response filter with nearest up speed.
                                //AccessType = item.GraniteAccessType,
                                //DownloadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), // : is in Kbps
                                //UploadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), //: is in Kbps
                            }
                        );
                    }

                    if (item.AmountType == "MRC" && Convert.ToBoolean(item.RouterRequested))
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "EQUIPMENT",
                                ProductGroup = "RENTAL",
                                ProductDesc = "UCPE",
                                ProductDetail1 = "DEVICE",
                                ProductCode = item.RouterPartNumber,
                            }
                        );
                    }
                }
            });

            return listPimSearch;
        }

        /// <summary>
        /// Asynchronously retrieves a list of PIM search records for PIP products based on the provided search list and product type.
        /// </summary>
        /// <param name="_searchList">An enumerable collection of dynamic objects representing the search criteria.</param>
        /// <param name="productType">A string representing the product type to filter the search results.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a list of PimSearch objects representing the PIP search records.</returns>
        /// <remarks>
        /// This method iterates through the provided search list and creates PimSearch objects based on the search criteria.
        /// It filters the search results based on the product type and amount type (NRC or MRC).
        /// The method also calculates the contract term and sets various properties of the PimSearch objects accordingly.
        /// </remarks>
        public async Task<List<PimSearch>> QueryForDIA_GetPIMSearchRecord_PIP(
            IEnumerable<dynamic> _searchList,
            string productType
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();
            GraniteDefaultRateAndCost selGraniteCost = new GraniteDefaultRateAndCost();
            await Task.Run(() =>
            {
                int countMrc = 0;
                foreach (var item in _searchList)
                {
                    string _term = string.Empty;

                    if (int.TryParse(item.TermMonth.ToString(), out int intTerm))
                    {
                        _term = $"{intTerm / 12} YR";
                    }
                    else if (!string.IsNullOrEmpty(item.TermMonth))
                    {
                        _term = "MTM";
                    }

                    if (item.AmountType == "NRC") //NRC Installation
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = item.PartnerResponseLocationProductID.ToString(),
                                ProductFamily = "ACCESS",
                                ProductType = "SERVICE",
                                ProductGroup = "Layer 3",
                                ProductDesc = "PIP",
                                ProductDetail1 = "SERVICE ACTIVATION",
                                VendorName = "Granite",
                                ContractTerm = _term,
                                AccessType = item.GraniteAccessType, //E.G FE, 10GE
                            }
                        );
                    }
                    else if (item.AmountType == "MRC")
                    {
                        //1.Circuit
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "SERVICE",
                                ProductGroup = "Layer 3",
                                AccessType = item.GraniteAccessType,
                                ProductDesc = "PIP",
                                ProductDetail1 = "MONTHLY SERVICE",
                                VendorName = "Granite",
                                ContractTerm = _term,
                                DownloadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), //: is in Kbps
                                UploadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), //: is in Kbps
                            }
                        );

                        //2. CLASS OF SERVICE : PIP
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countMrc)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "FEATURE",
                                ProductGroup = "LAYER 3",
                                ProductDesc = "PIP",
                                ProductDetail1 = "CLASS OF SERVICE",
                                VendorName = "Granite",
                                ContractTerm = _term,
                                ServiceLevelTier =
                                    item.ProductServiceLevelTier //Silver/Bronze/Gold/Platinum
                                ,

                                // apply response filter with nearest up speed.
                                //AccessType = item.GraniteAccessType,
                                //DownloadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), // : is in Kbps
                                //UploadSpeedInKbps = Convert.ToDecimal(item.GraniteSpeed), //: is in Kbps
                            }
                        );
                    }
                }
            });

            return listPimSearch;
        }

        /// <summary>
        /// Generates a list of SqlDataRecord objects containing PIM product details and pricing information.
        /// </summary>
        /// <param name="quoteBusinessUnit">The business unit for the quote (e.g. "wholesale", "channels").</param>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="pimProducts">A list of PimProduct objects containing product information.</param>
        /// <param name="graniteDefaultRateAndCost">A GraniteDefaultRateAndCost object containing default rate and cost information.</param>
        /// <param name="HasPartnerResponse"> Tells information that depend on Serviceability APIs like MasterStream and NI, BS APIs. True for products like DIA, BB, VOC, Grid. Used to store PartnerResonseLocationProductID in PIMResponse table </param>
        /// <returns>A list of SqlDataRecord objects containing PIM product details and pricing information.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered while processing the PIM products.</exception>
        /// <exception cref="Exception">Thrown when an unspecified error occurs while processing the PIM products.</exception>
        private List<SqlDataRecord> GetPIMDetailResponseParameter(
            string quoteBusinessUnit,
            int quoteRequestLocationProductId,
            List<PimProduct> pimProducts,
            GraniteDefaultRateAndCost graniteDefaultRateAndCost,
            bool HasPartnerResponse = false
        )
        {
            var dataTable = new List<SqlDataRecord>();

            try
            {
                SqlMetaData[] metaData =
                {
                    new SqlMetaData("HasError", SqlDbType.Bit),
                    new SqlMetaData("RowError", SqlDbType.VarChar, 50),
                    new SqlMetaData("PartnerResponseLocationProductID", SqlDbType.Int),
                    new SqlMetaData("QuoteLocationProductID", SqlDbType.Int),
                    new SqlMetaData("Currency", SqlDbType.VarChar, 25),
                    new SqlMetaData("Price", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("PimProductPricingID", SqlDbType.Int),
                    new SqlMetaData("ProductFamily", SqlDbType.VarChar, 256),
                    new SqlMetaData("ProductType", SqlDbType.VarChar, 256),
                    new SqlMetaData("AccessType", SqlDbType.VarChar, 256),
                    new SqlMetaData("ProductGroup", SqlDbType.VarChar, 256),
                    new SqlMetaData("ProductDesc", SqlDbType.VarChar, 256),
                    new SqlMetaData("ProductDetail1", SqlDbType.VarChar, 256),
                    new SqlMetaData("ProductDetail2", SqlDbType.VarChar, 256),
                    new SqlMetaData("ProductDetail3", SqlDbType.VarChar, 256),
                    new SqlMetaData("VendorName", SqlDbType.VarChar, 50),
                    new SqlMetaData("StateCode", SqlDbType.VarChar, 3),
                    new SqlMetaData("ProductCode", SqlDbType.VarChar, 50),
                    new SqlMetaData("ProductCodeDesc", SqlDbType.VarChar, 150),
                    new SqlMetaData("ProductAlias", SqlDbType.VarChar, 150),
                    new SqlMetaData("Country", SqlDbType.VarChar, 10),
                    new SqlMetaData("IpQuantity", SqlDbType.Int),
                    new SqlMetaData("DownloadSpeedInKbps", SqlDbType.Decimal, 20, 2),
                    new SqlMetaData("UploadSpeedInKbps", SqlDbType.Decimal, 20, 2),
                    new SqlMetaData("ContractTerm", SqlDbType.VarChar, 50),
                    new SqlMetaData("ServiceLevelTier", SqlDbType.VarChar, 50),
                    new SqlMetaData("CostLevelTier", SqlDbType.VarChar, 100),
                    new SqlMetaData("VolumeTier", SqlDbType.VarChar, 50),
                    new SqlMetaData("Market", SqlDbType.VarChar, 50),
                    new SqlMetaData("DataPlan", SqlDbType.VarChar, 50),
                    new SqlMetaData("RateGroup", SqlDbType.VarChar, 50),
                    new SqlMetaData("UsageGroup", SqlDbType.VarChar, 50),
                    new SqlMetaData("Fixed", SqlDbType.VarChar, 50),
                    new SqlMetaData("Frequency", SqlDbType.VarChar, 50),
                    new SqlMetaData("MappedPrice", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("MappedCost", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("DisplayDownloadSpeed", SqlDbType.VarChar, 50),
                    new SqlMetaData("DisplayUploadSpeed", SqlDbType.VarChar, 50),
                    new SqlMetaData("ExternalQuoteLocationProductID", SqlDbType.VarChar, 100),
                    new SqlMetaData("multiSimCompatible", SqlDbType.VarChar, 1),
                    new SqlMetaData("compatibleServiceProviderName", SqlDbType.VarChar, 500),
                    new SqlMetaData("secondarySimIndicator", SqlDbType.Bit),
                    new SqlMetaData("CostCode", SqlDbType.VarChar, 50),
                    new SqlMetaData("BBIsAdditionalSpeed", SqlDbType.Bit),
                    new SqlMetaData("MCU_Utilities_ID", SqlDbType.Int),
                };

                foreach (PimProduct pp in pimProducts)
                {
                    SqlDataRecord record = new SqlDataRecord(metaData);

                    if (
                        quoteBusinessUnit.Equals(
                            "wholesale",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        && ((pp.whsl_utilities_id ?? 0) == 0)
                        && ((pp.price_wholesale ?? 0) == 0)
                        && pp.hasErrors == false
                    )
                    {
                        record.SetValue(record.GetOrdinal("HasError"), true);
                        record.SetValue(
                            record.GetOrdinal("RowError"),
                            QuoteDetailStatus.NoBusinessUnitFound.ToString()
                        );
                    }
                    else
                    {
                        record.SetValue(record.GetOrdinal("HasError"), pp.hasErrors);
                        record.SetValue(
                            record.GetOrdinal("RowError"),
                            pp.errors.Length > 0 ? pp.errors[0].ToString() : ""
                        );
                    }

                    record.SetValue(
                        record.GetOrdinal("PartnerResponseLocationProductID"),
                        HasPartnerResponse ? Convert.ToInt32(pp.callerQueryId.Split('-')[0]) : null
                    );
                    record.SetValue(
                        record.GetOrdinal("QuoteLocationProductID"),
                        quoteRequestLocationProductId
                    );

                    record.SetValue(record.GetOrdinal("Currency"), pp.currency);

                    //Note: Currently Wholesale rate for BB only, Channels rate for Pots only and price- i.e std_rate is for All
                    decimal price = 0;
                    if (!pp.hasErrors)
                    {
                        if (
                            StringHelper.CompareString(
                                quoteBusinessUnit,
                                "Wholesale",
                                StringHelper.ComparisonType.Equals
                            )
                            && pp.price_wholesale != null
                        )
                        {
                            price = Convert.ToDecimal(pp.price_wholesale);
                        }
                        else if (
                            StringHelper.CompareString(
                                quoteBusinessUnit,
                                "Channels",
                                StringHelper.ComparisonType.Equals
                            )
                            && StringHelper.CompareString(
                                pp.productGroup,
                                "POTS",
                                StringHelper.ComparisonType.Equals
                            )
                            && pp.price_Channel_Rate != null
                        )
                        {
                            price = Convert.ToDecimal(pp.price_Channel_Rate);
                        }
                        else
                        {
                            price = Convert.ToDecimal(pp.price);
                        }
                    }

                    record.SetValue(record.GetOrdinal("Price"), price);

                    record.SetValue(record.GetOrdinal("PimProductPricingID"), pp.pricingId);
                    record.SetValue(
                        record.GetOrdinal("ProductFamily"),
                        string.IsNullOrEmpty(pp.productFamily) ? null : pp.productFamily
                    );
                    record.SetValue(
                        record.GetOrdinal("ProductType"),
                        string.IsNullOrEmpty(pp.productType) ? null : pp.productType
                    );
                    record.SetValue(
                        record.GetOrdinal("AccessType"),
                        string.IsNullOrEmpty(pp.accessType) ? null : pp.accessType
                    );
                    record.SetValue(
                        record.GetOrdinal("ProductGroup"),
                        string.IsNullOrEmpty(pp.productGroup) ? null : pp.productGroup
                    );
                    record.SetValue(
                        record.GetOrdinal("ProductDesc"),
                        string.IsNullOrEmpty(pp.productDesc) ? null : pp.productDesc
                    );
                    record.SetValue(
                        record.GetOrdinal("ProductDetail1"),
                        string.IsNullOrEmpty(pp.productDetail1) ? null
                            : pp.productDetail1.Equals("N/A") ? null
                            : pp.productDetail1
                    );
                    record.SetValue(
                        record.GetOrdinal("ProductDetail2"),
                        string.IsNullOrEmpty(pp.productDetail2) ? null
                            : pp.productDetail2.Equals("N/A") ? null
                            : pp.productDetail2
                    );
                    record.SetValue(
                        record.GetOrdinal("ProductDetail3"),
                        string.IsNullOrEmpty(pp.productDetail3) ? null
                            : pp.productDetail3.Equals("N/A") ? null
                            : pp.productDetail3
                    );
                    record.SetValue(
                        record.GetOrdinal("VendorName"),
                        string.IsNullOrEmpty(pp.vendorName) ? null : pp.vendorName
                    );
                    record.SetValue(
                        record.GetOrdinal("StateCode"),
                        string.IsNullOrEmpty(pp.stateCode) ? null
                            : pp.stateCode.Equals("N/A") ? null
                            : pp.stateCode
                    );
                    record.SetValue(
                        record.GetOrdinal("ProductCode"),
                        string.IsNullOrEmpty(pp.productCode) ? null : pp.productCode
                    );
                    record.SetValue(
                        record.GetOrdinal("ProductCodeDesc"),
                        string.IsNullOrEmpty(pp.productCodeDesc) ? null : pp.productCodeDesc
                    );
                    record.SetValue(
                        record.GetOrdinal("ProductAlias"),
                        string.IsNullOrEmpty(pp.productAlias) ? null : pp.productAlias
                    );
                    record.SetValue(
                        record.GetOrdinal("Country"),
                        string.IsNullOrEmpty(pp.country) ? null : pp.country
                    );
                    record.SetValue(
                        record.GetOrdinal("IpQuantity"),
                        pp.ipQuantity == null ? null : Convert.ToInt32(pp.ipQuantity)
                    );

                    record.SetValue(
                        record.GetOrdinal("DownloadSpeedInKbps"),
                        Convert.ToDecimal(pp.downloadSpeedInKbps)
                    );
                    record.SetValue(
                        record.GetOrdinal("UploadSpeedInKbps"),
                        Convert.ToDecimal(pp.uploadSpeedInKbps)
                    );
                    record.SetValue(record.GetOrdinal("DisplayDownloadSpeed"), pp.downloadSpeed);
                    record.SetValue(record.GetOrdinal("DisplayUploadSpeed"), pp.uploadSpeed);

                    record.SetValue(
                        record.GetOrdinal("ContractTerm"),
                        string.IsNullOrEmpty(pp.contractTerm) ? null : pp.contractTerm
                    );
                    record.SetValue(
                        record.GetOrdinal("ServiceLevelTier"),
                        string.IsNullOrEmpty(pp.serviceLevelTier) ? null : pp.serviceLevelTier
                    );
                    record.SetValue(
                        record.GetOrdinal("CostLevelTier"),
                        string.IsNullOrEmpty(pp.costLevelTier) ? null : pp.costLevelTier
                    );
                    record.SetValue(
                        record.GetOrdinal("VolumeTier"),
                        string.IsNullOrEmpty(pp.volumeTier) ? null : pp.volumeTier
                    );
                    record.SetValue(
                        record.GetOrdinal("Market"),
                        string.IsNullOrEmpty(pp.market) ? null : pp.market
                    );
                    record.SetValue(
                        record.GetOrdinal("DataPlan"),
                        string.IsNullOrEmpty(pp.dataPlan) ? null : pp.dataPlan
                    );
                    record.SetValue(
                        record.GetOrdinal("RateGroup"),
                        string.IsNullOrEmpty(pp.rateGroup) ? null : pp.rateGroup
                    );
                    record.SetValue(
                        record.GetOrdinal("UsageGroup"),
                        string.IsNullOrEmpty(pp.usageGroup) ? null : pp.usageGroup
                    );
                    record.SetValue(
                        record.GetOrdinal("Fixed"),
                        string.IsNullOrEmpty(pp.Fixed) ? null : pp.Fixed
                    );
                    record.SetValue(
                        record.GetOrdinal("Frequency"),
                        string.IsNullOrEmpty(pp.frequency) ? null : pp.frequency
                    );

                    if (
                        !string.IsNullOrEmpty(pp.productDetail2)
                        && !pp.productDetail2.Equals("N/A")
                        && pp.productDetail2.ToString().Equals("IP BLOCK")
                        && graniteDefaultRateAndCost != null
                    ) //: For DIA
                    {
                        record.SetValue(
                            record.GetOrdinal("MappedPrice"),
                            Convert.ToDecimal(graniteDefaultRateAndCost.Rate)
                        );
                        record.SetValue(
                            record.GetOrdinal("MappedCost"),
                            Convert.ToDecimal(graniteDefaultRateAndCost.Cost)
                        );
                    }

                    record.SetValue(
                        record.GetOrdinal("ExternalQuoteLocationProductID"),
                        string.IsNullOrEmpty(pp.externalQuoteLocationProductID)
                            ? null
                            : pp.externalQuoteLocationProductID
                    );

                    record.SetValue(record.GetOrdinal("multiSimCompatible"), pp.multiSimCompatible);
                    record.SetValue(
                        record.GetOrdinal("compatibleServiceProviderName"),
                        pp.compatibleServiceProviderName
                    );
                    record.SetValue(
                        record.GetOrdinal("secondarySimIndicator"),
                        pp.secondarySimiIndicator
                    );

                    record.SetValue(
                        record.GetOrdinal("CostCode"),
                        string.IsNullOrEmpty(pp.CostCode) ? null : pp.CostCode
                    );

                    record.SetValue(
                        record.GetOrdinal("BBIsAdditionalSpeed"),
                        pp.BBIsAdditionalSpeed
                    );

                    record.SetValue(
                        record.GetOrdinal("mcu_utilities_id"),
                        (
                            quoteBusinessUnit.Equals(
                                "wholesale",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                                ? pp.whsl_utilities_id
                            : pp.std_utilities_id == null ? null
                            : pp.std_utilities_id
                        )
                    );

                    dataTable.Add(record);
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (d43b2d23-19b5-482c-b9de-e01cf5e67a56) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (807e8d7d-a025-4517-982f-dc7742fcd793) Exception: {ex.Message}"
                );
            }

            return dataTable;
        }

        #endregion

        #region BroadBand

        /// <summary>
        /// Queries the PIM API for broadband information based on the provided IBBRequest and quoteRequestLocationProductId.
        /// </summary>
        /// <param name="quoteBusinessUnit">The business unit IE: Standard and Wholesale</param>
        /// <param name="quoteCurrencyType">The currency of the request, USD or CAD</param>
        /// <param name="quoteRequestLocationProductId">An integer representing the QuoteRequestLocationProductId for the broadband query.</param>
        /// <param name="marketType">An optional IEnumerable of MarketTypeDtos representing the market types to be considered in the query. Default is null.</param>
        /// <param name="quoteType">ENUM to specify the type of quote, defaults to A3</param>
        /// <param name="companyId">Company string for External Partners</param>
        /// <param name="bBPimDetailsByVendor">For specific vendor requests to PIM</param>
        /// <returns>A Task that represents the asynchronous operation, containing a PimResponse object with the results of the PIM API query.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the query information.
        /// 2. Updates the quote detail status to ProductandPricingPending.
        /// 3. Retrieves the Connected2FiberResponse list for the given quoteRequestLocationProductId.
        /// 4. Processes the Connected2FiberResponse list, querying the PIM API for each item and updating the quote detail status accordingly.
        /// 5. Returns the final PimResponse object.
        /// </remarks>
        public async Task<PimResponse> QueryForBB(
            string quoteBusinessUnit,
            string quoteCurrencyType,
            int quoteRequestLocationProductId,
            IEnumerable<MarketTypeDtos> marketType = null,
            QuoteType quoteType = QuoteType.A3,
            string companyId = "",
            BBPimDetails bBPimDetailsByVendor = null
        )
        {
            _logger.LogInformation(
                "QueryPIMApiBB for BroabBand QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );

            ISpan span = APM.getSpan("BB-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );
                List<Connected2FiberResponseDto> _connectFiberResponseList =
                    new List<Connected2FiberResponseDto>();

                if (quoteType == QuoteType.A3 || quoteType == QuoteType.Epik)
                {
                    _connectFiberResponseList = await _broadbandRepository.GetPIMDetails(
                        quoteRequestLocationProductId
                    );
                }
                else if (quoteType == QuoteType.OneIntake && bBPimDetailsByVendor != null)
                {
                    _connectFiberResponseList =
                        await _broadbandRepository.GetBroadbandPIMQuoteDetailsByVendor(
                            quoteRequestLocationProductId,
                            bBPimDetailsByVendor.vendor,
                            bBPimDetailsByVendor.download,
                            bBPimDetailsByVendor.upload
                        );

                    if (
                        _connectFiberResponseList.Any(x =>
                            StringHelper.CompareString(
                                x.GraniteVendor,
                                "/",
                                StringHelper.ComparisonType.Contains
                            )
                        )
                    )
                    {
                        foreach (
                            var item in _connectFiberResponseList.Where(x =>
                                StringHelper.CompareString(
                                    x.GraniteVendor,
                                    "/",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                        )
                        {
                            var vendorSplit = item.GraniteVendor.Split(
                                "/",
                                StringSplitOptions.TrimEntries
                            );

                            if (vendorSplit.Length > 1)
                            {
                                var foundVendor = vendorSplit
                                    .Where(z =>
                                        StringHelper.CompareString(
                                            z,
                                            bBPimDetailsByVendor.vendor,
                                            StringHelper.ComparisonType.Contains
                                        )
                                    )
                                    .FirstOrDefault();

                                if (foundVendor != null)
                                {
                                    item.GraniteVendor = foundVendor;
                                }
                            }
                        }
                    }
                }

                if (
                    quoteType == QuoteType.Epik
                    && _connectFiberResponseList.Any(x =>
                        x.GraniteVendor.Contains("Cox", StringComparison.InvariantCultureIgnoreCase)
                        || x.GraniteVendor.Contains(
                            "Comcast",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || x.GraniteVendor.Contains(
                            "Spectrum",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                )
                {
                    _connectFiberResponseList.RemoveAll(x =>
                        !x.GraniteVendor.Contains(
                            "Cox",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || !x.GraniteVendor.Contains(
                            "Comcast",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || !x.GraniteVendor.Contains(
                            "Spectrum",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    );
                }

                bool isOnlyGraniteRuralBB =
                    _connectFiberResponseList != null
                    && _connectFiberResponseList.Count > 0
                    && _connectFiberResponseList.All(x =>
                        StringHelper.CompareString(
                            x.GraniteVendor,
                            "Granite Rural Broadband",
                            StringHelper.ComparisonType.Equals
                        )
                    );

                #region Granite Unmatched Flow
                if (
                    quoteType != QuoteType.Epik
                    && quoteType != QuoteType.OneIntake
                    && (
                        isOnlyGraniteRuralBB
                        || _connectFiberResponseList == null
                        || _connectFiberResponseList?.Count == 0
                    )
                )
                {
                    List<PimSearch> graniteUnmatchedSearch = new List<PimSearch>();

                    var graniteUnmatchedRouterSearch = GraniteUnmatchedAddRouter(
                        "3 YR",
                        quoteRequestLocationProductId,
                        1
                    );
                    var cradlePointDevice = GraniteUnmatchedAddDevice(
                        "3 YR",
                        quoteRequestLocationProductId,
                        2,
                        "BE03-1850-5GC-GN",
                        true
                    );
                    var inHandDevice = GraniteUnmatchedAddDevice(
                        "3 YR",
                        quoteRequestLocationProductId,
                        3,
                        "ER805-NRQ3-WLAN",
                        true
                    );

                    if (graniteUnmatchedRouterSearch != null)
                    {
                        graniteUnmatchedSearch.Add(graniteUnmatchedRouterSearch);
                    }

                    if (cradlePointDevice != null)
                    {
                        graniteUnmatchedSearch.Add(cradlePointDevice);
                    }

                    if (inHandDevice != null)
                    {
                        graniteUnmatchedSearch.Add(inHandDevice);
                    }

                    List<int> _quoteLocationProductIDs = graniteUnmatchedSearch
                        .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _quoteLocationProductIDs,
                        Convert.ToInt32(InternalSourceType.PIM)
                    );
                    _logger.LogInformation(
                        "Pim Request JSON of Granite Unmatched for BB Quote Location Product ID {0}",
                        quoteRequestLocationProductId.ToString()
                    );
                    _pimResponse = await ConnectPIMApi(graniteUnmatchedSearch);

                    if (_pimResponse != null && _pimResponse.status == "success")
                    {
                        List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                        pimResponseData.RemoveAll(x =>
                            StringHelper.CompareString(
                                x.productCodeDesc,
                                "Granite Unmatched Router",
                                StringHelper.ComparisonType.Equals
                            )
                            && !StringHelper.CompareString(
                                x.compatibleServiceProviderName,
                                "VERIZON WIRELESS",
                                StringHelper.ComparisonType.Equals
                            )
                        );

                        if (pimResponseData.Count > 0)
                        {
                            int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                                RequestDbId,
                                GetPIMDetailResponseParameter(
                                    quoteBusinessUnit: quoteBusinessUnit,
                                    quoteRequestLocationProductId,
                                    pimResponseData,
                                    null,
                                    HasPartnerResponse: true
                                )
                            );

                            if (ResponseDbId != 0 && ResponseDbId != -1)
                            {
                                await _quoteRepository.UpdateQuoteDetailStatus(
                                    quoteRequestLocationProductId,
                                    QuoteDetailStatus.CompletedPIM.ToString()
                                );
                                _pimResponse.data = pimResponseData.ToArray();
                            }
                            else
                            {
                                await _quoteRepository.UpdateQuoteDetailStatus(
                                    quoteRequestLocationProductId,
                                    QuoteDetailStatus.UnhandledException.ToString()
                                );
                            }
                        }
                        else
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.NoPIMProductFound.ToString()
                            );
                        }
                    }
                    else
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorPIM.ToString()
                        );
                    }
                }
                #endregion

                #region Broadband flow
                if (_connectFiberResponseList != null && _connectFiberResponseList.Count > 0)
                {
                    int i = 0;
                    bool IsNotPIMProcessed = false;

                    _connectFiberResponseList = _connectFiberResponseList
                        .DistinctBy(r =>
                            (
                                r.GraniteVendor.ToUpper(),
                                r.GraniteAccessType.ToUpper(),
                                r.GraniteProductGroup.ToUpper(),
                                r.GraniteProductAlias.ToUpper()
                            )
                        )
                        .ToList();                    

                        foreach (Connected2FiberResponseDto dto in _connectFiberResponseList)
                    {
                        ++i;
                        _pimResponse = null;
                        if (dto.GraniteVendor.ToUpper() == "ATT")
                        {
                            List<PimSearch> _listPimSearchRecord =
                                await QueryForBB_GetPIMSearchRecord_BB_ATT(dto);

                            _pimResponse = await QueryForBB_ProcessResponse_BB_ATT(
                                quoteBusinessUnit: quoteBusinessUnit,
                                quoteCurrencyType: quoteCurrencyType,
                                quoteRequestLocationProductId,
                                dto,
                                _listPimSearchRecord,
                                quoteType
                            );
                        }
                        else
                        {
                            List<PimSearch> _listPimSearchRecord =
                                await QueryForBB_GetPIMSearchRecord_BB(dto, marketType, quoteType);

                            _pimResponse = await QueryForBB_ProcessResponse_BB(
                                quoteBusinessUnit: quoteBusinessUnit,
                                quoteCurrencyType: quoteCurrencyType,
                                quoteRequestLocationProductId,
                                dto,
                                _listPimSearchRecord,
                                quoteType
                            );
                        }

                        if (_pimResponse == null)
                        {
                            IsNotPIMProcessed = true;
                            break;
                        }
                    }

                    //Update single status of Broaband from ATT or BB itself
                    if (IsNotPIMProcessed)
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorPIM.ToString()
                        );
                        _pimResponse = null;
                    }
                    else
                    {
                        //Update status : QuoteDetailStatus.CompletedPIM commented for CMS : CMS Call to made
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.CompletedPIM.ToString()
                        );
                        if (quoteType != QuoteType.Epik && Shared.IsA3OrDev(companyId))
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.ProductandPricingPending.ToString()
                            );
                        }
                    }
                }
                #endregion Broadbandflow
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);

                throw;
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Queries for PIM search records for broadband products based on the Connected2FiberResponseDto item and optional market types.
        /// </summary>
        /// <param name="item">A Connected2FiberResponseDto object containing information about the broadband product.</param>
        /// <param name="marketTypes">An optional IEnumerable of MarketTypeDtos objects containing market type information for specific carriers.</param>
        /// <param name="quoteType">The Quote Type ENUM for how to interact with PIM</param>
        /// <returns>A Task that represents the asynchronous operation, containing a List of PimSearch objects with the queried PIM search records.</returns>
        /// <remarks>
        /// This function processes the given Connected2FiberResponseDto item and generates a list of PimSearch objects based on the item's properties.
        /// It handles different scenarios such as Granite Grid, carrier-specific market types, and various product details (e.g., IP block, installation, modem).
        /// </remarks>
        public async Task<List<PimSearch>> QueryForBB_GetPIMSearchRecord_BB(
            Connected2FiberResponseDto item,
            IEnumerable<MarketTypeDtos> marketTypes = null,
            QuoteType quoteType = QuoteType.A3
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            //List Carrier related with MarketType
            List<string> CarrierByMarket = new List<string>()
            {
                "Atlantic Broadband",
                "Windstream",
                "RCN",
                "WAVE",
                "WOW",
                "GREAT PLAINS COMMUNICATIONS",
            };
            MarketTypeDtos marketType = null;

            await Task.Run(() =>
            {
                int countPimCall = 0;

                var _term = item.Term.ToLower().Contains("mtm")
                    ? item.Term.ToUpper()
                    : string.Concat(item.Term.Trim(), " YR");
                string[] optionalServicesArray = !string.IsNullOrEmpty(item.ProductDesc)
                    ? item.ProductDesc.ToString().Split(",", StringSplitOptions.TrimEntries)
                    : System.Array.Empty<string>();

                string[] grtVendors = item.GraniteVendor.Split('/'); // Implemented for carrier like Alice- that has Granite Mapping vendors as Altice - Suddenlink/ Altice - Cablevision

                //iterate by Vendor
                foreach (var itemGrtVendor in grtVendors)
                {
                    #region If Granite Grid : Do as Acces Type = FE TAIL
                    if (
                        itemGrtVendor.Equals("Granite")
                        && (
                            item.GraniteAccessType.ToUpper() == "FE"
                            || item.GraniteAccessType.ToUpper() == "FE Tail".ToUpper()
                            || item.GraniteAccessType.ToUpper() == "GE Tail".ToUpper()
                        )
                    )
                    {
                        // User # 127292 - If GridLevelTier is having value, treat this as Broadband Grid.
                        bool isBroadbandGrid =
                            !string.IsNullOrEmpty(item.GridLevelTier)
                            && (
                                StringHelper.CompareString(
                                    item.GridLevelTier,
                                    "Tier 1",
                                    StringHelper.ComparisonType.Equals
                                )
                                || StringHelper.CompareString(
                                    item.GridLevelTier,
                                    "Tier 2",
                                    StringHelper.ComparisonType.Equals
                                )
                            );
                        bool isWalmartISP = StringHelper.CompareString(
                            item.ProviderName,
                            "Walmart ISP",
                            StringHelper.ComparisonType.Equals
                        );

                        //1. Installation
                        if (!isWalmartISP)
                        {
                            listPimSearch.Add(
                                GetPIMSearchRecord_GridActivation(
                                    item.PartnerResponseLocationProductID.ToString(),
                                    _A3Term: _term,
                                    _A3AccessType: "GE TAIL",
                                    countPimCallId: ++countPimCall,
                                    productDesc: "DIA"
                                )
                            );
                        }

                        //2. MRC : Do as Acces Type = FE TAIL And Speed divide by 10 , when less then 5M; It is taken as first Preferred Product
                        decimal BBGridSpeedInKbps = Convert.ToDecimal(10 * 1024); //:Speed = 10M / 10M to Kbps
                        try
                        {
                            var result = (int)(item.DownloadCircuitSpeedinMbps * 1024);

                            if (result <= 5 * 1024) // 5 Mbps in Kbps
                                BBGridSpeedInKbps = 5 * 1024;
                            else
                                BBGridSpeedInKbps = result;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(
                                $"{LoggingUtils.GetCallerName()} (a99a7bfd-ef51-4ea7-a00d-0a58b15917dc) Exception: {ex.Message}"
                            );
                        }

                        if (
                            StringHelper.CompareString(
                                item.ProviderName,
                                "Walmart",
                                StringHelper.ComparisonType.Contains
                            )
                        )
                        {
                            listPimSearch.Add(
                                GetPIMSearchRecord_WalmartMonthlyService(
                                    item.PartnerResponseLocationProductID.ToString(),
                                    _term,
                                    ++countPimCall,
                                    item.ProviderName,
                                    productType: "BB"
                                )
                            );
                        }
                        else
                        {
                            listPimSearch.Add(
                                GetPIMSearchRecord_GridMonthlyService(
                                    item.PartnerResponseLocationProductID.ToString(),
                                    _A3Term: _term,
                                    _A3AccessType: "GE Tail",
                                    _A3DownSpeedInKbps: BBGridSpeedInKbps, // Convert.ToDecimal(10 * 1024),// :Speed = 10M/10M to  Kbps
                                    _A3UpSpeedInKbps: null,
                                    countPimCallId: ++countPimCall,
                                    productAlias: StringHelper.CompareString(
                                        item.GraniteProductAlias,
                                        "Expansion",
                                        StringHelper.ComparisonType.Contains
                                    )
                                        ? item.GraniteProductAlias
                                        : "",
                                    gridLevelTier: isBroadbandGrid ? item.GridLevelTier : null,
                                    isBBGrid: isBroadbandGrid,
                                    isBroadbandQuote: true
                                )
                            );
                        }
                        PimSearch ipSearch = null;
                        //3.IP Block
                        if (StringHelper.CompareString(item.IpType, "STATIC", StringHelper.ComparisonType.Equals) && item.A3IpQuantity >= 1)
                        {
                            ipSearch = GetPIMSearchRecord_GridIPBlock(
                                item.PartnerResponseLocationProductID.ToString(),
                                _A3Term: _term,
                                _A3AccessType: isWalmartISP ? "N/A" : "GE TAIL",
                                _IPType: item.IpType,
                                countPimCallId: ++countPimCall
                            );

                            listPimSearch.Add(
                                ipSearch
                            );
                        }

                        if (isWalmartISP)
                        {
                            if (ipSearch != null)
                            {
                                ipSearch.ProductAlias = "Walmart DIA";
                            }                            

                            listPimSearch.Add(
                                new PimSearch
                                {
                                    CallerQueryId =
                                        $"{item.PartnerResponseLocationProductID}-{++countPimCall}",
                                    ProductFamily = "Access",
                                    ProductType = "Equipment",
                                    ProductGroup = "Rental",
                                    AccessType = "N/A",
                                    ProductDesc = "UCPE",
                                    ProductDetail1 = "Device",
                                    ProductCode = "GFLEX-EPIK-4P-LTE",
                                }
                            );
                        }

                        continue; //That's it for Granite Grid
                    }
                    #endregion

                    //Check MarketType
                    if (CarrierByMarket.Contains(itemGrtVendor))
                    {
                        marketType = marketTypes
                            .Where(c => c.Carrier.ToUpper() == itemGrtVendor.ToUpper())
                            .FirstOrDefault();
                    }

                    //1.Circuit : Filter by Speed for response
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "BROADBAND", //item.ProductFamily.ToUpper(),
                            ProductType = "SERVICE",
                            ProductGroup = item.GraniteProductGroup,
                            AccessType = item.GraniteAccessType, //cable
                            ProductDesc = "INTERNET ACCESS",
                            ProductDetail1 = !string.IsNullOrEmpty(item.IpType)
                                ? item.IpType
                                : "Dynamic", //static or dynamic
                            ProductDetail2 = "MONTHLY SERVICE",
                            ProductAlias = itemGrtVendor.Equals("BRIGHTSPEED") && item.GraniteProductAlias == "BBF 2G" ? "BBBF" : null,
                            StateCode = itemGrtVendor.Equals("GRANITE RURAL BROADBAND")
                                ? null
                                : item.State, // No State available for GRT Rural
                            VendorName = itemGrtVendor, // item.GraniteVendor,
                            ContractTerm = _term,
                            //added market for Windstream pricing Tiers
                            Market =
                                marketType == null || !CarrierByMarket.Contains(itemGrtVendor)
                                    ? item.Market
                                    : marketType.MarketType,
                            CostLevelTier =
                                itemGrtVendor.StartsWith("Spectrum")
                                && quoteType != QuoteType.OneIntake
                                    ? "NEW VOL"
                                    : null,
                            Country = item.Country,
                        }
                    );

                    //2. BB IP Block
                    if (StringHelper.CompareString(item.IpType, "STATIC", StringHelper.ComparisonType.Equals) && item.A3IpQuantity >= 1)
                    {
                        if (itemGrtVendor.Equals("GRANITE RURAL BROADBAND"))
                        {
                            listPimSearch.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}",
                                        item.PartnerResponseLocationProductID.ToString(),
                                        (++countPimCall)
                                    ),
                                    ProductFamily = "BROADBAND", //item.ProductFamily,
                                    ProductType = "FEATURE",
                                    ProductGroup = item.GraniteProductGroup,
                                    AccessType = item.GraniteAccessType,
                                    ProductDesc = "INTERNET ACCESS",
                                    ProductDetail1 = item.IpType,
                                    ProductDetail2 = "IP BLOCK",
                                    VendorName = itemGrtVendor,
                                    ContractTerm = _term,
                                    Country = item.Country,
                                }
                            );
                        }
                        else
                        {
                            listPimSearch.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}",
                                        item.PartnerResponseLocationProductID.ToString(),
                                        (++countPimCall)
                                    ),
                                    ProductFamily = "BROADBAND", //item.ProductFamily,
                                    ProductType = "FEATURE",
                                    ProductGroup = item.GraniteProductGroup,
                                    AccessType = item.GraniteAccessType,
                                    ProductDesc = "INTERNET ACCESS",
                                    ProductDetail1 = !string.IsNullOrEmpty(item.IpType)
                                        ? item.IpType
                                        : "Dynamic",
                                    ProductDetail2 = "IP BLOCK",
                                    VendorName = itemGrtVendor,
                                    ContractTerm = _term,
                                    StateCode = item.State,
                                    Country = item.Country,
                                }
                            );
                        }
                    }

                    //3. Installation:
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "BROADBAND", //item.ProductFamily,
                            ProductType = "SERVICE",
                            ProductGroup = item.GraniteProductGroup,
                            AccessType = item.GraniteAccessType,
                            ProductDetail1 = item.IpType,
                            ProductDetail2 = "INSTALLATION",
                            VendorName = itemGrtVendor, //item.GraniteVendor,
                            ContractTerm = _term,
                            ProductAlias = null,
                            Country = item.Country,
                        }
                    );

                    //4: Modem : Always Added
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "BROADBAND", //item.ProductFamily,
                            ProductType = "EQUIPMENT",
                            ProductDesc = "MODEM",
                            ProductDetail1 = "DEVICE",
                            VendorName = itemGrtVendor, //item.GraniteVendor,
                            ContractTerm = _term,
                            ProductCode =
                                quoteType == QuoteType.OneIntake ? null
                                : item.Country.Equals(
                                    "Canada",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                    ? "BB_MO-001"
                                : "BB-MO-001",
                            Country = item.Country,
                        }
                    );

        #endregion
                } //end for loop

                // Only Add MNS + Edgeboot Bundles once no matter how many vendors

                //5: Edgeboot bundle
                if (quoteType != QuoteType.QuoteUpdate)
                {
                    AddEdgeBoot();
                    AddGdn();
                }

                #region BB Bundles
                void AddGdn()
                {
                    if (
                        item.ProductDesc != null
                        && item.ProductDesc.ToString()
                            .Contains(
                                "Managed Network Services",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                    )
                    {
                        string defaultProductDesc =
                            item.ProductDesc.Replace("(false)", "")
                                .Split("||", StringSplitOptions.TrimEntries)
                                .FirstOrDefault() ?? "";

                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "Access",
                                AccessType = "ACCESS REMEDIATION",
                                ProductCodeDesc =
                                    item.ProductDesc.ToString() //E.g. "productDesc": "Managed Network Services - Essentials||b9MD20000008yMamao",
                                        .Split(",", StringSplitOptions.TrimEntries)
                                        .Where(x => IsValidMNSService(x))
                                        .FirstOrDefault()
                                        ?.Split("||", StringSplitOptions.TrimEntries)
                                        .ToList()[0] ?? defaultProductDesc,
                                ContractTerm = _term,
                            }
                        );

                        if (
                            !string.IsNullOrEmpty(item.ProductServiceLevelTier)
                            && item.ProductServiceLevelTier.Equals(
                                "Yes",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        {
                            listPimSearch.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}-MNS-Install",
                                        item.PartnerResponseLocationProductID.ToString(),
                                        (++countPimCall)
                                    ),
                                    ProductFamily = "ACCESS",
                                    ProductType = "SERVICE",
                                    AccessType = "FE TAIL",
                                    ProductDesc = "DIA",
                                    ProductCodeDesc = "ACTIVATION",
                                    ProductDetail1 = "SERVICE ACTIVATION",
                                    ContractTerm = "3 YR",
                                }
                            );
                        }
                    }
                }
                void AddEdgeBoot()
                {
                    if (IsValidMNSService(item.ProductDesc))
                    {
                        //5. Main Service (Default)
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "Professional Service",
                                ProductGroup = "MANAGED SERVICE",
                                AccessType = "ACCESS REMEDIATION",
                                ProductDesc = "Managed PDU",
                                ProductDetail1 = "MANAGED SERVICES",
                                ProductCodeDesc = "EDGEBOOT",
                                ContractTerm = "3 YR",
                                Country = item.Country,
                            }
                        );

                        //6. Equipment (Default)
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "EQUIPMENT",
                                ProductGroup = "RENTAL",
                                AccessType = "N/A",
                                ProductDesc = "Managed PDU",
                                ProductDetail1 = "DEVICE",
                                ProductCode = "EDGEBOOT",
                                Country = item.Country,
                            }
                        );

                        // 7. Port Service (Default) : ProductDesc : Managed Network Services - Essentials||Qty||ID = Managed Network Services - Essentials||2||a126378yasd
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "Access",
                                ProductType = "Professional Service",
                                ProductGroup = "MANAGED SERVICE",
                                AccessType = "ACCESS REMEDIATION",
                                ProductDesc = "Managed PDU",
                                ProductDetail1 = "MANAGED SERVICES",
                                ProductCodeDesc = "EDGEBOOT PORT",
                                ContractTerm = "3 YR",
                                Country = item.Country,
                            }
                        );

                        //8. Edgeboot Plus - ProductDesc => Managed Network Services - Essentials||Qty||ID = Managed Network Services - Essentials||5||a9MKQ0000008um62AA
                        if (AddEdgebootPlus(item.ProductDesc))
                        {
                            listPimSearch.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}",
                                        item.PartnerResponseLocationProductID.ToString(),
                                        (++countPimCall)
                                    ),
                                    ProductFamily = "ACCESS",
                                    ProductType = "EQUIPMENT",
                                    ProductGroup = "RENTAL",
                                    AccessType = "N/A",
                                    ProductDesc = "Managed PDU",
                                    ProductDetail1 = "DEVICE",
                                    ProductCodeDesc = "EDGEBOOT+",
                                }
                            );
                        }
                    }
                }
            });

            return listPimSearch;
        }

        /// <summary>
        /// Queries for PIM search records for BB_ATT based on the provided Connected2FiberResponseDto item.
        /// </summary>
        /// <param name="item">A Connected2FiberResponseDto object containing the necessary data for the query.</param>
        /// <param name="quoteType">The Quote Type ENUM for the quote</param>
        /// <returns>A Task that represents the asynchronous operation, containing a list of PimSearch objects.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Circuit: Filters by Speed for response.
        /// 2. BB IP Block: Adds an IP block if the item has a static IP type and A3IpQuantity is greater than or equal to 1.
        /// 3. Installation: Adds an installation if the term is month-to-month or less than 3 years.
        /// 4. Modem: Always adds a modem.
        /// </remarks>
        public async Task<List<PimSearch>> QueryForBB_GetPIMSearchRecord_BB_ATT(
            Connected2FiberResponseDto item,
            QuoteType quoteType = QuoteType.A3
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            await Task.Run(() =>
            {
                int countPimCall = 0;

                var _term = item.Term.ToLower().Contains("mtm")
                    ? item.Term.ToUpper()
                    : string.Concat(item.Term.Trim(), " YR");
                var optionalServicesArray = item
                    .ProductDesc.ToString()
                    .Split(",", StringSplitOptions.TrimEntries);

                //ATT : RuleNo_BB002

                //1.Circuit : Filter by Speed for response
                listPimSearch.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            item.PartnerResponseLocationProductID.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "BROADBAND",
                        ProductType = "SERVICE",
                        ProductGroup = item.GraniteProductGroup,
                        AccessType = item.GraniteAccessType, //e.g dryloop
                        ProductDesc = "INTERNET ACCESS",
                        ProductDetail1 = !string.IsNullOrEmpty(item.IpType)
                            ? item.IpType
                            : "Dynamic", //static or dynamic
                        ProductDetail2 = "MONTHLY SERVICE",
                        StateCode = item.State,
                        VendorName = item.GraniteVendor,
                        ContractTerm = _term,
                        Market = item.Market,
                        Country = item.Country,
                        // Filter in response ProductAlias= item.GraniteProductAlias and Speed
                    }
                );

                //2. BB IP Block
                if (item.A3IpQuantity >= 1 && item.IpType.ToUpper().Equals("STATIC"))
                {
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "BROADBAND", //item.ProductFamily,
                            ProductType = "FEATURE",
                            ProductGroup = item.GraniteProductGroup,
                            AccessType = item.GraniteAccessType,
                            ProductDesc = "INTERNET ACCESS",
                            ProductDetail1 = item.IpType,
                            ProductDetail2 = "IP BLOCK",
                            VendorName = item.GraniteVendor, //item.GraniteVendor,
                            ContractTerm = _term,
                            StateCode = item.State,
                            Country = item.Country,
                            //Get IpQuantity = item.A3IpQuantity or lower than this
                            // ProductAlias = null : Filter in Response
                        }
                    );
                }

                //3. Installation:
                listPimSearch.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            item.PartnerResponseLocationProductID.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "BROADBAND", //item.ProductFamily,
                        ProductType = "SERVICE",
                        ProductGroup = item.GraniteProductGroup,
                        AccessType = item.GraniteAccessType,
                        ProductDetail1 = item.IpType,
                        ProductDetail2 = "INSTALLATION",
                        VendorName = item.GraniteVendor,
                        ContractTerm = _term,
                        Country = item.Country,
                        // ProductAlias = null : Filter in Response
                    }
                );

                //4: Modem : Always Added
                listPimSearch.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            item.PartnerResponseLocationProductID.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "BROADBAND", //item.ProductFamily,
                        ProductType = "EQUIPMENT",
                        ProductDesc = "MODEM",
                        ProductDetail1 = "DEVICE",
                        VendorName = item.GraniteVendor,
                        ContractTerm = _term,
                        ProductCode =
                            item.GraniteProductAlias == "FTTB" ? "BB-MO-002"
                            : item.Country.Equals(
                                "Canada",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                                ? "BB_MO-001"
                            : "BB-MO-001",
                        Country = item.Country,
                        // ProductAlias = null : Filter in Response
                    }
                );

                if (
                    quoteType != QuoteType.QuoteUpdate
                    && item.ProductDesc != null
                    && item.ProductDesc.ToString()
                        .Contains(
                            "Managed Network Services",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                )
                {
                    string defaultProductDesc =
                        item.ProductDesc.Replace("(false)", "")
                            .Split("||", StringSplitOptions.TrimEntries)
                            .FirstOrDefault() ?? "";

                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Access",
                            AccessType = "ACCESS REMEDIATION",
                            ProductCodeDesc =
                                item.ProductDesc.ToString() // E.g. "productDesc": "Managed Network Services - Essentials||b9MD20000008yMamao"
                                    .Split(",", StringSplitOptions.TrimEntries)
                                    .Where(x => IsValidMNSService(x))
                                    .FirstOrDefault()
                                    ?.Split("||", StringSplitOptions.TrimEntries)
                                    .ToList()[0] ?? defaultProductDesc,
                            ContractTerm = _term,
                        }
                    );

                    if (
                        !string.IsNullOrEmpty(item.ProductServiceLevelTier)
                        && item.ProductServiceLevelTier.Equals(
                            "Yes",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}-MNS-Install",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "SERVICE",
                                AccessType = "FE TAIL",
                                ProductDesc = "DIA",
                                ProductCodeDesc = "ACTIVATION",
                                ProductDetail1 = "SERVICE ACTIVATION",
                                ContractTerm = "3 YR",
                            }
                        );
                    }
                }

                //5: Edgeboot bundle
                #region EdgeBoot Bundle : BB
                if (quoteType != QuoteType.QuoteUpdate && IsValidMNSService(item.ProductDesc))
                {
                    //5. Main Service (Default)
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "Professional Service",
                            ProductGroup = "MANAGED SERVICE",
                            AccessType = "ACCESS REMEDIATION",
                            ProductDesc = "Managed PDU",
                            ProductDetail1 = "MANAGED SERVICES",
                            ProductCodeDesc = "EDGEBOOT",
                            ContractTerm = "3 YR",
                            Country = item.Country,
                        }
                    );

                    //6. Equipment (Default)
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "EQUIPMENT",
                            ProductGroup = "RENTAL",
                            AccessType = "N/A",
                            ProductDesc = "Managed PDU",
                            ProductDetail1 = "DEVICE",
                            ProductCode = "EDGEBOOT",
                            Country = item.Country,
                        }
                    );

                    // 7. Port Service (Default) : ProductDesc : Managed Network Services - Essentials||Qty||ID = Managed Network Services - Essentials||2||a126378yasd
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Access", // Bug 74466 "BROADBAND",
                            ProductType = "Professional Service",
                            ProductGroup = "MANAGED SERVICE",
                            AccessType = "ACCESS REMEDIATION",
                            ProductDesc = "Managed PDU",
                            ProductDetail1 = "MANAGED SERVICES",
                            ProductCodeDesc = "EDGEBOOT PORT",
                            ContractTerm = "3 YR",
                            Country = item.Country,
                        }
                    );

                    //8. Edgeboot Plus - ProductDesc => Managed Network Services - Essentials||Qty||ID = Managed Network Services - Essentials||5||a9MKQ0000008um62AA
                    if (AddEdgebootPlus(item.ProductDesc))
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "ACCESS",
                                ProductType = "EQUIPMENT",
                                ProductGroup = "RENTAL",
                                AccessType = "N/A",
                                ProductDesc = "Managed PDU",
                                ProductDetail1 = "DEVICE",
                                ProductCodeDesc = "EDGEBOOT+",
                            }
                        );
                    }
                }
                #endregion
            });

            return listPimSearch;
        }

        /// <summary>
        /// Queries the PIM API for broadband products and processes the response to filter and select the appropriate products based on the provided criteria.
        /// </summary>
        /// <param name="quoteBusinessUnit">The business unit associated with the quote.</param>
        /// <param name="quoteCurrencyType">The Currency Type, CAD or USD, that the Quote requested</param>
        /// <param name="quoteRequestLocationProductID">The unique identifier for the quote request location product.</param>
        /// <param name="connectedResponse">The Connected2Fiber response data containing carrier speed and other information.</param>
        /// <param name="_pimSearchList">A list of PimSearch objects containing the search criteria for the PIM API query.</param>
        /// <param name="quoteType">The Quote Type ENUM for different PIM interactions</param>
        /// <returns>A PimResponse object containing the filtered and selected broadband products based on the provided criteria, or null if an error occurs.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Get A4 Speeds and IP Quantity from the Connected2Fiber response.
        /// 2. Save the internal service request to the database.
        /// 3. Call the PIM API with the provided search criteria.
        /// 4. Process the PIM API response by filtering and selecting the appropriate products based on the provided criteria.
        /// 5. Save the internal service response to the database.
        /// 6. Update the quote detail status based on the processing result.
        /// </remarks>
        public async Task<PimResponse> QueryForBB_ProcessResponse_BB(
            string quoteBusinessUnit,
            string quoteCurrencyType,
            int quoteRequestLocationProductID,
            Connected2FiberResponseDto connectedResponse,
            List<PimSearch> _pimSearchList,
            QuoteType quoteType = QuoteType.A3
        )
        {
            PimResponse pimResponse = null;
            int RequestDbId;
            decimal? _CarrierMaxDownloadSpeedInKbps = null;
            decimal? _CarrierMaxUploadSpeedInKbps = null;

            decimal? A3DownloadSpeedInKbps = null;
            decimal? A3UploadSpeedInKbps = null;
            int? A3ipQuantity = null;

            string grtVendorDecidedWhenMultipleVendorExist = string.Empty;

            bool isManagedNetworkService = false;
            bool isRequiredIpQuantity = false;

            try
            {
                //1. Get A4 Speeds, IpQuantity
                //Connected2FiberResponseDto connectedResponse = _connectFiberResponseList.FirstOrDefault(); //Supposed to be single record like Comcast/ Verizon etc

                if (quoteType != QuoteType.QuoteUpdate && quoteType != QuoteType.OneIntake)
                {
                    //Rule: Pick the circuit speed from PIM response that is less than or equal to maximum speed offered by the carrier
                    _CarrierMaxDownloadSpeedInKbps =
                        connectedResponse.CarrierMaxDownloadSpeedInKbps != null
                            ? Convert.ToDecimal(connectedResponse.CarrierMaxDownloadSpeedInKbps)
                            : 9999999999;
                    _CarrierMaxUploadSpeedInKbps =
                        connectedResponse.CarrierMaxUploadSpeedInKbps != null
                            ? Convert.ToDecimal(connectedResponse.CarrierMaxUploadSpeedInKbps)
                            : 9999999999;
                }

                //Rule: Pick the circuit speed from PIM response that is Greater than or equal to speed asked by A3
                var graniteDownloadSpeed = new GraniteSpeedAndUnit(
                    connectedResponse.DownloadCircuitSpeedinMbps.ToString(),
                    "M"
                );
                var graniteUploadSpeed = new GraniteSpeedAndUnit(
                    connectedResponse.UploadCircuitSpeedinMbps.ToString(),
                    "M"
                );

                if (quoteType != QuoteType.Epik)
                {
                    A3DownloadSpeedInKbps = graniteDownloadSpeed.getSpeedInKbps(); //connectedResponse.DownloadCircuitSpeedinMbps * 1024;
                    A3UploadSpeedInKbps = graniteUploadSpeed.getSpeedInKbps();
                }
                A3ipQuantity = connectedResponse.A3IpQuantity;

                #region Get RequestID
                //2.Request Saving
                List<int> _partnerResponseLocationProductID = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                //2.1Request is saving for only unique locationProductId
                RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _partnerResponseLocationProductID,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _logger.LogInformation(
                    "Pim Request JSON of BB {0}",
                    quoteRequestLocationProductID.ToString()
                );
                pimResponse = await ConnectPIMApi(_pimSearchList, true, quoteBusinessUnit);

                //4 PIM API Response
                #region Process for Response
                if (pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = pimResponse.data.ToList();

                    if (StringHelper.CompareString(connectedResponse.ProviderName, "Walmart ISP", StringHelper.ComparisonType.Equals))
                    {
                        pimResponseData
                            .Where(r => r.hasErrors == false)
                            .ForEach(x => x.vendorName = "Walmart ISP");
                    }

                    grtVendorDecidedWhenMultipleVendorExist = pimResponseData
                        .FirstOrDefault()
                        .vendorName.ToUpper(); //By Default: When single vendor exists
                    #region RuleNo_BB001
                    pimResponseData.RemoveAll(s =>
                        !string.IsNullOrEmpty(s.productAlias) && s.productAlias == "Teleworker"
                    );

                    if (quoteType != QuoteType.OneIntake)
                    {
                        pimResponseData.RemoveAll(s =>
                            !string.IsNullOrEmpty(s.productAlias)
                            && s.productAlias.Equals(
                                "EPIK Wireline Access",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        );
                    }

                    //1. Find Right min speed - MRC: looks for Carrier offer speed(less or equal) and Then greater than what A3 asked(QuoteRequest product)
                    List<PimProduct> _multipleRecords = null;
                    PimProduct _recordFilteredBySpeed = null;

                    if (quoteType == QuoteType.Epik)
                    {
                        // Lowest Cost for EPIK
                        _recordFilteredBySpeed = pimResponseData
                            .Where(r =>
                                !string.IsNullOrEmpty(r.productType)
                                && r.productType.ToUpper() == "SERVICE"
                                && r.productDetail2 == "MONTHLY SERVICE"
                                && r.hasErrors == false
                            )
                            .OrderBy(x => x.price)
                            .FirstOrDefault();

                        if (_recordFilteredBySpeed != null)
                        {
                            pimResponseData.RemoveAll(r =>
                                !string.IsNullOrEmpty(r.productType)
                                && r.productType.ToUpper() == "SERVICE"
                                && r.productDetail2 == "MONTHLY SERVICE"
                                && r.pricingId != _recordFilteredBySpeed.pricingId
                            );
                        }
                    }
                    else if (quoteType == QuoteType.OneIntake || quoteType == QuoteType.QuoteUpdate)
                    {
                        if (A3UploadSpeedInKbps != null && A3UploadSpeedInKbps > 0)
                        {
                            _recordFilteredBySpeed = pimResponseData
                                .Where(r =>
                                    !string.IsNullOrEmpty(r.productType)
                                    && r.productType.ToUpper() == "SERVICE"
                                    && (
                                        (
                                            StringHelper.CompareString(
                                                r.productAlias,
                                                "Tenant Broadband Access",
                                                StringHelper.ComparisonType.Equals
                                            )
                                            && StringHelper.CompareString(
                                                r.productDetail1,
                                                "MONTHLY SERVICE",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                        || (
                                            !StringHelper.CompareString(
                                                r.productAlias,
                                                "Tenant Broadband Access",
                                                StringHelper.ComparisonType.Equals
                                            )
                                            && StringHelper.CompareString(
                                                r.productDetail2,
                                                "MONTHLY SERVICE",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                    )
                                    && r.downloadSpeedInKbps == A3DownloadSpeedInKbps
                                    && r.uploadSpeedInKbps == A3UploadSpeedInKbps
                                    && r.hasErrors == false
                                )
                                .FirstOrDefault();
                        }
                        else
                        {
                            _recordFilteredBySpeed = pimResponseData
                                .Where(r =>
                                    !string.IsNullOrEmpty(r.productType)
                                    && r.productType.ToUpper() == "SERVICE"
                                    && (
                                        (
                                            StringHelper.CompareString(
                                                r.productAlias,
                                                "Tenant Broadband Access",
                                                StringHelper.ComparisonType.Equals
                                            )
                                            && StringHelper.CompareString(
                                                r.productDetail1,
                                                "MONTHLY SERVICE",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                        || (
                                            !StringHelper.CompareString(
                                                r.productAlias,
                                                "Tenant Broadband Access",
                                                StringHelper.ComparisonType.Equals
                                            )
                                            && StringHelper.CompareString(
                                                r.productDetail2,
                                                "MONTHLY SERVICE",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                    )
                                    && r.downloadSpeedInKbps == A3DownloadSpeedInKbps
                                    && r.hasErrors == false
                                )
                                .FirstOrDefault();
                        }

                        // Remove other MRC
                        if (_recordFilteredBySpeed != null)
                        {
                            grtVendorDecidedWhenMultipleVendorExist =
                                _recordFilteredBySpeed.vendorName.ToUpper();

                            pimResponseData.RemoveAll(x =>
                                !string.IsNullOrEmpty(x.productType)
                                && x.productType.ToUpper() == "SERVICE"
                                && (
                                    (
                                        StringHelper.CompareString(
                                            x.productAlias,
                                            "Tenant Broadband Access",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            x.productDetail1,
                                            "MONTHLY SERVICE",
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                    || (
                                        !StringHelper.CompareString(
                                            x.productAlias,
                                            "Tenant Broadband Access",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            x.productDetail2,
                                            "MONTHLY SERVICE",
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                )
                                && (
                                    x.pricingId != _recordFilteredBySpeed.pricingId
                                    || x.index != _recordFilteredBySpeed.index
                                )
                            );
                        }
                        else
                        {
                            // Single Error record for reporting it back to A3 - Requested MRC record not found.
                            var errorRecord = pimResponseData
                                .Where(x =>
                                    !string.IsNullOrEmpty(x.productType)
                                    && x.productType.ToUpper() == "SERVICE"
                                    && (
                                        (
                                            StringHelper.CompareString(
                                                x.productAlias,
                                                "Tenant Broadband Access",
                                                StringHelper.ComparisonType.Equals
                                            )
                                            && StringHelper.CompareString(
                                                x.productDetail1,
                                                "MONTHLY SERVICE",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                        || (
                                            !StringHelper.CompareString(
                                                x.productAlias,
                                                "Tenant Broadband Access",
                                                StringHelper.ComparisonType.Equals
                                            )
                                            && StringHelper.CompareString(
                                                x.productDetail2,
                                                "MONTHLY SERVICE",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                    )
                                    && x.hasErrors == true
                                )
                                .FirstOrDefault();

                            pimResponseData.RemoveAll(x =>
                                !string.IsNullOrEmpty(x.productType)
                                && x.productType.ToUpper() == "SERVICE"
                                && (
                                    (
                                        StringHelper.CompareString(
                                            x.productAlias,
                                            "Tenant Broadband Access",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            x.productDetail1,
                                            "MONTHLY SERVICE",
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                    || (
                                        !StringHelper.CompareString(
                                            x.productAlias,
                                            "Tenant Broadband Access",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            x.productDetail2,
                                            "MONTHLY SERVICE",
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                )
                            );

                            if (errorRecord != null && quoteType == QuoteType.QuoteUpdate)
                            {
                                pimResponseData.Add(errorRecord);
                            }
                        }
                    }
                    else
                    {
                        #region Return Download Speeds matched with the lowest available upload speed and discard other speeds - For COX Only.

                        // Step 1: Identify relevant speeds for "COX"
                        var relevantCoxRecords = pimResponseData
                            .Where(item =>
                                StringHelper.CompareString(
                                    item.vendorName,
                                    "COX",
                                    StringHelper.ComparisonType.Equals
                                )
                                && StringHelper.CompareString(
                                    item.frequency,
                                    "Monthly",
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                            .GroupBy(record => record.downloadSpeedInKbps)
                            .Select(group =>
                                group.OrderBy(record => record.uploadSpeedInKbps).First()
                            )
                            .ToList();

                        // Step 2: Remove irrelevant speed records for "COX"
                        pimResponseData.RemoveAll(item =>
                            StringHelper.CompareString(
                                item.vendorName,
                                "COX",
                                StringHelper.ComparisonType.Equals
                            )
                            && StringHelper.CompareString(
                                item.frequency,
                                "Monthly",
                                StringHelper.ComparisonType.Equals
                            )
                            && !StringHelper.CompareString(
                                item.productDetail2,
                                "IP BLOCK",
                                StringHelper.ComparisonType.Equals
                            )
                            && !StringHelper.CompareString(
                                item.productDetail1,
                                "DEVICE",
                                StringHelper.ComparisonType.Equals
                            )
                            && !relevantCoxRecords.Contains(item)
                        );

                        #endregion

                        #region Spectrum Symmetrical

                        if (
                            StringHelper.CompareString(
                                connectedResponse.GraniteVendor,
                                "Spectrum",
                                StringHelper.ComparisonType.Contains
                            )
                        )
                        {
                            List<PimProduct> relevantSpectrumRecords;
                            if (
                                StringHelper.CompareString(
                                    connectedResponse.GraniteProductDetail3,
                                    "SYMMETRICAL",
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                            {
                                // Only Symmetrical
                                relevantSpectrumRecords = pimResponseData
                                    .Where(item =>
                                        StringHelper.CompareString(
                                            item.vendorName,
                                            "Spectrum",
                                            StringHelper.ComparisonType.Contains
                                        )
                                        && StringHelper.CompareString(
                                            item.frequency,
                                            "Monthly",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            item.productType,
                                            "Service",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            item.productDetail2,
                                            "MONTHLY SERVICE",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && item.downloadSpeedInKbps > 0
                                        && item.uploadSpeedInKbps > 0
                                        && item.downloadSpeedInKbps == item.uploadSpeedInKbps
                                    )
                                    .ToList();
                            }
                            else
                            {
                                // Asymmetrical
                                relevantSpectrumRecords = pimResponseData
                                    .Where(item =>
                                        StringHelper.CompareString(
                                            item.vendorName,
                                            "Spectrum",
                                            StringHelper.ComparisonType.Contains
                                        )
                                        && StringHelper.CompareString(
                                            item.frequency,
                                            "Monthly",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            item.productType,
                                            "Service",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            item.productDetail2,
                                            "MONTHLY SERVICE",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && item.downloadSpeedInKbps > 0
                                        && item.uploadSpeedInKbps > 0
                                        && item.downloadSpeedInKbps != item.uploadSpeedInKbps
                                    )
                                    .ToList();
                            }

                            if (relevantSpectrumRecords.Count > 0)
                            {
                                pimResponseData.RemoveAll(item =>
                                    StringHelper.CompareString(
                                        item.vendorName,
                                        "Spectrum",
                                        StringHelper.ComparisonType.Contains
                                    )
                                    && StringHelper.CompareString(
                                        item.frequency,
                                        "Monthly",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && StringHelper.CompareString(
                                        item.productType,
                                        "Service",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && StringHelper.CompareString(
                                        item.productDetail2,
                                        "MONTHLY SERVICE",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && item.downloadSpeedInKbps > 0
                                    && item.uploadSpeedInKbps > 0
                                    && !relevantSpectrumRecords.Contains(item)
                                );
                            }
                        }

                        #endregion

                        #region Brightspeed GPON - Speed Filter

                        if (
                           StringHelper.CompareString(
                               connectedResponse.GraniteProductAlias,
                               "GPON", // To be updated back to GPON
                               StringHelper.ComparisonType.Equals
                           ) &&
                           StringHelper.CompareString(
                               connectedResponse.GraniteVendor,
                               "Brightspeed",
                               StringHelper.ComparisonType.Equals
                           )
                       )
                        {
                            // US# 169102 - Allowed Speeds in MBPS for GPON.
                            var allowedDownloadSpeeds = new List<GraniteSpeedAndUnit> {
                                new GraniteSpeedAndUnit("200","M"),
                                new GraniteSpeedAndUnit("500","M"),
                                new GraniteSpeedAndUnit("1000","M")
                            };        

                            pimResponseData
                                    .RemoveAll(item =>
                                        StringHelper.CompareString(
                                            item.vendorName,
                                            "Brightspeed",
                                            StringHelper.ComparisonType.Contains
                                        )
                                        && StringHelper.CompareString(
                                            item.frequency,
                                            "Monthly",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            item.productType,
                                            "Service",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            item.productDetail2,
                                            "MONTHLY SERVICE",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && !string.IsNullOrEmpty(item.productAlias)
                                        && !allowedDownloadSpeeds.Any(speed => speed.getSpeedInKbps() == item.downloadSpeedInKbps)
                                    );
                        }

                        #endregion

                        #region Comcast Vendor Network Filter

                            if (
                            StringHelper.CompareString(
                                connectedResponse.GraniteVendor,
                                "Comcast",
                                StringHelper.ComparisonType.Contains
                            ) && !string.IsNullOrEmpty(connectedResponse.GraniteProductDetail3)
                        )
                        {
                            var comcastNetworkType = connectedResponse.GraniteProductDetail3;
                            var splitComcastNetworkType =
                                connectedResponse.GraniteProductDetail3.Split(
                                    ":",
                                    StringSplitOptions.TrimEntries
                                );

                            if (splitComcastNetworkType.Length > 1)
                            {
                                comcastNetworkType = splitComcastNetworkType[0];
                            }

                            if (StringHelper.CompareString(connectedResponse.GraniteProductDetail3, "Nextgen", StringHelper.ComparisonType.Contains))
                            {
                                switch (connectedResponse.GraniteProductDetail3.Replace(" ", "").ToUpper())
                                {
                                    case "NEXTGEN:MS":
                                        comcastNetworkType = "Nextgen";
                                        break;
                                    case "NEXTGEN:FDX":
                                        comcastNetworkType = "Nextgen FDX";
                                        break;
                                    default: break;
                                }
                            }                           

                            pimResponseData.RemoveAll(item =>
                                StringHelper.CompareString(
                                    item.vendorName,
                                    "Comcast",
                                    StringHelper.ComparisonType.Contains
                                )
                                && StringHelper.CompareString(
                                    item.frequency,
                                    "Monthly",
                                    StringHelper.ComparisonType.Equals
                                )
                                && StringHelper.CompareString(
                                    item.productType,
                                    "Service",
                                    StringHelper.ComparisonType.Equals
                                )
                                && StringHelper.CompareString(
                                    item.productDetail2,
                                    "MONTHLY SERVICE",
                                    StringHelper.ComparisonType.Equals
                                )
                                &&
                                ( comcastNetworkType.Contains("Nextgen", StringComparison.OrdinalIgnoreCase) ? 
                                  !item.VendorNetwork.Split(',').Select(part => part.Trim()).Any(part => part.Replace(" ","").Equals(comcastNetworkType.Replace(" ",""), StringComparison.OrdinalIgnoreCase)): 
                                  !StringHelper.CompareString(
                                      item.VendorNetwork,
                                      comcastNetworkType,
                                      StringHelper.ComparisonType.Contains
                                    )
                                )
                            );
                        }

                        #endregion

                        // Multiple Speeds for BB
                        _multipleRecords = pimResponseData
                            .Where(r =>
                                !string.IsNullOrEmpty(r.productType)
                                && r.productType.ToUpper() == "SERVICE"
                                && (
                                    r.productDetail2 == "MONTHLY SERVICE"
                                    || //Broadband filter
                                    (
                                        !string.IsNullOrEmpty(r.productAlias)
                                        && //Walmart Tenant Access & Grid BB Filter
                                        !string.IsNullOrEmpty(r.productDetail1)
                                        && (
                                            r.productAlias.Equals("Tenant Broadband Access")
                                            || StringHelper.CompareString(
                                                r.productAlias,
                                                "Grid",
                                                StringHelper.ComparisonType.Contains
                                            )
                                            || StringHelper.CompareString(
                                                r.productAlias,
                                                "Walmart DIA",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                        && r.productDetail1.Equals(
                                            "Monthly Service",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                )
                                && r.hasErrors == false
                            )
                            .ToList();

                        if (_multipleRecords != null && _multipleRecords.Count() > 0)
                        {
                            var MorethanCarrier = _multipleRecords
                                .Where(c =>
                                    c.downloadSpeedInKbps > _CarrierMaxDownloadSpeedInKbps
                                    && c.uploadSpeedInKbps > _CarrierMaxUploadSpeedInKbps
                                )
                                .ToList();

                            var LessAndEqualthanCarrier = _multipleRecords
                                .Where(c =>
                                    c.downloadSpeedInKbps <= _CarrierMaxDownloadSpeedInKbps
                                    && c.uploadSpeedInKbps <= _CarrierMaxUploadSpeedInKbps
                                )
                                .ToList();

                            // Remove those that have speed more than Carrier offered
                            foreach (var item in MorethanCarrier)
                                _multipleRecords.Remove(item);

                            foreach (var item in MorethanCarrier)
                                pimResponseData.Remove(item);

                            bool blnExistsCarrierSpeedMatch = _multipleRecords.Exists(c =>
                                c.downloadSpeedInKbps <= _CarrierMaxDownloadSpeedInKbps
                                && c.uploadSpeedInKbps <= _CarrierMaxUploadSpeedInKbps
                            );

                            if (blnExistsCarrierSpeedMatch) //Match with MaxCarrierSpeed
                            {
                                _multipleRecords = _multipleRecords
                                    .Where(c =>
                                        c.downloadSpeedInKbps <= _CarrierMaxDownloadSpeedInKbps
                                        && c.uploadSpeedInKbps <= _CarrierMaxUploadSpeedInKbps
                                    )
                                    .ToList();
                            }

                            if (
                                (
                                    _CarrierMaxDownloadSpeedInKbps < A3DownloadSpeedInKbps
                                )
                                ||
                                (
                                    _CarrierMaxDownloadSpeedInKbps == 9999999999
                                    && _CarrierMaxUploadSpeedInKbps == 9999999999
                                )
                            )
                            {
                                _multipleRecords = _multipleRecords
                                    .OrderByDescending(dw => dw.downloadSpeedInKbps)
                                    .ThenByDescending(up => up.uploadSpeedInKbps)
                                    .ToList();
                            }
                            else
                            {
                                _multipleRecords = _multipleRecords
                                    .OrderBy(dw => dw.downloadSpeedInKbps)
                                    .ThenBy(up => up.uploadSpeedInKbps)
                                    .ToList();
                            }

                            _recordFilteredBySpeed = _multipleRecords
                                .Where(r =>
                                    r.downloadSpeedInKbps >= A3DownloadSpeedInKbps
                                    && r.uploadSpeedInKbps >= A3UploadSpeedInKbps
                                )
                                .FirstOrDefault();
                            if (_recordFilteredBySpeed == null)
                            {
                                _recordFilteredBySpeed = _multipleRecords
                                    .Where(r => r.downloadSpeedInKbps >= A3DownloadSpeedInKbps)
                                    .FirstOrDefault();

                                //if No greater than or Equal found pick lowest closet rule : Worst Case
                                if (_recordFilteredBySpeed == null)
                                {
                                    _recordFilteredBySpeed = _multipleRecords
                                        .Where(r => r.downloadSpeedInKbps < A3DownloadSpeedInKbps)
                                        .FirstOrDefault();
                                }
                            }

                            if (_recordFilteredBySpeed != null)
                            {
                                grtVendorDecidedWhenMultipleVendorExist =
                                    _recordFilteredBySpeed.vendorName.ToUpper();

                                if (
                                    _recordFilteredBySpeed.vendorName.Equals("Granite")
                                    && _recordFilteredBySpeed.productAlias.Equals(
                                        "Tenant Broadband Access"
                                    )
                                )
                                {
                                    pimResponseData.RemoveAll(s =>
                                        !string.IsNullOrEmpty(s.productType)
                                        && s.productType.ToUpper() == "SERVICE"
                                        && !string.IsNullOrEmpty(s.productDetail1)
                                        && s.productDetail1 == "MONTHLY SERVICE"
                                        && s.vendorName.ToUpper()
                                            == grtVendorDecidedWhenMultipleVendorExist
                                        && s.hasErrors == false
                                        && s.index != _recordFilteredBySpeed.index
                                    );
                                }
                                else
                                {
                                    pimResponseData
                                        .Where(s =>
                                            !string.IsNullOrEmpty(s.productType)
                                            && s.productType.ToUpper() == "SERVICE"
                                            && !string.IsNullOrEmpty(s.productDetail2)
                                            && (
                                                s.productDetail1 == "MONTHLY SERVICE"
                                                || s.productDetail2 == "MONTHLY SERVICE"
                                            )
                                            && s.vendorName.ToUpper()
                                                == grtVendorDecidedWhenMultipleVendorExist
                                            && s.hasErrors == false
                                            && s.index != _recordFilteredBySpeed.index
                                        )
                                        .ToList()
                                        .ForEach(update => update.BBIsAdditionalSpeed = true);
                                }
                            }
                        }
                    }

                    //Remove vendor beside grtVendorDecidedWhenMultipleVendorExist But Not Edgeboot where vendor is edgeboot. Later remove duplicate edgeboot below.
                    pimResponseData.RemoveAll(s =>
                        s.vendorName?.ToUpper() != grtVendorDecidedWhenMultipleVendorExist
                        && s.productDesc?.ToUpper() != "MANAGED PDU"
                        && (
                            string.IsNullOrEmpty(s.productCodeDesc)
                            || !s.productCodeDesc.Contains(
                                "Managed Network Services",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                                && !s.productCodeDesc.Equals(
                                    "ACTIVATION",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                        )
                    );

                    //2. Find IP Block IPQuantity - lower than or equal
                    var _multipleRecordsIPqty = pimResponseData
                        .Where(r =>
                            !string.IsNullOrEmpty(r.productType)
                            && r.productType.ToUpper() == "FEATURE"
                            && r.productDetail2 == "IP BLOCK"
                            && r.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && r.hasErrors == false
                        )
                        .ToList();

                    if (_multipleRecordsIPqty != null && _recordFilteredBySpeed != null)
                    {
                        var _recordFilteredByIpQty = _multipleRecordsIPqty
                            .Where(i => i.ipQuantity <= A3ipQuantity && i.productAlias == "N/A")
                            .OrderByDescending(or => or.ipQuantity)
                            .FirstOrDefault();

                        if (_recordFilteredByIpQty == null)
                        {
                            _recordFilteredByIpQty = _multipleRecordsIPqty
                                .Where(i => i.ipQuantity <= A3ipQuantity)
                                .OrderByDescending(or => or.ipQuantity)
                                .FirstOrDefault();
                        }

                        if (_recordFilteredByIpQty != null)
                        {
                            pimResponseData.RemoveAll(s =>
                                !string.IsNullOrEmpty(s.productType)
                                && s.productType.ToUpper() == "FEATURE"
                                && s.productDetail2 == "IP BLOCK"
                                && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                                && s.hasErrors == false
                                && s.index != _recordFilteredByIpQty.index
                            );
                        }
                    }
                    else
                    {
                        pimResponseData.RemoveAll(s =>
                            !string.IsNullOrEmpty(s.productType)
                            && s.productType.ToUpper() == "FEATURE"
                            && s.productDetail2 == "IP BLOCK"
                            && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && s.hasErrors == false
                        );
                    }

                    //3. Find Installation ProductAlias=null
                    var _multipleRecordsInstallation = pimResponseData
                        .Where(r =>
                            !string.IsNullOrEmpty(r.productType)
                            && r.productType.ToUpper() == "SERVICE"
                            && r.productDetail2 == "INSTALLATION"
                            && r.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && r.hasErrors == false
                        )
                        .ToList();

                    if (_multipleRecordsInstallation != null && _recordFilteredBySpeed != null)
                    {
                        PimProduct _recordFilteredByProductAlias;

                        if (quoteType == QuoteType.OneIntake)
                        {
                            _recordFilteredByProductAlias = _multipleRecordsInstallation
                                .Where(p =>
                                    StringHelper.CompareString(
                                        p.productAlias,
                                        _recordFilteredBySpeed.productAlias,
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                .FirstOrDefault();
                        }
                        else
                        {
                            _recordFilteredByProductAlias = _multipleRecordsInstallation
                                .Where(p => p.productAlias == "N/A")
                                .FirstOrDefault();
                        }

                        if (_recordFilteredByProductAlias == null)
                        {
                            _recordFilteredByProductAlias =
                                _multipleRecordsInstallation.FirstOrDefault();
                        }

                        if (_recordFilteredByProductAlias != null)
                        {
                            pimResponseData.RemoveAll(s =>
                                !string.IsNullOrEmpty(s.productType)
                                && s.productType.ToUpper() == "SERVICE"
                                && s.productDetail2 == "INSTALLATION"
                                && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                                && s.hasErrors == false
                                && s.index != _recordFilteredByProductAlias.index
                            );
                        }
                    }
                    else
                    {
                        pimResponseData.RemoveAll(s =>
                            !string.IsNullOrEmpty(s.productType)
                            && s.productType.ToUpper() == "SERVICE"
                            && s.productDetail2 == "INSTALLATION"
                            && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && s.hasErrors == false
                        );
                    }

                    //4. Find MODEM with selected graniteVendor
                    var _multipleRecordsModem = pimResponseData
                        .Where(r =>
                            !string.IsNullOrEmpty(r.productType)
                            && r.productType.ToUpper() == "EQUIPMENT"
                            && r.productDesc == "MODEM"
                            && r.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && r.hasErrors == false
                        )
                        .ToList();

                    if (_multipleRecordsModem != null && _recordFilteredBySpeed != null)
                    {
                        PimProduct _recordFilteredByProductModem;

                        if (quoteType == QuoteType.OneIntake)
                        {
                            _recordFilteredByProductModem = _multipleRecordsModem
                                .Where(x =>
                                    StringHelper.CompareString(
                                        x.productAlias,
                                        _recordFilteredBySpeed.productAlias,
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                .FirstOrDefault();

                            if (_recordFilteredByProductModem == null)
                            {
                                _recordFilteredByProductModem =
                                    _multipleRecordsModem.FirstOrDefault();
                            }
                        }
                        else
                        {
                            _recordFilteredByProductModem = _multipleRecordsModem.FirstOrDefault();
                        }

                        pimResponseData.RemoveAll(s =>
                            s.productType != null
                            && s.productType.ToUpper() == "EQUIPMENT"
                            && s.productDesc == "MODEM"
                            && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && s.hasErrors == false
                            && s.index != _recordFilteredByProductModem.index
                        );
                    }
                    else
                    {
                        pimResponseData.RemoveAll(s =>
                            s.productType != null
                            && s.productType.ToUpper() == "EQUIPMENT"
                            && s.productDesc == "MODEM"
                            && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && s.hasErrors == false
                        );
                    }

                    var productDescArray = connectedResponse.ProductDesc.Split(
                        ",",
                        StringSplitOptions.TrimEntries
                    );

                    //5 EdgeBoot Bundle :BB - Update externalQuoteLocationProductID and Remove Duplicates
                    #region EdgeBoot Bundle : BB
                    var _edgeBootList = pimResponseData
                        .Where(c =>
                            c.productDesc != null
                            && c.productDesc.Equals(
                                "Managed PDU",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        .ToList();
                    if (_edgeBootList.Count > 0)
                    {
                        var _edgeBootProductDesc = productDescArray
                            .Where(x => IsValidMNSService(x))
                            .FirstOrDefault(); //: ProductDec = Managed Network Services - Essentials||3||a126378yasd
                        var _edgeBootProductID = _edgeBootProductDesc
                            ?.ToString()
                            .Split("||", StringSplitOptions.TrimEntries)
                            .LastOrDefault();
                        _edgeBootList.ForEach(i =>
                            i.externalQuoteLocationProductID = _edgeBootProductID
                        );

                        List<PimProduct> _edgeBootGroupByPT = _edgeBootGroupByPT = _edgeBootList
                            .OrderBy(e => e.productType)
                            .ToList();
                        var _remove = _edgeBootList.Except(_edgeBootGroupByPT.ToList());
                        foreach (var item in _remove)
                            pimResponseData.RemoveAll(s =>
                                s.productDesc != null
                                && s.productDesc.ToUpper() == "MANAGED PDU"
                                && s.callerQueryId == item.callerQueryId
                            );
                    }
                    #endregion

                    var service =
                        productDescArray // E.g. "productDesc": "Managed Network Services - Essentials||b9MD20000008yMamao",
                            .Where(x => IsValidMNSService(x))
                            .FirstOrDefault()
                            ?.Split("||", StringSplitOptions.TrimEntries)
                            .ToList()[0] ?? "";

                    var productDescDetails =
                        productDescArray.Length > 0
                            ? productDescArray[0]
                                .Split("||", StringSplitOptions.TrimEntries)
                                .ToList()
                            : new List<string>();
                    isManagedNetworkService =
                        productDescDetails.Count > 0
                        && (
                            StringHelper.CompareString(
                                productDescDetails[0].Replace(" ", ""),
                                "ManagedNetworkServices-Enhanced",
                                StringHelper.ComparisonType.Equals
                            )
                            || StringHelper.CompareString(
                                productDescDetails[0].Replace(" ", ""),
                                "ManagedNetworkServices-Essentials",
                                StringHelper.ComparisonType.Equals
                            )
                        );

                    // US # 123242
                    // BB + MNS Enhanced   - return port rate if >2 other wise zero out charges
                    // BB + MNS Essentials - return port rate if >1 other wise zero out charges
                    var ipQuantity =
                        (
                            productDescDetails.Count > 1
                            && int.TryParse(productDescDetails[1], out var temp)
                            && temp >= 0
                        )
                            ? temp
                            : 0;

                    isRequiredIpQuantity =
                        productDescDetails.Count > 0
                        && (
                            (
                                StringHelper.CompareString(
                                    productDescDetails[0].Replace(" ", ""),
                                    "ManagedNetworkServices-Enhanced",
                                    StringHelper.ComparisonType.Equals
                                ) && !(ipQuantity > 2)
                            )
                            || (
                                StringHelper.CompareString(
                                    productDescDetails[0].Replace(" ", ""),
                                    "ManagedNetworkServices-Essentials",
                                    StringHelper.ComparisonType.Equals
                                ) && !(ipQuantity > 1)
                            )
                        );

                    var _gdnList = pimResponseData
                        .Where(c =>
                            c.productCodeDesc != null
                            && c.productCodeDesc.Equals(
                                service,
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        .ToList();
                    if (_gdnList.Count > 0)
                    {
                        var _gdnProductDesc = productDescArray
                            .Where(x =>
                                x.Contains(
                                    "Managed Network Services",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .FirstOrDefault(); //: ProductDec = Managed Network Services - Essentials||3||a126378yasd
                        var _installArray = pimResponseData
                            .Where(x =>
                                x.callerQueryId.Contains(
                                    "MNS-Install",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .ToList();
                        var _gdnProductID = _gdnProductDesc
                            .ToString()
                            .Split("||", StringSplitOptions.TrimEntries)
                            .LastOrDefault();

                        _gdnList.ForEach(i => i.externalQuoteLocationProductID = _gdnProductID);
                        _installArray.ForEach(i =>
                            i.externalQuoteLocationProductID = _gdnProductID
                        );

                        var _gdnByPT = _gdnList.OrderBy(e => e.productType).ToList();
                        var _remove = _gdnList.Except(_gdnByPT.ToList());
                        foreach (var item in _remove)
                            pimResponseData.RemoveAll(s =>
                                s.productCodeDesc != null
                                && s.productCodeDesc.Equals(
                                    service,
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                && s.callerQueryId == item.callerQueryId
                            );
                    }

                    #endregion

                    #region Currency Exchange

                    if (
                        pimResponseData.Any(x =>
                            x.currency.Equals(
                                CurrencyTypeEnum.CAD.ToString(),
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        ) && quoteCurrencyType.Equals(CurrencyTypeEnum.USD.ToString())
                    )
                    {
                        decimal cadToUsdRate = await _currencyRepository.GetCADToUSDRate();
                        if (cadToUsdRate > 0)
                        {
                            foreach (
                                var item in pimResponseData.Where(x =>
                                    x.currency.Equals(
                                        CurrencyTypeEnum.CAD.ToString(),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            {
                                if (item.price != null && item.price > 0)
                                {
                                    item.price = item.price / ((float)cadToUsdRate);
                                }

                                if (item.price_wholesale != null && item.price_wholesale > 0)
                                {
                                    item.price_wholesale =
                                        item.price_wholesale / ((float)cadToUsdRate);
                                }

                                if (item.price_Channel_Rate != null && item.price_Channel_Rate > 0)
                                {
                                    item.price_Channel_Rate =
                                        item.price_Channel_Rate / ((float)cadToUsdRate);
                                }
                            }
                        }
                    }

                    #endregion

                    #region Zero out Installation Charges for terms - MTM, 3, 4 and 5 years

                    var filteredInstallationRecords = pimResponseData
                        .Where(item =>
                            !string.IsNullOrEmpty(item.productDetail2)
                            && !string.IsNullOrEmpty(item.contractTerm)
                            && StringHelper.CompareString(
                                item.productDetail2,
                                "INSTALLATION",
                                StringHelper.ComparisonType.Equals
                            )
                            && (
                                StringHelper.CompareString(
                                    item.contractTerm,
                                    "3",
                                    StringHelper.ComparisonType.Contains
                                )
                                || StringHelper.CompareString(
                                    item.contractTerm,
                                    "4",
                                    StringHelper.ComparisonType.Contains
                                )
                                || StringHelper.CompareString(
                                    item.contractTerm,
                                    "5",
                                    StringHelper.ComparisonType.Contains
                                )
                                || StringHelper.CompareString(
                                    item.contractTerm,
                                    "MTM",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                        )
                        .ToList();

                    if (filteredInstallationRecords.Any())
                    {
                        foreach (var item in filteredInstallationRecords)
                        {
                            if (HelperClass.NotNull(item.price) && item.price.Value > 0)
                            {
                                item.price = 0;
                            }

                            if (
                                HelperClass.NotNull(item.price_wholesale)
                                && item.price_wholesale.Value > 0
                            )
                            {
                                item.price_wholesale = 0;
                            }

                            if (
                                HelperClass.NotNull(item.price_Channel_Rate)
                                && item.price_Channel_Rate.Value > 0
                            )
                            {
                                item.price_Channel_Rate = 0;
                            }
                        }
                    }

                    #endregion

                    #region Zero out charges of Edgeboot & Edgeboot Port(based on IpQuantity) records.

                    var edgebootRecords = pimResponseData
                        .Where(item =>
                            !string.IsNullOrEmpty(item.productCodeDesc)
                            && StringHelper.CompareString(
                                item.productCodeDesc,
                                "edgeboot",
                                StringHelper.ComparisonType.Contains
                            )
                        )
                        .ToList();

                    if (edgebootRecords.Any())
                    {
                        foreach (var item in edgebootRecords)
                        {
                            bool isEdgebootRecord =
                                StringHelper.CompareString(
                                    item.productCodeDesc,
                                    "edgeboot",
                                    StringHelper.ComparisonType.Equals
                                )
                                || StringHelper.CompareString(
                                    item.productCodeDesc,
                                    "edgeboot+",
                                    StringHelper.ComparisonType.Equals
                                );
                            bool isEdgebootPortRecord = StringHelper.CompareString(
                                item.productCodeDesc,
                                "edgeboot Port",
                                StringHelper.ComparisonType.Equals
                            );

                            if (
                                isEdgebootRecord
                                || (
                                    isEdgebootPortRecord
                                    && isManagedNetworkService
                                    && isRequiredIpQuantity
                                )
                            )
                            {
                                if (HelperClass.NotNull(item.price) && item.price.Value > 0)
                                {
                                    item.price = 0;
                                }

                                if (
                                    HelperClass.NotNull(item.price_wholesale)
                                    && item.price_wholesale.Value > 0
                                )
                                {
                                    item.price_wholesale = 0;
                                }

                                if (
                                    HelperClass.NotNull(item.price_Channel_Rate)
                                    && item.price_Channel_Rate.Value > 0
                                )
                                {
                                    item.price_Channel_Rate = 0;
                                }
                            }
                        }
                    }

                    #endregion

                    #region Walmart Access Vendor Name Coding

                    if (
                        pimResponseData.Any(x =>
                            StringHelper.CompareString(
                                x.productAlias,
                                "Tenant Broadband Access",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                    )
                    {
                        foreach (
                            var item in pimResponseData.Where(x =>
                                StringHelper.CompareString(
                                    x.vendorName,
                                    "Granite",
                                    StringHelper.ComparisonType.Equals
                                )
                                && (
                                    StringHelper.CompareString(
                                        x.productDetail1,
                                        "SERVICE ACTIVATION",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    || StringHelper.CompareString(
                                        x.productDetail1,
                                        "MONTHLY SERVICE",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    || StringHelper.CompareString(
                                        x.productDetail2,
                                        "IP BLOCK",
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                            )
                        )
                        {
                            item.vendorName = "Walmart Access";
                            item.productAlias = "Tenant Broadband Access";
                        }
                    }

                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteRequestLocationProductID,
                            pimResponseData,
                            null,
                            HasPartnerResponse: quoteType != QuoteType.OneIntake
                            && quoteType != QuoteType.QuoteUpdate
                                ? true
                                : false
                        )
                    );

                    pimResponse.data = pimResponseData.ToArray();
                }
                else
                {
                    pimResponse = null;
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );

                    //Update status : see Parent Method for ProductID:ErrorPIM
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductID,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (6e41dee9-e12f-48df-a1f9-769edade88a4) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductID,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (34131a7c-ad67-4630-8893-3a11b3bda9c5) Exception: {ex.Message}"
                );
            }

            return pimResponse;
        }

        /// <summary>
        /// Queries the PIM API for broadband products and processes the response for ATT business rules.
        /// </summary>
        /// <param name="quoteBusinessUnit">The quote business unit.</param>
        /// <param name="quoteCurrencyType">The Currency Type, CAD or USD, that the Quote requested</param>
        /// <param name="quoteRequestLocationProductID">The quote request location product ID.</param>
        /// <param name="connectedResponse">The Connected2Fiber response DTO.</param>
        /// <param name="_pimSearchList">The list of PIM search objects.</param>
        /// <param name="quoteType">The Quote Type ENUM</param>
        /// <returns>A PimResponse object containing the filtered PIM data based on ATT business rules.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Filters the PIM response data based on ATT business rules.
        /// 2. Saves the request and response data to the database.
        /// 3. Updates the quote detail status based on the success or failure of the PIM API call.
        /// </remarks>
        public async Task<PimResponse> QueryForBB_ProcessResponse_BB_ATT(
            string quoteBusinessUnit,
            string quoteCurrencyType,
            int quoteRequestLocationProductID,
            Connected2FiberResponseDto connectedResponse,
            List<PimSearch> _pimSearchList,
            QuoteType quoteType = QuoteType.A3
        )
        {
            PimResponse pimResponse = null;
            int RequestDbId;
            decimal _CarrierMaxDownloadSpeedInKbps;
            decimal _CarrierMaxUploadSpeedInKbps;
            decimal? A3DownloadSpeedInKbps = null;
            decimal? A3UploadSpeedInKbps = null;
            int? A3ipQuantity = null;
            string graniteProductAlias = "N/A"; //default for Null we grt from Pim
            string grtVendorDecidedWhenMultipleVendorExist = string.Empty;
            bool isManagedNetworkService = false;
            bool isRequiredIpQuantity = false;

            try
            {
                //1. Filter variables : A4 Speeds, IpQuantity , ProductAlias
                //Rule: Pick the circuit speed from PIM response that is less than or equal to maximum speed offered by the carrier
                _CarrierMaxDownloadSpeedInKbps =
                    connectedResponse.CarrierMaxDownloadSpeedInKbps != null
                        ? Convert.ToDecimal(connectedResponse.CarrierMaxDownloadSpeedInKbps)
                        : 9999999999;
                _CarrierMaxUploadSpeedInKbps =
                    connectedResponse.CarrierMaxUploadSpeedInKbps != null
                        ? Convert.ToDecimal(connectedResponse.CarrierMaxUploadSpeedInKbps)
                        : 9999999999;

                //Rule: Pick the circuit speed from PIM response that is Greater than or equal to speed asked by A3
                string strConvertSpeedDownload = !string.IsNullOrEmpty(
                    connectedResponse.DownloadCircuitSpeedinMbps.ToString()
                )
                    ? ConvertToKBPS(connectedResponse.DownloadCircuitSpeedinMbps.ToString())
                    : string.Empty;

                string strConvertSpeedUpload = !string.IsNullOrEmpty(
                    connectedResponse.UploadCircuitSpeedinMbps.ToString()
                )
                    ? ConvertToKBPS(connectedResponse.UploadCircuitSpeedinMbps.ToString())
                    : string.Empty;

                if (quoteType != QuoteType.Epik)
                {
                    A3DownloadSpeedInKbps = Convert.ToDecimal(strConvertSpeedDownload); //connectedResponse.DownloadCircuitSpeedinMbps * 1024;
                    A3UploadSpeedInKbps = Convert.ToDecimal(strConvertSpeedUpload); // connectedResponse.UploadCircuitSpeedinMbps * 1024;
                }

                A3ipQuantity = connectedResponse.A3IpQuantity;
                graniteProductAlias = string.IsNullOrEmpty(connectedResponse.GraniteProductAlias)
                    ? graniteProductAlias
                    : connectedResponse.GraniteProductAlias;

                #region Get RequestID
                //2.Request Saving
                List<int> _partnerResponseLocationProductID = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                //2.1Request is saving for only unique locationProductId
                RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _partnerResponseLocationProductID,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _logger.LogInformation(
                    "Pim Request JSON of BB ATT {0}",
                    quoteRequestLocationProductID.ToString()
                );
                pimResponse = await ConnectPIMApi(_pimSearchList, true, quoteBusinessUnit);

                //4 PIM API Response
                #region Process for Response
                if (pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = pimResponse.data.ToList();
                    grtVendorDecidedWhenMultipleVendorExist = pimResponseData
                        .FirstOrDefault()
                        .vendorName.ToUpper(); //By Default: When single vendor exists
                    #region RuleNo_BB002
                    pimResponseData.RemoveAll(s =>
                        !string.IsNullOrEmpty(s.productAlias) && s.productAlias == "Teleworker"
                    );
                    pimResponseData.RemoveAll(s =>
                        !string.IsNullOrEmpty(s.productAlias)
                        && s.productAlias.Equals(
                            "EPIK Wireline Access",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    );
                    if (quoteType != QuoteType.QuoteUpdate && quoteType != QuoteType.OneIntake)
                        pimResponseData.RemoveAll(c => c.productAlias != graniteProductAlias);

                    //1. Find Right min speed - MRC
                    if (quoteType == QuoteType.Epik)
                    {
                        // Lowest Cost for EPIK
                        var cheapestRecord = pimResponseData
                            .Where(r =>
                                !string.IsNullOrEmpty(r.productType)
                                && r.productType.ToUpper() == "SERVICE"
                                && r.productDetail2 == "MONTHLY SERVICE"
                                && r.hasErrors == false
                            )
                            .OrderBy(x => x.price)
                            .FirstOrDefault();

                        if (cheapestRecord != null)
                        {
                            pimResponseData.RemoveAll(r =>
                                !string.IsNullOrEmpty(r.productType)
                                && r.productType.ToUpper() == "SERVICE"
                                && r.productDetail2 == "MONTHLY SERVICE"
                                && r.pricingId != cheapestRecord.pricingId
                            );
                        }
                    }
                    else if (quoteType == QuoteType.OneIntake || quoteType == QuoteType.QuoteUpdate)
                    {
                        var monthlyRecord = pimResponseData
                            .Where(r =>
                                !string.IsNullOrEmpty(r.productType)
                                && r.productType.ToUpper() == "SERVICE"
                                && r.productDetail2 == "MONTHLY SERVICE"
                                && r.downloadSpeedInKbps == A3DownloadSpeedInKbps
                                && r.hasErrors == false
                            )
                            .FirstOrDefault();

                        // Remove other MRC
                        if (monthlyRecord != null)
                        {
                            pimResponseData.RemoveAll(x =>
                                !string.IsNullOrEmpty(x.productType)
                                && x.productType.ToUpper() == "SERVICE"
                                && x.productDetail2 == "MONTHLY SERVICE"
                                && x.index != monthlyRecord.index
                            );
                        }
                        else
                        {
                            // Single Error record for reporting it back to A3 - Requested MRC record not found.
                            var errorRecord = pimResponseData
                                .Where(x =>
                                    !string.IsNullOrEmpty(x.productType)
                                    && x.productType.ToUpper() == "SERVICE"
                                    && x.productDetail2 == "MONTHLY SERVICE"
                                    && x.hasErrors == true
                                )
                                .FirstOrDefault();

                            pimResponseData.RemoveAll(x =>
                                !string.IsNullOrEmpty(x.productType)
                                && x.productType.ToUpper() == "SERVICE"
                                && x.productDetail2 == "MONTHLY SERVICE"
                            );

                            if (errorRecord != null && quoteType == QuoteType.QuoteUpdate)
                            {
                                pimResponseData.Add(errorRecord);
                            }
                        }
                    }
                    else
                    {
                        var _multipleRecords = pimResponseData
                            .Where(r =>
                                !string.IsNullOrEmpty(r.productType)
                                && r.productType.ToUpper() == "SERVICE"
                                && r.productDetail2 == "MONTHLY SERVICE"
                                && r.hasErrors == false
                            )
                            .ToList();
                        if (_multipleRecords != null && _multipleRecords.Count() > 0)
                        {
                            var MorethanCarrier = _multipleRecords
                                .Where(c =>
                                    c.downloadSpeedInKbps > _CarrierMaxDownloadSpeedInKbps
                                    && c.uploadSpeedInKbps > _CarrierMaxUploadSpeedInKbps
                                )
                                .ToList();
                            var LessAndEqualthanCarrier = _multipleRecords
                                .Where(c =>
                                    c.downloadSpeedInKbps <= _CarrierMaxDownloadSpeedInKbps
                                    && c.uploadSpeedInKbps <= _CarrierMaxUploadSpeedInKbps
                                )
                                .ToList();

                            // Remove those that have speed more than Carrier offered
                            foreach (var item in MorethanCarrier)
                                pimResponseData.Remove(item);

                            bool blnExistsCarrierSpeedMatch = _multipleRecords.Exists(c =>
                                c.downloadSpeedInKbps <= _CarrierMaxDownloadSpeedInKbps
                                && c.uploadSpeedInKbps <= _CarrierMaxUploadSpeedInKbps
                            );

                            if (blnExistsCarrierSpeedMatch) //Match with MaxCarrierSpeed
                            {
                                _multipleRecords = _multipleRecords
                                    .Where(c =>
                                        c.downloadSpeedInKbps <= _CarrierMaxDownloadSpeedInKbps
                                        && c.uploadSpeedInKbps <= _CarrierMaxUploadSpeedInKbps
                                    )
                                    .ToList();
                            }

                            var _recordFilteredBySpeed = _multipleRecords
                                .Where(r =>
                                    r.productAlias == graniteProductAlias
                                    && r.downloadSpeedInKbps >= A3DownloadSpeedInKbps
                                    && r.uploadSpeedInKbps >= A3UploadSpeedInKbps
                                )
                                .OrderBy(dw => dw.downloadSpeedInKbps)
                                .ThenBy(up => up.uploadSpeedInKbps)
                                .GroupBy(data => data.callerQueryId)
                                .Select(x => x.FirstOrDefault())
                                .ToList()
                                .FirstOrDefault();
                            if (_recordFilteredBySpeed == null)
                            {
                                _recordFilteredBySpeed = _multipleRecords
                                    .Where(r =>
                                        r.productAlias == graniteProductAlias
                                        && r.downloadSpeedInKbps >= A3DownloadSpeedInKbps
                                    )
                                    .OrderBy(dw => dw.downloadSpeedInKbps)
                                    .ThenBy(up => up.uploadSpeedInKbps)
                                    .GroupBy(data => data.callerQueryId)
                                    .Select(x => x.FirstOrDefault())
                                    .ToList()
                                    .FirstOrDefault();

                                //if No greater than or Equal found pick lowest closet rule : Worst Case
                                if (_recordFilteredBySpeed == null)
                                {
                                    _recordFilteredBySpeed = _multipleRecords
                                        .Where(r =>
                                            r.productAlias == graniteProductAlias
                                            && r.downloadSpeedInKbps < A3DownloadSpeedInKbps
                                        )
                                        .OrderByDescending(dw => dw.downloadSpeedInKbps)
                                        .ThenBy(up => up.uploadSpeedInKbps)
                                        .GroupBy(data => data.callerQueryId)
                                        .Select(x => x.FirstOrDefault())
                                        .ToList()
                                        .FirstOrDefault();
                                }
                            }

                            if (_recordFilteredBySpeed != null)
                            {
                                grtVendorDecidedWhenMultipleVendorExist =
                                    _recordFilteredBySpeed.vendorName.ToUpper();

                                pimResponseData
                                    .Where(s =>
                                        !string.IsNullOrEmpty(s.productType)
                                        && s.productType.ToUpper() == "SERVICE"
                                        && s.productDetail2 == "MONTHLY SERVICE"
                                        && s.vendorName.ToUpper()
                                            == grtVendorDecidedWhenMultipleVendorExist
                                        && s.hasErrors == false
                                        && s.index != _recordFilteredBySpeed.index
                                    )
                                    .ToList()
                                    .ForEach(update => update.BBIsAdditionalSpeed = true);
                            }

                            //Remove vendor beside grtVendorDecidedWhenMultipleVendorExist But Not Edgeboot where vendor is edgeboot. Later remove duplicate edgeboot below.
                            pimResponseData.RemoveAll(s =>
                                s.vendorName?.ToUpper() != grtVendorDecidedWhenMultipleVendorExist
                                && s.productDesc?.ToUpper() != "MANAGED PDU"
                                && !string.IsNullOrEmpty(s.productType)
                                && !s.productType.Equals(
                                    "Professional Service",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            );
                        }
                    }

                    //2. Find IP Block IPQuantity - lower than or equal
                    var _multipleRecordsIPqty = pimResponseData
                        .Where(r =>
                            !string.IsNullOrEmpty(r.productType)
                            && r.productType.ToUpper() == "FEATURE"
                            && r.productDetail2 == "IP BLOCK"
                            && r.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && r.hasErrors == false
                        )
                        .ToList();
                    if (_multipleRecordsIPqty != null)
                    {
                        var _recordFilteredByIpQty = _multipleRecordsIPqty
                            .Where(i =>
                                i.productAlias == graniteProductAlias
                                && i.ipQuantity <= A3ipQuantity
                            )
                            .OrderByDescending(or => or.ipQuantity)
                            .FirstOrDefault();

                        if (_recordFilteredByIpQty == null)
                            _recordFilteredByIpQty = _multipleRecordsIPqty
                                .Where(i =>
                                    i.productAlias == graniteProductAlias
                                    && i.ipQuantity >= A3ipQuantity
                                )
                                .OrderBy(or => or.ipQuantity)
                                .FirstOrDefault();

                        if (_recordFilteredByIpQty != null)
                            pimResponseData.RemoveAll(s =>
                                !string.IsNullOrEmpty(s.productType)
                                && s.productType.ToUpper() == "FEATURE"
                                && s.productDetail2 == "IP BLOCK"
                                && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                                && s.hasErrors == false
                                && s.index != _recordFilteredByIpQty.index
                            );
                        else
                            pimResponseData.RemoveAll(s =>
                                !string.IsNullOrEmpty(s.productType)
                                && s.productType.ToUpper() == "FEATURE"
                                && s.productDetail2 == "IP BLOCK"
                                && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                                && s.hasErrors == false
                            );
                    }

                    //3. Find Installation ProductAlias=null
                    var _multipleRecordsIPBlock = pimResponseData
                        .Where(r =>
                            !string.IsNullOrEmpty(r.productType)
                            && r.productType.ToUpper() == "SERVICE"
                            && r.productDetail2 == "INSTALLATION"
                            && r.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && r.hasErrors == false
                        )
                        .ToList();
                    if (_multipleRecordsIPBlock != null)
                    {
                        var _recordFilteredByProductAlias = _multipleRecordsIPBlock
                            .Where(p => p.productAlias == graniteProductAlias)
                            .FirstOrDefault();
                        if (_recordFilteredByProductAlias != null)
                            pimResponseData.RemoveAll(s =>
                                !string.IsNullOrEmpty(s.productType)
                                && s.productType.ToUpper() == "SERVICE"
                                && s.productDetail2 == "INSTALLATION"
                                && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                                && s.hasErrors == false
                                && s.index != _recordFilteredByProductAlias.index
                            );
                        else
                            pimResponseData.RemoveAll(s =>
                                !string.IsNullOrEmpty(s.productType)
                                && s.productType.ToUpper() == "SERVICE"
                                && s.productDetail2 == "INSTALLATION"
                                && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                                && s.hasErrors == false
                            );
                    }

                    //4. Find MODEM with selected graniteVendor
                    var _multipleRecordsModem = pimResponseData
                        .Where(r =>
                            !string.IsNullOrEmpty(r.productType)
                            && r.productType.ToUpper() == "EQUIPMENT"
                            && r.productDesc == "MODEM"
                            && r.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                            && r.hasErrors == false
                        )
                        .ToList();
                    if (_multipleRecordsModem != null)
                    {
                        var _recordFilteredByProductModem = _multipleRecordsModem
                            .Where(p => p.productAlias == graniteProductAlias)
                            .FirstOrDefault();
                        if (_recordFilteredByProductModem != null)
                            pimResponseData.RemoveAll(s =>
                                !string.IsNullOrEmpty(s.productType)
                                && s.productType.ToUpper() == "EQUIPMENT"
                                && s.productDesc == "MODEM"
                                && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                                && s.hasErrors == false
                                && s.index != _recordFilteredByProductModem.index
                            );
                        else
                            pimResponseData.RemoveAll(s =>
                                !string.IsNullOrEmpty(s.productType)
                                && s.productType.ToUpper() == "EQUIPMENT"
                                && s.productDesc == "MODEM"
                                && s.vendorName.ToUpper() == grtVendorDecidedWhenMultipleVendorExist
                                && s.hasErrors == false
                            );
                    }

                    var productDescArray = connectedResponse.ProductDesc.Split(
                        ",",
                        StringSplitOptions.TrimEntries
                    );
                    //5 EdgeBoot Bundle :BB
                    #region EdgeBoot Bundle : BB
                    var _edgeBootList = pimResponseData
                        .Where(c =>
                            c.productDesc != null
                            && c.productDesc.Equals(
                                "Managed PDU",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        .ToList();
                    if (_edgeBootList.Count > 0)
                    {
                        var _edgeBootProductDesc = productDescArray
                            .Where(x => IsValidMNSService(x))
                            .FirstOrDefault(); //: ProductDec = Managed Network Services - Essentials||3||a126378yasd
                        var _edgeBootProductID = _edgeBootProductDesc
                            ?.ToString()
                            .Split("||", StringSplitOptions.TrimEntries)
                            .LastOrDefault();
                        _edgeBootList.ForEach(i =>
                            i.externalQuoteLocationProductID = _edgeBootProductID
                        );

                        //Additional: when multiple vendor exists then edgeboots: Mainline and Equipement will be duplicates. Remove duplicates
                        var _edgeBootGroupByPT = _edgeBootList
                            .GroupBy(e => e.productType)
                            .Select(x => x.FirstOrDefault())
                            .ToList();
                        var _remove = _edgeBootList.Except(_edgeBootGroupByPT.ToList());
                        foreach (var item in _remove)
                            pimResponseData.RemoveAll(s =>
                                s.productDesc.ToUpper() == "MANAGED PDU"
                                && s.callerQueryId == item.callerQueryId
                            );
                    }
                    #endregion

                    var service =
                        productDescArray // E.g. "productDesc": "Managed Network Services - Essentials||b9MD20000008yMamao"
                            .Where(x => IsValidMNSService(x))
                            .FirstOrDefault()
                            ?.Split("||", StringSplitOptions.TrimEntries)
                            .ToList()[0] ?? "";

                    var productDescDetails =
                        productDescArray.Length > 0
                            ? productDescArray[0]
                                .Split("||", StringSplitOptions.TrimEntries)
                                .ToList()
                            : new List<string>();
                    isManagedNetworkService =
                        productDescDetails.Count > 0
                        && (
                            StringHelper.CompareString(
                                productDescDetails[0].Replace(" ", ""),
                                "ManagedNetworkServices-Enhanced",
                                StringHelper.ComparisonType.Equals
                            )
                            || StringHelper.CompareString(
                                productDescDetails[0].Replace(" ", ""),
                                "ManagedNetworkServices-Essentials",
                                StringHelper.ComparisonType.Equals
                            )
                        );

                    // US # 123242
                    // BB + MNS Enhanced   - return port rate if >2 other wise zero out charges
                    // BB + MNS Essentials - return port rate if >1 other wise zero out charges
                    var ipQuantity =
                        (
                            productDescDetails.Count > 1
                            && int.TryParse(productDescDetails[1], out var temp)
                            && temp >= 0
                        )
                            ? temp
                            : 0;

                    isRequiredIpQuantity =
                        productDescDetails.Count > 0
                        && (
                            (
                                StringHelper.CompareString(
                                    productDescDetails[0].Replace(" ", ""),
                                    "ManagedNetworkServices-Enhanced",
                                    StringHelper.ComparisonType.Equals
                                ) && !(ipQuantity > 2)
                            )
                            || (
                                StringHelper.CompareString(
                                    productDescDetails[0].Replace(" ", ""),
                                    "ManagedNetworkServices-Essentials",
                                    StringHelper.ComparisonType.Equals
                                ) && !(ipQuantity > 1)
                            )
                        );

                    var _gdnList = pimResponseData
                        .Where(c =>
                            c.productCodeDesc != null
                            && c.productCodeDesc.Equals(
                                service,
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        .ToList();
                    if (_gdnList.Count > 0)
                    {
                        var _gdnProductDesc = productDescArray
                            .Where(x =>
                                x.Contains(
                                    "Managed Network Services",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .FirstOrDefault(); //: ProductDec = Managed Network Services - Essentials||3||a126378yasd
                        var _installArray = pimResponseData
                            .Where(x =>
                                x.callerQueryId.Contains(
                                    "MNS-Install",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .ToList();
                        var _gdnProductID = _gdnProductDesc
                            .ToString()
                            .Split("||", StringSplitOptions.TrimEntries)
                            .LastOrDefault();
                        _gdnList.ForEach(i => i.externalQuoteLocationProductID = _gdnProductID);
                        _installArray.ForEach(i =>
                            i.externalQuoteLocationProductID = _gdnProductID
                        );

                        //Additional: when multiple vendor exists then edgeboots: Mainline and Equipement will be duplicates. Remove duplicates
                        var _gdnByPT = _gdnList
                            .GroupBy(e => e.productType)
                            .Select(x => x.FirstOrDefault())
                            .ToList();
                        var _remove = _gdnList.Except(_gdnByPT.ToList());
                        foreach (var item in _remove)
                            pimResponseData.RemoveAll(s =>
                                s.productCodeDesc.Equals(
                                    service,
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                && s.callerQueryId == item.callerQueryId
                            );
                    }

                    #endregion

                    #region Currency Exchange

                    if (
                        pimResponseData.Any(x =>
                            x.currency.Equals(
                                CurrencyTypeEnum.CAD.ToString(),
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        ) && quoteCurrencyType.Equals(CurrencyTypeEnum.USD.ToString())
                    )
                    {
                        decimal cadToUsdRate = await _currencyRepository.GetCADToUSDRate();
                        if (cadToUsdRate > 0)
                        {
                            foreach (
                                var item in pimResponseData.Where(x =>
                                    x.currency.Equals(
                                        CurrencyTypeEnum.CAD.ToString(),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            {
                                if (item.price != null && item.price > 0)
                                {
                                    item.price = item.price / ((float)cadToUsdRate);
                                }

                                if (item.price_wholesale != null && item.price_wholesale > 0)
                                {
                                    item.price_wholesale =
                                        item.price_wholesale / ((float)cadToUsdRate);
                                }

                                if (item.price_Channel_Rate != null && item.price_Channel_Rate > 0)
                                {
                                    item.price_Channel_Rate =
                                        item.price_Channel_Rate / ((float)cadToUsdRate);
                                }
                            }
                        }
                    }

                    #endregion


                    #region Zero out Installation Charges for terms - MTM, 3, 4 and 5 years

                    var filteredInstallationRecords = pimResponseData
                        .Where(item =>
                            !string.IsNullOrEmpty(item.productDetail2)
                            && !string.IsNullOrEmpty(item.contractTerm)
                            && StringHelper.CompareString(
                                item.productDetail2,
                                "INSTALLATION",
                                StringHelper.ComparisonType.Equals
                            )
                            && (
                                StringHelper.CompareString(
                                    item.contractTerm,
                                    "3",
                                    StringHelper.ComparisonType.Contains
                                )
                                || StringHelper.CompareString(
                                    item.contractTerm,
                                    "4",
                                    StringHelper.ComparisonType.Contains
                                )
                                || StringHelper.CompareString(
                                    item.contractTerm,
                                    "5",
                                    StringHelper.ComparisonType.Contains
                                )
                                || StringHelper.CompareString(
                                    item.contractTerm,
                                    "MTM",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                        )
                        .ToList();

                    if (filteredInstallationRecords.Any())
                    {
                        foreach (var item in filteredInstallationRecords)
                        {
                            if (HelperClass.NotNull(item.price) && item.price.Value > 0)
                            {
                                item.price = 0;
                            }

                            if (
                                HelperClass.NotNull(item.price_wholesale)
                                && item.price_wholesale.Value > 0
                            )
                            {
                                item.price_wholesale = 0;
                            }

                            if (
                                HelperClass.NotNull(item.price_Channel_Rate)
                                && item.price_Channel_Rate.Value > 0
                            )
                            {
                                item.price_Channel_Rate = 0;
                            }
                        }
                    }

                    #endregion

                    #region Zero out charges of edgeboot records

                    var edgebootRecords = pimResponseData
                        .Where(item =>
                            !string.IsNullOrEmpty(item.productCodeDesc)
                            && StringHelper.CompareString(
                                item.productCodeDesc,
                                "edgeboot",
                                StringHelper.ComparisonType.Contains
                            )
                        )
                        .ToList();

                    if (edgebootRecords.Any())
                    {
                        foreach (var item in edgebootRecords)
                        {
                            bool isEdgebootRecord =
                                StringHelper.CompareString(
                                    item.productCodeDesc,
                                    "edgeboot",
                                    StringHelper.ComparisonType.Equals
                                )
                                || StringHelper.CompareString(
                                    item.productCodeDesc,
                                    "edgeboot+",
                                    StringHelper.ComparisonType.Equals
                                );
                            bool isEdgebootPortRecord = StringHelper.CompareString(
                                item.productCodeDesc,
                                "edgeboot Port",
                                StringHelper.ComparisonType.Equals
                            );

                            if (
                                isEdgebootRecord
                                || (
                                    isEdgebootPortRecord
                                    && isManagedNetworkService
                                    && isRequiredIpQuantity
                                )
                            )
                            {
                                if (HelperClass.NotNull(item.price) && item.price.Value > 0)
                                {
                                    item.price = 0;
                                }

                                if (
                                    HelperClass.NotNull(item.price_wholesale)
                                    && item.price_wholesale.Value > 0
                                )
                                {
                                    item.price_wholesale = 0;
                                }

                                if (
                                    HelperClass.NotNull(item.price_Channel_Rate)
                                    && item.price_Channel_Rate.Value > 0
                                )
                                {
                                    item.price_Channel_Rate = 0;
                                }
                            }
                        }
                    }

                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteRequestLocationProductID,
                            pimResponseData,
                            null,
                            HasPartnerResponse: quoteType != QuoteType.OneIntake
                            && quoteType != QuoteType.QuoteUpdate
                                ? true
                                : false
                        )
                    );

                    //Update status : see Parent Method for ProductID:CompletedPIM, ProductandPricingPending
                }
                else
                {
                    pimResponse = null;
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );

                    //Update status : see Parent Method for ProductID:ErrorPIM
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductID,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8916d118-f42c-4c68-9792-1f1beeb6002b) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductID,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (78fb3d06-ae45-4fb1-94c9-83402b1fab35) Exception: {ex.Message}"
                );
            }

            return pimResponse;
        }
                #endregion

        #region GRANITE GRID
        /// /// <summary>
        /// This method is used to get the PIM (Price Information Management) search record for grid activation.
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The product ID from the partner's response location.</param>
        /// <param name="_A3Term">The term from A3/Salesforce.</param>
        /// <param name="_A3AccessType">The access type from A3/Salesforce.</param>
        /// <param name="countPimCallId">The count of PIM call ID. Default value is 0.</param>
        /// <param name="productDesc">For DIA etc</param>
        /// <returns>
        /// Returns a new instance of PimSearch with the specified parameters.
        /// </returns>
        /// <remarks>
        /// A3AccessType : FE TAIL or GE TAIL
        /// </remarks>
        public PimSearch GetPIMSearchRecord_GridActivation(
            string PartnerResponseLocationProductID,
            string _A3Term,
            string _A3AccessType,
            int countPimCallId = 0,
            string productDesc = ""
        )
        {
            //1. Activation
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "ACCESS",
                ProductType = "SERVICE",
                ProductGroup = "LAYER 3",
                AccessType = _A3AccessType,
                ProductDesc = productDesc,
                ProductDetail1 = "SERVICE ACTIVATION",
                ProductCodeDesc = "ACTIVATION",
                VendorName = "Granite",
                ContractTerm = _A3Term,
            };
        }

        /// <summary>
        /// Generates a PimSearch object with the specified parameters for a monthly service.
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The partner response location product ID.</param>
        /// <param name="_A3Term">The contract term for the service.</param>
        /// <param name="countPimCallId">The count of PIM call IDs (optional, default is 0).</param>
        /// <param name="providerName">providerName for Provider specific logic</param>
        /// <param name="productType">For BB and DIA primarily</param>
        /// <returns>A PimSearch object with the specified parameters for a monthly service.</returns>
        public PimSearch GetPIMSearchRecord_WalmartMonthlyService(
            string PartnerResponseLocationProductID,
            string _A3Term,
            int countPimCallId,
            string providerName,
            string productType = "",
            decimal speed = 0.0M
        )
        {
            //2. MRC : Monthly Service
            PimSearch monthlyRecord = new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "ACCESS",
                ProductType = "SERVICE",
                ProductGroup = "LAYER 3",
                ProductDesc = "DIA",
                ProductDetail1 = "MONTHLY SERVICE",
                VendorName = "Granite",
                ContractTerm = _A3Term,
            };

            if (
                StringHelper.CompareString(
                    providerName,
                    "Walmart ISP",
                    StringHelper.ComparisonType.Equals
                )
            )
            {
                monthlyRecord.AccessType = "FE";
                monthlyRecord.ProductAlias = "Walmart DIA";                
            }
            else if (
                StringHelper.CompareString(
                    providerName,
                    "Walmart Access",
                    StringHelper.ComparisonType.Equals
                )
            )
            {
                monthlyRecord.AccessType = "GE TAIL";

                if (
                    StringHelper.CompareString(
                        productType,
                        "BB",
                        StringHelper.ComparisonType.Equals
                    )
                )
                {
                    monthlyRecord.ProductAlias = "Tenant Broadband Access";
                }
                else if (
                    StringHelper.CompareString(
                        productType,
                        "DIA",
                        StringHelper.ComparisonType.Equals
                    )
                )
                {
                    monthlyRecord.ProductAlias = "Tenant Ethernet Access";
                }
            }

            if (
                    StringHelper.CompareString(
                        productType,
                        "DIA",
                        StringHelper.ComparisonType.Equals
                    )
                )
            {
                monthlyRecord.DownloadSpeedInKbps = speed;
                monthlyRecord.UploadSpeedInKbps = speed;
            }

            return monthlyRecord;
        }

        /// <summary>
        /// Generates a PimSearch object with the specified parameters for a monthly service.
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The partner response location product ID.</param>
        /// <param name="_A3Term">The contract term for the service.</param>
        /// <param name="_A3AccessType">The access type for the service.</param>
        /// <param name="_A3DownSpeedInKbps">The speed of the service in Kbps - DownloadSpeed.</param>
        /// <param name="_A3UpSpeedInKbps">The speed of the service in Kbps -UploadSpeed.</param>
        /// <param name="countPimCallId">The count of PIM call IDs (optional, default is 0).</param>
        /// <param name="gridLevelTier">The Tier if it is a GRID BB Product, IE Tier 1 or Tier 2</param>
        /// <param name="providerName">providerName for Provider specific logic</param>
        /// <param name="productAlias">productAlias for Grid</param>
        /// <param name="isBBGrid">Is request for BroadbandGrid</param>
        /// <param name="isBroadbandQuote">Handles Broadband quotes MRC request little differently, no speed on the request</param>
        /// <returns>A PimSearch object with the specified parameters for a monthly service.</returns>
        public PimSearch GetPIMSearchRecord_GridMonthlyService(
            string PartnerResponseLocationProductID,
            string _A3Term,
            string _A3AccessType,
            decimal? _A3DownSpeedInKbps,
            decimal? _A3UpSpeedInKbps,
            int countPimCallId = 0,
            string gridLevelTier = "",
            string providerName = "",
            string productAlias = "",
            bool isBBGrid = false,
            bool isBroadbandQuote = false
        )
        {
            string GraniteVendor = "Granite";

            //2. MRC : Monthly Service
            PimSearch monthlyRecord = new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "ACCESS",
                ProductType = "SERVICE",
                ProductGroup = "LAYER 3",
                AccessType = _A3AccessType,
                ProductDesc = "DIA",
                ProductDetail1 = "MONTHLY SERVICE",
                VendorName = GraniteVendor,
                ContractTerm = _A3Term,
                DownloadSpeedInKbps =
                    !string.IsNullOrEmpty(productAlias)
                    && productAlias.Equals(
                        "Tenant Broadband Access",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? null
                        : _A3DownSpeedInKbps, //exact speed
                UploadSpeedInKbps =
                    !string.IsNullOrEmpty(productAlias)
                    && productAlias.Equals(
                        "Tenant Broadband Access",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? null
                    : _A3UpSpeedInKbps == null ? _A3DownSpeedInKbps
                    : _A3UpSpeedInKbps //: User Story 68390: Serviceability API: Grid Asymmetric speeds : Download speed and upload speed was synching in this pim call. Addition uploadSpeed looked for not sysnced speed.
                ,
            };

            /*
             Grid BB              : Has a 'Tier Level'
             Grid Expansion       : No 'Service Level Tier' and has 'Expansion'
             Grid Proper          : No 'Service Level Tier' and not 'Expansion'
             Walmart Tenant Access:'Provider name' is 'Tenant Access'
             */

            // For Grid BB record
            if (
                !string.IsNullOrEmpty(gridLevelTier)
                && (
                    StringHelper.CompareString(
                        gridLevelTier,
                        "Tier 1",
                        StringHelper.ComparisonType.Equals
                    )
                    || StringHelper.CompareString(
                        gridLevelTier,
                        "Tier 2",
                        StringHelper.ComparisonType.Equals
                    )
                )
            )
            {
                monthlyRecord.ServiceLevelTier = gridLevelTier;
            }

            if (isBBGrid)
            {
                if (isBroadbandQuote)
                {
                    monthlyRecord.DownloadSpeedInKbps = null;
                }

                monthlyRecord.UploadSpeedInKbps = null;
            }

            // For Grid Expansion record
            if (
                StringHelper.CompareString(
                    productAlias,
                    "Expansion",
                    StringHelper.ComparisonType.Contains
                ) && !isBBGrid
            )
            {
                monthlyRecord.ProductAlias = productAlias;
            }

            // For Grid Proper record
            if (
                !StringHelper.CompareString(
                    productAlias,
                    "Expansion",
                    StringHelper.ComparisonType.Contains
                )
                && !isBBGrid
                && StringHelper.CompareString(
                    _A3AccessType,
                    "GE TAIL",
                    StringHelper.ComparisonType.Equals
                )
            )
            {
                monthlyRecord.ProductAlias = "Grid";
            }

            // For Walmart Tenant Access record
            if (
                !string.IsNullOrEmpty(providerName)
                && (
                    providerName.Equals(
                        "Walmart Tenant Access",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                    || providerName.Equals(
                        "Walmart Access",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
            )
            {
                monthlyRecord.ProductCodeDesc = "Tenant Access";
                if (!string.IsNullOrEmpty(productAlias))
                {
                    monthlyRecord.ProductAlias = productAlias;
                }
            }

            return monthlyRecord;
        }

        /// <summary>
        /// Retrieves a PIM search record for a Grid IP Block - Static
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The partner response location product ID.</param>
        /// <param name="_A3Term">The contract term for the IP block.</param>
        /// <param name="_A3AccessType">The access type for the IP block : FE Tail or GE Tail. Standalone Grid it's GE Tail.</param>
        /// <param name="_IPType">productDetail1 that could be either Static or Dynamic  </param>
        /// <param name="countPimCallId">The count of PIM call IDs (optional, default is 0).</param>
        /// <returns>A PimSearch object containing the search record for the Grid IP Block.</returns>
        public PimSearch GetPIMSearchRecord_GridIPBlock(
            string PartnerResponseLocationProductID,
            string _A3Term,
            string _A3AccessType,
            string _IPType,
            int countPimCallId = 0
        )
        {
            //3 IP Block
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "ACCESS",
                ProductType = "FEATURE",
                ProductGroup = "LAYER 3",
                AccessType = _A3AccessType,
                ProductDesc = "DIA",
                ProductDetail1 = _IPType, //STATIC or Dynamic
                ProductDetail2 = "IP BLOCK",

                VendorName = "Granite",
                ContractTerm = _A3Term,
                //IPQuantity : item.A3IpQuantity or lower than this
            };
        }

        /// <summary>
        /// Retrieves a PIM search record for Grid Hosted Voice - ePOTS.
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The partner response location product ID.</param>
        /// <param name="_A3Term">The contract term for the A3 access type.</param>
        /// <param name="countPimCallId">The count of PIM call IDs (optional, default is 0).</param>
        /// <returns>A PimSearch object containing the search record for Grid Hosted Voice - ePOTS.</returns>
        public PimSearch GetPIMSearchRecord_GridHostedVoiceEPOTS(
            string PartnerResponseLocationProductID,
            string _A3Term,
            int countPimCallId = 0
        )
        {
            //4 Grid Hosted Voice - ePOTS
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "VoIP",
                ProductDesc = "Emulated POTS",
                ProductCodeDesc = "Merged Voice - Emulated POTS",
                ProductDetail1 = "Subscriber",
                ProductCode = "VP-BG-EPOTS-002",
                ContractTerm = _A3Term,
                //IPQuantity : item.A3IpQuantity or lower than this
            };
        }

        /// <summary>
        /// Retrieves a PIM search record for a grid voice package device based on the given parameters.
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The partner response location product ID.</param>
        /// <param name="routerPartNumber">The router part number.</param>
        /// <param name="countPimCallId">The count of PIM call IDs (optional, default is 0).</param>
        /// <returns>A PimSearch object containing the search record for the specified grid voice package device.</returns>
        /// <remarks>
        /// This method checks the router part number and creates a PimSearch object with the appropriate product family and details.
        /// If the router part number is "HT812", "HT814", or "HT818", the product family is set to "VOIP" and product detail is set to "DEVICE".
        /// Otherwise, the product family is set to "ACCESS" and product detail is set to "DEVICE".
        /// </remarks>
        public PimSearch GetPIMSearchRecord_GridVoicePackageDevice(
            string PartnerResponseLocationProductID,
            string routerPartNumber,
            int countPimCallId = 0
        )
        {
            if (
                routerPartNumber == "HT812"
                || routerPartNumber == "HT814"
                || routerPartNumber == "HT818"
            )
            {
                return new PimSearch()
                {
                    CallerQueryId = string.Format(
                        "{0}-{1}",
                        PartnerResponseLocationProductID.ToString(),
                        (countPimCallId)
                    ),
                    ProductCode = routerPartNumber,
                    ProductGroup = "RENTAL",
                    ProductFamily = "VOIP",
                    ProductDetail1 = "DEVICE",
                };
            }
            else //if (routerPartNumber == "4243908F1 + 1800001L1" || routerPartNumber == "4243916F1 + 1800001L1")
            {
                return new PimSearch()
                {
                    CallerQueryId = string.Format(
                        "{0}-{1}",
                        PartnerResponseLocationProductID.ToString(),
                        (countPimCallId)
                    ),
                    ProductCodeDesc = routerPartNumber,
                    ProductGroup = "RENTAL",
                    ProductFamily = "ACCESS",
                    ProductDetail1 = "DEVICE",
                };
            }
        }

        /// <summary>
        /// Generates a PimSearch object with specific properties for a GridNetvantaVoicePackageDevice.
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The partner response location product ID.</param>
        /// <param name="countPimCallId">The count of PIM call IDs (optional, default is 0).</param>
        /// <returns>A PimSearch object with the specified properties.</returns>
        public PimSearch GetPIMSearchRecord_GridNetvantaVoicePackageDevice(
            string PartnerResponseLocationProductID,
            int countPimCallId = 0
        )
        {
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductCode = "1700341F1",
                ProductGroup = "RENTAL",
                ProductFamily = "ACCESS",
                ProductDetail1 = "DEVICE",
                ProductDesc = "ROUTER",
                ProductType = "EQUIPMENT",
            };
        }

        /// <summary>
        /// Returns Pim Search records in list
        /// </summary>
        /// <param name="item"></param>
        /// <param name="product"></param>
        /// <returns></returns>
        public async Task<List<PimSearch>> QueryForGRID_GetPIMSearchRecord(
            Connected2FiberResponseDto item,
            Product_DB product
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            await Task.Run(() =>
            {
                int countPimCall = 0;

                var _term = item.Term.ToLower().Contains("mtm")
                    ? item.Term.ToUpper()
                    : string.Concat(item.Term.Trim(), " YR");
                //var _accessTerm =
                string[] grtVendors = item.GraniteVendor.Split('/'); // Implemented for carrier like Alice- that has Granite Mapping vendors as Altice - Suddenlink/ Altice - Cablevision

                //iterate by Vendor
                foreach (var itemGrtVendor in grtVendors)
                {
                    #region If Granite Grid : Do as Acces Type = FE TAIL And Speed = 10M/10M; It is taken as first Preferred Product
                    string strConvertUnit = string.Empty;

                    static string GetProductAlias(string accessType, string productClass)
                    {
                        if (
                            StringHelper.CompareString(
                                accessType,
                                "BB",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                            return null;

                        return StringHelper.CompareString(
                                productClass,
                                "Proper",
                                StringHelper.ComparisonType.Equals
                            )
                                ? "Grid"
                            : StringHelper.CompareString(
                                productClass,
                                "Expansion",
                                StringHelper.ComparisonType.Contains
                            )
                                ? "Grid Expansion"
                            : "";
                    }

                    //1 + 2. Installation + MRC
                    if (
                        StringHelper.CompareString(
                            item.ProviderName,
                            "Walmart",
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    {
                        bool isWalmartISP = StringHelper.CompareString(
                            item.ProviderName,
                            "Walmart ISP",
                            StringHelper.ComparisonType.Equals
                        );
                        item.GraniteAccessType = isWalmartISP ? "FE" : "GE TAIL";

                        if (!isWalmartISP)
                        {
                            listPimSearch.Add(
                                GetPIMSearchRecord_GridActivation(
                                    item.PartnerResponseLocationProductID.ToString(),
                                    _A3Term: _term,
                                    _A3AccessType: item.GraniteAccessType,
                                    countPimCallId: ++countPimCall
                                )
                            );
                        }
                        else
                        {
                            // Walmart ISP - Modem Lookup
                            listPimSearch.Add(
                                new PimSearch
                                {
                                    CallerQueryId =
                                        $"{item.PartnerResponseLocationProductID}-{++countPimCall}",
                                    ProductFamily = "Access",
                                    ProductType = "Equipment",
                                    ProductGroup = "Rental",
                                    AccessType = "N/A",
                                    ProductDesc = "UCPE",
                                    ProductDetail1 = "Device",
                                    ProductCode = "GFLEX-EPIK-4P-LTE",
                                }
                            );
                        }

                        listPimSearch.Add(
                            GetPIMSearchRecord_WalmartMonthlyService(
                                item.PartnerResponseLocationProductID.ToString(),
                                _term,
                                ++countPimCall,
                                item.ProviderName
                            )
                        );

                        if (
                            StringHelper.CompareString(
                                item.ProviderName,
                                "Walmart Access",
                                StringHelper.ComparisonType.Equals
                            )
                            || (
                                StringHelper.CompareString(
                                    item.IpType,
                                    "Static",
                                    StringHelper.ComparisonType.Equals
                                ) && isWalmartISP
                            )
                        )
                        {
                            PimSearch walmartIpSearch = GetPIMSearchRecord_GridIPBlock(
                                item.PartnerResponseLocationProductID.ToString(),
                                _A3Term: _term,
                                _A3AccessType: isWalmartISP ? "N/A" : item.GraniteAccessType,
                                _IPType: item.IpType.ToUpper(),
                                countPimCallId: ++countPimCall
                            );

                            if (isWalmartISP)
                            {
                                walmartIpSearch.ProductAlias = "Walmart DIA";
                            }                            

                            listPimSearch.Add(
                                walmartIpSearch
                            );
                        }
                    }
                    else
                    {
                        item.GraniteAccessType = "GE TAIL";
                        //1. Installation
                        listPimSearch.Add(
                            GetPIMSearchRecord_GridActivation(
                                item.PartnerResponseLocationProductID.ToString(),
                                _A3Term: _term,
                                _A3AccessType: item.GraniteAccessType,
                                countPimCallId: ++countPimCall
                            )
                        );
                        //2. MRC
                        listPimSearch.Add(
                            GetPIMSearchRecord_GridMonthlyService(
                                item.PartnerResponseLocationProductID.ToString(),
                                _A3Term: _term,
                                _A3AccessType: item.GraniteAccessType,
                                _A3DownSpeedInKbps: StringHelper.CompareString(
                                    product.ProductClass,
                                    "Expansion",
                                    StringHelper.ComparisonType.Contains
                                )
                                && !StringHelper.CompareString(
                                    item.AccessType,
                                    "BB",
                                    StringHelper.ComparisonType.Equals
                                )
                                    ? null
                                    : Convert.ToDecimal(item.DownloadCircuitSpeedinMbps) * 1024, //GraniteSpeed : 10M/10M , no syched speed now available e.g 10M/2M
                                _A3UpSpeedInKbps: StringHelper.CompareString(
                                    product.ProductClass,
                                    "Expansion",
                                    StringHelper.ComparisonType.Contains
                                )
                                && !StringHelper.CompareString(
                                    item.AccessType,
                                    "BB",
                                    StringHelper.ComparisonType.Equals
                                )
                                    ? null
                                    : Convert.ToDecimal(item.UploadCircuitSpeedinMbps) * 1024,
                                countPimCallId: ++countPimCall,
                                gridLevelTier: !string.IsNullOrEmpty(product?.GridLevelTier)
                                && StringHelper.CompareString(
                                    item.AccessType,
                                    "BB",
                                    StringHelper.ComparisonType.Equals
                                )
                                && (
                                    StringHelper.CompareString(
                                        product?.GridLevelTier,
                                        "Tier 1",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    || StringHelper.CompareString(
                                        product?.GridLevelTier,
                                        "Tier 2",
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                    ? product.GridLevelTier
                                    : "",
                                productAlias: GetProductAlias(
                                    item.AccessType,
                                    product.ProductClass
                                ),
                                isBBGrid: StringHelper.CompareString(
                                    item.AccessType,
                                    "BB",
                                    StringHelper.ComparisonType.Equals
                                )
                                    && (
                                        StringHelper.CompareString(
                                            product?.GridLevelTier,
                                            "Tier 1",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        || StringHelper.CompareString(
                                            product?.GridLevelTier,
                                            "Tier 2",
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                            )
                        );

                        listPimSearch.Add(
                            GetPIMSearchRecord_GridIPBlock(
                                item.PartnerResponseLocationProductID.ToString(),
                                _A3Term: _term,
                                _A3AccessType: item.GraniteAccessType,
                                _IPType: item.IpType.ToUpper(),
                                countPimCallId: ++countPimCall
                            )
                        );
                    }

                    //4. and 5:  More Look for A3 ProductDesc : e.g: "Grid Voice Package B - Netvanta 3140 - HT814"
                    List<string> _productCode = product
                        .ProductDesc?.Split("-", StringSplitOptions.TrimEntries)
                        .ToList();
                    //Epots: GRID Hosted Voice  - ePOTs And GRID Voice Package - DEVICE
                    if (_productCode != null)
                    {
                        string _routerPartNumber = _productCode.LastOrDefault();
                        listPimSearch.Add(
                            GetPIMSearchRecord_GridHostedVoiceEPOTS(
                                item.PartnerResponseLocationProductID.ToString(),
                                _A3Term: _term,
                                countPimCallId: ++countPimCall
                            )
                        );

                        listPimSearch.Add(
                            GetPIMSearchRecord_GridVoicePackageDevice(
                                item.PartnerResponseLocationProductID.ToString(),
                                _routerPartNumber,
                                countPimCallId: ++countPimCall
                            )
                        );

                        if (
                            (
                                _productCode.FindIndex(x =>
                                    x.Contains("NETVANTA", StringComparison.OrdinalIgnoreCase)
                                ) != -1
                            )
                            && (
                                _routerPartNumber == "HT812"
                                || _routerPartNumber == "HT814"
                                || _routerPartNumber == "HT818"
                            )
                        )
                        {
                            listPimSearch.Add(
                                GetPIMSearchRecord_GridNetvantaVoicePackageDevice(
                                    item.PartnerResponseLocationProductID.ToString(),
                                    countPimCallId: ++countPimCall
                                )
                            );
                        }
                    }
                    #endregion
                } //end for loop
            });

            return listPimSearch;
        }

        /// <summary>
        /// Queries the PIM API for GRID information and updates the quote detail status accordingly.
        /// </summary>
        /// <param name="connectedToFiberBroadbandEvent">An IBBRequest object containing the connected to fiber broadband event information.</param>
        /// <param name="quoteRequestLocationProductId">An integer representing the quote request location product ID.</param>
        /// <param name="product">A Product_DB object containing the product information.</param>
        /// <returns>A Task&lt;PimResponse&gt; object containing the PIM response for the GRID query.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Logs the information about the query.
        /// 2. Updates the quote detail status to ProductandPricingPending.
        /// 3. Retrieves the connected to fiber response list for the given quote request location product ID.
        /// 4. If the response list is not empty, iterates through the list and queries the PIM API for GRID information.
        /// 5. If the response list is empty, updates the quote detail status to NoCarrierFound.
        /// </remarks>
        public async Task<PimResponse> QueryForGRID(
            IBBRequest connectedToFiberBroadbandEvent,
            int quoteRequestLocationProductId,
            Product_DB product
        )
        {
            _logger.LogInformation(
                "QueryForGRID for GRID QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("Grid-PIM", "PIM");
            PimResponse _pimResponse = null;
            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                var _connectFiberResponseList = await _broadbandRepository.GetPIMDetails(
                    quoteRequestLocationProductId
                );

                if (_connectFiberResponseList != null && _connectFiberResponseList.Count > 0)
                {
                    foreach (Connected2FiberResponseDto dto in _connectFiberResponseList) //Only One Iterate : Grid Granite
                    {
                        List<PimSearch> _listPimSearchRecord =
                            await QueryForGRID_GetPIMSearchRecord(dto, product);
                        _pimResponse = await QueryForGRID_ProcessResponse(
                            connectedToFiberBroadbandEvent.QuoteBusinessUnit,
                            quoteRequestLocationProductId,
                            dto,
                            _listPimSearchRecord
                        );
                    }
                }
                else
                {
                    //Update status: NoCarrierFound - no saved of required Data
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoCarrierFound.ToString()
                    );
                }
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);

                throw;
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Queries the PIM API for GRID data and processes the response.
        /// </summary>
        /// <param name="quoteBusinessUnit">The business unit associated with the quote.</param>
        /// <param name="quoteRequestLocationProductID">The location product ID associated with the quote request.</param>
        /// <param name="connectedResponse">The Connected2Fiber response data.</param>
        /// <param name="_pimSearchList">A list of PimSearch objects to be used in the PIM API query.</param>
        /// <returns>A PimResponse object containing the processed PIM API response data.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Get A4 Speeds and IP Quantity from the Connected2Fiber response.
        /// 2. Save the internal service request to the database.
        /// 3. Connect to the PIM API and retrieve the response.
        /// 4. Process the PIM API response, applying various rules and filters.
        /// 5. Save the internal service response to the database.
        /// 6. Update the quote detail status based on the success or failure of the PIM API query.
        /// </remarks>
        public async Task<PimResponse> QueryForGRID_ProcessResponse(
            string quoteBusinessUnit,
            int quoteRequestLocationProductID,
            Connected2FiberResponseDto connectedResponse,
            List<PimSearch> _pimSearchList
        )
        {
            PimResponse pimResponse = null;

            int RequestDbId;
            decimal _CarrierMaxDownloadSpeedInKbps;
            decimal _CarrierMaxUploadSpeedInKbps;
            decimal? A3DownloadSpeedInKbps = null;
            decimal? A3UploadSpeedInKbps = null;
            int? A3ipQuantity = null;

            try
            {
                //1. Get A4 Speeds, IpQuantity
                //Connected2FiberResponseDto connectedResponse = _connectFiberResponseList.FirstOrDefault(); //Supposed to be single record like Comcast/ Verizon etc

                //Rule: Pick the circuit speed from PIM response that is less than or equal to maximum speed offered by the carrier
                _CarrierMaxDownloadSpeedInKbps =
                    connectedResponse.CarrierMaxDownloadSpeedInKbps != null
                        ? Convert.ToDecimal(connectedResponse.CarrierMaxDownloadSpeedInKbps)
                        : 9999999999;
                _CarrierMaxUploadSpeedInKbps =
                    connectedResponse.CarrierMaxUploadSpeedInKbps != null
                        ? Convert.ToDecimal(connectedResponse.CarrierMaxUploadSpeedInKbps)
                        : 9999999999;

                //Rule: Pick the circuit speed from PIM response that is Greater than or equal to speed asked by A3
                string strConvertSpeedDownload = ConvertToKBPS(
                    connectedResponse.DownloadCircuitSpeedinMbps.ToString()
                );
                string strConvertSpeedUpload = ConvertToKBPS(
                    connectedResponse.UploadCircuitSpeedinMbps.ToString()
                );

                A3DownloadSpeedInKbps = Convert.ToDecimal(strConvertSpeedDownload); //connectedResponse.DownloadCircuitSpeedinMbps * 1024;
                A3UploadSpeedInKbps = Convert.ToDecimal(strConvertSpeedUpload); // connectedResponse.UploadCircuitSpeedinMbps * 1024;
                A3ipQuantity = connectedResponse.A3IpQuantity;

                #region Get RequestID
                //2.Request Saving
                List<int> _partnerResponseLocationProductID = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                //2.1Request is saving for only unique locationProductId
                RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _partnerResponseLocationProductID,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _logger.LogInformation(
                    "Pim Request JSON of Grid {0}",
                    quoteRequestLocationProductID.ToString()
                );
                pimResponse = await ConnectPIMApi(_pimSearchList);

                //4 PIM API Response
                #region Process for Response
                if (pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = pimResponse.data.ToList();

                    #region RuleNo_BB001
                    pimResponseData.RemoveAll(s =>
                        !string.IsNullOrEmpty(s.productAlias)
                        && (
                            s.productAlias.Equals(
                                "Teleworker",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            || s.productAlias.Equals(
                                "Tenant Broadband Access",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            || s.productAlias.Equals(
                                "Tenant Ethernet Access",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                    );

                    //1. Find Right min speed - MRC For Grid Expansion & Walmart DIA
                    if (
                        _pimSearchList.Any(x =>
                            StringHelper.CompareString(
                                x.ProductDetail1,
                                "Monthly Service",
                                StringHelper.ComparisonType.Equals
                            )
                            && (
                                StringHelper.CompareString(
                                    x.ProductAlias,
                                    "Grid Expansion",
                                    StringHelper.ComparisonType.Equals
                                )
                                || StringHelper.CompareString(
                                    x.ProductAlias,
                                    "Walmart DIA",
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                        )
                        && pimResponseData.Any(x =>
                            StringHelper.CompareString(
                                x.productDetail1,
                                "Monthly Service",
                                StringHelper.ComparisonType.Equals
                            )
                            && (
                                StringHelper.CompareString(
                                    x.productAlias,
                                    "Grid Expansion",
                                    StringHelper.ComparisonType.Equals
                                )
                                || StringHelper.CompareString(
                                    x.productAlias,
                                    "Walmart DIA",
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                        )
                    )
                    {
                        var multipleGridExpansion = pimResponseData
                            .Where(x =>
                                StringHelper.CompareString(
                                    x.productDetail1,
                                    "Monthly Service",
                                    StringHelper.ComparisonType.Equals
                                )
                                && (
                                    StringHelper.CompareString(
                                        x.productAlias,
                                        "Grid Expansion",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    || StringHelper.CompareString(
                                        x.productAlias,
                                        "Walmart DIA",
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                            )
                            .ToList();

                        if (multipleGridExpansion != null && multipleGridExpansion.Count > 0)
                        {
                            var gridExpansionBySpeed = multipleGridExpansion
                                .Where(s =>
                                    s.downloadSpeedInKbps <= A3DownloadSpeedInKbps
                                    && s.uploadSpeedInKbps <= A3UploadSpeedInKbps
                                )
                                .OrderByDescending(s => s.downloadSpeedInKbps)
                                .ThenByDescending(s => s.uploadSpeedInKbps)
                                .ToList();

                            if (gridExpansionBySpeed != null && gridExpansionBySpeed.Count > 0)
                            {
                                var recordBySpeed = gridExpansionBySpeed.FirstOrDefault();

                                if (recordBySpeed != null)
                                {
                                    pimResponseData.RemoveAll(z =>
                                        StringHelper.CompareString(
                                            z.productDetail1,
                                            "Monthly Service",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && (
                                            StringHelper.CompareString(
                                                z.productAlias,
                                                "Grid Expansion",
                                                StringHelper.ComparisonType.Equals
                                            )
                                            || StringHelper.CompareString(
                                                z.productAlias,
                                                "Walmart DIA",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                        && z.pricingId != recordBySpeed.pricingId
                                    );
                                }
                            }
                            else
                            {
                                pimResponseData.RemoveAll(z =>
                                    StringHelper.CompareString(
                                        z.productDetail1,
                                        "Monthly Service",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && (
                                        StringHelper.CompareString(
                                            z.productAlias,
                                            "Grid Expansion",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        || StringHelper.CompareString(
                                            z.productAlias,
                                            "Walmart DIA",
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                );
                            }
                        }
                    }

                    //2. Find IP Block IPQuantity - lower than or equal
                    #region Filter by IPQuantity - lower than or equal (1,5,16)
                    var _multipleRecordsIPqty = pimResponseData
                        .Where(r =>
                            r.hasErrors == false
                            && StringHelper.CompareString(
                                r.productType,
                                "FEATURE",
                                StringHelper.ComparisonType.Equals
                            )
                            && StringHelper.CompareString(
                                r.productDetail2,
                                "IP BLOCK",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        .ToList();

                    if (_multipleRecordsIPqty != null)
                    {
                        PimProduct _recordFilteredByIpQty = null;

                        if (
                            StringHelper.CompareString(
                                connectedResponse.ProviderName,
                                "Walmart ISP",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        {
                            _recordFilteredByIpQty = _multipleRecordsIPqty
                                .Where(i => i.ipQuantity <= A3ipQuantity && i.productAlias == "Walmart DIA")
                                .OrderByDescending(or => or.ipQuantity)
                                .FirstOrDefault();
                        }
                        else
                        {
                            _recordFilteredByIpQty = _multipleRecordsIPqty
                                .Where(i => i.ipQuantity <= A3ipQuantity && i.productAlias == "N/A")
                                .OrderByDescending(or => or.ipQuantity)
                                .FirstOrDefault();
                        }
                            

                        if (_recordFilteredByIpQty == null)
                        {
                            _recordFilteredByIpQty = _multipleRecordsIPqty
                                .Where(i => i.ipQuantity <= A3ipQuantity)
                                .OrderByDescending(or => or.ipQuantity)
                                .FirstOrDefault();
                        }

                        if (_recordFilteredByIpQty != null)
                        {
                            pimResponseData.RemoveAll(s =>
                                s.productType.ToUpper() == "FEATURE"
                                && s.productDetail2 == "IP BLOCK"
                                && s.hasErrors == false
                                && s.index != _recordFilteredByIpQty.index
                            );

                            if (
                                !string.IsNullOrEmpty(connectedResponse.AccessType)
                                && connectedResponse.AccessType.Equals(
                                    "BB",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                && _recordFilteredByIpQty.productDetail1.Equals(
                                    "STATIC",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                && _recordFilteredByIpQty.ipQuantity == 1
                            )
                            {
                                _recordFilteredByIpQty.price = 0;
                            }
                        }
                    }
                    #endregion
                    //3. Find Installation ProductAlias=null

                    // Duplicate remove
                    //Lastly again if still exists more for same id - For ALL incase
                    {
                        var listCallerQueryID = pimResponseData
                            .GroupBy(s => s.callerQueryId)
                            .ToList();
                        foreach (var itemgroup in listCallerQueryID)
                        {
                            var item = itemgroup.OrderBy(s => s.price).FirstOrDefault();
                            pimResponseData.RemoveAll(i =>
                                i.callerQueryId == item.callerQueryId && i.index != item.index
                            );
                        }
                    }

                    #endregion

                    if (
                        StringHelper.CompareString(
                            connectedResponse.ProviderName,
                            "Walmart",
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    {
                        pimResponseData
                            .Where(x => x.hasErrors == false)
                            .ForEach(v => v.vendorName = connectedResponse.ProviderName);
                    }

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteRequestLocationProductID,
                            pimResponseData,
                            null,
                            HasPartnerResponse: true
                        )
                    );
                    //Update status : QuoteDetailStatus.CompletedPIM commented for CMS : CMS Call to made
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductID,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                }
                else
                {
                    pimResponse = null;
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductID,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductID,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (4dc92c77-f2f8-4daa-804b-369f14522241) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductID,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (eaae2c83-dff3-4df9-8b5a-a90664479ec6) Exception: {ex.Message}"
                );
            }

            return pimResponse;
        }
        #endregion

        #region Direct Products - Equipment, Guardian, Epik

        /// <summary>
        /// Queries the PIM API for equipment information based on the given quoteRequestLocationProductId and product details.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="product">The product details to be used for querying the PIM API.</param>
        /// <returns>A PimResponse object containing the equipment information from the PIM API, or null if an error occurs or no matching equipment is found.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Updates the quote detail status to ProductandPricingPending.
        /// 2. Constructs a PimSearch object based on the product details.
        /// 3. Saves the internal service request to the database.
        /// 4. Connects to the PIM API and retrieves the equipment information.
        /// 5. Processes the PIM API response, filtering and selecting the appropriate equipment.
        /// 6. Saves the internal service response to the database.
        /// 7. Updates the quote detail status based on the PIM API response.
        /// 8. If no errors are found in the PIM API response, continues with CMS invocation.
        /// 9. Handles any exceptions that may occur during the process.
        /// </remarks>
        public async Task<PimResponse> QueryForEquipment(
            int quoteRequestLocationProductId,
            Product_DB product,
            string companyId = ""
        )
        {
            _logger.LogInformation(
                "QueryPIMApi.QueryPIMApiForEquipment QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan childSpan = APM.getChildSpan("Equipment-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                //Todo: CMS calls: Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
                List<PimSearch> _pimSearchList = new();

                var _term =
                    product.Term == null || String.IsNullOrEmpty(product.Term)
                        ? null
                        : string.Concat(product.Term.Trim(), " YR");

                if (product.ProductBillingType.ToUpper() == "MRC")
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = product.QuoteRequestLocationProductId.ToString(),
                            ProductFamily = product.ProductFamily.ToUpper(),
                            ProductType = "EQUIPMENT",
                            ProductGroup = _term == null ? "RENTAL" : "FINANCED",
                            ProductDesc = product.ProductDesc.ToUpper(),
                            ProductDetail1 = product.ProductDetail.ToUpper(),
                            ProductCode = product.ProductCodeDesc, //: partnumber
                            VendorName = product.ProductVendor,
                            ContractTerm = _term,
                        }
                    );
                }
                else if (product.ProductBillingType.ToUpper() == "NRC")
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = product.QuoteRequestLocationProductId.ToString(),
                            ProductFamily = product.ProductFamily.ToUpper(),
                            ProductType = "EQUIPMENT",
                            ProductGroup = "PURCHASED",
                            ProductDesc = product.ProductDesc.ToUpper(),
                            ProductDetail1 = product.ProductDetail.ToUpper(),
                            ProductCode = product.ProductCodeDesc, //: partnumber
                            VendorName = product.ProductVendor,
                            ContractTerm = null,
                        }
                    );
                }

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _logger.LogInformation(
                    "QueryPIMApi.QueryPIMApiForEquipment JSON QuoteRequestLocationProductID {0}",
                    quoteRequestLocationProductId.ToString()
                );

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response Equipment");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    //Default to one selection by cheapeast price
                    var item = pimResponseData.OrderBy(p => p.price).FirstOrDefault();
                    if (pimResponseData.Count() > 1)
                        pimResponseData.RemoveAll(s => s.index != item.index);

                    #region Response Filter
                    //N/A
                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status : CMS Call to made
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );

                    //continue CMS invocation:
                    if (
                        pimResponseData.FirstOrDefault().hasErrors == false
                        && Shared.IsA3OrDev(companyId)
                    )
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ProductandPricingPending.ToString()
                        );
                    }
                    else
                    {
                        _pimResponse = null; // No PimProductID found so no CMS invocation required
                    }
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (4c66005e-b490-4b6e-a00a-7d352be47cdf) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.spanCaptureException(childSpan, ex);
            }
            catch (Exception ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (11990d2d-2377-4a9d-9625-b890fe22c4dc) Exception: {ex.Message}"
                );
                APM.spanCaptureException(childSpan, ex);
            }
            finally
            {
                APM.endSpan(childSpan);
            }
            return _pimResponse;
        }

        /// <summary>
        /// Queries the PIM API for Guardian products and optional services based on the given quoteRequestLocationProductId and product.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The QuoteRequestLocationProductId used to identify the product request.</param>
        /// <param name="product">The Product_DB object containing product information to be used in the PIM API query.</param>
        /// <returns>A PimResponse object containing the PIM API response data or null if an error occurs or no valid product is found.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Updates the quote detail status to ProductandPricingPending.
        /// 2. Constructs a list of PimSearch objects based on the input product and optional services.
        /// 3. Saves the internal service request to the database.
        /// 4. Calls the ConnectPIMApi function to query the PIM API.
        /// 5. Processes the PIM API response, filtering and selecting the appropriate products and optional services.
        /// 6. Saves the internal service response to the database.
        /// 7. Updates the quote detail status based on the PIM API response.
        /// 8. If a valid product is found, continues with CMS invocation.
        /// </remarks>
        public async Task<PimResponse> QueryForGuardian(
            int quoteRequestLocationProductId,
            Product_DB product,
            string companyId = ""
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForGuardian QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan childSpan = APM.getChildSpan("Guardian-PIM", "PIM");
            PimResponse _pimResponse = null;
            bool validMNSService = IsValidMNSService(product.ProductCodeDesc);
            var ipQuantity = 0;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<(string optionalDesc, string optionalId)> parsedOptionalServices = null;
                bool isOptionalServices = !string.IsNullOrEmpty(product.ProductDesc);
                var callerIdOptionalDesc =
                    new List<(string callerId, string optionalDesc, string optionalId)>();

                //Todo: CMS calls: Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
                List<PimSearch> _pimSearchList = new();

                var _term =
                    product.Term == null ? null
                    : product.Term.ToLower().Contains("mtm") ? product.Term.ToUpper()
                    : string.Concat(product.Term.Trim(), " YR");

                List<string> ProductFamilies = new List<string>()
                {
                    "ACCESS",
                    "BROADBAND",
                    "VoIP",
                    "Wireless Mobility",
                };
                int count = 1;
                foreach (var pf in ProductFamilies)
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++count)
                            ),
                            ProductFamily = pf, //default "ACCESS",
                            AccessType = product.AccessType,
                            ProductCodeDesc = product.ProductCodeDesc,
                            ContractTerm = _term,
                        }
                    );
                }

                if (
                    !string.IsNullOrEmpty(product.ServiceLevelTier)
                    && product.ServiceLevelTier.Equals(
                        "Yes",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++count)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "SERVICE",
                            AccessType = "FE TAIL",
                            ProductDesc = "DIA",
                            ProductCodeDesc = "ACTIVATION",
                            ProductDetail1 = "SERVICE ACTIVATION",
                            ContractTerm = "3 YR",
                        }
                    );
                }

                #region Optional Service Requests
                if (isOptionalServices)
                {
                    List<(string optionalDesc, string optionalId)> ParseGuardianOptionalServices(
                        string input
                    )
                    {
                        List<(string optionalDesc, string optionalId)> values =
                            new List<(string optionalDesc, string optionalId)>();

                        string[] splitInput = input.Split(',');

                        foreach (string item in splitInput)
                        {
                            string[] keyValue = item.Split(
                                new string[] { "||" },
                                StringSplitOptions.RemoveEmptyEntries
                            );
                            if (keyValue.Length > 0)
                            {
                                if (
                                    (
                                        keyValue[0]
                                            .Contains(
                                                "edgeboot",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                    )
                                    && keyValue.Length == 3
                                )
                                {
                                    values.Add((keyValue[0].Trim(), keyValue[2].Trim()));
                                }
                                else if (keyValue.Length == 2)
                                {
                                    values.Add((keyValue[0].Trim(), keyValue[1].Trim()));
                                }
                            }
                        }

                        return values;
                    }

                    parsedOptionalServices = ParseGuardianOptionalServices(product.ProductDesc);

                    //Iterate for other PFs too but default will be Access in response
                    foreach (var pf in ProductFamilies)
                    {
                        foreach (var optionalService in parsedOptionalServices)
                        {
                            var callerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++count)
                            );
                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = callerQueryId,
                                    ProductFamily = pf, //"ACCESS",
                                    ProductCodeDesc = optionalService.optionalDesc,
                                }
                            );
                            callerIdOptionalDesc.Add(
                                (
                                    callerQueryId,
                                    optionalService.optionalDesc,
                                    optionalService.optionalId
                                )
                            );
                        }
                    }

                    string[] keyValue = product.ProductDesc.Split(
                        new string[] { "||" },
                        StringSplitOptions.RemoveEmptyEntries
                    );
                    if (keyValue.Length > 0)
                    {
                        if (
                            (
                                keyValue[0]
                                    .Contains(
                                        "edgeboot",
                                        StringComparison.InvariantCultureIgnoreCase
                                    ) && validMNSService
                            )
                            && keyValue.Length >= 1
                        )
                        {
                            ipQuantity =
                                (
                                    keyValue.Length > 1
                                    && int.TryParse(keyValue[1], out var temp)
                                    && temp >= 0
                                )
                                    ? temp
                                    : 0;

                            //Port MRC
                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}",
                                        product.QuoteRequestLocationProductId.ToString(),
                                        (++count)
                                    ),
                                    ProductFamily = "Access",
                                    ProductType = "Professional Service",
                                    ProductGroup = "MANAGED SERVICE",
                                    AccessType = "ACCESS REMEDIATION",
                                    ProductDesc = "Managed PDU",
                                    ProductDetail1 = "MANAGED SERVICES",
                                    ProductCodeDesc = "EDGEBOOT PORT",
                                    ContractTerm = "3 YR",
                                }
                            );

                            // Equipment (Default)
                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}",
                                        product.QuoteRequestLocationProductId.ToString(),
                                        (++count)
                                    ),
                                    ProductFamily = "Access",
                                    ProductType = "EQUIPMENT",
                                    ProductGroup = "RENTAL",
                                    AccessType = "N/A",
                                    ProductDesc = "Managed PDU",
                                    ProductDetail1 = "DEVICE",
                                    ProductCode = "EDGEBOOT",
                                }
                            );
                        }
                    }
                }
                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _logger.LogInformation(
                    "PimService.QueryPIMApiForGuardian JSON QuoteRequestLocationProductID {0}",
                    quoteRequestLocationProductId.ToString()
                );

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response Guardian ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();
                    List<PimProduct> optionalServices = new List<PimProduct>();

                    #region Response Filter
                    #region Optional Services Filter
                    // Process the optional services first, make their own list
                    // Removes optional services in pim data before normal filters
                    // Adds any selected back into pim data before saving
                    if (isOptionalServices)
                    {
                        //foreach (var optionalRequest in callerIdOptionalDesc)
                        foreach (var optionalService in parsedOptionalServices)
                        {
                            var optionalItemList = pimResponseData
                                .Where(p =>
                                    p.hasErrors == false
                                    && p.productCodeDesc == optionalService.optionalDesc
                                )
                                .ToList();

                            if (optionalItemList != null && optionalItemList.Count() > 0)
                            {
                                var _orderList = optionalItemList
                                    .GroupBy(p => p.productFamily)
                                    .ToList()
                                    .OrderBy(pf => ProductFamilies)
                                    .FirstOrDefault();
                                var _selectedItem = _orderList
                                    .Where(o => o.contractTerm == _term)
                                    .FirstOrDefault();
                                if (_selectedItem != null)
                                {
                                    _selectedItem.externalQuoteLocationProductID =
                                        callerIdOptionalDesc
                                            .Where(c => c.callerId == _selectedItem.callerQueryId)
                                            .FirstOrDefault()
                                            .optionalId;
                                }
                                else
                                {
                                    _selectedItem = _orderList
                                        .Where(o => o.contractTerm == "N/A")
                                        .FirstOrDefault();
                                    _selectedItem.externalQuoteLocationProductID =
                                        callerIdOptionalDesc
                                            .Where(c => c.callerId == _selectedItem.callerQueryId)
                                            .FirstOrDefault()
                                            .optionalId;
                                }
                                pimResponseData.RemoveAll(s =>
                                    s.productCodeDesc == _selectedItem.productCodeDesc
                                    && s.callerQueryId != _selectedItem.callerQueryId
                                    && s.productGroup != "RENTAL"
                                );
                                pimResponseData.RemoveAll(s =>
                                    s.productCodeDesc == _selectedItem.productCodeDesc
                                    && s.callerQueryId == _selectedItem.callerQueryId
                                    && s.index != _selectedItem.index
                                    && s.productGroup != "RENTAL"
                                );
                            }
                            else
                            {
                                // Remove error optional service
                                pimResponseData.RemoveAll(s =>
                                    s.productCodeDesc == optionalService.optionalDesc
                                );
                            }
                        }
                    }
                    #endregion

                    if (validMNSService)
                    {
                        pimResponseData.RemoveAll(s =>
                            !string.IsNullOrEmpty(s.productGroup)
                            && StringHelper.CompareString(
                                s.productGroup,
                                "Rental",
                                StringHelper.ComparisonType.Equals
                            )
                            && !StringHelper.CompareString(
                                s.productFamily,
                                "Access",
                                StringHelper.ComparisonType.Equals
                            )
                        );
                    }

                    //p.productCodeDesc == product.ProductCodeDesc and always first Default  p.productFamily.ToUpper() == "ACCESS"

                    //If none found then Remove PF that has hasError = true
                    pimResponseData.RemoveAll(s =>
                        s.hasErrors == true && s.productCodeDesc == product.ProductCodeDesc
                    );

                    var _listProductCodeDesc = pimResponseData
                        .Where(p =>
                            p.hasErrors == false && p.productCodeDesc == product.ProductCodeDesc
                        )
                        .ToList(); //.FirstOrDefault();
                    if (_listProductCodeDesc != null && _listProductCodeDesc.Count > 0)
                    {
                        PimProduct itemSelected = null;

                        //:Special Case: If multiple result exists, take by price order or by 1Device for Managed -wifi only - Pick Volume Tier = 1 Device
                        var itemsByFinalSelect = pimResponseData
                            .Where(p =>
                                p.productCodeDesc == product.ProductCodeDesc
                                && p.productCodeDesc == product.ProductCodeDesc
                            )
                            .OrderBy(pf => pf.productFamily)
                            .OrderByDescending(s => s.price)
                            .ToList();

                        if (
                            pimResponseData.Any(s =>
                                s.productCodeDesc == product.ProductCodeDesc
                                && s.productCodeDesc == "Managed - WiFi"
                            )
                        )
                        {
                            itemSelected = itemsByFinalSelect
                                .Where(s => s.volumeTier == "1 DEVICE")
                                .FirstOrDefault();
                        }
                        else
                        {
                            itemSelected = itemsByFinalSelect.FirstOrDefault();
                        }
                        //Final Remove other than itemSelected
                        pimResponseData.RemoveAll(s =>
                            s.productCodeDesc == product.ProductCodeDesc
                            && s.callerQueryId != itemSelected.callerQueryId
                        );
                        pimResponseData.RemoveAll(s =>
                            s.productCodeDesc == product.ProductCodeDesc
                            && s.callerQueryId == itemSelected.callerQueryId
                            && s.index != itemSelected.index
                        );
                    }

                    #endregion

                    #region Zero out charges of Edgeboot & Edgeboot Port(based on IpQuantity) records.

                    var edgebootRecords = pimResponseData
                        .Where(item =>
                            !string.IsNullOrEmpty(item.productDesc)
                            && StringHelper.CompareString(
                                item.productDesc,
                                "Managed PDU",
                                StringHelper.ComparisonType.Equals
                            )
                            && StringHelper.CompareString(
                                item.productCodeDesc,
                                "edgeboot",
                                StringHelper.ComparisonType.Contains
                            )
                        )
                        .ToList();

                    if (edgebootRecords.Any())
                    {
                        bool isManagedNetworkService = StringHelper.CompareString(
                            product.ProductCodeDesc.Replace(" ", ""),
                            "ManagedNetworkServices-Enhanced",
                            StringHelper.ComparisonType.Equals
                        );
                        //US # 123242 - MNS Standalone - MNS Enhanced (edgeboot) - return port rate if >2 other wise zero out charges
                        bool isRequiredIpQuantity = !(ipQuantity > 2);

                        foreach (var item in edgebootRecords)
                        {
                            bool isEdgebootRecord = StringHelper.CompareString(
                                item.productCodeDesc,
                                "edgeboot",
                                StringHelper.ComparisonType.Equals
                            );
                            bool isEdgebootPortRecord = StringHelper.CompareString(
                                item.productCodeDesc,
                                "edgeboot Port",
                                StringHelper.ComparisonType.Equals
                            );

                            if (
                                isEdgebootRecord
                                || (
                                    isEdgebootPortRecord
                                    && isManagedNetworkService
                                    && isRequiredIpQuantity
                                )
                            )
                            {
                                if (HelperClass.NotNull(item.price) && item.price.Value > 0)
                                {
                                    item.price = 0;
                                }
                                if (
                                    HelperClass.NotNull(item.price_wholesale)
                                    && item.price_wholesale.Value > 0
                                )
                                {
                                    item.price_wholesale = 0;
                                }
                                if (
                                    HelperClass.NotNull(item.price_Channel_Rate)
                                    && item.price_Channel_Rate.Value > 0
                                )
                                {
                                    item.price_Channel_Rate = 0;
                                }
                            }
                        }
                    }

                    #endregion

                    // Remove all records other than edgeboot record - For MNS Opt out scenario
                    if (
                        StringHelper.CompareString(
                            product.ProductCodeDesc,
                            "Managed Network Services",
                            StringHelper.ComparisonType.Contains
                        )
                        && StringHelper.CompareString(
                            product.ProductCodeDesc,
                            "false",
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    {
                        pimResponseData.RemoveAll(s =>
                            !string.IsNullOrEmpty(s.productGroup)
                            && StringHelper.CompareString(
                                s.productGroup,
                                "Rental",
                                StringHelper.ComparisonType.Equals
                            )
                        );
                        pimResponseData.RemoveAll(s =>
                            !StringHelper.CompareString(
                                s.productCodeDesc,
                                "edgeboot",
                                StringHelper.ComparisonType.Equals
                            )
                        );
                    }

                    #region Update externalQuoteId for each related edgeboot record

                    if (validMNSService)
                    {
                        var validExternalQuoteIdRecordsByFamily = pimResponseData
                            .Where(product =>
                                StringHelper.CompareString(
                                    product.productDesc,
                                    "MANAGED PDU",
                                    StringHelper.ComparisonType.Equals
                                ) && !string.IsNullOrEmpty(product.externalQuoteLocationProductID)
                            )
                            .GroupBy(product => product.productFamily);

                        foreach (var externalQuoteIdRecord in validExternalQuoteIdRecordsByFamily)
                        {
                            string externalQuoteIdToUpdate = externalQuoteIdRecord
                                .Select(product => product.externalQuoteLocationProductID)
                                .FirstOrDefault();

                            // Update all products in the same family with the found externalQuoteID
                            foreach (
                                var record in pimResponseData.Where(p =>
                                    p.productFamily == externalQuoteIdRecord.Key
                                    && StringHelper.CompareString(
                                        p.productDesc,
                                        "MANAGED PDU",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && string.IsNullOrEmpty(p.externalQuoteLocationProductID)
                                )
                            )
                            {
                                record.externalQuoteLocationProductID = externalQuoteIdToUpdate;
                            }
                        }
                    }
                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status : CMS Call to made
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );

                    //continue CMS invocation:
                    if (pimResponseData.Count > 0 && Shared.IsA3OrDev(companyId))
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ProductandPricingPending.ToString()
                        );
                    }
                    else
                    {
                        _pimResponse = null; // No PimProductID found so no CMS invocation required
                    }
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(childSpan, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (012af836-b90f-4260-97e4-fba6e6792f01) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(childSpan, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (40ad5589-b29a-4b01-8a35-ad5a6a94f4e3) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(childSpan);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Queries the PIM API for EPIK product information and updates the quote detail status accordingly.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID.</param>
        /// <param name="term">The term string for the product.</param>
        /// <param name="quoteBusinessUnit">The quote business unit.</param>
        /// <returns>A PimResponse object containing the PIM API response data or null if an error occurs.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Updates the quote detail status to ProductandPricingPending.
        /// 2. Constructs a list of PimSearch objects for the EPIK product.
        /// 3. Saves the internal service request to the database.
        /// 4. Connects to the PIM API and retrieves the response.
        /// 5. Processes the PIM API response and updates the quote detail status accordingly.
        /// 6. If the response is successful and has no errors, continues with CMS invocation.
        /// 7. If an error occurs, updates the quote detail status to ErrorPIM and logs the exception.
        /// </remarks>
        public async Task<PimResponse> QueryForEpik(
            int quoteRequestLocationProductId,
            string term,
            string quoteBusinessUnit,
            string companyId = ""
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForEpik QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("EpikEdge-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                //Todo: CMS calls: Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
                List<PimSearch> _pimSearchList = new();

                int countPimCall = 0;

                var _term =
                    term == null ? null
                    : term.ToLower().Contains("mtm") ? term.ToUpper()
                    : string.Concat(term.Trim(), " YR");

                // DID Bundle
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            quoteRequestLocationProductId.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "Wireless Mobility",
                        ProductType = "Software",
                        ProductDesc = "EPIK EDGE",
                        ProductDetail1 = "DID - DATA BUNDLE",
                        ProductCode = "EPIK-4-FIRE-0001",
                        ContractTerm = _term,
                    }
                );

                // Equipment
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            quoteRequestLocationProductId.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "Wireless Mobility",
                        ProductType = "Equipment",
                        ProductDesc = "EPIK EDGE",
                        ProductDetail1 = "DEVICE",
                        ProductCode = "G4-4S20",
                        Country = "US",
                        ContractTerm = _term,
                    }
                );

                // Data Plans
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            quoteRequestLocationProductId.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "Wireless Mobility",
                        ProductType = "Service",
                        ProductDesc = "EPIK EDGE",
                        ProductDetail1 = "POOLED CONNECTION",
                        ProductDetail2 = "MONTHLY SERVICE",
                        AccessType = "M2M/Iot",
                        ProductCodeDesc = "EPIK - Pooled",
                        DataPlan = "500 MB",
                        ContractTerm = _term,
                    }
                );

                // Static IPs
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            quoteRequestLocationProductId.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "Wireless Mobility",
                        ProductType = "Feature",
                        ProductDesc = "EPIK EDGE",
                        ProductDetail1 = "STATIC IP",
                        AccessType = "M2M/Iot",
                        ProductCodeDesc = "EPIK Edge - Static-Verizon",
                        ContractTerm = _term,
                    }
                );

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response Epik ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter
                    //N/A
                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );

                    //continue CMS invocation:
                    if (
                        pimResponseData.FirstOrDefault().hasErrors == false
                        && Shared.IsA3OrDev(companyId)
                    )
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ProductandPricingPending.ToString()
                        );
                    }
                    else
                    {
                        _pimResponse = null; // No PimProductID found so no CMS invocation required
                    }
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (eaae5846-1974-4af2-864d-c0af3cc48f61) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a5c79b44-cbbd-4f5c-adbc-bea61518961d) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Queries the PIM API for EPIK product information and updates the quote detail status accordingly.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID.</param>
        /// <param name="term">The term string for the product.</param>
        /// <param name="quoteBusinessUnit">The quote business unit.</param>
        /// <param name="quoteCurrencyType">The currency of the Quote, USD OR CAD</param>
        /// <param name="carrier">The carrier, comcast etc</param>
        /// <param name="stateCode">The State of the quote</param>
        /// <param name="country">The Country requested, US or Canada</param>
        /// <param name="epikVendors">Epik Vendors list that prequal</param>
        /// <param name="quoteType">Adding Quote Type for OneIntake Quotes</param>
        /// <returns>A PimResponse object containing the PIM API response data or null if an error occurs.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Updates the quote detail status to ProductandPricingPending.
        /// 2. Constructs a list of PimSearch objects for the EPIK product.
        /// 3. Saves the internal service request to the database.
        /// 4. Connects to the PIM API and retrieves the response.
        /// 5. Processes the PIM API response and updates the quote detail status accordingly.
        /// 6. If the response is successful and has no errors, continues with CMS invocation.
        /// 7. If an error occurs, updates the quote detail status to ErrorPIM and logs the exception.
        /// </remarks>
        public async Task<PimResponse> QueryForEpikBB(
            int quoteRequestLocationProductId,
            string term,
            string quoteBusinessUnit,
            string quoteCurrencyType,
            string carrier,
            string stateCode,
            string country,
            List<VendorMappingDto> epikVendors,
            QuoteType quoteType = QuoteType.A3
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForEpikBB QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("EpikBB-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                //Todo: CMS calls: Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
                List<PimSearch> _pimSearchList = new();

                int countPimCall = 0;

                var _term =
                    term == null ? null
                    : term.ToLower().Contains("mtm") ? term.ToUpper()
                    : string.Concat(term.Trim(), " YR");

                if (quoteType == QuoteType.A3 && string.IsNullOrEmpty(carrier))
                {
                    // MRC
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                quoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Broadband",
                            AccessType = "Cable",
                            ProductGroup = "Coax",
                            ProductAlias = "Epik Wireline Access",
                            ProductDetail1 = "Dynamic",
                            ProductDetail2 = "Monthly Service",
                            ContractTerm = _term,
                            StateCode = stateCode,
                            Country = country,
                        }
                    );

                    // Install
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                quoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Broadband",
                            AccessType = "Cable",
                            ProductGroup = "Coax",
                            ProductDetail1 = "Dynamic",
                            ProductDetail2 = "INSTALLATION",
                            ContractTerm = _term,
                            Country = country,
                        }
                    );

                    //Modem
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                quoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "BROADBAND",
                            ProductType = "EQUIPMENT",
                            ProductDesc = "MODEM",
                            ProductDetail1 = "DEVICE",
                            ContractTerm = _term,
                            ProductCode = country.Equals(
                                "Canada",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                                ? "BB_MO-001"
                                : "BB-MO-001",
                            Country = country,
                        }
                    );
                }
                else
                {
                    List<string> grtVendors = new List<string> { }; // Implemented for carrier like Alice- that has Granite Mapping vendors as Altice - Suddenlink/ Altice - Cablevision

                    if (quoteType == QuoteType.A3)
                    {
                        grtVendors.AddRange(carrier.Split('/'));
                    }
                    else
                    {
                        if (
                            StringHelper.CompareString(
                                carrier,
                                "Charter",
                                StringHelper.ComparisonType.Equals
                            )
                            || StringHelper.CompareString(
                                carrier,
                                "Time Warner",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        {
                            carrier = $"Spectrum - {carrier}";
                        }

                        if (
                            StringHelper.CompareString(
                                carrier,
                                "Cablevision",
                                StringHelper.ComparisonType.Equals
                            )
                            || StringHelper.CompareString(
                                carrier,
                                "Suddenlink",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        {
                            carrier = $"Altice - {carrier}";
                        }

                        grtVendors.Add(carrier);
                    }

                    //iterate by Vendor
                    foreach (var itemGrtVendor in grtVendors)
                    {
                        // Monthly Service Rate
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    quoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "Broadband",
                                AccessType = "Cable",
                                ProductGroup = "Coax",
                                ProductAlias = "Epik Wireline Access",
                                ProductDetail1 = "Dynamic",
                                ProductDetail2 = "Monthly Service",
                                VendorName = itemGrtVendor,
                                ContractTerm = _term,
                                StateCode = stateCode,
                                Country = country,
                            }
                        );

                        // Install PIM ID (Save as 0 rate)
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    quoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "Broadband",
                                AccessType = "Cable",
                                ProductGroup = "Coax",
                                ProductDetail1 = "Dynamic",
                                ProductDetail2 = "INSTALLATION",
                                VendorName = itemGrtVendor,
                                ContractTerm = _term,
                                Country = country,
                            }
                        );
                    }

                    List<string> vendorsForModem = new List<string>(); // Modem needs to be sent once, each for Altice, Spectrum vendors.

                    if (quoteType == QuoteType.A3)
                    {
                        foreach (var item in epikVendors)
                        {
                            if (item.GraniteVendor.Contains('/'))
                            {
                                vendorsForModem.Add(item.GraniteVendor.Split('/').FirstOrDefault());
                            }
                            else
                            {
                                vendorsForModem.Add(item.GraniteVendor);
                            }
                        }
                    }
                    else
                    {
                        vendorsForModem.Add(carrier);
                    }

                    vendorsForModem = vendorsForModem.Distinct().ToList();

                    foreach (var vendor in vendorsForModem)
                    {
                        //Modem
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    quoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "BROADBAND",
                                ProductType = "EQUIPMENT",
                                AccessType = "N/A",
                                ProductDesc = "MODEM",
                                ProductGroup = "Carrier Provided",
                                ProductDetail1 = "DEVICE",
                                ProductAlias = "Epik Wireline Access",
                                VendorName = vendor,
                                ContractTerm = _term,
                                Country = country,
                            }
                        );
                    }
                }

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation(
                    $"Received PIM Response EpikBB ({quoteRequestLocationProductId})"
                );

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter

                    pimResponseData.RemoveAll(s =>
                        !string.IsNullOrEmpty(s.productAlias)
                        && !string.IsNullOrEmpty(s.productDetail2)
                        && !s.productAlias.Equals(
                            "Epik Wireline Access",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        && s.productDetail2.Equals(
                            "Installation",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    );

                    if (!string.IsNullOrEmpty(carrier))
                    {
                        foreach (
                            var installRow in pimResponseData.Where(x =>
                                !string.IsNullOrEmpty(x.productDetail2)
                                && x.productDetail2.Equals(
                                    "Installation",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                        )
                        {
                            installRow.price = 0;
                            installRow.price_wholesale = 0;
                            installRow.price_Channel_Rate = 0;
                        }
                    }

                    if (
                        pimResponseData.Any(x =>
                            x.currency.Equals(
                                CurrencyTypeEnum.CAD.ToString(),
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        ) && quoteCurrencyType.Equals(CurrencyTypeEnum.USD.ToString())
                    )
                    {
                        decimal cadToUsdRate = await _currencyRepository.GetCADToUSDRate();
                        if (cadToUsdRate > 0)
                        {
                            foreach (
                                var item in pimResponseData.Where(x =>
                                    x.currency.Equals(
                                        CurrencyTypeEnum.CAD.ToString(),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            {
                                if (item.price != null && item.price > 0)
                                {
                                    item.price = item.price / ((float)cadToUsdRate);
                                }

                                if (item.price_wholesale != null && item.price_wholesale > 0)
                                {
                                    item.price_wholesale =
                                        item.price_wholesale / ((float)cadToUsdRate);
                                }

                                if (item.price_Channel_Rate != null && item.price_Channel_Rate > 0)
                                {
                                    item.price_Channel_Rate =
                                        item.price_Channel_Rate / ((float)cadToUsdRate);
                                }
                            }
                        }
                    }

                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} ({quoteRequestLocationProductId}) (86e15969-d6de-48b3-adae-51b5afc205bd) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} ({quoteRequestLocationProductId}) (7365081e-f268-40e6-ad31-18a0ae1b0915) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Asynchronously queries the PIM API for EpikGrid data based on the provided parameters, updates quote detail status, and processes the response.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The unique identifier for the quote request location product.</param>
        /// <param name="term">The contract term for the product. If the term contains "mtm", it is converted to uppercase; otherwise, " YR" is appended to the term.</param>
        /// <param name="quoteBusinessUnit">The business unit associated with the quote.</param>
        /// <param name="quoteCurrencyType">The currency type of the quote (e.g., USD, CAD).</param>
        /// <param name="ipType">Static or Dynamic</param>
        /// <param name="ipQuantity">When the IP Type is Static, then a number is required for the number of Static IPs</param>
        /// <returns>A <see cref="Task{PimResponse}"/> representing the asynchronous operation, with a PIM response containing the queried data.</returns>
        /// <remarks>
        /// This method performs several key operations:
        /// - Updates the quote detail status to <c>ProductandPricingPending</c>.
        /// - Constructs a search query for the PIM API based on the provided parameters.
        /// - Submits the query to the PIM API and processes the response.
        /// - Updates the quote detail status based on the response (to either <c>CompletedPIM</c>, <c>ErrorPIM</c>, or <c>ProductandPricingPending</c>).
        /// - Converts currency from CAD to USD if necessary, based on the response data.
        /// - Saves the request and response data to the database.
        /// This method handles <see cref="NullReferenceException"/> and <see cref="Exception"/> by logging the error and updating the quote detail status to <c>ErrorPIM</c>.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the operation.</exception>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during the operation.</exception>
        public async Task<PimResponse> QueryForEpikGrid(
            int quoteRequestLocationProductId,
            string term,
            string quoteBusinessUnit,
            string quoteCurrencyType,
            string ipType,
            float ipQuantity
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForEpikGrid QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("Epik-Grid-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );
                // var _connectFiberResponseList = await _broadbandRepository.GetPIMDetails(quoteRequestLocationProductId);

                List<PimSearch> _pimSearchList = new();

                int countPimCall = 0;

                var _term =
                    term == null ? null
                    : term.ToLower().Contains("mtm") ? term.ToUpper()
                    : string.Concat(term.Trim(), " YR");

                // MRC
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            quoteRequestLocationProductId.ToString(),
                            (++countPimCall)
                        ),
                        ProductDesc = "DIA",
                        ProductFamily = "Access",
                        AccessType = "GE Tail",
                        ProductDetail1 = "Monthly Service",
                        DownloadSpeedInKbps = 25600,
                        ServiceLevelTier = "Tier 2",
                        ContractTerm = _term,
                    }
                );

                // IP Block
                _pimSearchList.Add(
                    GetPIMSearchRecord_GridIPBlock(
                        quoteRequestLocationProductId.ToString(),
                        _A3Term: _term,
                        _A3AccessType: "GE Tail",
                        _IPType: ipType,
                        countPimCallId: ++countPimCall
                    )
                );

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response EpikGrid");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    // Get the cheapest record without errors
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter

                    // IP Filter
                    var _multipleRecordsIPqty = pimResponseData
                        .Where(r =>
                            r.hasErrors == false
                            && !string.IsNullOrEmpty(r.productType)
                            && !string.IsNullOrEmpty(r.productDetail2)
                            && r.productType.Equals(
                                "FEATURE",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && r.productDetail2.Equals(
                                "IP BLOCK",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        .ToList();
                    if (_multipleRecordsIPqty != null)
                    {
                        var _recordFilteredByIpQty = _multipleRecordsIPqty
                            .Where(i => i.ipQuantity <= ipQuantity && i.productAlias == "N/A")
                            .OrderByDescending(or => or.ipQuantity)
                            .FirstOrDefault();

                        if (_recordFilteredByIpQty == null)
                        {
                            _recordFilteredByIpQty = _multipleRecordsIPqty
                                .Where(i => i.ipQuantity <= ipQuantity)
                                .OrderByDescending(or => or.ipQuantity)
                                .FirstOrDefault();
                        }

                        if (_recordFilteredByIpQty != null)
                            pimResponseData.RemoveAll(s =>
                                s.productType.ToUpper() == "FEATURE"
                                && s.productDetail2 == "IP BLOCK"
                                && s.hasErrors == false
                                && s.index != _recordFilteredByIpQty.index
                            );
                    }

                    if (
                        pimResponseData.Any(x =>
                            x.currency.Equals(
                                CurrencyTypeEnum.CAD.ToString(),
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        ) && quoteCurrencyType.Equals(CurrencyTypeEnum.USD.ToString())
                    )
                    {
                        decimal cadToUsdRate = await _currencyRepository.GetCADToUSDRate();
                        if (cadToUsdRate > 0)
                        {
                            foreach (
                                var item in pimResponseData.Where(x =>
                                    x.currency.Equals(
                                        CurrencyTypeEnum.CAD.ToString(),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            {
                                if (item.price != null && item.price > 0)
                                {
                                    item.price = item.price / ((float)cadToUsdRate);
                                }

                                if (item.price_wholesale != null && item.price_wholesale > 0)
                                {
                                    item.price_wholesale =
                                        item.price_wholesale / ((float)cadToUsdRate);
                                }

                                if (item.price_Channel_Rate != null && item.price_Channel_Rate > 0)
                                {
                                    item.price_Channel_Rate =
                                        item.price_Channel_Rate / ((float)cadToUsdRate);
                                }
                            }
                        }
                    }

                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (3c0fd93e-8396-4a53-88fe-473a19e48b9b) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (7d20895d-bd99-4297-869a-9f96b40bd937) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        #endregion

        #region POTS

        /// <summary>
        /// Queries the PIM API for POTS (Plain Old Telephone Service) information and updates the quote detail status accordingly.
        /// </summary>
        /// <param name="quoteBusinessUnit">The business unit associated with the quote.</param>
        /// <param name="quoteRequestLocationProductId">The unique identifier for the quote request location product.</param>
        /// <param name="quoteCurrencyType">The Currency Type, CAD or USD, that the Quote requested</param>
        /// <param name="pots">The POTS response object containing information about the POTS service.</param>
        /// <returns>A PimResponse object containing the PIM API response data or null if an error occurs.</returns>
        /// <remarks>
        /// This method performs the following tasks:
        /// 1. Updates the quote detail status to ProductandPricingPending.
        /// 2. Constructs a PimSearch object with the necessary information from the POTS response.
        /// 3. Saves the internal service request to the database.
        /// 4. Connects to the PIM API and retrieves the response.
        /// 5. Processes the PIM API response, updating the quote detail status and saving the internal service response to the database.
        /// 6. Handles any exceptions that may occur during the process, logging the errors and updating the quote detail status accordingly.
        /// </remarks>
        public async Task<PimResponse> QueryPIMApiForPOTS(
            string quoteBusinessUnit,
            string quoteCurrencyType,
            int quoteRequestLocationProductId,
            PotsResponse pots,
            string companyId = ""
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForPOTS QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("POTS-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();

                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = pots.QuoteRequestLocationProductID.ToString(),
                        ProductFamily = pots.GraniteProductFamily.ToUpper(), //: "VOICE"
                        RateGroup = pots.RateGroup,
                        UsageGroup = pots.UsageGroup,
                        VendorName = pots.GraniteVendor,
                        StateCode = pots.State,
                    }
                );

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _logger.LogInformation(
                    "Pim Request JSON of POTS QuoteRequestLocationProductID {0}",
                    quoteRequestLocationProductId.ToString()
                );

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response Pots ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region POTS Data Deletion based on Product Desc is Local only. Default value for Product Desc - Lcoal+ LD is LD with PICC

                    if (
                        pots.GraniteProductType == "POTS"
                        && (pots.GraniteProductDescription?.ToUpper() == "LOCAL")
                    )
                    {
                        pimResponseData.RemoveAll(s =>
                            s.productCode != null && s.productCode.ToUpper() == "PICC"
                        ); // is "productGroup": "Regulatory Charge"
                    }

                    #endregion

                    #region Exclude  "productCode": "ACCEL" when Business unit is Channel. "productCode": "ACCEL-CHANNEL" was setup for channel rate only.
                    // Use channel rate only for product group pots not for Regulatroy Charge
                    if (
                        quoteBusinessUnit.Equals(
                            "channels",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    {
                        pimResponseData.RemoveAll(s =>
                            s.productCode != null && s.productCode.ToUpper() == "ACCEL"
                        );
                    }
                    else
                    {
                        pimResponseData.RemoveAll(s =>
                            s.productCode != null && s.productCode.ToUpper() == "ACCEL-CHANNEL"
                        );
                    }
                    #endregion

                    #region Response Filter
                    /*var distinctPim = pimResponseData.OrderBy(s => s.price).FirstOrDefault();
                    pimResponseData.RemoveAll(s => s.index != distinctPim.index); */

                    var selectedDistinctByProductCode = pimResponseData
                        .GroupBy(s => s.productCode)
                        .OrderBy(k => k.Key)
                        .Select(r => r.Where(p => p.price == r.Min(c => c.price)))
                        .ToList();

                    foreach (var itemgroup in selectedDistinctByProductCode)
                    {
                        var item = itemgroup.OrderBy(p => p.price).FirstOrDefault();
                        pimResponseData.RemoveAll(i =>
                            i.productCode == item.productCode && i.index != item.index
                        );
                    }

                    // pimResponseData.RemoveAll(item => !selectedDistinctByPC.Contains(item));
                    #endregion

                    #region Currency Exchange

                    if (
                        pimResponseData.Any(x =>
                            x.currency.Equals(
                                CurrencyTypeEnum.CAD.ToString(),
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        ) && quoteCurrencyType.Equals(CurrencyTypeEnum.USD.ToString())
                    )
                    {
                        decimal cadToUsdRate = await _currencyRepository.GetCADToUSDRate();
                        if (cadToUsdRate > 0)
                        {
                            foreach (
                                var item in pimResponseData.Where(x =>
                                    x.currency.Equals(
                                        CurrencyTypeEnum.CAD.ToString(),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            {
                                if (item.price != null && item.price > 0)
                                {
                                    item.price = item.price / ((float)cadToUsdRate);
                                }

                                if (item.price_wholesale != null && item.price_wholesale > 0)
                                {
                                    item.price_wholesale =
                                        item.price_wholesale / ((float)cadToUsdRate);
                                }

                                if (item.price_Channel_Rate != null && item.price_Channel_Rate > 0)
                                {
                                    item.price_Channel_Rate =
                                        item.price_Channel_Rate / ((float)cadToUsdRate);
                                }
                            }
                        }
                    }

                    #endregion
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                    //cms invocation
                    if (Shared.IsA3OrDev(companyId))
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ProductandPricingPending.ToString()
                        );
                    }
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (83f6c423-844f-43a7-a1ca-8d53ff78bf1f) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (51121b94-b432-4cdb-ace3-48f035dc800e) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        #endregion

        #region VOIP - ePots, HPBX

        /// <summary>
        /// Queries the PIM API for ePots products and updates the quote request location product status accordingly.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID.</param>
        /// <param name="product">The product details from the database.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the PimResponse object with the PIM API response data.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Updates the quote detail status to ProductandPricingPending.
        /// 2. Constructs a list of PimSearch objects based on the product details.
        /// 3. Connects to the PIM API and retrieves the response.
        /// 4. Processes the PIM API response and updates the quote detail status accordingly.
        /// 5. If there are no errors in the PIM API response, continues with the CMS invocation.
        /// 6. If there are errors in the PIM API response or an exception occurs, updates the quote detail status to ErrorPIM.
        /// </remarks>
        public async Task<PimResponse> QueryPIMApiForEPots(
            int quoteRequestLocationProductId,
            Product_DB product,
            string companyId = ""
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForePots QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("EPOTS-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();
                int countPimCall = 0;

                var _term =
                    product.Term == null ? null
                    : product.Term.ToLower().Contains("mtm") ? product.Term.ToUpper()
                    : string.Concat(product.Term.Trim(), " YR");

                List<string> productCode = product
                    .ProductDesc?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList(); //e.g [0]:Local Usage Package|a9K760000004I62EAE
                #region Add PimSearch

                //1.Monthly Service
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            product.QuoteRequestLocationProductId.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "VoIP",
                        ProductType = "SERVICE",
                        ProductDesc = "EMULATED POTS",
                        ProductDetail1 = "SUBSCRIBER",
                        ProductCode = "VP-BG-EPOTS-002",
                        ContractTerm = _term,
                    }
                );

                //2.Feature: Local Usage Package: Merged Voice- Local Unlimited Usage
                if (
                    productCode != null
                    && IsProductCodeAvailable(productCode, "Local Usage Package")
                )
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "VoIP",
                            ProductType = "FEATURE",
                            ProductDesc = "EMULATED POTS",
                            ProductCodeDesc = "Merged Voice- Local Unlimited Usage",
                            ProductDetail1 = "USAGE",
                            ProductCode = "VP-BG-EP-UL-002",
                            ContractTerm = _term,
                        }
                    );

                //3.Feature: LD Usage Package: Merged Voice- LD Unlimited Usage
                if (
                    productCode != null
                    && productCode.Any(p =>
                        p.Split("||", StringSplitOptions.TrimEntries)
                            .Contains("LD Usage Package", StringComparer.InvariantCultureIgnoreCase)
                    )
                )
                    //if (A3productDescpList.Contains("LD Usage Package", StringComparer.InvariantCultureIgnoreCase))
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "VoIP",
                            ProductType = "FEATURE",
                            ProductDesc = "EMULATED POTS",
                            ProductCodeDesc = "Merged Voice- LD Unlimited Usage",
                            ProductDetail1 = "USAGE",
                            ProductCode = "VP-BG-EP-ULD-002",
                            ContractTerm = _term,
                        }
                    );

                //4.Feature: All Usage Package : Merged Voice- Domestic Unlimited Usage
                if (
                    productCode != null
                    && productCode.Any(p =>
                        p.Split("||", StringSplitOptions.TrimEntries)
                            .Contains(
                                "All Usage Package",
                                StringComparer.InvariantCultureIgnoreCase
                            )
                    )
                )
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "VoIP",
                            ProductType = "FEATURE",
                            ProductDesc = "EMULATED POTS",
                            ProductCodeDesc = "Merged Voice- Domestic Unlimited Usage",
                            ProductDetail1 = "USAGE",
                            ProductCode = "VP-BG-EP-ULD-002",
                            ContractTerm = _term,
                        }
                    );

                //5.Enhanced Feature: VOICEMAIL
                if (
                    productCode != null
                    && productCode.Any(p =>
                        p.Split("||", StringSplitOptions.TrimEntries)
                            .Contains("Voicemail", StringComparer.InvariantCultureIgnoreCase)
                    )
                )
                    _pimSearchList.Add(
                        GetPIMSearchRecordForVoip_VoiceMail(
                            product.QuoteRequestLocationProductId.ToString(),
                            ++countPimCall
                        )
                    );

                //6.Enhanced Feature: Easy Auto Attendant
                if (
                    productCode != null
                    && productCode.Any(p =>
                        p.Split("||", StringSplitOptions.TrimEntries)
                            .Contains("Easy AA", StringComparer.InvariantCultureIgnoreCase)
                    )
                )
                    _pimSearchList.Add(
                        GetPIMSearchRecordForVoip_EAA(
                            product.QuoteRequestLocationProductId.ToString(),
                            ++countPimCall
                        )
                    );

                //7.Enhanced Feature: Premium Auto Attendant
                if (
                    productCode != null
                    && productCode.Any(p =>
                        p.Split("||", StringSplitOptions.TrimEntries)
                            .Contains("Premium AA", StringComparer.InvariantCultureIgnoreCase)
                    )
                )
                    _pimSearchList.Add(
                        GetPIMSearchRecordForVoip_PAA(
                            product.QuoteRequestLocationProductId.ToString(),
                            ++countPimCall
                        )
                    );

                //Router
                if (Convert.ToBoolean(product.RouterRequested))
                {
                    List<string> EquipmentCode = product
                        .RouterPartNumber.Split(",", StringSplitOptions.TrimEntries)
                        .ToList();

                    foreach (var equipmentCode in EquipmentCode)
                    {
                        var equipmentCodeItem = equipmentCode
                            .Split("||", StringSplitOptions.TrimEntries)
                            .FirstOrDefault();
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "EQUIPMENT",
                                ProductGroup = "RENTAL",
                                //ProductDesc = "ATA",
                                ProductDetail1 = "DEVICE",
                                ProductCode =
                                    equipmentCodeItem // product.RouterPartNumber||OptionItemID : A3 Input(HT812 or HT814 or HT818)
                                ,
                            }
                        );
                    }
                }

                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response ePots ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter
                    // Duplicate remove
                    //Lastly again if still exists more for same id - For ALL incase
                    {
                        var listCallerQueryID = pimResponseData
                            .GroupBy(s => s.callerQueryId)
                            .ToList();
                        foreach (var itemgroup in listCallerQueryID)
                        {
                            var item = itemgroup.OrderBy(s => s.price).FirstOrDefault();
                            pimResponseData.RemoveAll(i =>
                                i.callerQueryId == item.callerQueryId && i.index != item.index
                            );
                        }
                    }
                    #endregion

                    #region Load ProductOptionID belonging to ProductCode in externalQuoteLocationProductID

                    if (productCode != null)
                    {
                        var pc = productCode
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Local Usage Package",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c =>
                                    c.productCodeDesc == "Merged Voice- Local Unlimited Usage"
                                )
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        pc = productCode
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "LD Usage Package",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.productCodeDesc == "Merged Voice- LD Unlimited Usage")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        pc = productCode
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "All Usage Package",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c =>
                                    c.productCodeDesc == "Merged Voice- Domestic Unlimited Usage"
                                )
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        pc = productCode
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Voicemail",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.productCodeDesc == "Standalone Voicemail")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        pc = productCode
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains("Easy AA", StringComparer.InvariantCultureIgnoreCase)
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.productCodeDesc == "Easy Auto Attendant")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        pc = productCode
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Premium AA",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.productCodeDesc == "Premium Auto Attendant")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }
                    }
                    #endregion

                    #region Load ProductOptionID belonging to Router ProductCode in externalQuoteLocationProductID

                    if (Convert.ToBoolean(product.RouterRequested))
                    {
                        List<string> EquipmentCode = product
                            .RouterPartNumber.Split(",", StringSplitOptions.TrimEntries)
                            .ToList();

                        foreach (var equipmentCode in EquipmentCode)
                        {
                            var _CodeItem = equipmentCode.Split(
                                "||",
                                StringSplitOptions.TrimEntries
                            );
                            if (_CodeItem.Length == 2)
                            {
                                pimResponseData
                                    .Where(c => c.productCode == _CodeItem.FirstOrDefault())
                                    .ToList()
                                    .ForEach(i =>
                                        i.externalQuoteLocationProductID = _CodeItem.LastOrDefault()
                                    );
                            }
                        }
                    }
                    #endregion


                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );

                    //continue CMS invocation:
                    if (
                        pimResponseData.FirstOrDefault().hasErrors == false
                        && Shared.IsA3OrDev(companyId)
                    )
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ProductandPricingPending.ToString()
                        );
                    }
                    else
                    {
                        _pimResponse = null; // No PimProductID found so no CMS invocation required
                    }
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (0b92ac5a-b876-4dd2-8ffc-0e9c14e2d1f3) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (953bf30c-1046-4ada-a4e3-074a035a4ec4) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Determines if the given searchCode is available in the list of product descriptions.
        /// </summary>
        /// <param name="productDesc">A list of product descriptions, each containing product codes separated by "||".</param>
        /// <param name="searchCode">The product code to search for in the list of product descriptions.</param>
        /// <returns>Returns true if the searchCode is found in any of the product descriptions, otherwise returns false.</returns>
        protected bool IsProductCodeAvailable(List<string> productDesc, string searchCode) =>
            productDesc.Any(p =>
                p.Split("||", StringSplitOptions.TrimEntries)
                    .Any(part =>
                        part.Trim()
                            .Contains(searchCode, StringComparison.InvariantCultureIgnoreCase)
                    )
            );

        /// <summary>
        /// Returns Service Level Tier based on Product Description
        /// </summary>
        /// <param name="A3productDescpList">A list of product descriptions, each containing product codes separated by "||".</param>
        /// <returns>Returns string - Service Level Tier based on Product Description</returns>

        protected string GetServiceLevelTierForVOIP(List<string> A3productDescpList)
        {
            switch (true)
            {
                case bool _ when IsProductCodeAvailable(A3productDescpList, "Gold License"):
                    return "GOLD";

                case bool _ when IsProductCodeAvailable(A3productDescpList, "Silver License"):
                    return "SILVER";

                case bool _ when IsProductCodeAvailable(A3productDescpList, "Platinum License"):
                    return "PLATINUM";

                case bool _ when IsProductCodeAvailable(A3productDescpList, "Retail IVR"):
                    return "TELAGENT";

                default:
                    return "";
            }
        }

        /// <summary>
        /// Gets the external ID for a product based on the provided search code and product descriptions.
        /// </summary>
        /// <param name="productDesc">A list of product descriptions, each containing the product code and external ID separated by "||".</param>
        /// <param name="searchCode">The product code to search for in the list of product descriptions.</param>
        /// <returns>Returns the external ID (A3ID) associated with the search code if found, otherwise returns an empty string.</returns>
        protected string GetExternalIdForProductCodeDescAvailable(
            List<string> productDesc,
            string searchCode
        )
        {
            var pc = productDesc
                .Where(p =>
                    p.Split("||", StringSplitOptions.TrimEntries)
                        .Any(part =>
                            part.Contains(searchCode, StringComparison.InvariantCultureIgnoreCase)
                        )
                )
                .FirstOrDefault();

            if (pc != null)
            {
                string A3ID = pc.Split("||", StringSplitOptions.TrimEntries).LastOrDefault();
                return A3ID;
            }
            return string.Empty;
        }

        /// <summary>
        /// Queries the PIM API for HPBX products and returns a PimResponse object containing the results.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The QuoteRequestLocationProductId used to identify the quote request location product.</param>
        /// <param name="product">The Product_DB object containing the product details to be queried.</param>
        /// <returns>A Task that represents the asynchronous operation, containing a PimResponse object with the results of the PIM API query.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Updates the quote detail status to ProductandPricingPending.
        /// 2. Constructs a list of PimSearch objects based on the product details.
        /// 3. Connects to the PIM API and retrieves the PIM response.
        /// 4. Processes the PIM response and updates the quote detail status accordingly.
        /// 5. If there are no errors in the PIM response, continues with the CMS invocation.
        /// 6. If there are errors in the PIM response, updates the quote detail status to ErrorPIM and logs the error.
        /// </remarks>
        public async Task<PimResponse> QueryPIMApiForHPBX(
            int quoteRequestLocationProductId,
            Product_DB product,
            string companyId
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForHPBX QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("HPBX-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();
                int countPimCall = 0;

                var _term =
                    product.Term == null ? null
                    : product.Term.ToLower().Contains("mtm") ? product.Term.ToUpper()
                    : string.Concat(product.Term.Trim(), " YR");

                List<string> A3productDescpList = product
                    .ProductDesc?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList();

                #region Add PimSearch
                if (A3productDescpList != null)
                {
                    #region HOSTED PBX

                    //1.Base Seat
                    if (IsProductCodeAvailable(A3productDescpList, "Base Seat"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SERVICE",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "HOSTED PBX",
                                ProductDetail1 = "SUBSCRIBER",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Merged Voice - Base Seat",
                                ContractTerm = _term,
                            }
                        );
                    //2. Executive seat : see below //4 and //5:  Executive Seat add ons features includes Meeting Size 25 and 100

                    //3.Business Seat
                    if (IsProductCodeAvailable(A3productDescpList, "Business Seat"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SERVICE",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "HOSTED PBX",
                                ProductDetail1 = "SUBSCRIBER",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Merged Voice - Business Seat",
                                ContractTerm = _term,
                            }
                        );

                    #region 4. Executive seat

                    //4. Executive seat : Also include Executive Seat if Alone exists without 25/100 participants
                    if (
                        IsProductCodeAvailable(
                            A3productDescpList,
                            "Meeting Size Upgrade~Executive Seat-25 participants"
                        )
                        || IsProductCodeAvailable(
                            A3productDescpList,
                            "Meeting Size Upgrade~Executive Seat-100 participants"
                        )
                    )
                    {
                        //4.Meeting Size Upgrade (25 participants)
                        if (
                            IsProductCodeAvailable(
                                A3productDescpList,
                                "Meeting Size Upgrade~Executive Seat-25 participants"
                            )
                        )
                        {
                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}",
                                        product.QuoteRequestLocationProductId.ToString(),
                                        (++countPimCall)
                                    ),
                                    ProductFamily = "VoIP",
                                    ProductType = "FEATURE",
                                    ProductDesc = "HOSTED PBX",
                                    AccessType = "HOSTED PBX",
                                    ProductDetail1 = "SWITCH FEATURES",
                                    ProductDetail2 = "MONTHLY SERVICE",
                                    ProductCodeDesc = "Executive Meeting w/25 Participants",
                                    ContractTerm = _term,
                                }
                            );
                            //Add Executive seat
                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}-{2}",
                                        product.QuoteRequestLocationProductId.ToString(),
                                        (++countPimCall),
                                        "25size"
                                    ),
                                    ProductFamily = "VoIP",
                                    ProductType = "SERVICE",
                                    ProductDesc = "HOSTED PBX",
                                    AccessType = "HOSTED PBX",
                                    ProductDetail1 = "SUBSCRIBER",
                                    ProductDetail2 = "MONTHLY SERVICE",
                                    ProductCodeDesc = "Merged Voice - Executive Seat",
                                    ContractTerm = _term,
                                }
                            );
                        }

                        //5.Meeting Size Upgrade (100 participants)
                        if (
                            IsProductCodeAvailable(
                                A3productDescpList,
                                "Meeting Size Upgrade~Executive Seat-100 participants"
                            )
                        )
                        {
                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}",
                                        product.QuoteRequestLocationProductId.ToString(),
                                        (++countPimCall)
                                    ),
                                    ProductFamily = "VoIP",
                                    ProductType = "FEATURE",
                                    ProductDesc = "HOSTED PBX",
                                    AccessType = "HOSTED PBX",
                                    ProductDetail1 = "SWITCH FEATURES",
                                    ProductDetail2 = "MONTHLY SERVICE",
                                    ProductCodeDesc = "Executive Meeting w/100 Participants",
                                    ContractTerm = _term,
                                }
                            );
                            //Add Executive seat
                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}-{2}",
                                        product.QuoteRequestLocationProductId.ToString(),
                                        (++countPimCall),
                                        "100size"
                                    ),
                                    ProductFamily = "VoIP",
                                    ProductType = "SERVICE",
                                    ProductDesc = "HOSTED PBX",
                                    AccessType = "HOSTED PBX",
                                    ProductDetail1 = "SUBSCRIBER",
                                    ProductDetail2 = "MONTHLY SERVICE",
                                    ProductCodeDesc = "Merged Voice - Executive Seat",
                                    ContractTerm = _term,
                                }
                            );
                        }
                    }
                    else //Only Executive Seat available
                    {
                        if (IsProductCodeAvailable(A3productDescpList, "Executive Seat"))
                        {
                            //Add Executive seat
                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format(
                                        "{0}-{1}-{2}",
                                        product.QuoteRequestLocationProductId.ToString(),
                                        (++countPimCall),
                                        "ExecSeat"
                                    ),
                                    ProductFamily = "VoIP",
                                    ProductType = "SERVICE",
                                    ProductDesc = "HOSTED PBX",
                                    AccessType = "HOSTED PBX",
                                    ProductDetail1 = "SUBSCRIBER",
                                    ProductDetail2 = "MONTHLY SERVICE",
                                    ProductCodeDesc = "Merged Voice - Executive Seat",
                                    ContractTerm = _term,
                                }
                            );
                        }
                    }

                    #endregion //Executive seat

                    //6.Feature: Voice Operator Panel
                    if (IsProductCodeAvailable(A3productDescpList, "Voice Operator Panel"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "FEATURE",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "HOSTED PBX",
                                ProductDetail1 = "SWITCH FEATURES",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Voice Operator Panel",
                                ContractTerm = _term,
                            }
                        );

                    //7.Additional Call Path :multiple can occur Additional Call Path~Base Seat||a9M8N000000CcyAUAS,Additional Call Path~Business Seat||a9M8N000000CcyDUAS
                    if (A3productDescpList.Exists(s => s.StartsWith("Additional Call Path"))) //if (IsProductCodeAvailable(A3productDescpList, "Additional Call Path"))
                    {
                        string strSeatType = string.Empty;
                        List<string> A3ProductDecpList_ForAdditionalCallPath = A3productDescpList
                            .Where(s =>
                                s.Contains(
                                    "Additional Call Path",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .ToList();

                        foreach (var item in A3ProductDecpList_ForAdditionalCallPath)
                        {
                            strSeatType = item.Split("||")
                                .FirstOrDefault()
                                .Split("~")
                                .LastOrDefault();

                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId =
                                        string.Format(
                                            "{0}-{1}",
                                            product.QuoteRequestLocationProductId.ToString(),
                                            (++countPimCall)
                                        )
                                        + " - "
                                        + strSeatType,
                                    ProductFamily = "VoIP",
                                    ProductType = "SERVICE",
                                    AccessType = "HOSTED PBX",
                                    ProductDesc = "HOSTED PBX",
                                    ProductDetail1 = "CALL PATH",
                                    ProductDetail2 = "MONTHLY SERVICE",
                                    ProductCodeDesc = "Call Path",
                                    ContractTerm = _term,
                                }
                            );
                        }
                    }

                    //8.Feature: Voicemail Transcription : Adds on Feature for Executive, Business and Seat seats like Additional Call Path
                    if (A3productDescpList.Exists(s => s.StartsWith("Voicemail Transcription")))
                    {
                        string strSeatType = string.Empty;
                        List<string> A3ProductDecpList_ForVocemailTranscription = A3productDescpList
                            .Where(s =>
                                s.Contains(
                                    "Voicemail Transcription",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .ToList();

                        foreach (var item in A3ProductDecpList_ForVocemailTranscription)
                        {
                            strSeatType = item.Split("||")
                                .FirstOrDefault()
                                .Split("~")
                                .LastOrDefault();

                            _pimSearchList.Add(
                                new PimSearch()
                                {
                                    CallerQueryId =
                                        string.Format(
                                            "{0}-{1}",
                                            product.QuoteRequestLocationProductId.ToString(),
                                            (++countPimCall)
                                        )
                                        + " - "
                                        + strSeatType,
                                    ProductFamily = "VoIP",
                                    ProductType = "FEATURE",
                                    AccessType = "HOSTED PBX",
                                    ProductGroup = "BUSINESS GROUP",
                                    ProductDesc = "HOSTED PBX",
                                    ProductDetail1 = "SWITCH FEATURES",
                                    ProductDetail2 = "MONTHLY SERVICE",
                                    ProductCodeDesc = "Voice Mail Transcription Service",
                                    ProductCode = "VP-BG-HBX-VMT",
                                    ContractTerm = _term,
                                }
                            );
                        }
                    }

                    if (IsProductCodeAvailable(A3productDescpList, "Toll Free Number"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SERVICE",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "TOLL-FREE NUMBER",
                                ProductGroup = "BUSINESS GROUP",
                                ProductDetail1 = "SUBSCRIBER",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ContractTerm = _term,
                            }
                        );

                    if (IsProductCodeAvailable(A3productDescpList, "DID"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "Service",
                                ProductDesc = "HOSTED PBX",
                                ProductCodeDesc = "Direct Inward Dialing",
                                ProductGroup = "BUSINESS GROUP",
                                ProductDetail1 = "DID NEW",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ContractTerm = _term,
                            }
                        );

                    if (IsProductCodeAvailable(A3productDescpList, "RCF"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "Service",
                                AccessType = "BUSINESS SIP TRUNK",
                                ProductDesc = "RCF",
                                ProductGroup = "PBX OBJECT",
                                ProductCodeDesc = "RCF Plus",
                                ProductDetail1 = "MONTHLY SERVICE",
                                ProductCode = "VP-PBX-RCF-001",
                                ContractTerm = _term,
                            }
                        );

                    #endregion

                    #region Granite Connector

                    //1.Feature: Granite Connector
                    if (IsProductCodeAvailable(A3productDescpList, "Granite Connector"))
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_GraniteConnector(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall,
                                _term
                            )
                        );

                    //2.FEATURE: Click to Dial
                    if (IsProductCodeAvailable(A3productDescpList, "Click to Dial"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "FEATURE",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "HOSTED PBX",
                                ProductDetail1 = "SWITCH FEATURES",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Click to Dial",
                                ContractTerm = _term,
                            }
                        );

                    //3.Feature: Embedded Connector
                    if (IsProductCodeAvailable(A3productDescpList, "Embedded Connector"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "FEATURE",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "HOSTED PBX",
                                ProductDetail1 = "SUBSCRIBER",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Embedded Connector",
                                ContractTerm = _term,
                            }
                        );
                    #endregion

                    #region Call Recording

                    //1.Feature: Live Monitoring
                    if (IsProductCodeAvailable(A3productDescpList, "Live Monitoring"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "FEATURE",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "HOSTED PBX",
                                ProductDetail1 = "SWITCH FEATURES",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Live Monitoring",
                                ContractTerm = _term,
                            }
                        );

                    //2.Feature: Call Recording
                    if (IsProductCodeAvailable(A3productDescpList, "Call Recording"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "FEATURE",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "HOSTED PBX",
                                ProductDetail1 = "SWITCH FEATURES",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Call Recording",
                                ContractTerm = _term,
                            }
                        );

                    //3.Feature: Monitored Call Recording
                    if (IsProductCodeAvailable(A3productDescpList, "Monitored Call Recording"))
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_CallRecording(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall,
                                _term
                            )
                        );

                    //4.Feature: Compliance Call Recording
                    if (IsProductCodeAvailable(A3productDescpList, "Compliance Call Recording"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "FEATURE",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "HOSTED PBX",
                                ProductDetail1 = "SWITCH FEATURES",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Compliance Call Recording",
                                ContractTerm = _term,
                            }
                        );
                    #endregion

                    #region Cloud contact Center

                    //1. ACD Steering
                    if (IsProductCodeAvailable(A3productDescpList, "ACD Steering"))
                    {
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_ACD(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall,
                                _term
                            )
                        );

                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}-{2}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    "VoIP-Activation",
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                AccessType = "N/A",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductCodeDesc = "Cloud Contact License Activation",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "SERVICE ACTIVATION",
                                ServiceLevelTier = GetServiceLevelTierForVOIP(A3productDescpList),
                            }
                        );
                    }

                    //2. GOLD
                    if (IsProductCodeAvailable(A3productDescpList, "Gold License"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Cloud Contact Center",
                                ServiceLevelTier = "GOLD",
                                ContractTerm = _term,
                            }
                        );

                    //3. SILVER
                    if (IsProductCodeAvailable(A3productDescpList, "SILVER License"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Cloud Contact Center",
                                ServiceLevelTier = "SILVER",
                                ContractTerm = _term,
                            }
                        );

                    //4. PLATINUM
                    if (IsProductCodeAvailable(A3productDescpList, "Platinum License"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Cloud Contact Center",
                                ServiceLevelTier = "PLATINUM",
                                ContractTerm = _term,
                            }
                        );

                    //4. REATAIL IVR: TELAGENT
                    if (IsProductCodeAvailable(A3productDescpList, "Retail IVR"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Cloud Contact Center",
                                ServiceLevelTier = "TELAGENT",
                                ContractTerm = _term,
                            }
                        );
                    #endregion

                    #region Other: Premium AA, Easy AA
                    if (IsProductCodeAvailable(A3productDescpList, "Easy AA"))
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_EAA(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall
                            )
                        );

                    //7.Enhanced Feature: Premium Auto Attendant
                    if (IsProductCodeAvailable(A3productDescpList, "Premium AA"))
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_PAA(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall
                            )
                        );
                    //Multiline Hunt Group
                    if (IsProductCodeAvailable(A3productDescpList, "Multi Line Hunt Group"))
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_MultiHunt(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall
                            )
                        );

                    //Voicemail
                    if (IsProductCodeAvailable(A3productDescpList, "Voicemail"))
                    {
                        var pcVMList = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Voicemail",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .ToList();

                        foreach (var item in pcVMList)
                            _pimSearchList.Add(
                                GetPIMSearchRecordForVoip_VoiceMail(
                                    product.QuoteRequestLocationProductId.ToString(),
                                    ++countPimCall
                                )
                            );
                    }
                    //soft seat
                    if (IsProductCodeAvailable(A3productDescpList, "Soft Seat"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SERVICE",
                                ProductGroup = "BUSINESS GROUP",
                                AccessType = "HOSTED PBX",
                                ProductDesc = "HOSTED PBX",
                                ProductDetail1 = "SUBSCRIBER",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Merged Voice - Soft Seat",
                                ProductCode = "VP-BG-HPX-SS-001",
                                ContractTerm = _term,
                            }
                        );

                    #endregion

                    #region Equipment : RouterInfo
                    //Router : As told Only one/multiple equipment will be sending e.g "routerModelNumber": "ProductCode||optionitemid||SubBillingType"
                    if (
                        Convert.ToBoolean(product.RouterRequested)
                        && !string.IsNullOrEmpty(product.RouterPartNumber)
                    )
                    {
                        List<string> EquipmentCode = product
                            .RouterPartNumber.Split(",", StringSplitOptions.TrimEntries)
                            .ToList();

                        foreach (var equipmentCode in EquipmentCode)
                        {
                            var _CodeItem = equipmentCode.Split(
                                "||",
                                StringSplitOptions.TrimEntries
                            );
                            if (_CodeItem.Length == 3)
                            {
                                var _equipmentCodeItem = _CodeItem.FirstOrDefault();
                                var _billingType = _CodeItem[2].ToString().ToUpper();

                                _pimSearchList.Add(
                                    new PimSearch()
                                    {
                                        CallerQueryId = string.Format(
                                            "{0}-{1}",
                                            product.QuoteRequestLocationProductId.ToString(),
                                            (++countPimCall)
                                        ),
                                        ProductFamily = "VoIP",
                                        ProductType = "EQUIPMENT",
                                        ProductGroup = _billingType, //Take from SubBillingType: "RENTAL" or Purchase,
                                        ProductDetail1 = "DEVICE",
                                        ProductCode = _equipmentCodeItem,
                                    }
                                );
                            }
                        }
                    }

                    #endregion
                }

                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response HPBX ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter
                    if (A3productDescpList != null)
                    {
                        pimResponseData
                            .Where(c => c.productCodeDesc == "Merged Voice - Base Seat")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Base Seat"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Merged Voice - Business Seat")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Business Seat"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "RCF Plus")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "RCF"
                                    )
                            );

                        #region Executive Seat
                        // Rule Executive seat and Upgrade size: //grab it own id - for 25/100size and executive seat both
                        if (
                            IsProductCodeAvailable(
                                A3productDescpList,
                                "Meeting Size Upgrade~Executive Seat-25 participants"
                            )
                            || IsProductCodeAvailable(
                                A3productDescpList,
                                "Meeting Size Upgrade~Executive Seat-100 participants"
                            )
                        )
                        {
                            if (
                                !string.IsNullOrEmpty(
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Meeting Size Upgrade~Executive Seat-25 participants"
                                    )
                                )
                            )
                            {
                                pimResponseData
                                    .Where(c =>
                                        c.productCodeDesc == "Executive Meeting w/25 Participants"
                                    )
                                    .ToList()
                                    .ForEach(i =>
                                        i.externalQuoteLocationProductID =
                                            GetExternalIdForProductCodeDescAvailable(
                                                A3productDescpList,
                                                "Meeting Size Upgrade~Executive Seat-25 participants"
                                            )
                                    );

                                pimResponseData
                                    .Where(c =>
                                        c.productCodeDesc == "Merged Voice - Executive Seat"
                                        && c.callerQueryId.Contains("25size")
                                    )
                                    .ToList()
                                    .ForEach(i =>
                                        i.externalQuoteLocationProductID =
                                            GetExternalIdForProductCodeDescAvailable(
                                                A3productDescpList,
                                                "Executive Seat"
                                            )
                                    );
                            }
                            if (
                                !string.IsNullOrEmpty(
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Meeting Size Upgrade~Executive Seat-100 participants"
                                    )
                                )
                            )
                            {
                                pimResponseData
                                    .Where(c =>
                                        c.productCodeDesc == "Executive Meeting w/100 Participants"
                                    )
                                    .ToList()
                                    .ForEach(i =>
                                        i.externalQuoteLocationProductID =
                                            GetExternalIdForProductCodeDescAvailable(
                                                A3productDescpList,
                                                "Meeting Size Upgrade~Executive Seat-100 participants"
                                            )
                                    );

                                pimResponseData
                                    .Where(c =>
                                        c.productCodeDesc == "Merged Voice - Executive Seat"
                                        && c.callerQueryId.Contains("100size")
                                    )
                                    .ToList()
                                    .ForEach(i =>
                                        i.externalQuoteLocationProductID =
                                            GetExternalIdForProductCodeDescAvailable(
                                                A3productDescpList,
                                                "Executive Seat"
                                            )
                                    );
                            }
                        }
                        else
                        {
                            pimResponseData
                                .Where(c =>
                                    c.productCodeDesc == "Merged Voice - Executive Seat"
                                    && c.callerQueryId.Contains("ExecSeat")
                                )
                                .ToList()
                                .ForEach(i =>
                                    i.externalQuoteLocationProductID =
                                        GetExternalIdForProductCodeDescAvailable(
                                            A3productDescpList,
                                            "Executive Seat"
                                        )
                                );
                        }
                        #endregion

                        #region Voice Operator

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Voice Operator Panel")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Voice Operator Panel"
                                    )
                            );
                        #endregion

                        #region Addition Call Path

                        List<string> A3ProductDecpList_ForAdditionalCallPath = A3productDescpList
                            .Where(s =>
                                s.Contains(
                                    "Additional Call Path",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .ToList();

                        foreach (var item in A3ProductDecpList_ForAdditionalCallPath)
                        {
                            string strSearchCode = item.Split("||").FirstOrDefault();
                            string strSeatType = item.Split("||")
                                .FirstOrDefault()
                                .Split("~")
                                .LastOrDefault();

                            pimResponseData
                                .Where(c =>
                                    c.productCodeDesc == "Call Path"
                                    && c.callerQueryId.EndsWith(strSeatType)
                                )
                                .ToList()
                                .ForEach(i =>
                                    i.externalQuoteLocationProductID =
                                        GetExternalIdForProductCodeDescAvailable(
                                            A3productDescpList,
                                            strSearchCode
                                        )
                                );
                        }
                        #endregion

                        #region Voicemail Transcription

                        List<string> A3ProductDecpList_ForVocemailTranscription = A3productDescpList
                            .Where(s =>
                                s.Contains(
                                    "Voicemail Transcription",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            .ToList();

                        foreach (var item in A3ProductDecpList_ForVocemailTranscription)
                        {
                            string strSearchCode = item.Split("||").FirstOrDefault();
                            string strSeatType = item.Split("||")
                                .FirstOrDefault()
                                .Split("~")
                                .LastOrDefault();

                            pimResponseData
                                .Where(c =>
                                    c.productCodeDesc == "Voice Mail Transcription Service"
                                    && c.callerQueryId.EndsWith(strSeatType)
                                )
                                .ToList()
                                .ForEach(i =>
                                    i.externalQuoteLocationProductID =
                                        GetExternalIdForProductCodeDescAvailable(
                                            A3productDescpList,
                                            strSearchCode
                                        )
                                );
                        }
                        #endregion

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Granite Connector")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Granite Connector"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Basic Toll Free Subscriber")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Toll Free Number"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Direct Inward Dialing")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "DID"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Click to Dial")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Click to Dial"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Embedded Connector")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Embedded Connector"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Live Monitoring")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Live Monitoring"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Call Recording")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Call Recording"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Monitored Call Recording")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Monitored Call Recording"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Compliance Call Recording")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Compliance Call Recording"
                                    )
                            );

                        //Cloud contact center
                        pimResponseData
                            .Where(c => c.productCodeDesc == "ACD Steering Number")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "ACD Steering"
                                    )
                            );

                        //Gold: serviceLevelTier
                        var pc = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "GOLD License",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.serviceLevelTier == "GOLD")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }
                        //Silver: serviceLevelTier
                        pc = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "SILVER License",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.serviceLevelTier == "SILVER")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        //Platinum: serviceLevelTier
                        pc = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Platinum License",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.serviceLevelTier == "PLATINUM")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        //TELAGENT: serviceLevelTier
                        pc = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Retail IVR",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.serviceLevelTier == "TELAGENT")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        #region Other: Premium AA, Easy AA, multi line, voicemail

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Easy Auto Attendant")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Easy AA"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Premium Auto Attendant")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Premium AA"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Multi-Line Hunt Group Pilot")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Multi Line Hunt Group"
                                    )
                            );

                        #region Voicemail : multiple voicemail exists

                        var pcVMList = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Voicemail",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .ToList();
                        var _responseData = pimResponseData
                            .Where(c => c.productCodeDesc == "Standalone Voicemail")
                            .GroupBy(c => c.callerQueryId)
                            .ToList();

                        for (int i = 0; i < pcVMList.Count; i++)
                        {
                            var id = pcVMList[i].Split("||").LastOrDefault();
                            pimResponseData
                                .Where(c =>
                                    c.productCodeDesc == "Standalone Voicemail"
                                    && c.callerQueryId == _responseData[i].Key
                                )
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = id);
                        }
                        #endregion

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Merged Voice - Soft Seat")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Soft Seat"
                                    )
                            );

                        #endregion

                        #region Load ProductOptionID belonging to Router ProductCode in externalQuoteLocationProductID - multiple occurance

                        if (
                            Convert.ToBoolean(product.RouterRequested)
                            && !string.IsNullOrEmpty(product.RouterPartNumber)
                        )
                        {
                            List<string> EquipmentCode = product
                                .RouterPartNumber.Split(",", StringSplitOptions.TrimEntries)
                                .ToList();

                            foreach (var equipmentCode in EquipmentCode)
                            {
                                var _CodeItem = equipmentCode.Split(
                                    "||",
                                    StringSplitOptions.TrimEntries
                                );
                                if (_CodeItem.Length == 3)
                                {
                                    pimResponseData
                                        .Where(c =>
                                            c.productType.ToUpper() == "Equipment".ToUpper()
                                            && c.productDetail1.ToUpper() == "DEVICE"
                                            && (
                                                c.productCode.ToUpper()
                                                == _CodeItem.FirstOrDefault().ToUpper()
                                            )
                                        )
                                        .ToList()
                                        .ForEach(i =>
                                            i.externalQuoteLocationProductID = _CodeItem[1]
                                                .ToString()
                                        );
                                }
                            }
                        }
                        #endregion
                    }
                    //Duplicate remove
                    //Lastly again if still exists more for same id - For ALL incase
                    {
                        var listCallerQueryID = pimResponseData
                            .GroupBy(s => s.callerQueryId)
                            .ToList();
                        foreach (var itemgroup in listCallerQueryID)
                        {
                            var item = itemgroup.OrderBy(s => s.price).FirstOrDefault();
                            pimResponseData.RemoveAll(i =>
                                i.callerQueryId == item.callerQueryId && i.index != item.index
                            );
                        }
                    }
                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );

                    //continue CMS invocation:
                    if (
                        pimResponseData.FirstOrDefault().hasErrors == false
                        && Shared.IsA3OrDev(companyId)
                    )
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ProductandPricingPending.ToString()
                        );
                    }
                    else
                    {
                        _pimResponse = null; // No PimProductID found so no CMS invocation required
                    }
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (693fc478-f35c-443c-931a-35aa32a2598a) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (95208253-7e4e-4390-b9c4-7ff50fc7aecf) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Queries the PIM API for VoIP Operator Connect for Microsoft Teams and updates the quote detail status accordingly.
        /// </summary>
        /// <param name="quoteBusinessUnit">BusinessUnit of Quote.</param>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID.</param>
        /// <param name="product">The product details from the database.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the PIM response for the VoIP Standalone products.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Logs the quote request location product ID.
        /// 2. Updates the quote detail status to ProductandPricingPending.
        /// 3. Creates a list of PimSearch objects based on the product details.
        /// 4. Saves the internal service request to the database.
        /// 5. Connects to the PIM API and retrieves the response.
        /// 6. Processes the PIM response and updates the quote detail status accordingly.
        /// 7. If successful, saves the internal service response to the database.
        /// 8. If unsuccessful, updates the quote detail status to ErrorPIM and logs the error.
        /// </remarks>
        public async Task<PimResponse> QueryPIMApiFor_OCMSTEAMS(
            string quoteBusinessUnit,
            int quoteRequestLocationProductId,
            Product_DB product
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiFor OCMSTEAMS QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("OCMTEAMS-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();
                int countPimCall = 0;

                var _term =
                    product.Term == null ? null
                    : product.Term.ToLower().Contains("mtm") ? product.Term.ToUpper()
                    : string.Concat(product.Term.Trim(), " YR");

                List<string> productCode = product
                    .ProductDesc?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList();

                #region Add PimSearch

                //1.Monthly Service - STEERING NUMBER
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            product.QuoteRequestLocationProductId.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "VoIP",
                        ProductType = "SERVICE",
                        AccessType = "N/A",
                        ProductGroup = "INDIVIDUAL",
                        ProductDesc = "OC MS TEAMS",
                        ProductDetail1 = "STEERING NUMBER",
                        ProductDetail2 = "MONTHLY SERVICE",
                        ContractTerm = _term,
                    }
                );

                //2.Surcharge (EUCL/NAC)
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            product.QuoteRequestLocationProductId.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "VoIP",
                        ProductType = "REGULATORY CHARGE",
                        AccessType = "OC MS TEAMS",
                        ProductGroup = "INDIVIDUAL",
                        ProductDesc = "INDIVIDUAL REGULATORY CHARGE",
                        ProductDetail1 = "EUCL",
                        ContractTerm = _term,
                    }
                );

                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response OC MS TEAMS ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter

                    // Duplicate remove
                    //Lastly again if still exists more for same id - For ALL incase
                    {
                        var listCallerQueryID = pimResponseData
                            .GroupBy(s => s.callerQueryId)
                            .ToList();
                        foreach (var itemgroup in listCallerQueryID)
                        {
                            var item = itemgroup.OrderBy(s => s.price).FirstOrDefault();
                            pimResponseData.RemoveAll(i =>
                                i.callerQueryId == item.callerQueryId && i.index != item.index
                            );
                        }
                    }
                    #endregion


                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8D4FC5E2-478A-41A6-9081-66791EE1FB3A) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8C920857-42A8-4459-99A4-812FC380ED62) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Queries the PIM API for VoIP Standalone products and updates the quote detail status accordingly.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID.</param>
        /// <param name="product">The product details from the database.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the PIM response for the VoIP Standalone products.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Logs the quote request location product ID.
        /// 2. Updates the quote detail status to ProductandPricingPending.
        /// 3. Creates a list of PimSearch objects based on the product details.
        /// 4. Saves the internal service request to the database.
        /// 5. Connects to the PIM API and retrieves the response.
        /// 6. Processes the PIM response and updates the quote detail status accordingly.
        /// 7. If successful, saves the internal service response to the database.
        /// 8. If unsuccessful, updates the quote detail status to ErrorPIM and logs the error.
        /// </remarks>
        public async Task<PimResponse> QueryPIMApiForVoip_Standalones(
            int quoteRequestLocationProductId,
            Product_DB product
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForePots QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("Standalones-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();
                int countPimCall = 0;

                var _term =
                    product.Term == null ? null
                    : product.Term.ToLower().Contains("mtm") ? product.Term.ToUpper()
                    : string.Concat(product.Term.Trim(), " YR");

                List<string> productCode = product
                    .ProductDesc?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList(); //e.g [0]:Local Usage Package|a9K760000004I62EAE
                #region Add PimSearch

                if (productCode?.Count > 0)
                {
                    //Enhanced Feature: VOICEMAIL
                    if (
                        productCode.Contains("Voicemail", StringComparer.InvariantCultureIgnoreCase)
                    )
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_VoiceMail(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall
                            )
                        );

                    //Enhanced Feature: Easy Auto Attendant
                    if (productCode.Contains("Easy AA", StringComparer.InvariantCultureIgnoreCase))
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_EAA(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall
                            )
                        );

                    //Enhanced Feature: Premium Auto Attendant
                    if (
                        productCode.Contains(
                            "Premium AA",
                            StringComparer.InvariantCultureIgnoreCase
                        )
                    )
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_PAA(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall
                            )
                        );

                    //Cloud Contact
                    if (productCode.Contains("ACD", StringComparer.InvariantCultureIgnoreCase))
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_ACD(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall,
                                _term
                            )
                        );

                    //Granite Connector
                    if (
                        productCode.Contains(
                            "Granite Connector",
                            StringComparer.InvariantCultureIgnoreCase
                        )
                    )
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_GraniteConnector(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall,
                                _term
                            )
                        );

                    //Call Recording
                    if (
                        productCode.Contains(
                            "Call Recording",
                            StringComparer.InvariantCultureIgnoreCase
                        )
                    )
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_CallRecording(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall,
                                _term
                            )
                        );

                    //Multiline Hunt Group
                    if (
                        productCode.Contains(
                            "Multiline Hunt Group",
                            StringComparer.InvariantCultureIgnoreCase
                        )
                    )
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_MultiHunt(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall
                            )
                        );
                }

                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response ePots ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter
                    // Duplicate remove
                    //Lastly again if still exists more for same id - For ALL incase
                    {
                        var listCallerQueryID = pimResponseData
                            .GroupBy(s => s.callerQueryId)
                            .ToList();
                        foreach (var itemgroup in listCallerQueryID)
                        {
                            var item = itemgroup.OrderBy(s => s.price).FirstOrDefault();
                            pimResponseData.RemoveAll(i =>
                                i.callerQueryId == item.callerQueryId && i.index != item.index
                            );
                        }
                    }
                    #endregion

                    #region Load ProductOptionID belonging to ProductCode in externalQuoteLocationProductID

                    //if (A3productDescpList != null)
                    //{
                    //    string pc = string.Empty;

                    //    pc = A3productDescpList.Where(p => p.Split("||", StringSplitOptions.TrimEntries).Contains("Voicemail", StringComparer.InvariantCultureIgnoreCase)).FirstOrDefault();
                    //    if (pc != null)
                    //    {
                    //        string A3ID = pc.Split("||", StringSplitOptions.TrimEntries).LastOrDefault();
                    //        pimResponseData.Where(c => c.productCodeDesc == "Standalone Voicemail").ToList().ForEach(i => i.externalQuoteLocationProductID = A3ID);
                    //    }

                    //    pc = A3productDescpList.Where(p => p.Split("||", StringSplitOptions.TrimEntries).Contains("Easy AA", StringComparer.InvariantCultureIgnoreCase)).FirstOrDefault();
                    //    if (pc != null)
                    //    {
                    //        string A3ID = pc.Split("||", StringSplitOptions.TrimEntries).LastOrDefault();
                    //        pimResponseData.Where(c => c.productCodeDesc == "Easy Auto Attendant").ToList().ForEach(i => i.externalQuoteLocationProductID = A3ID);
                    //    }

                    //    pc = A3productDescpList.Where(p => p.Split("||", StringSplitOptions.TrimEntries).Contains("Premium AA", StringComparer.InvariantCultureIgnoreCase)).FirstOrDefault();
                    //    if (pc != null)
                    //    {
                    //        string A3ID = pc.Split("||", StringSplitOptions.TrimEntries).LastOrDefault();
                    //        pimResponseData.Where(c => c.productCodeDesc == "Premium Auto Attendant").ToList().ForEach(i => i.externalQuoteLocationProductID = A3ID);
                    //    }

                    //    pc = A3productDescpList.Where(p => p.Split("||", StringSplitOptions.TrimEntries).Contains("ACD", StringComparer.InvariantCultureIgnoreCase)).FirstOrDefault();
                    //    if (pc != null)
                    //    {
                    //        string A3ID = pc.Split("||", StringSplitOptions.TrimEntries).LastOrDefault();
                    //        pimResponseData.Where(c => c.productCodeDesc == "Premium Auto Attendant").ToList().ForEach(i => i.externalQuoteLocationProductID = A3ID);
                    //    }

                    //    pc = A3productDescpList.Where(p => p.Split("||", StringSplitOptions.TrimEntries).Contains("Granite Connector", StringComparer.InvariantCultureIgnoreCase)).FirstOrDefault();
                    //    if (pc != null)
                    //    {
                    //        string A3ID = pc.Split("||", StringSplitOptions.TrimEntries).LastOrDefault();
                    //        pimResponseData.Where(c => c.productCodeDesc == "Premium Auto Attendant").ToList().ForEach(i => i.externalQuoteLocationProductID = A3ID);
                    //    }
                    //}

                    #endregion


                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1f415584-bf41-4a8c-9639-a9801f6e8c27) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (9e248ee5-9b97-422a-9d92-c04036d30d79) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// For Feature Voicemail
        /// </summary>
        /// <param name="PartnerResponseLocationProductID"></param>
        /// <param name="countPimCallId"></param>
        /// <returns></returns>
        public PimSearch GetPIMSearchRecordForVoip_VoiceMail(
            string PartnerResponseLocationProductID,
            int countPimCallId
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "VoIP",
                ProductType = "ENHANCED FEATURE",
                ProductGroup = "INDIVIDUAL",
                ProductDesc = "VOICEMAIL",
                ProductCodeDesc = "Standalone Voicemail",
                ProductDetail1 = "BOX",
                ProductDetail2 = "MONTHLY SERVICE",
                ProductCode = "VP-IND-VMB-001",
            };
        }

        /// <summary>
        /// For Premium Auto Attendant
        /// </summary>
        /// <param name="PartnerResponseLocationProductID"></param>
        /// <param name="countPimCallId"></param>
        /// <returns></returns>
        public PimSearch GetPIMSearchRecordForVoip_PAA(
            string PartnerResponseLocationProductID,
            int countPimCallId
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "VoIP",
                ProductType = "ENHANCED FEATURE",
                ProductGroup = "INDIVIDUAL",
                ProductDesc = "AUTO ATTENDANT",
                ProductCodeDesc = "Premium Auto Attendant",
                ProductDetail1 = "SUBSCRIBER",
                ProductDetail2 = "MONTHLY SERVICE",
                ProductCode = "VP-IND-PAA-001",
            };
        }

        /// <summary>
        /// For Easy Auto Attendanto
        /// </summary>
        /// <param name="PartnerResponseLocationProductID"></param>
        /// <param name="countPimCallId"></param>
        /// <returns></returns>
        public PimSearch GetPIMSearchRecordForVoip_EAA(
            string PartnerResponseLocationProductID,
            int countPimCallId
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "VoIP",
                ProductType = "ENHANCED FEATURE",
                ProductGroup = "INDIVIDUAL",
                ProductDesc = "AUTO ATTENDANT",
                ProductCodeDesc = "Easy Auto Attendant",
                ProductDetail1 = "SUBSCRIBER",
                ProductDetail2 = "MONTHLY SERVICE",
                ProductCode = "VP-IND-EAA-001",
            };
        }

        /// <summary>
        /// Cloud Contact
        /// </summary>
        /// <param name="PartnerResponseLocationProductID"></param>
        /// <param name="countPimCallId"></param>
        /// <param name="_term"></param>
        /// <returns></returns>
        public PimSearch GetPIMSearchRecordForVoip_ACD(
            string PartnerResponseLocationProductID,
            int countPimCallId,
            string _term
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "VoIP",
                ProductType = "SOFTWARE",
                ProductGroup = "PBX OBJECT",
                ProductDesc = "ACD",
                ProductDetail1 = "STEERING NUMBER",
                ProductDetail2 = "MONTHLY SERVICE",
                ProductCodeDesc = "ACD Steering Number",
                ContractTerm = _term,
            };
        }

        /// <summary>
        /// Granite Connector: Feature
        /// </summary>
        /// <param name="PartnerResponseLocationProductID"></param>
        /// <param name="countPimCallId"></param>
        /// <param name="_term"></param>
        /// <returns></returns>
        public PimSearch GetPIMSearchRecordForVoip_GraniteConnector(
            string PartnerResponseLocationProductID,
            int countPimCallId,
            string _term
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "VoIP",
                ProductType = "FEATURE",
                ProductDesc = "HOSTED PBX",
                ProductDetail1 = "SWITCH FEATURES",
                ProductDetail2 = "MONTHLY SERVICE",
                ProductCodeDesc = "Granite Connector",
                ContractTerm = _term,
            };
        }

        /// <summary>
        /// Call Recording : feature
        /// </summary>
        public PimSearch GetPIMSearchRecordForVoip_CallRecording(
            string PartnerResponseLocationProductID,
            int countPimCallId,
            string _term
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "VoIP",
                ProductType = "FEATURE",
                ProductDesc = "HOSTED PBX",
                ProductDetail1 = "SWITCH FEATURES",
                ProductDetail2 = "MONTHLY SERVICE",
                ProductCodeDesc = "Monitored Call Recording",
                ContractTerm = _term,
            };
        }

        /// <summary>
        /// Generates a PimSearch object for a VoIP Multi-Line Hunt Group Pilot product.
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The partner response location product ID.</param>
        /// <param name="countPimCallId">The count of PIM call IDs.</param>
        /// <returns>A PimSearch object with the specified product details.</returns>
        public PimSearch GetPIMSearchRecordForVoip_MultiHunt(
            string PartnerResponseLocationProductID,
            int countPimCallId
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    PartnerResponseLocationProductID.ToString(),
                    (countPimCallId)
                ),
                ProductFamily = "VoIP",
                ProductType = "FEATURE",
                ProductGroup = "BUSINESS GROUP",
                ProductDesc = "HOSTED PBX",
                ProductCodeDesc = "Multi-Line Hunt Group Pilot",
                ProductDetail1 = "MLHG",
                ProductCode = "VP-BG-HPBX-MLHG-002",
            };
        }
        #endregion

        #region VoIP - Business SIP

        /// <summary>
        /// Queries the PIM API for Business SIP products and returns a PimResponse object containing the results.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The QuoteRequestLocationProductId used to identify the quote request location product.</param>
        /// <param name="product">The Product_DB object containing the product details to be queried.</param>
        /// <returns>A PimResponse object containing the results of the PIM API query for Business SIP products.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Updates the quote detail status to ProductandPricingPending.
        /// 2. Constructs a list of PimSearch objects based on the product details provided.
        /// 3. Saves the internal service request to the database.
        /// 4. Connects to the PIM API and retrieves the PIM response.
        /// 5. Processes the PIM response and updates the quote detail status accordingly.
        /// 6. If there are no errors in the PIM response, continues with the CMS invocation.
        /// 7. If there are errors in the PIM response, updates the quote detail status to ErrorPIM and logs the error.
        /// </remarks>
        public async Task<PimResponse> QueryPIMApiForBusinessSIP(
            int quoteRequestLocationProductId,
            Product_DB product,
            string companyId = ""
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForBusinessSIP QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("SIP-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();
                int countPimCall = 0;

                var _term =
                    product.Term == null ? null
                    : product.Term.ToLower().Contains("mtm") ? product.Term.ToUpper()
                    : string.Concat(product.Term.Trim(), " YR");

                List<string> A3productDescpList = product
                    .ProductDesc?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList();

                #region Add PimSearch
                if (A3productDescpList != null)
                {
                    //1.Monthly Service - Standard Call Path
                    if (IsProductCodeAvailable(A3productDescpList, "Standard Call Path"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SERVICE",
                                AccessType = "BUSINESS SIP TRUNK",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "BUSINESS SIP TRUNK",
                                ProductCodeDesc = "Business SIP Trunking",
                                ProductDetail1 = "CALL PATH",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ContractTerm = _term,
                            }
                        );

                    //2.Monthly Service - Direct Routing Call Path
                    if (
                        IsProductCodeAvailable(A3productDescpList, "Teams Direct Routing Call Path")
                    )
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "Service",
                                ProductDesc = "BUSINESS SIP TRUNK",
                                ProductCodeDesc = "SIP TRUNK Direct ROUTING",
                                ProductDetail1 = "CALL PATH",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ContractTerm = _term,
                            }
                        );

                    //3.Monthly Service - DID
                    if (IsProductCodeAvailable(A3productDescpList, "DID"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "Service",
                                ProductDesc = "BUSINESS SIP TRUNK",
                                ProductCodeDesc = "Direct Inward Dialing",
                                ProductDetail1 = "DID NEW",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ContractTerm = _term,
                            }
                        );

                    //4 e911 Registration
                    if (IsProductCodeAvailable(A3productDescpList, "Additional e911 Registration"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "ENHANCED FEATURE",
                                AccessType = "BUSINESS SIP TRUNK",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "E911",
                                ProductCodeDesc = "Additional e911 Registration",
                                ProductDetail1 = "REGISTRATION",
                                ProductDetail2 = null,
                                ContractTerm = _term,
                            }
                        );

                    //5 SIP COMM PORTAL:
                    if (IsProductCodeAvailable(A3productDescpList, "SIP COMM PORTAL"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SOFTWARE",
                                AccessType = "BUSINESS SIP TRUNK",
                                //ProductDesc = "ROUTING" or "BUSINESS SIP TRUNK" ?
                                ProductGroup = "PBX OBJECT",
                                ProductDetail1 = "PORTAL",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ContractTerm = _term,
                            }
                        );

                    //6 Direct TRUNK Overflow
                    if (IsProductCodeAvailable(A3productDescpList, "Direct Trunk Failover")) //Direct TRUNK Overflow
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "FEATURE",
                                AccessType = "BUSINESS SIP TRUNK",
                                ProductDesc = "ROUTING",
                                ProductGroup = "PBX OBJECT",
                                ProductDetail1 = "OVERFLOW",
                                ContractTerm = _term,
                            }
                        );

                    //7 Toll Free Number
                    if (IsProductCodeAvailable(A3productDescpList, "Toll Free Number"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SERVICE",
                                AccessType = "BUSINESS SIP TRUNK",
                                ProductDesc = "TOLL-FREE NUMBER",
                                ProductGroup = "PBX OBJECT",
                                ProductDetail1 = "SUBSCRIBER",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ContractTerm = _term,
                            }
                        );

                    //8 LD Usage Package
                    if (A3productDescpList.Exists(s => s.StartsWith("LD Usage Package"))) //(IsProductCodeAvailable(A3productDescpList, "LD Usage Package"))
                    {
                        var strLDPkg = A3productDescpList
                            .Where(s => s.StartsWith("LD Usage Package"))
                            .FirstOrDefault();
                        var strID = strLDPkg
                            .Split("||", StringSplitOptions.TrimEntries)
                            .LastOrDefault();

                        var strVolume = string.Empty; // strLDPkg.Substring(strLDPkg.IndexOf("~") + 1);
                        if (
                            strLDPkg
                                .Split("~")
                                .LastOrDefault()
                                .Replace("||" + strID, string.Empty)
                                .Contains("Min", StringComparison.InvariantCultureIgnoreCase)
                        )
                        {
                            string strVol = strLDPkg
                                .Split("~")
                                .LastOrDefault()
                                .Trim()
                                .Replace(" ", "");
                            Tuple<decimal, string> speedAndUnit = HelperClass.GetSpeedAndUnit(
                                strVol
                            );
                            strVolume = speedAndUnit.Item1.ToString() + " MINUTES";
                        }

                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "FEATURE",
                                AccessType = "BUSINESS SIP TRUNK",
                                ProductDesc = "BUSINESS SIP TRUNK",
                                ProductGroup = "PBX OBJECT",
                                ProductCodeDesc = "LD Usage Package",
                                ProductDetail1 = "USAGE",
                                ProductDetail2 = "INTERSTATE PACKAGE",
                                ProductCode = "VP-PBX-UP-002",
                                ContractTerm = _term,
                                VolumeTier = strVolume,
                            }
                        );

                        //Here  Update text with "LD Usage package" without volumn minutes
                        int indx = A3productDescpList.FindIndex(s =>
                            s.StartsWith("LD Usage Package")
                        );
                        A3productDescpList[indx] = "LD Usage Package" + "||" + strID;
                    }

                    if (IsProductCodeAvailable(A3productDescpList, "Bursting SIP Call Path"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "FEATURE",
                                ProductDesc = "BUSINESS SIP TRUNK",
                                ProductGroup = "PBX OBJECT",
                                ProductCodeDesc = "SIP Bursting",
                                ProductDetail1 = "USAGE",
                                ProductDetail2 = "BURSTING",
                                ProductCode = "VP-PBX-BST-BUR-002",
                                ContractTerm = _term,
                            }
                        );

                    if (IsProductCodeAvailable(A3productDescpList, "RCF"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "Service",
                                AccessType = "BUSINESS SIP TRUNK",
                                ProductDesc = "RCF",
                                ProductGroup = "PBX OBJECT",
                                ProductCodeDesc = "RCF Plus",
                                ProductDetail1 = "MONTHLY SERVICE",
                                ProductCode = "VP-PBX-RCF-001",
                                ContractTerm = _term,
                            }
                        );

                    #region Cloud contact Center

                    //1. ACD Steering
                    if (IsProductCodeAvailable(A3productDescpList, "ACD Steering"))
                    {
                        _pimSearchList.Add(
                            GetPIMSearchRecordForVoip_ACD(
                                product.QuoteRequestLocationProductId.ToString(),
                                ++countPimCall,
                                _term
                            )
                        );

                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}-{2}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    "VoIP-Activation",
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                AccessType = "N/A",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductCodeDesc = "Cloud Contact License Activation",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "SERVICE ACTIVATION",
                                ServiceLevelTier = GetServiceLevelTierForVOIP(A3productDescpList),
                            }
                        );
                    }

                    //2. GOLD
                    if (IsProductCodeAvailable(A3productDescpList, "Gold License"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Cloud Contact Center",
                                ServiceLevelTier = "GOLD",
                                ContractTerm = _term,
                            }
                        );

                    //3. SILVER
                    if (IsProductCodeAvailable(A3productDescpList, "SILVER License"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Cloud Contact Center",
                                ServiceLevelTier = "SILVER",
                                ContractTerm = _term,
                            }
                        );

                    //4. PLATINUM
                    if (IsProductCodeAvailable(A3productDescpList, "Platinum License"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Cloud Contact Center",
                                ServiceLevelTier = "PLATINUM",
                                ContractTerm = _term,
                            }
                        );

                    //4. REATAIL IVR: TELAGENT
                    if (IsProductCodeAvailable(A3productDescpList, "Retail IVR"))
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    (++countPimCall)
                                ),
                                ProductFamily = "VoIP",
                                ProductType = "SOFTWARE",
                                ProductGroup = "PBX OBJECT",
                                ProductDesc = "ACD",
                                ProductDetail1 = "LICENSE",
                                ProductDetail2 = "MONTHLY SERVICE",
                                ProductCodeDesc = "Cloud Contact Center",
                                ServiceLevelTier = "TELAGENT",
                                ContractTerm = _term,
                            }
                        );
                    #endregion
                }
                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response for Business SIP ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter
                    if (A3productDescpList != null)
                    {
                        pimResponseData
                            .Where(c =>
                                c.productCodeDesc == "Business SIP Trunking"
                                && c.productDetail1 == "CALL PATH"
                            )
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Standard Call Path"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "SIP Trunk Direct Routing")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Teams Direct Routing Call Path"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "Direct Inward Dialing")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "DID"
                                    )
                            );

                        pimResponseData
                            .Where(c =>
                                c.productCodeDesc == "Additional e911 Registration"
                                && c.productDetail1 == "REGISTRATION"
                            )
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Additional e911 Registration"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productDetail1 == "PORTAL")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "SIP COMM PORTAL"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productDetail1 == "OVERFLOW")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Direct Trunk Failover"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productDesc == "TOLL-FREE NUMBER")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Toll Free Number"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "LD Usage Package")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "LD Usage Package"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "SIP Bursting")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "Bursting SIP Call Path"
                                    )
                            );

                        pimResponseData
                            .Where(c => c.productCodeDesc == "RCF Plus")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "RCF"
                                    )
                            );

                        #region Cloud contact center
                        //Cloud contact center
                        pimResponseData
                            .Where(c => c.productCodeDesc == "ACD Steering Number")
                            .ToList()
                            .ForEach(i =>
                                i.externalQuoteLocationProductID =
                                    GetExternalIdForProductCodeDescAvailable(
                                        A3productDescpList,
                                        "ACD Steering"
                                    )
                            );

                        //Gold: serviceLevelTier
                        var pc = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Gold License",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.serviceLevelTier == "GOLD")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }
                        //Silver: serviceLevelTier
                        pc = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "SILVER License",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.serviceLevelTier == "SILVER")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        //Platinum: serviceLevelTier
                        pc = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Platinum License",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.serviceLevelTier == "PLATINUM")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        //TELAGENT: serviceLevelTier
                        pc = A3productDescpList
                            .Where(p =>
                                p.Split("||", StringSplitOptions.TrimEntries)
                                    .Contains(
                                        "Retail IVR",
                                        StringComparer.InvariantCultureIgnoreCase
                                    )
                            )
                            .FirstOrDefault();
                        if (pc != null)
                        {
                            string A3ID = pc.Split("||", StringSplitOptions.TrimEntries)
                                .LastOrDefault();
                            pimResponseData
                                .Where(c => c.serviceLevelTier == "TELAGENT")
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }
                        #endregion
                    }
                    // Duplicate remove
                    //Lastly again if still exists more for same id - For ALL incase
                    {
                        var listCallerQueryID = pimResponseData
                            .GroupBy(s => s.callerQueryId)
                            .ToList();
                        foreach (var itemgroup in listCallerQueryID)
                        {
                            var item = itemgroup.OrderBy(s => s.price).FirstOrDefault();
                            pimResponseData.RemoveAll(i =>
                                i.callerQueryId == item.callerQueryId && i.index != item.index
                            );
                        }
                    }
                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );

                    //continue CMS invocation:
                    if (
                        pimResponseData.FirstOrDefault().hasErrors == false
                        && Shared.IsA3OrDev(companyId)
                    )
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ProductandPricingPending.ToString()
                        );
                    }
                    else
                    {
                        _pimResponse = null; // No PimProductID found so no CMS invocation required
                    }
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (0662acbf-ec29-4e23-a352-07bd35669107) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (6b126057-4b08-45d7-9931-038de949760f) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }
        #endregion

        #region Mobility

        /// <summary>
        /// Constructs a list of PimSearch objects to represent mobility optional services for a quote request.
        /// </summary>
        /// <param name="countPimCall">Reference to the running total of PIM API calls made.</param>
        /// <param name="OptionalServices">List of optional services required for a quote.</param>
        /// <param name="_ProductAccessType">Access type for the product, e.g., Cellular or M2M/IOT.</param>
        /// <param name="QuoteRequestLocationProductId">Unique identifier for the quote request location product.</param>
        /// <returns>A list of PimSearch objects to define the optional services search criteria.</returns>
        /// <remarks>
        /// Optional services are identified by their descriptive names, such as "Noverage - Overage Protection Plan"
        /// or "Static IP". These services are requested by splitting the input strings and looking for matches.
        /// Each found service results in a PimSearch object being added to the returned list.
        /// </remarks>
        protected List<PimSearch> BuildMobilityOptionalPIMSearch(
            ref int countPimCall,
            List<string> OptionalServices,
            string _ProductAccessType,
            int QuoteRequestLocationProductId
        )
        {
            List<PimSearch> _pimSearchList = new List<PimSearch>();
            for (int i = 0; i < OptionalServices.Count(); i++)
            {
                if (
                    OptionalServices[i]
                        .Contains(
                            "Noverage - Overage Protection Plan",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Feature",
                            AccessType = _ProductAccessType, //Cellular or M2M/IOT
                            ProductDesc = "Data",
                            ProductDetail1 = "Data Overage",
                            DataPlan = "1 GB",
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("Static IP", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = "FEATURE",
                            AccessType = _ProductAccessType,
                            ProductDesc = "Data",
                            ProductDetail1 = "Static IP",
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("Dynamic IP", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = "FEATURE",
                            AccessType = _ProductAccessType,
                            ProductDesc = "Data",
                            ProductDetail1 = "Dynamic IP",
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains(
                            "Security Compliance",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Enhanced Feature",
                            AccessType = _ProductAccessType,
                            ProductDesc = "Data",
                            ProductDetail1 = "MOBILE SECURITY/COMPLIANCE",
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("Wireless GDN BB", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            AccessType = "ACCESS REMEDIATION",
                            ProductCodeDesc = "Advanced Monitoring – Wireless Broadband/IoT Access",
                            ContractTerm = "3 YR",
                        }
                    );

                    continue;
                }

                // Granite eSIM
                if (
                    OptionalServices[i]
                        .Contains("Throttle Control", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Enhanced Feature",
                            AccessType = _ProductAccessType,
                            ProductDesc = "MOBILE DATA USAGE CONTROL",
                            ProductCodeDesc = "Granite eSIM Throttle - 100GB",
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("Traffic Control", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Enhanced Feature",
                            AccessType = _ProductAccessType,
                            ProductDesc = "MOBILE DATA USAGE CONTROL",
                            ProductCodeDesc = "Granite eSIM Traffic Block - 100GB",
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("Business Only", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Enhanced Feature",
                            AccessType = _ProductAccessType,
                            ProductDesc = "CONTENT CONTROL",
                            ProductCodeDesc = "Business Only",
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("No Adult Content", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Enhanced Feature",
                            AccessType = _ProductAccessType,
                            ProductDesc = "CONTENT CONTROL",
                            ProductCodeDesc = "No Adult Content",
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("No Entertainment", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Enhanced Feature",
                            AccessType = _ProductAccessType,
                            ProductDesc = "CONTENT CONTROL",
                            ProductCodeDesc = "No Entertainment",
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("AT&T 10GB International Passport", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = $"{QuoteRequestLocationProductId}-{(++countPimCall)}",
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Feature",
                            AccessType = _ProductAccessType,
                            ProductGroup = "N/A",
                            ProductDesc = "Data",
                            ProductCodeDesc = "AT&T 10GB International Passport",
                            ProductDetail1 = "INTERNATIONAL USAGE",
                            VendorName = "APEX"
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("AT&T 1GB International", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = $"{QuoteRequestLocationProductId}-{(++countPimCall)}",
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Feature",
                            AccessType = _ProductAccessType,
                            ProductGroup = "N/A",
                            ProductDesc = "Data",
                            ProductCodeDesc = "AT&T 1GB International",
                            ProductDetail1 = "INTERNATIONAL USAGE",
                            VendorName = "APEX"
                        }
                    );

                    continue;
                }

                if (
                    OptionalServices[i]
                        .Contains("Mobility Management", StringComparison.InvariantCultureIgnoreCase)
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = $"{QuoteRequestLocationProductId}-{(++countPimCall)}",
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Professional Service",
                            AccessType = "N/A",
                            ProductGroup = "N/A",
                            ProductDesc = "MANAGED MOBILITY SERVICE",
                            ProductCodeDesc = "Vision Wireless - Management Fee"
                        }
                    );

                    continue;
                }
            }

            return _pimSearchList;
        }

        /// <summary>
        /// Filters the PIM response data for mobility optional services, ensuring only relevant products are included.
        /// </summary>
        /// <param name="OptionalServices">List of optional services for which the PIM response should be filtered.</param>
        /// <param name="pimResponseData">Reference to the list of PimProduct objects from the PIM response to be filtered.</param>
        /// <param name="simCarrierName">The name of the SIM carrier to use for additional filtering criteria.</param>
        /// <param name="accessType">The access type related to the SIM carrier, affecting the filtering process.</param>
        /// <returns>A boolean indicating if the filtering operation was successful.</returns>
        /// <remarks>
        /// The method calls the 'FilterResponse_OptionalService_AddExternalID' function for various optional services
        /// and uses its output to execute conditional filtering on the response data. It aims to narrow down responses
        /// to the most relevant products based on external identifiers and criteria like vendor name and fixed attributes.
        /// </remarks>
        protected bool FilterMobilityOptionalPIMResponse(
            List<string> OptionalServices,
            ref List<PimProduct> pimResponseData,
            string simCarrierName,
            string accessType
        )
        {
            bool FilterResponse_OptionalService_AddExternalID(
                string optionService,
                string pimSearchString,
                List<PimProduct> pimResponseData,
                bool isESIM = false
            )
            {
                var pc = OptionalServices
                    .Where(p =>
                        p.Contains(optionService, StringComparison.InvariantCultureIgnoreCase)
                    )
                    .FirstOrDefault();
                if (pc != null)
                {
                    string A3ID = pc.Split("||", StringSplitOptions.TrimEntries).LastOrDefault();
                    if (A3ID != null)
                    {
                        if (!isESIM)
                        {
                            pimResponseData
                                .Where(c => c.productDetail1 == pimSearchString)
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }
                        else
                        {
                            pimResponseData
                                .Where(c => c.productCodeDesc == pimSearchString)
                                .ToList()
                                .ForEach(i => i.externalQuoteLocationProductID = A3ID);
                        }

                        return true;
                    }
                }
                return false;
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "Noverage - Overage Protection Plan",
                    "Data Overage",
                    pimResponseData
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c => c.productDetail1 == "Data Overage")
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productDetail1 == "Data Overage" && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "Static IP",
                    "Static IP",
                    pimResponseData
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c =>
                        c.productDetail1 == "Static IP"
                        && c.vendorName == MobilityTranslateVendor(simCarrierName, accessType, true)
                        && c.Fixed == "YES"
                    )
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productDetail1 == "Static IP" && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "Dynamic IP",
                    "Dynamic IP",
                    pimResponseData
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c =>
                        c.productDetail1 == "Dynamic IP"
                        && c.vendorName == MobilityTranslateVendor(simCarrierName, accessType, true)
                        && c.Fixed == "YES"
                    )
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productDetail1 == "Dynamic IP" && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "Security Compliance",
                    "MOBILE SECURITY/COMPLIANCE",
                    pimResponseData
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c =>
                        c.productDetail1 == "MOBILE SECURITY/COMPLIANCE" && c.Fixed == "YES"
                    )
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productDetail1 == "MOBILE SECURITY/COMPLIANCE"
                        && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "Wireless GDN BB",
                    "MANAGED SERVICES",
                    pimResponseData
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c =>
                        c.productDetail1 == "MANAGED SERVICES"
                        && c.productCodeDesc
                            == "Advanced Monitoring – Wireless Broadband/IoT Access"
                    )
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productDetail1 == "MANAGED SERVICES"
                        && p.productCodeDesc
                            == "Advanced Monitoring – Wireless Broadband/IoT Access"
                        && p.index != selectedIndex.index
                    );
                }
            }

            // eSIM
            if (
                FilterResponse_OptionalService_AddExternalID(
                    "Throttle Control",
                    "Granite eSIM Throttle - 100GB",
                    pimResponseData,
                    true
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c => c.productCodeDesc == "Granite eSIM Throttle - 100GB")
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productCodeDesc == "Granite eSIM Throttle - 100GB"
                        && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "Traffic Control",
                    "Granite eSIM Traffic Block - 100GB",
                    pimResponseData,
                    true
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c => c.productCodeDesc == "Granite eSIM Traffic Block - 100GB")
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productCodeDesc == "Granite eSIM Traffic Block - 100GB"
                        && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "Business Only",
                    "Business Only",
                    pimResponseData,
                    true
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c => c.productCodeDesc == "Business Only")
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productCodeDesc == "Business Only" && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "No Adult Content",
                    "No Adult Content",
                    pimResponseData,
                    true
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c => c.productCodeDesc == "No Adult Content")
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productCodeDesc == "No Adult Content" && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "No Entertainment",
                    "No Entertainment",
                    pimResponseData,
                    true
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c => c.productCodeDesc == "No Entertainment")
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        p.productCodeDesc == "No Entertainment" && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "AT&T 10GB International Passport",
                    "AT&T 10GB International Passport",
                    pimResponseData,
                    true
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c => StringHelper.CompareString(c.productCodeDesc, "AT&T 10GB International Passport", StringHelper.ComparisonType.Equals))
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        StringHelper.CompareString(p.productCodeDesc, "AT&T 10GB International Passport", StringHelper.ComparisonType.Equals) && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "AT&T 1GB International",
                    "AT&T 1GB International",
                    pimResponseData,
                    true
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c => StringHelper.CompareString(c.productCodeDesc, "AT&T 1GB International", StringHelper.ComparisonType.Equals))
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        StringHelper.CompareString(p.productCodeDesc, "AT&T 1GB International", StringHelper.ComparisonType.Equals) && p.index != selectedIndex.index
                    );
                }
            }

            if (
                FilterResponse_OptionalService_AddExternalID(
                    "Mobility Management",
                    "Vision Wireless - Management Fee",
                    pimResponseData,
                    true
                )
            )
            {
                //now filter vendor with primary simcarrier vendor
                var selectedIndex = pimResponseData
                    .Where(c => StringHelper.CompareString(c.productCodeDesc, "Vision Wireless - Management Fee", StringHelper.ComparisonType.Equals))
                    .FirstOrDefault();
                if (selectedIndex != null)
                {
                    pimResponseData.RemoveAll(p =>
                        StringHelper.CompareString(p.productCodeDesc, "Vision Wireless - Management Fee", StringHelper.ComparisonType.Equals) && p.index != selectedIndex.index
                    );
                }
            }

            return true;
        }

        /// <summary>
        /// Translates a SIM carrier name to a vendor-specific identifier based on the access type and whether the service is optional.
        /// </summary>
        /// <param name="_simCarrierName">The name of the SIM carrier to translate.</param>
        /// <param name="accessType">The access type (such as Voice or Data) which impacts the translation logic.</param>
        /// <param name="IsOptionalService">A flag indicating if the service is an optional feature.</param>
        /// <returns>A vendor-specific identifier based on the provided SIM carrier name and access type.</returns>
        /// <remarks>
        /// Vendor identifiers are specific to certain SIM carrier names and may be different if the service is an optional feature.
        /// The method uses a series of conditional checks to determine the correct vendor identifier to return.
        /// </remarks>
        protected string MobilityTranslateVendor(
            string _simCarrierName,
            string accessType,
            bool IsOptionalService = false
        )
        {
            string _vendor = string.Empty;

            _simCarrierName = _simCarrierName.ToUpper();

            if (IsOptionalService)
            {
                _vendor =
                    _simCarrierName == "ATT" ? "EOD"
                    : _simCarrierName.Contains(
                        "VERIZON",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                    || _simCarrierName.Contains(
                        "GRANITE WIRELESS - VZW",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "VPP"
                    : _simCarrierName == "TMOBILE" ? "TMOBILE"
                    : _simCarrierName;

                return _vendor;
            }

            if (accessType == "Voice") //product.AccessType = Voice: Cellular - Smartphone and BasicPhone
            {
                _vendor =
                    _simCarrierName == "ATT" ? "APEX"
                    : _simCarrierName == "VERIZON WIRELESS" ? "READY WIRELESS"
                    : _simCarrierName == "TMOBILE" ? "TMOBILE@WORK"
                    : _simCarrierName; //e.g "GRANITE WIRELESS - VZW"
            }
            else if (accessType.Contains("Data", StringComparison.InvariantCultureIgnoreCase)) // : product.AccessType = Data i.e M2M/IOT
            {
                _vendor =
                    _simCarrierName == "ATT" ? "ATT"
                    //: _simCarrierName == "VERIZON WIRELESS" ? "VPP" // Bug# 125771 - Commented for VZ Plans
                    : _simCarrierName == "TMOBILE" ? "TMOBILE"
                    : _simCarrierName;
            }
            else if (accessType == "Wireless Broadband")
            {
                _vendor =
                    _simCarrierName == "ATT" ? "P19WBB"
                    : _simCarrierName == "VERIZON WIRELESS" ? "VPP"
                    //no TMobile for Wirless BB
                    : _simCarrierName;
            }

            return _vendor;
        }

        /// <summary>
        /// Used for SmartPhone and Basic Phone, Routerm Tablet, Hostspot, Air Card, Wireless Broadband
        /// </summary>
        /// <param name="quoteBusinessUnit">Standard or Wholesale</param>
        /// <param name="quoteRequestLocationProductId">The location product ID associated with the quote request.</param>
        /// <param name="product">Contains the Product information for the given location</param>
        /// <param name="companyId">The Company ID for External Quotes</param>
        /// <param name="quoteCurrencyType">The currency for the quote: USD or CAD</param>
        /// <returns></returns>
        public async Task<PimResponse> QueryPIMApiForMobility(
            string quoteBusinessUnit,
            int quoteRequestLocationProductId,
            Product_DB product,
            string companyId = "",
            string quoteCurrencyType = "USD"
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForMobility {0} QuoteRequestLocationProductId - {1}",
                product.ProductDesc,
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("Mobility-PIM", "PIM");
            PimResponse _pimResponse = null;
            bool IsDeviceAvailable =
                (product.ProductDesc == null || product.ProductDesc.ToUpper().Equals("NONE"))
                    ? false
                    : true;

            try
            {
                string _ProductDescription =
                    product
                        .ProductDesc.Replace(" ", "")
                        .Equals("SMARTPHONE", StringComparison.InvariantCultureIgnoreCase)
                        ? "Smart Phone"
                    : StringHelper.CompareString(product.ProductDesc, "Basic Cell Phone", StringHelper.ComparisonType.Equals)
                        ? "Basic Cell Phone"
                    : product.ProductDesc.Equals(
                        "AIR CARD",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "DATA"
                    : product.ProductDesc.Contains(
                        "ROUTER",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "WIRELESS ROUTER"
                    : product.ProductDesc.Equals(
                        "HOT SPOT",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "HOTSPOT"
                    : product.ProductDesc.ToUpper();

                string _ProductAccessType =
                    product
                        .AccessType.Replace(" ", "")
                        .Equals("VOICE", StringComparison.InvariantCultureIgnoreCase)
                        ? "Cellular"
                    : product
                        .AccessType.Replace(" ", "")
                        .Contains("Data", StringComparison.InvariantCultureIgnoreCase)
                    || product.AccessType.Contains(
                        "Wireless Broadband",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "M2M/Iot"
                    : string.Empty;
                //product.ProductDesc.Replace(" ", "").Equals("SMARTPHONE", StringComparison.InvariantCultureIgnoreCase) || product.ProductDesc.Replace(" ", "").Equals("BasicPhone", StringComparison.InvariantCultureIgnoreCase)
                //? "Cellular" : "M2M/Iot";

                #region product.SimCarrierName/product.SecondarySIMCarrierName:     Mapping of AT&T with ATT, T-Mobile with TMobile, and Verizon to Verizon Wireless
                if (
                    !string.IsNullOrEmpty(product.SimCarrierName)
                    && product.SimCarrierName.StartsWith(
                        "AT&T",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                    product.SimCarrierName = "ATT";
                if (
                    !string.IsNullOrEmpty(product.SecondarySIMCarrierName)
                    && product.SecondarySIMCarrierName.StartsWith(
                        "AT&T",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                    product.SecondarySIMCarrierName = "ATT";

                if (
                    !string.IsNullOrEmpty(product.SimCarrierName)
                    && product.SimCarrierName.StartsWith(
                        "T-Mobile",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                    product.SimCarrierName = "TMOBILE";
                if (
                    !string.IsNullOrEmpty(product.SecondarySIMCarrierName)
                    && product.SecondarySIMCarrierName.StartsWith(
                        "T-Mobile",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                    product.SecondarySIMCarrierName = "TMOBILE";

                if (
                    !string.IsNullOrEmpty(product.SimCarrierName)
                    && product.SimCarrierName.StartsWith(
                        "Verizon",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                    product.SimCarrierName = "VERIZON WIRELESS";
                if (
                    !string.IsNullOrEmpty(product.SecondarySIMCarrierName)
                    && product.SecondarySIMCarrierName.StartsWith(
                        "Verizon",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                    product.SecondarySIMCarrierName = "VERIZON WIRELESS";
                #endregion

                var _term =
                    product.Term == null || String.IsNullOrEmpty(product.Term) ? null
                    : product.Term.Trim().Equals("MTM", StringComparison.InvariantCultureIgnoreCase)
                        ? "MTM"
                    : product
                        .Term.Trim()
                        .Contains("MO", StringComparison.InvariantCultureIgnoreCase)
                        ? HelperClass
                            .GetSpeedAndUnit(product.Term.Replace(" ", ""))
                            .Item1.ToString() + " MO"
                    : string.Concat(product.Term.Trim(), " YR");

                string _ProductGroup = _term == null ? "PURCHASED" : "FINANCED";
                //In US but not avaiable in Pim: if (_ProductDescription != "SMARTPHONE" || _ProductDescription != "BASICPHONE") _ProductGroup = "RENTAL";


                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();
                int countPimCall = 0;

                List<string> _optionalServices = product
                    .OptionalServices?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList();
                //e.g
                //string _MobilityPlan1 = product.MobilityPlan.ToString(); // "Granite Wireless - VzW - 3GB Pooled Smartphone (Plan B)";
                //string _MobilityPlan2 = product.SecondarySIM?.ToString();

                #region Add PimSearch

                //A.Sim Card : Gets ALL Sim Card and filter by SmartPhone.packageDetail = ProductCode
                if (IsDeviceAvailable)
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (000)
                            ), //e.g xxxxx-000
                            ProductFamily = "Wireless Mobility",
                            ProductType = "Equipment",
                            ProductGroup = "PURCHASED",
                            ProductDesc = "SIM CARD",
                            ProductDetail1 = "ACCESSORY",
                            ProductDetail2 = "GENERAL",
                            Country = "US",
                            // e.g ProductCode = "BULKTRI-WS-GE-A" //Filter in Response i.e multiple PackageDetail and compatibleServiceProvider
                        }
                    );

                    //1.Equipment
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductType = _ProductDescription == "DATA" ? "Service" : "Equipment",
                            ProductGroup = _term == null ? "PURCHASED" : "Financed",
                            ProductDesc = _ProductDescription,
                            ProductDetail1 = "Device",
                            ProductCode = product.MobilityDevice, // e.g Smart Phone
                            ContractTerm = _term,
                            Country = "US",
                        }
                    );

                    if (
                            StringHelper.CompareString(_ProductAccessType, "Cellular", StringHelper.ComparisonType.Equals) 
                            && 
                            (
                                StringHelper.CompareString(product.SimCarrierName, "ATT", StringHelper.ComparisonType.Equals)
                                || StringHelper.CompareString(product.SecondarySIMCarrierName, "ATT", StringHelper.ComparisonType.Equals)
                            )
                        )
                    {
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = $"{product.QuoteRequestLocationProductId}-{(++countPimCall)}",
                                ProductFamily = "Wireless Mobility",
                                ProductType = "Feature",
                                AccessType = _ProductAccessType,
                                ProductGroup = "N/A",
                                ProductDesc = "Data",
                                ProductCodeDesc = "AT&T International Day Pass",
                                ProductDetail1 = "INTERNATIONAL USAGE",
                                VendorName = "APEX"
                            }
                        );
                    }
                }

                #region 3. Add Data Plan MobilityPlan, SecondarySim for Mobility and Wireless BB
                void AddMobilityPlan(string _MobilityPlan)
                {
                    string _dataPlan =
                        _MobilityPlan.Contains(
                            "Unlimited",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                            ? "UNLIMITED"
                        : _MobilityPlan.Contains(
                            "STANDBY",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                            ? "STANDBY"
                        : String.Empty;

                    int indexGB1 = _MobilityPlan
                        .Split(' ')
                        .ToList()
                        .FindIndex(s =>
                            s.Contains("GB", StringComparison.OrdinalIgnoreCase)
                            || s.Contains("MB", StringComparison.OrdinalIgnoreCase)
                        );
                    if (indexGB1 > -1)
                    {
                        Tuple<decimal, string> speedAndUnit = HelperClass.GetSpeedAndUnit(
                            _MobilityPlan.Split(' ')[indexGB1].ToString()
                        ); // 3GB :converts to 3 GB
                        _dataPlan = string.Format(
                            speedAndUnit.Item1.ToString() + " " + speedAndUnit.Item2
                        );
                    }
                    #region DataPlan StandBy
                    // ProductDetail1: Individual Connection,  term = MTM datPlan = STANDBY
                    #endregion
                    var dataPlanSearch = new PimSearch()
                    {
                        CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                        ProductFamily = "Wireless Mobility",
                        ProductType = "Service",
                        AccessType = _ProductAccessType,
                        ProductDesc = "Data",
                        ProductDetail1 =
                                _MobilityPlan.Contains("Pooled") || _MobilityPlan.Contains("M2M")
                                    ? "Pooled Connection"
                                    : "Individual Connection",
                        ProductDetail2 = "Monthly Service",

                        DataPlan = _dataPlan,
                        ContractTerm = _MobilityPlan.Contains(
                                "STANDBY",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                                ? "MTM"
                                : _term
                    };

                    if (string.IsNullOrEmpty(product.ProductVendor) && StringHelper.CompareString(product.SimCarrierName, "Granite Multi Carrier SIM", StringHelper.ComparisonType.Equals))
                    {
                        dataPlanSearch.VendorName = product.SimCarrierName;
                    }
                    else if (!string.IsNullOrEmpty(product.ProductVendor) && !string.IsNullOrEmpty(product.GlobalZone))
                    {
                        dataPlanSearch.ProductAlias = product.GlobalZone;
                    }

                    _pimSearchList.Add(
                        dataPlanSearch
                    );
                }

                async Task<bool> AddWirelessBBPlan(string _MobilityPlan, bool prequalCheck = false)
                {
                    List<Connected2FiberResponseDto> wirelessBBPrequalDetails = prequalCheck
                        ? await _broadbandRepository.GetPIMDetails(
                            product.QuoteRequestLocationProductId
                        )
                        : null;

                    string _dataPlan =
                        _MobilityPlan.Contains(
                            "Unlimited",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                            ? "UNLIMITED"
                        : _MobilityPlan.Contains(
                            "STANDBY",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                            ? "STANDBY"
                        : String.Empty;

                    int indexGB1 = _MobilityPlan
                        .Split(' ')
                        .ToList()
                        .FindIndex(s =>
                            s.Contains("GB", StringComparison.OrdinalIgnoreCase)
                            || s.Contains("MB", StringComparison.OrdinalIgnoreCase)
                        );
                    if (indexGB1 > -1)
                    {
                        //e.g : 50M/50M - 300GB (5G)
                        Tuple<decimal, string> speedAndUnit = HelperClass.GetSpeedAndUnit(
                            _MobilityPlan.Split(' ')[indexGB1].ToString()
                        ); // 3GB :converts to 3 GB
                        _dataPlan = string.Format(
                            speedAndUnit.Item1.ToString() + " " + speedAndUnit.Item2
                        );
                    }

                    string pattern = @"(\d+)\s?M/(\d+)\s?M";

                    Match match = Regex.Match(_MobilityPlan, pattern);

                    decimal downloadSpeedKbps = 0;
                    decimal uploadSpeedKbps = 0;

                    if (match.Success)
                    {
                        string downloadSpeed = match.Groups[1].Value;
                        string uploadSpeed = match.Groups[2].Value;

                        if (wirelessBBPrequalDetails != null && wirelessBBPrequalDetails.Count > 0)
                        {
                            // Find by exact speed first
                            var exactSpeedRecord = wirelessBBPrequalDetails
                                .Where(s =>
                                    StringHelper.CompareString(
                                        downloadSpeed,
                                        s.GraniteSpeed,
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && StringHelper.CompareString(
                                        uploadSpeed,
                                        s.GraniteSpeed,
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                .FirstOrDefault();

                            if (exactSpeedRecord != null)
                            {
                                downloadSpeedKbps = Convert.ToDecimal(
                                    ConvertToKBPS(exactSpeedRecord.GraniteSpeed)
                                );
                                uploadSpeedKbps = Convert.ToDecimal(
                                    ConvertToKBPS(exactSpeedRecord.GraniteSpeed)
                                );
                            }
                            else
                            {
                                // If the exact speed isn't available, select the highest closest speed.
                                var recordsBySpeed = wirelessBBPrequalDetails
                                    .Where(s =>
                                        int.Parse(downloadSpeed) >= int.Parse(s.GraniteSpeed)
                                    )
                                    .OrderByDescending(x => x.GraniteSpeed)
                                    .ToList();

                                var closestWirelessBBSpeed = recordsBySpeed.FirstOrDefault();

                                if (closestWirelessBBSpeed != null)
                                {
                                    downloadSpeedKbps = Convert.ToDecimal(
                                        ConvertToKBPS(closestWirelessBBSpeed.GraniteSpeed)
                                    );
                                    uploadSpeedKbps = Convert.ToDecimal(
                                        ConvertToKBPS(closestWirelessBBSpeed.GraniteSpeed)
                                    );
                                }
                            }
                        }
                        else
                        {
                            downloadSpeedKbps = Convert.ToDecimal(ConvertToKBPS(downloadSpeed));
                            uploadSpeedKbps = Convert.ToDecimal(ConvertToKBPS(uploadSpeed));
                        }
                    }

                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Wireless Mobility",
                            ProductDesc = "WIRELESS BROADBAND",
                            ProductDetail1 = "INDIVIDUAL CONNECTION",
                            AccessType = _ProductAccessType,
                            ProductType = "Service",
                            DataPlan = _dataPlan,
                            DownloadSpeedInKbps = downloadSpeedKbps == 0 ? null : downloadSpeedKbps,
                            UploadSpeedInKbps = uploadSpeedKbps == 0 ? null : downloadSpeedKbps,
                            ContractTerm = _MobilityPlan.Contains(
                                "STANDBY",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                                ? "MTM"
                                : _term,
                        }
                    );

                    return true;
                }

                if (
                    product.AccessType.Contains(
                        "Wireless Broadband",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    bool prequalCheck = false;
                    if (product.MobilityPlan != null)
                    {
                        /*if (StringHelper.CompareString(product.SimCarrierName, "Verizon", StringHelper.ComparisonType.Contains))
                        {
                            prequalCheck = true;
                        }*/

                        await AddWirelessBBPlan(product.MobilityPlan, prequalCheck);
                    }
                    if (product.SecondarySIM != null)
                    {
                        /*if (StringHelper.CompareString(product.SecondarySIMCarrierName, "Verizon", StringHelper.ComparisonType.Contains))
                        {
                            prequalCheck = true;
                        }*/

                        await AddWirelessBBPlan(product.SecondarySIM, prequalCheck);
                    }
                }
                else
                {
                    if (product.MobilityPlan != null)
                    {
                        AddMobilityPlan(product.MobilityPlan);
                    }

                    if (product.SecondarySIM != null)
                    {
                        AddMobilityPlan(product.SecondarySIM);
                    }
                }
                #endregion

                #region Optional Services
                List<string> OptionalServices = product
                    .OptionalServices?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList();

                _pimSearchList.AddRange(
                    BuildMobilityOptionalPIMSearch(
                        ref countPimCall,
                        OptionalServices,
                        _ProductAccessType,
                        product.QuoteRequestLocationProductId
                    )
                );
                #endregion


                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response Mobility");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    //Bug # 112028 - Fix. Edgeboot plans being pulled into Mobility Quotes
                    pimResponseData.RemoveAll(p =>
                        p.productDesc.Equals("Data", StringComparison.InvariantCultureIgnoreCase)
                        && !string.IsNullOrEmpty(p.productDesc)
                        && p.productType.Equals(
                            "Service",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        && !string.IsNullOrEmpty(p.productType)
                        && IsValidMNSService(p.productCodeDesc)
                        && !string.IsNullOrEmpty(p.productCodeDesc)
                    );

                    // Remove all in PIM response that do not match the quote currency type
                    pimResponseData.RemoveAll(x =>
                        !StringHelper.CompareString(
                            x.currency,
                            quoteCurrencyType,
                            StringHelper.ComparisonType.Equals
                        )
                    );

                    List<PimProduct> _simCarrierSelected = new();

                    #region Response Filter

                    if (IsDeviceAvailable)
                    {
                        #region Response Filter : IsDeviceAvailable

                        //Step1: Find Right Device like Smartphone
                        PimProduct _MobilityDevice = new();
                        var __MobilityDeviceList = pimResponseData
                            .Where(p =>
                                p.productDesc.Equals(
                                    _ProductDescription,
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                && p.hasErrors == false
                            )
                            .ToList();
                        if (__MobilityDeviceList?.Count > 0)
                        {
                            _MobilityDevice = __MobilityDeviceList.FirstOrDefault();

                            if (_MobilityDevice != null && __MobilityDeviceList.Count > 1)
                            {
                                var mobilityDevicesToRemove = pimResponseData
                                    .Where(p =>
                                        p.productDesc.Equals(
                                            _ProductDescription,
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                        && p.hasErrors == false
                                    )
                                    .Except(new List<PimProduct>() { _MobilityDevice })
                                    .ToList();

                                foreach (var device in mobilityDevicesToRemove)
                                {
                                    pimResponseData.Remove(device);
                                }
                            }
                        }
                        else if (__MobilityDeviceList?.Count == 0) //No Equipement Found
                        {
                            var itemNoMatchEquipment = pimResponseData
                                .Where(p =>
                                    p.productDesc.ToUpper() == _ProductDescription.ToUpper()
                                )
                                .FirstOrDefault();
                            pimResponseData.RemoveAll(s =>
                                s.callerQueryId != itemNoMatchEquipment.callerQueryId
                            );
                        }

                        //Step2 and Step 3: Find Right SimCard from equipment PackageDetail and by SimCarrierName/SecondarySimCarrierName
                        if (!string.IsNullOrEmpty(_MobilityDevice.packageDetail))
                        {
                            //Sim Card [Max 2] : filter by A3productDescpList and compatibleServiceProviderName
                            //With PackageDetail: which can be multiple
                            List<string> packageDetails = _MobilityDevice
                                .packageDetail.Split(",", StringSplitOptions.TrimEntries)
                                .ToList();

                            var _SIMCardList = pimResponseData
                                .Where(p => p.productDesc == "SIM CARD" && p.hasErrors == false)
                                .ToList();
                            if (_SIMCardList?.Count > 0)
                            {
                                //var _SimCardGroupList = _SIMCardList.Where(p => p.productDesc == "SIM CARD" && p.hasErrors == false).GroupBy(p => p.callerQueryId).ToList();
                                //if(_SimCardGroupList)

                                var filteredSimCard = _SIMCardList
                                    .Where(s =>
                                        packageDetails.Contains(
                                            s.productCode,
                                            StringComparer.InvariantCultureIgnoreCase
                                        )
                                    )
                                    .ToList();

                                if (
                                    product.MobilityPlan != null
                                    && !string.IsNullOrEmpty(product.SimCarrierName)
                                )
                                {
                                    var _simCarrier1 = filteredSimCard
                                        .Where(s1 =>
                                            s1.compatibleServiceProviderName.Equals(
                                                product.SimCarrierName,
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                        .FirstOrDefault();
                                    if (!string.IsNullOrEmpty(_simCarrier1?.vendorName))
                                        _simCarrierSelected.Add(_simCarrier1);
                                }

                                if (
                                    product.SecondarySIM != null
                                    && !string.IsNullOrEmpty(product.SecondarySIMCarrierName)
                                )
                                {
                                    var _simCarrier2 = filteredSimCard
                                        .Where(s1 =>
                                            s1.compatibleServiceProviderName.Equals(
                                                product.SecondarySIMCarrierName,
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                        .FirstOrDefault();
                                    if (!string.IsNullOrEmpty(_simCarrier2?.vendorName))
                                        _simCarrierSelected.Add(_simCarrier2);
                                }
                                //Remove other SimCarrier that not match to _simCarrier1 and _simCarrier2
                                var _SimCarrierSelectedWithNoMatchVendor = _SIMCardList.Except(
                                    _simCarrierSelected
                                );

                                foreach (var item in _SimCarrierSelectedWithNoMatchVendor)
                                    pimResponseData.Remove(item);
                            }

                            //Step3: Find Right DataPlan from SimCard.VendorName(s) and by MobilityPlan/SecondarySim
                            #region DataPlan Filter Mobility Devices

                            var _DataPlansGroupList = pimResponseData
                                .Where(p => p.productDesc == "Data" && p.productType == "Service")
                                .GroupBy(s => s.callerQueryId)
                                .ToList();
                            List<PimProduct> selectedDataPlan = new();

                            if (_DataPlansGroupList?.Count > 0 && _simCarrierSelected?.Count > 0)
                            {
                                for (int i = 0; i < _DataPlansGroupList.Count; i++)
                                {
                                    bool secondaryDataPlanIndicatorFlag = false;

                                    if (i > 0)
                                        secondaryDataPlanIndicatorFlag = true;

                                    try
                                    {
                                        var simcarrierItem = _simCarrierSelected.ElementAt(i);
                                        if (simcarrierItem == null)
                                            break;
                                    }
                                    catch (Exception)
                                    {
                                        break;
                                    }
                                    // Prefer POD19 for ATT
                                    var DataPlanGroupInd = pimResponseData
                                        .Where(p =>
                                            p.productDesc == "Data"
                                            && p.productType == "Service"
                                            && p.hasErrors == false
                                            && p.callerQueryId
                                                == _DataPlansGroupList[i]
                                                    .FirstOrDefault()
                                                    .callerQueryId
                                        )
                                        .Where(s =>
                                            s.compatibleServiceProviderName.ToUpper()
                                                == _simCarrierSelected[i]
                                                    .compatibleServiceProviderName.ToUpper()
                                            && (
                                                !StringHelper.CompareString(
                                                    _simCarrierSelected[i],
                                                    "ATT",
                                                    StringHelper.ComparisonType.Equals
                                                )
                                                || StringHelper.CompareString(
                                                    s.productCodeDesc,
                                                    "POD19",
                                                    StringHelper.ComparisonType.Contains
                                                )
                                            )
                                        )
                                        .FirstOrDefault();

                                    if (DataPlanGroupInd != null)
                                    {
                                        DataPlanGroupInd.secondarySimiIndicator =
                                            secondaryDataPlanIndicatorFlag; //Update SecondaryFlag
                                        selectedDataPlan.Add(DataPlanGroupInd);
                                    }
                                    else //if HasError True or not found pimpricing then update SecondaryFlag only to indicate MobilityPlan1or MobilityPlan2
                                    {
                                        pimResponseData
                                            .Where(p =>
                                                p.productDesc == "Data"
                                                && p.productType == "Service"
                                                && p.callerQueryId
                                                    == _DataPlansGroupList[i]
                                                        .FirstOrDefault()
                                                        .callerQueryId
                                            )
                                            .FirstOrDefault()
                                            .secondarySimiIndicator =
                                            secondaryDataPlanIndicatorFlag;
                                    }
                                }

                                //Remove none filtered ones
                                var _DataPlanSelectedWithNoMatch = pimResponseData
                                    .Where(p =>
                                        p.productDesc == "Data"
                                        && p.productType == "Service"
                                        && p.hasErrors == false
                                    )
                                    .Except(selectedDataPlan)
                                    .ToList();

                                foreach (var item in _DataPlanSelectedWithNoMatch)
                                    pimResponseData.Remove(item);
                            }
                            else
                            {
                                pimResponseData.RemoveAll(p =>
                                    p.productDesc == "Data" && p.productType == "Service"
                                );
                            }
                            #endregion

                            #region Data Plan Filter : Wireless BB

                            var _WirelessBroadbandList = pimResponseData
                                .Where(p =>
                                    p.productDesc == "WIRELESS BROADBAND"
                                    && p.productType == "Service"
                                )
                                .GroupBy(s => s.callerQueryId)
                                .ToList();
                            List<PimProduct> selectedWirelessBroadbandPlan = new();

                            if (_WirelessBroadbandList?.Count > 0 && _simCarrierSelected?.Count > 0)
                            {
                                for (int i = 0; i < _WirelessBroadbandList.Count; i++)
                                {
                                    bool secondaryDataPlanIndicatorFlag = false;

                                    if (i > 0)
                                        secondaryDataPlanIndicatorFlag = true;

                                    try
                                    {
                                        var simcarrierItem = _simCarrierSelected.ElementAt(i);
                                        if (simcarrierItem == null)
                                            break;
                                    }
                                    catch (Exception)
                                    {
                                        break;
                                    }

                                    var WirelessBroadbandPlanGroupInd = pimResponseData
                                        .Where(p =>
                                            p.productDesc == "WIRELESS BROADBAND"
                                            && p.productType == "Service"
                                            && p.hasErrors == false
                                            && p.callerQueryId
                                                == _WirelessBroadbandList[i]
                                                    .FirstOrDefault()
                                                    .callerQueryId
                                        )
                                        .Where(s =>
                                            s.vendorName.ToUpper()
                                            == this.MobilityTranslateVendor(
                                                _simCarrierSelected[
                                                    i
                                                ].compatibleServiceProviderName,
                                                product.AccessType
                                            )
                                        )
                                        .FirstOrDefault();

                                    if (WirelessBroadbandPlanGroupInd != null)
                                    {
                                        selectedWirelessBroadbandPlan.Add(
                                            WirelessBroadbandPlanGroupInd
                                        );
                                        WirelessBroadbandPlanGroupInd.secondarySimiIndicator =
                                            secondaryDataPlanIndicatorFlag; //Update SecondaryFlag
                                    }
                                    else //if HasError True or not found pimpricing then update SecondaryFlag only to indicate MobilityPlan1or MobilityPlan2
                                    {
                                        pimResponseData
                                            .Where(p =>
                                                p.productDesc == "WIRELESS BROADBAND"
                                                && p.productType == "Service"
                                                && p.callerQueryId
                                                    == _WirelessBroadbandList[i]
                                                        .FirstOrDefault()
                                                        .callerQueryId
                                            )
                                            .FirstOrDefault()
                                            .secondarySimiIndicator =
                                            secondaryDataPlanIndicatorFlag;
                                    }
                                }

                                //Remove none filtered ones
                                var _WirelessBroadbandPlanSelectedWithNoMatch = pimResponseData
                                    .Where(p =>
                                        p.productDesc == "WIRELESS BROADBAND"
                                        && p.productType == "Service"
                                        && p.hasErrors == false
                                    )
                                    .Except(selectedWirelessBroadbandPlan)
                                    .ToList();

                                foreach (var item in _WirelessBroadbandPlanSelectedWithNoMatch)
                                    pimResponseData.Remove(item);
                            }
                            else
                            {
                                pimResponseData.RemoveAll(p =>
                                    p.productDesc == "WIRELESS BROADBAND"
                                    && p.productType == "Service"
                                );
                            }
                            #endregion
                        }

                        #endregion
                    }
                    else if (!IsDeviceAvailable)
                    {
                        #region Response Filter: IsDeviceAvailable =false

                        //First Collect simCarrier(s) from A3 SimCarrierName and SecondarSIMCarrierName
                        List<string> _simCarrierVendorList = new();
                        if (
                            product.MobilityPlan != null
                            && !string.IsNullOrEmpty(product.SimCarrierName)
                        )
                        {
                            string _carrierVendor = MobilityTranslateVendor(
                                product.SimCarrierName,
                                product.AccessType
                            );
                            _simCarrierVendorList.Add(_carrierVendor);
                        }

                        if (
                            product.SecondarySIM != null
                            && !string.IsNullOrEmpty(product.SecondarySIMCarrierName)
                        )
                        {
                            string _carrierVendor = MobilityTranslateVendor(
                                product.SecondarySIMCarrierName,
                                product.AccessType
                            );
                            _simCarrierVendorList.Add(_carrierVendor);
                        }

                        //Step3: Find Right DataPlan from SimCard.VendorName(s) and by MobilityPlan/SecondarySim
                        #region DataPlan Filter Mobility Devices - No Device

                        var _DataPlansGroupList = pimResponseData
                            .Where(p =>
                                p.productDesc == "Data"
                                && p.productType == "Service"
                                && p.hasErrors == false
                            )
                            .GroupBy(s => s.callerQueryId)
                            .ToList();
                        List<PimProduct> selectedDataPlan = new();

                        if (_DataPlansGroupList?.Count > 0)
                        {
                            for (int i = 0; i < _DataPlansGroupList.Count; i++)
                            {
                                bool secondaryDataPlanIndicatorFlag = false;

                                if (i > 0)
                                    secondaryDataPlanIndicatorFlag = true;

                                // Prefer POD19 for ATT
                                var DataPlanGroupInd = pimResponseData
                                    .Where(p =>
                                        p.productDesc == "Data"
                                        && p.productType == "Service"
                                        && p.callerQueryId
                                            == _DataPlansGroupList[i].FirstOrDefault().callerQueryId
                                    )
                                    .Where(s =>
                                        s.compatibleServiceProviderName.ToUpper()
                                            == _simCarrierVendorList[i].ToString()
                                        && (
                                            !StringHelper.CompareString(
                                                _simCarrierVendorList[i],
                                                "ATT",
                                                StringHelper.ComparisonType.Equals
                                            )
                                            || StringHelper.CompareString(
                                                s.productCodeDesc,
                                                "POD19",
                                                StringHelper.ComparisonType.Contains
                                            )
                                        )
                                    )
                                    .FirstOrDefault();

                                if (DataPlanGroupInd != null)
                                {
                                    DataPlanGroupInd.secondarySimiIndicator =
                                        secondaryDataPlanIndicatorFlag; //Update SecondaryFlag
                                    selectedDataPlan.Add(DataPlanGroupInd);
                                }
                            }

                            //Remove none filtered ones
                            var _DataPlanSelectedWithNoMatch = pimResponseData
                                .Where(p =>
                                    p.productDesc == "Data"
                                    && p.productType == "Service"
                                    && p.hasErrors == false
                                )
                                .Except(selectedDataPlan)
                                .ToList();

                            foreach (var item in _DataPlanSelectedWithNoMatch)
                                pimResponseData.Remove(item);
                        }
                        else
                        {
                            pimResponseData.RemoveAll(p =>
                                p.productDesc == "Data" && p.productType == "Service"
                            );
                        }
                        #endregion

                        #region Data Plan Filter : Wireless BB - No Device

                        var _WirelessBroadbandList = pimResponseData
                            .Where(p =>
                                p.productDesc == "WIRELESS BROADBAND"
                                && p.productType == "Service"
                                && p.hasErrors == false
                            )
                            .GroupBy(s => s.callerQueryId)
                            .ToList();
                        List<PimProduct> selectedWirelessBroadbandPlan = new();

                        if (_WirelessBroadbandList?.Count > 0 && _simCarrierVendorList?.Count > 0)
                        {
                            for (int i = 0; i < _WirelessBroadbandList.Count; i++)
                            {
                                bool secondaryDataPlanIndicatorFlag = false;

                                if (i > 0)
                                    secondaryDataPlanIndicatorFlag = true;

                                var WirelessBroadbandPlanGroupInd = pimResponseData
                                    .Where(p =>
                                        p.productDesc == "WIRELESS BROADBAND"
                                        && p.productType == "Service"
                                        && p.callerQueryId
                                            == _WirelessBroadbandList[i]
                                                .FirstOrDefault()
                                                .callerQueryId
                                    )
                                    .Where(s =>
                                        s.vendorName.ToUpper()
                                        == _simCarrierVendorList[i].ToString()
                                    )
                                    .FirstOrDefault();

                                if (WirelessBroadbandPlanGroupInd != null)
                                {
                                    WirelessBroadbandPlanGroupInd.secondarySimiIndicator =
                                        secondaryDataPlanIndicatorFlag; //Update SecondaryFlag
                                    selectedWirelessBroadbandPlan.Add(
                                        WirelessBroadbandPlanGroupInd
                                    );
                                }
                            }

                            //Remove none filtered ones
                            var _WirelessBroadbandPlanSelectedWithNoMatch = pimResponseData
                                .Where(p =>
                                    p.productDesc == "WIRELESS BROADBAND"
                                    && p.productType == "Service"
                                    && p.hasErrors == false
                                )
                                .Except(selectedWirelessBroadbandPlan)
                                .ToList();

                            foreach (var item in _WirelessBroadbandPlanSelectedWithNoMatch)
                                pimResponseData.Remove(item);
                        }
                        else
                        {
                            pimResponseData.RemoveAll(p =>
                                p.productDesc == "WIRELESS BROADBAND" && p.productType == "Service"
                            );
                        }
                        #endregion


                        #endregion
                    }

                    #region Optional Services : Updated externalQuoteLocationProductID
                    if (!string.IsNullOrEmpty(product.OptionalServices))
                    {
                        FilterMobilityOptionalPIMResponse(
                            OptionalServices,
                            ref pimResponseData,
                            product.SimCarrierName,
                            _ProductAccessType
                        );
                    }
                    #endregion

                    pimResponseData.Where(x =>
                        x.hasErrors == false
                        && StringHelper.CompareString(x.productCodeDesc, "AT&T International Day Pass", StringHelper.ComparisonType.Equals)
                    ).ForEach(z => {
                        z.price = 0;

                        if (z.price_wholesale != null && z.price_wholesale != 0)
                        {
                            z.price_wholesale = 0;
                        }

                        if (z.price_Channel_Rate != null && z.price_Channel_Rate != 0)
                        {
                            z.price_Channel_Rate = 0;
                        }
                    });

                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                    if (Shared.IsA3OrDev(companyId))
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ProductandPricingPending.ToString()
                        );
                    }
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error : " + product.ProductDesc
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (9c83b3d4-9a92-4c98-875d-d3062551d378) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (fa7cf2e8-a56a-4657-9667-ec49af6a586f) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Queries the PIM API for Mobility Accessory information based on the given quoteRequestLocationProductId and product.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID.</param>
        /// <param name="product">The Product_DB object containing product information.</param>
        /// <returns>A Task that represents the asynchronous operation, containing a PimResponse object with the PIM API query results.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the initial information.
        /// 2. Determines the product description, access type, term, and product group based on the given product.
        /// 3. Updates the quote detail status to ProductandPricingPending.
        /// 4. Creates a list of PimSearch objects based on the product information.
        /// 5. Gets the request ID and saves it to the database.
        /// 6. Connects to the PIM API and retrieves the response.
        /// 7. Processes the PIM API response, filtering the results based on the product information.
        /// 8. Saves the response to the database and updates the quote detail status accordingly.
        /// 9. Handles any exceptions that may occur during the process.
        /// </remarks>
        public async Task<PimResponse> QueryPIMApiForMobility_Accessory(
            int quoteRequestLocationProductId,
            Product_DB product
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForMobility {0} QuoteRequestLocationProductId - {1}",
                product.ProductDesc,
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("Mobility-Accessory-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                string _ProductDescription =
                    product
                        .ProductDesc.Replace(" ", "")
                        .Equals("SMARTPHONE", StringComparison.InvariantCultureIgnoreCase)
                        ? "Smart Phone"
                    : product
                        .ProductDesc.Replace(" ", "")
                        .Equals("BASICPHONE", StringComparison.InvariantCultureIgnoreCase)
                        ? "Basic Cell Phone"
                    : product.ProductDesc.Equals(
                        "AIR CARD",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "DATA"
                    : product.ProductDesc.Contains(
                        "Router",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "Wireless Router"
                    : product.ProductDesc.ToUpper();

                string _ProductAccessType =
                    product
                        .ProductDesc.Replace(" ", "")
                        .Equals("BASICPHONE", StringComparison.InvariantCultureIgnoreCase)
                    || product
                        .ProductDesc.Replace(" ", "")
                        .Equals("BasicPhone", StringComparison.InvariantCultureIgnoreCase)
                        ? "Cellular"
                        : "M2M/Iot";

                var _term =
                    product.Term == null || String.IsNullOrEmpty(product.Term)
                        ? null
                        : string.Concat(product.Term.Trim(), " YR");

                string _ProductGroup = _term == null ? "PURCHASED" : "FINANCED";
                //In US but not avaiable in Pim: if (_ProductDescription != "SMARTPHONE" || _ProductDescription != "BASICPHONE") _ProductGroup = "RENTAL";

                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();

                List<string> _optionalServices = product
                    .OptionalServices?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList();
                //e.g
                //string _MobilityPlan1 = product.MobilityPlan.ToString(); // "Granite Wireless - VzW - 3GB Pooled Smartphone (Plan B)";
                //string _MobilityPlan2 = product.SecondarySIM?.ToString();

                #region Add PimSearch

                //A.Sim Card : Gets ALL Sim Card and filter by SmartPhone.packageDetail = ProductCode
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            product.QuoteRequestLocationProductId.ToString(),
                            (000)
                        ), //e.g xxxxx-000
                        ProductFamily = "Wireless Mobility",
                        ProductType = "Equipment",
                        ProductGroup = "PURCHASED",
                        ProductDesc = "SIM CARD",
                        ProductDetail1 = "ACCESSORY",
                        ProductDetail2 = "GENERAL",
                        Country = "US",
                        // e.g ProductCode = "BULKTRI-WS-GE-A" //Filter in Response i.e multiple PackageDetail and compatibleServiceProvider
                    }
                );

                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response Mobility Accessory ");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter


                    PimProduct _SIMCardSelected = null;

                    if (product.SimCarrierName != null)
                        _SIMCardSelected = pimResponseData
                            .Where(p =>
                                p.productDesc == "SIM CARD"
                                && p.hasErrors == false
                                && p.compatibleServiceProviderName.Equals(product.SimCarrierName)
                            )
                            .FirstOrDefault();
                    if (_SIMCardSelected != null)
                    {
                        _SIMCardSelected = pimResponseData.FirstOrDefault();
                    }

                    pimResponseData.RemoveAll(p => p.index != _SIMCardSelected.index);

                    #endregion


                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error : " + product.ProductDesc
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (529946e5-aca6-4eba-b31c-29dcc90587a0) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (e8e895de-2513-4996-98ab-04752e90359f) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Creates a new PimSearch object for a Granite Unmatched Router.
        /// </summary>
        /// <param name="term">The contract term for the product.</param>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="pimCallCount">The call count for the PIM search.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the PimSearch object for the Granite Unmatched Router.</returns>
        protected PimSearch GraniteUnmatchedAddRouter(
            string term,
            int quoteRequestLocationProductId,
            int pimCallCount
        )
        {
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    quoteRequestLocationProductId.ToString(),
                    (pimCallCount)
                ), //e.g xxxxx-000
                ProductFamily = "Wireless Mobility",
                VendorName = "Granite",
                ContractTerm = term,
                ProductCodeDesc = "Granite Unmatched Router",
            };
        }

        /// <summary>
        /// Creates a new PimSearch object for a Granite Unmatched Tablet.
        /// </summary>
        /// <param name="term">The contract term for the product.</param>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="pimCallCount">The call count for the PIM search.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the PimSearch object for the Granite Unmatched Tablet.</returns>
        protected PimSearch GraniteUnmatchedAddTablet(
            string term,
            int quoteRequestLocationProductId,
            int pimCallCount
        )
        {
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    quoteRequestLocationProductId.ToString(),
                    (pimCallCount)
                ), //e.g xxxxx-000
                ProductFamily = "Wireless Mobility",
                VendorName = "Granite",
                ContractTerm = term,
                ProductCodeDesc = "Granite Unmatched Tablet",
            };
        }

        /// <summary>
        /// Creates a new PimSearch object for a Granite Unmatched Device.
        /// </summary>
        /// <param name="term">The contract term for the product.</param>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="pimCallCount">The call count for the PIM search.</param>
        /// <param name="productCode">The product code for the device.</param>
        /// <param name="isRouter">Wether it is a router, which affects the term we use.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the PimSearch object for the Granite Unmatched Device.</returns>
        protected PimSearch GraniteUnmatchedAddDevice(
            string term,
            int quoteRequestLocationProductId,
            int pimCallCount,
            string productCode,
            bool isRouter
        )
        {
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    quoteRequestLocationProductId.ToString(),
                    (pimCallCount)
                ), //e.g xxxxx-000
                ProductFamily = "Wireless Mobility",
                ProductType = "Equipment",
                ProductCode = productCode, //product.MobilityDevice,
                ContractTerm =
                    term.Equals("MTM", StringComparison.InvariantCultureIgnoreCase) && isRouter
                        ? "1 YR"
                        : term, // US# 95031
            };
        }

        /// <summary>
        /// Queries the PIM API for a mobility plan based on the specified location and product details. This method performs several operations like standardizing product descriptions,
        /// determining product access types, building PIM search filters, invoking the PIM API, and processing the API response. It also handles updating quote detail statuses and logging.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The identifier of the quote request location product.</param>
        /// <param name="product">The product details that include description, access type, term, optional services, etc.</param>
        /// <returns>
        /// A <see cref="PimResponse"/> object which contains the mobility plan data from the PIM API or <c>null</c> if an error occurs.
        /// </returns>
        /// <remarks>
        /// This method is part of the middleware that interfaces with the PIM API to provide mobile plan quotes. It utilises helper methods to add router,
        /// tablet, and device details to the search query. It also processes optional services for the quote. If an exception occurs, the status of the quote
        /// is updated to an error state, and an error log is recorded.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during operations. Logs and updates quote details accordingly.</exception>
        /// <exception cref="Exception">Thrown when an unspecified exception occurs. Logs and updates quote details accordingly.</exception>
        public async Task<PimResponse> QueryPIMApiForMobility_PlanOnly(
            int quoteRequestLocationProductId,
            Product_DB product
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForMobility {0} QuoteRequestLocationProductId - {1}",
                product.ProductDesc,
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("Mobility-PlanOnly-PIM", "PIM");
            PimResponse _pimResponse = null;
            int countPimCall = 0;

            try
            {
                string _ProductDescription =
                    product
                        .ProductDesc.Replace(" ", "")
                        .Equals("SMARTPHONE", StringComparison.InvariantCultureIgnoreCase)
                        ? "Smart Phone"
                    : product
                        .ProductDesc.Replace(" ", "")
                        .Equals("BASICPHONE", StringComparison.InvariantCultureIgnoreCase)
                        ? "Basic Cell Phone"
                    : product.ProductDesc.Equals(
                        "AIR CARD",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "DATA"
                    : product.ProductDesc.Contains(
                        "Router",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "Wireless Router"
                    : product.ProductDesc.ToUpper();

                string _ProductAccessType =
                    product
                        .AccessType.Replace(" ", "")
                        .Equals("VOICE", StringComparison.InvariantCultureIgnoreCase)
                        ? "Cellular"
                    : product
                        .AccessType.Replace(" ", "")
                        .Contains("Data", StringComparison.InvariantCultureIgnoreCase)
                    || product.AccessType.Contains(
                        "Wireless Broadband",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "M2M/Iot"
                    : string.Empty;

                var _term =
                    product.Term == null || String.IsNullOrEmpty(product.Term) ? null
                    : product.Term.Trim().Equals("MTM", StringComparison.InvariantCultureIgnoreCase)
                        ? "MTM"
                    : string.Concat(product.Term.Trim(), " YR");

                string _ProductGroup = _term == null ? "PURCHASED" : "FINANCED";

                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();

                #region Add PimSearch

                if (
                    product.ProductDesc.Equals(
                        "Plan Only",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    if (
                        product.MobilityDevice.Contains(
                            "Router",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    {
                        var graniteRouter = GraniteUnmatchedAddRouter(
                            _term,
                            product.QuoteRequestLocationProductId,
                            ++countPimCall
                        );

                        if (graniteRouter != null)
                        {
                            _pimSearchList.Add(graniteRouter);
                        }
                    }
                    else if (
                        product.MobilityDevice.Contains(
                            "Tablet",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    {
                        var graniteTablet = GraniteUnmatchedAddTablet(
                            _term,
                            product.QuoteRequestLocationProductId,
                            ++countPimCall
                        );

                        if (graniteTablet != null)
                        {
                            _pimSearchList.Add(graniteTablet);
                        }
                    }
                }
                else if (
                    product.ProductDesc.Contains(
                        "Router",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    var graniteRouter = GraniteUnmatchedAddRouter(
                        _term,
                        product.QuoteRequestLocationProductId,
                        ++countPimCall
                    );

                    if (graniteRouter != null)
                    {
                        _pimSearchList.Add(graniteRouter);
                    }

                    var graniteDevice = GraniteUnmatchedAddDevice(
                        _term,
                        product.QuoteRequestLocationProductId,
                        ++countPimCall,
                        product.MobilityDevice,
                        product.ProductDesc.Contains(
                            "Router",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    );

                    if (graniteDevice != null)
                    {
                        _pimSearchList.Add(graniteDevice);
                    }
                }
                else if (
                    product.ProductDesc.Contains(
                        "Tablet",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    var graniteTablet = GraniteUnmatchedAddTablet(
                        _term,
                        product.QuoteRequestLocationProductId,
                        ++countPimCall
                    );

                    if (graniteTablet != null)
                    {
                        _pimSearchList.Add(graniteTablet);
                    }

                    var graniteDevice = GraniteUnmatchedAddDevice(
                        _term,
                        product.QuoteRequestLocationProductId,
                        ++countPimCall,
                        product.MobilityDevice,
                        product.ProductDesc.Contains(
                            "Router",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    );

                    if (graniteDevice != null)
                    {
                        _pimSearchList.Add(graniteDevice);
                    }
                }

                // Optional Services
                List<string> OptionalServices = product
                    .OptionalServices?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList();

                if (OptionalServices != null && OptionalServices.Count() > 0)
                {
                    _pimSearchList.AddRange(
                        BuildMobilityOptionalPIMSearch(
                            ref countPimCall,
                            OptionalServices,
                            _ProductAccessType,
                            product.QuoteRequestLocationProductId
                        )
                    );
                }

                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response Mobility Plan");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Response Filter

                    pimResponseData.RemoveAll(x =>
                        !string.IsNullOrEmpty(x.productCodeDesc)
                        && !string.IsNullOrEmpty(x.compatibleServiceProviderName)
                        && (
                            x.productCodeDesc.Equals(
                                "Granite Unmatched Tablet",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            || x.productCodeDesc.Equals(
                                "Granite Unmatched Router",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        && !x.compatibleServiceProviderName.Equals(
                            "VERIZON WIRELESS",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    );

                    if (OptionalServices != null && OptionalServices.Count() > 0)
                    {
                        FilterMobilityOptionalPIMResponse(
                            OptionalServices,
                            ref pimResponseData,
                            product.SimCarrierName,
                            _ProductAccessType
                        );
                    }

                    #endregion


                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error : " + product.ProductDesc
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (6220333f-d4ad-483b-ac9b-29042f657406) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (2d531fd6-b101-44eb-953f-1dcaadcc3428) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        #endregion

        #region VOC

        /// <summary>
        /// Queries the PIM API for VOC (Voice Over Cable) information based on the provided IBBRequest, quoteRequestLocationProductId, and Product_DB.
        /// </summary>
        /// <param name="connectedToFiberBroadbandEvent">An IBBRequest object containing information about the connected fiber broadband event.</param>
        /// <param name="quoteRequestLocationProductId">An integer representing the quote request location product ID.</param>
        /// <param name="product">A Product_DB object containing information about the product.</param>
        /// <returns>A Task that represents the asynchronous operation, with a PimResponse object containing the PIM API response for the VOC query.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the start of the QueryPIMApiForVOC operation for the given quoteRequestLocationProductId.
        /// 2. Updates the quote detail status to ProductandPricingPending.
        /// 3. Retrieves the list of Connected2FiberResponseDto objects for the given quoteRequestLocationProductId.
        /// 4. If the list is not empty, iterates through the Connected2FiberResponseDto objects and performs the following steps for each:
        ///    a. Calls QueryForVOC_GetSearchRecord to get a list of PimSearch records.
        ///    b. Calls QueryForVOC_ProcessResponse to process the response and returns a PimResponse object.
        /// 5. If the list is empty, updates the quote detail status to NoCarrierFound.
        /// 6. Returns the PimResponse object.
        /// </remarks>
        public async Task<PimResponse> QueryForVOC(
            IBBRequest connectedToFiberBroadbandEvent,
            int quoteRequestLocationProductId,
            Product_DB product,
            string companyId = ""
        )
        {
            _logger.LogInformation(
                "QueryPIMApiForVOC for QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("VOC-PIM", "PIM");
            PimResponse _pimResponse = null;

            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                var _connectFiberResponseList = await _broadbandRepository.GetPIMDetails(
                    quoteRequestLocationProductId
                );

                if (_connectFiberResponseList != null && _connectFiberResponseList.Count > 0)
                {
                    bool IsNotPIMProcessed = false;
                    foreach (Connected2FiberResponseDto dto in _connectFiberResponseList)
                    {
                        List<PimSearch> _listPimSearchRecord = await QueryForVOC_GetSearchRecord(
                            dto,
                            product
                        );
                        _pimResponse = await QueryForVOC_ProcessResponse(
                            connectedToFiberBroadbandEvent.QuoteBusinessUnit,
                            quoteRequestLocationProductId,
                            dto,
                            _listPimSearchRecord,
                            product
                        );

                        if (_pimResponse == null)
                        {
                            IsNotPIMProcessed = true;
                            break;
                        }
                    }

                    //Update single status of multiple carriers if exists
                    if (IsNotPIMProcessed)
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorPIM.ToString()
                        );
                        _pimResponse = null;
                    }
                    else
                    {
                        //Update status : QuoteDetailStatus.CompletedPIM commented for CMS : CMS Call to made
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.CompletedPIM.ToString()
                        );

                        if (Shared.IsA3OrDev(companyId))
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.ProductandPricingPending.ToString()
                            );
                        }
                    }
                }
                else
                {
                    //Update status: NoCarrierFound - no saved of required Data
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoCarrierFound.ToString()
                    );
                }
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);

                throw;
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }

        /// <summary>
        /// Queries for Voice Over Cable (VOC) search records based on the provided Connected2FiberResponseDto item and Product_DB product.
        /// </summary>
        /// <param name="item">A Connected2FiberResponseDto object containing information about the product and its terms.</param>
        /// <param name="product">A Product_DB object containing information about the product's details.</param>
        /// <returns>A Task that represents the asynchronous operation, containing a list of PimSearch objects with the VOC search records.</returns>
        /// <remarks>
        /// This method creates a list of PimSearch objects for each vendor in the GraniteVendor property of the Connected2FiberResponseDto item.
        /// The PimSearch objects are populated with information from the Connected2FiberResponseDto item and the Product_DB product.
        /// </remarks>
        private async Task<List<PimSearch>> QueryForVOC_GetSearchRecord(
            Connected2FiberResponseDto item,
            Product_DB product
        )
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            await Task.Run(() =>
            {
                int countPimCallId = 0;

                var _term = item.Term.ToLower().Contains("mtm")
                    ? item.Term.ToUpper()
                    : string.Concat(item.Term.Trim(), " YR");

                List<string> A3productDescpList = product
                    .ProductDesc?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList();

                //var _accessTerm =
                string[] grtVendors = item.GraniteVendor.Split('/');

                //iterate by Vendor
                foreach (var itemGrtVendor in grtVendors)
                {
                    #region Add pim search record

                    //1. Service : Main Line
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCallId)
                            ),
                            ProductFamily = "VoIP",
                            ProductType = "SERVICE",
                            AccessType = "CABLE",
                            ProductGroup = "INDIVIDUAL",
                            ProductDesc = "VOICE OVER CABLE",
                            ProductCodeDesc = "MAIN LINE",
                            ProductDetail1 = "SUBSCRIBER",
                            ProductDetail2 = "MONTHLY SERVICE",
                            VendorName = itemGrtVendor,
                            ContractTerm = _term,
                            StateCode = item.State,
                        }
                    );

                    //2. Surcharge: EUCL
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCallId)
                            ),
                            ProductFamily = "VoIP",
                            ProductType = "REGULATORY CHARGE",
                            AccessType = "CABLE",
                            ProductGroup = "INDIVIDUAL",
                            ProductDesc = "VOICE OVER CABLE",
                            ProductDetail1 = "EUCL",
                            VendorName = itemGrtVendor,
                            StateCode = item.State,
                        }
                    );

                    //3. Surcharge: ARC
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCallId)
                            ),
                            ProductFamily = "VoIP",
                            ProductType = "REGULATORY CHARGE",
                            AccessType = "CABLE",
                            ProductGroup = "INDIVIDUAL",
                            ProductDesc = "VOICE OVER CABLE",
                            ProductDetail1 = "ARC",
                            VendorName = itemGrtVendor,
                            StateCode = null,
                        }
                    );

                    //4. Surcharge: LNP
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                item.PartnerResponseLocationProductID.ToString(),
                                (++countPimCallId)
                            ),
                            ProductFamily = "VoIP",
                            ProductType = "REGULATORY CHARGE",
                            AccessType = "CABLE",
                            ProductGroup = "INDIVIDUAL",
                            ProductDesc = "VOICE OVER CABLE",
                            ProductDetail1 = "LNP",
                            VendorName = itemGrtVendor,
                            StateCode = null,
                        }
                    );

                    //5. Installation: As in Broadband for Comcast, cox and spectrum User Story 64286: Serviceability Provider: Get Installation for VOC
                    if (item.Term.ToLower().Contains("mtm") || Convert.ToInt32(item.Term) < 3)
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}",
                                    item.PartnerResponseLocationProductID.ToString(),
                                    (++countPimCallId)
                                ),
                                ProductFamily = "BROADBAND", //item.ProductFamily,
                                ProductType = "SERVICE",
                                ProductGroup = "COAX",
                                AccessType = "CABLE",
                                ProductDetail1 = "STATIC",
                                ProductDetail2 = "INSTALLATION",
                                VendorName = itemGrtVendor,
                                ContractTerm = _term,
                                ProductAlias = null,
                            }
                        );
                    }
                    #endregion
                } //end for loop

                //Enhanced Feature: VOICEMAIL
                if (
                    A3productDescpList != null
                    && IsProductCodeAvailable(A3productDescpList, "Voicemail")
                )
                {
                    listPimSearch.Add(
                        GetPIMSearchRecordForVoip_VoiceMail(
                            item.PartnerResponseLocationProductID.ToString(),
                            ++countPimCallId
                        )
                    );
                }
            });

            return listPimSearch;
        }

        /// <summary>
        /// Queries the PIM API for a list of PimSearch objects and processes the response.
        /// </summary>
        /// <param name="quoteBusinessUnit">The business unit associated with the quote.</param>
        /// <param name="quoteRequestLocationProductID">The location product ID associated with the quote request.</param>
        /// <param name="connectedResponse">The Connected2Fiber response data transfer object.</param>
        /// <param name="_pimSearchList">A list of PimSearch objects to be queried.</param>
        /// <param name="product">The VoC Product to be quoted</param>
        /// <returns>A PimResponse object containing the results of the PIM API query, or null if the query was unsuccessful.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Saves the internal service request to the database.
        /// 2. Connects to the PIM API and retrieves the response.
        /// 3. Processes the PIM API response, removing duplicates and saving the response to the database.
        /// 4. VOC: only one vendor exists. But Rule created for Spectrum - if Timewarner and Charter both retuned from PIM then always pick Timewarner.
        /// 5. Updates the quote detail status based on the success or failure of the PIM API query.
        /// </remarks>
        private async Task<PimResponse> QueryForVOC_ProcessResponse(
            string quoteBusinessUnit,
            int quoteRequestLocationProductID,
            Connected2FiberResponseDto connectedResponse,
            List<PimSearch> _pimSearchList,
            Product_DB product
        )
        {
            PimResponse pimResponse = null;
            int RequestDbId;

            string strConvertUnit = string.Empty;
            try
            {
                #region Get RequestID
                //1.Request Saving
                List<int> _partnerResponseLocationProductID = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                //2.1Request is saving for only unique locationProductId
                RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _partnerResponseLocationProductID,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _logger.LogInformation(
                    "Pim Request JSON of VOC {0}",
                    quoteRequestLocationProductID.ToString()
                );
                pimResponse = await ConnectPIMApi(_pimSearchList);

                //4 PIM API Response
                #region Process for Response
                if (pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = pimResponse.data.ToList();

                    //Remove all Teleworker
                    pimResponseData.RemoveAll(s => s.productAlias == "Teleworker");

                    // Duplicate remove
                    //Lastly again if still exists more for same id - For ALL incase
                    {
                        var listCallerQueryID = pimResponseData
                            .GroupBy(s => s.callerQueryId)
                            .ToList();
                        foreach (var itemgroup in listCallerQueryID)
                        {
                            var item = itemgroup.OrderBy(s => s.price).FirstOrDefault();
                            pimResponseData.RemoveAll(i =>
                                i.callerQueryId == item.callerQueryId && i.index != item.index
                            );
                        }
                    }
                    #region VoiceMail
                    List<string> A3productDescpList = product
                        .ProductDesc?.Split(",", StringSplitOptions.TrimEntries)
                        .ToList();
                    pimResponseData
                        .Where(c => c.productCodeDesc?.ToUpper() == "STANDALONE VOICEMAIL")
                        .ToList()
                        .ForEach(i =>
                            i.externalQuoteLocationProductID =
                                GetExternalIdForProductCodeDescAvailable(
                                    A3productDescpList,
                                    "VOICEMAIL"
                                )
                        );
                    #endregion

                    //User Story 62458: Serviceability Provider: Default Spectrum vendor for VOC
                    //Rule: In Spectrum if Timewarner and Charter exists then pick Timewarner as default. E.g
                    //Default Spectrum TimeWarner when picked - Remove all Spectrum Charter that includes mainline, eucl, arc and lnp
                    //Spectrum Charter when picked - Remove all Spectrum Timewarner that includes mainline, eucl, arc and lnp
                    if (pimResponseData.Any(r => r.vendorName.ToUpper().Contains("SPECTRUM")))
                    {
                        if (
                            pimResponseData.Any(r =>
                                r.vendorName.ToUpper() == "SPECTRUM - TIME WARNER"
                                && r.productCodeDesc == "MAIN LINE"
                                && r.hasErrors == false
                            )
                        )
                        {
                            pimResponseData.RemoveAll(r =>
                                r.vendorName.ToUpper() == "SPECTRUM - CHARTER"
                            );
                        }
                        else if (
                            pimResponseData.Any(r =>
                                r.vendorName.ToUpper() == "SPECTRUM - TIME WARNER"
                                && r.productCodeDesc == "MAIN LINE"
                                && r.hasErrors == true
                            )
                        )
                        {
                            if (
                                pimResponseData.Any(r =>
                                    r.vendorName.ToUpper() == "SPECTRUM - CHARTER"
                                    && r.productCodeDesc == "MAIN LINE"
                                    && r.hasErrors == false
                                )
                            )
                            {
                                pimResponseData.RemoveAll(r =>
                                    r.vendorName.ToUpper() == "SPECTRUM - TIME WARNER"
                                );
                            }
                            else
                            {
                                pimResponseData.RemoveAll(r =>
                                    r.vendorName.ToUpper() == "SPECTRUM - CHARTER"
                                );
                            }
                        }
                    }

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductID,
                            pimResponseData,
                            null,
                            HasPartnerResponse: true
                        )
                    );

                    //Update status : see Parent Method QueryForVOC() for ProductID:CompletedPIM, ProductandPricingPending
                }
                else
                {
                    pimResponse = null;
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error"
                    );

                    //Update status : see Parent Method QueryForVOC() for ProductID:CompletedPIM, ProductandPricingPending
                }
                #endregion
            }
            catch (Exception ex)
            {
                pimResponse = null;

                //Update status : Error PIM

                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (2E6633B4-6988-4127-AD3A-796F048EAF3D) Exception: {ex.Message}"
                );
            }

            return pimResponse;
        }

        #endregion

        #region Edgeboot
        /// <summary>
        /// This method is used to query the PIM API for Edgeboot. It updates the status of the quote, prepares the PIM requests, gets the RequestID, connects to the PIM API, processes the response, and handles any exceptions that may occur during the process.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="product">The product details.</param>
        /// <returns>Returns a PimResponse object containing the response from the PIM API.</returns>
        /// <remarks>
        /// This method performs several operations. First, it updates the status of the quote to 'ProductandPricingPending'. Then, it prepares a list of PIM requests based on the product details. The method also handles special cases where the ServiceLevelTier is 'Yes' or the ProdDesc is 'Add On'. After preparing the requests, it saves the internal service request to the database and gets the RequestID. The method then connects to the PIM API and logs the response. Finally, it processes the response from the PIM API, updates the status of the quote based on the response, and saves the internal service response to the database. If any exceptions occur during the process, the method catches them, logs the error, updates the status of the quote to 'ErrorPIM', and returns null.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference exception occurs during the process.</exception>
        /// <exception cref="Exception">Thrown when a general exception occurs during the process.</exception>
        public async Task<PimResponse> QueryPIMApiForEdgeboot(
            int quoteRequestLocationProductId,
            Product_DB product,
            string companyId = ""
        )
        {
            PimResponse _pimResponse = null;
            var _dataPlan = "";
            ISpan span = APM.getSpan("Edgeboot-PIM", "PIM");
            
            try
            {
                //Update status: ProductandPricingPending
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                List<PimSearch> _pimSearchList = new();
                int countPimCall = 0;

                #region PIM Requests

                var isProductEdgebootPRO =
                    !string.IsNullOrEmpty(product.AccessType)
                    && product.AccessType.Contains(
                        "pro",
                        StringComparison.InvariantCultureIgnoreCase
                    );

                // Main Service (Default)
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            product.QuoteRequestLocationProductId.ToString(),
                            (000)
                        ), //e.g xxxxx-000
                        ProductFamily = "Access",
                        ProductType = "Professional Service",
                        ProductGroup = "MANAGED SERVICE",
                        AccessType = "ACCESS REMEDIATION",
                        ProductDesc = "Managed PDU",
                        ProductDetail1 = "MANAGED SERVICES",
                        ProductCodeDesc = isProductEdgebootPRO ? "edgebootPro" : "EDGEBOOT",
                        ContractTerm = "3 YR",
                    }
                );

                // Mobility Plan
                if (isProductEdgebootPRO)
                {
                    // Default Mobility Plan - "500MB T-Mobile Data Plan"
                    string _MobilityPlan = !string.IsNullOrEmpty(product.MobilityPlan)
                        ? product.MobilityPlan
                        : "500MB T-Mobile Data Plan";

                    int indexGB1 = _MobilityPlan
                        .Split(' ')
                        .ToList()
                        .FindIndex(s =>
                            s.Contains("GB", StringComparison.OrdinalIgnoreCase)
                            || s.Contains("MB", StringComparison.OrdinalIgnoreCase)
                        );

                    if (indexGB1 > -1)
                    {
                        Tuple<decimal, string> speedAndUnit = HelperClass.GetSpeedAndUnit(
                            _MobilityPlan.Split(' ')[indexGB1].ToString()
                        ); // 3GB :converts to 3 GB
                        _dataPlan = string.Format(
                            speedAndUnit.Item1.ToString() + " " + speedAndUnit.Item2
                        );
                    }

                    var edgeBootRequest = _pimSearchList
                        .Where(s =>
                            s.ProductCodeDesc.Equals(
                                "edgebootPro",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        .FirstOrDefault();

                    if (edgeBootRequest != null)
                    {
                        edgeBootRequest.DataPlan = _dataPlan;
                    }
                }

                // Port Service (condidition Qty)
                var iQty = Convert.ToInt16(product.ProductDesc?.ToString());
                if ((iQty >= 2 && !isProductEdgebootPRO) || (iQty > 4 && isProductEdgebootPRO))
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "Access",
                            ProductType = "Professional Service",
                            ProductGroup = "MANAGED SERVICE",
                            AccessType = "ACCESS REMEDIATION",
                            ProductDesc = "Managed PDU",
                            ProductDetail1 = "MANAGED SERVICES",
                            ProductCodeDesc = "EDGEBOOT PORT",
                            ContractTerm = "3 YR",
                        }
                    );
                }

                // Equipment (Default)
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}",
                            product.QuoteRequestLocationProductId.ToString(),
                            (++countPimCall)
                        ),
                        ProductFamily = "Access",
                        ProductType = "EQUIPMENT",
                        ProductGroup = "RENTAL",
                        AccessType = "N/A",
                        ProductDesc = "Managed PDU",
                        ProductDetail1 = "DEVICE",
                        ProductCode = isProductEdgebootPRO ? "edgebootPro" : "EDGEBOOT",
                    }
                );

                // Installation: When the ServiceLevelTier is Yes
                if (
                    product.ServiceLevelTier?.Equals(
                        "Yes",
                        StringComparison.InvariantCultureIgnoreCase
                    ) == true
                )
                {
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}",
                                product.QuoteRequestLocationProductId.ToString(),
                                (++countPimCall)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "SERVICE",
                            AccessType = "FE TAIL",
                            ProductDesc = "DIA",
                            ProductCodeDesc = "ACTIVATION",
                            ProductDetail1 = "SERVICE ACTIVATION",
                            ContractTerm = "3 YR",
                        }
                    );
                }

                // Optional Services
                //IE: Noverage - Overage Protection Plan||a9Mbf000000cAxfEAE,Static IP||b9Mbf000000cAxfEAz
                string[] splitOptionalServices = [];

                if (!string.IsNullOrEmpty(product.OptionalServices))
                {
                    splitOptionalServices = product.OptionalServices.Split(",", StringSplitOptions.TrimEntries);

                    if (splitOptionalServices.Length > 0)
                    {
                        foreach (string service in splitOptionalServices) 
                        {
                            var splitService = service.Split("||", StringSplitOptions.TrimEntries);

                            if (splitService.Length == 2)
                            {
                                if (StringHelper.CompareString(splitService[0], "Static IP", StringHelper.ComparisonType.Contains))
                                {
                                    _pimSearchList.Add(
                                        new PimSearch()
                                        {
                                            CallerQueryId = $"{product.QuoteRequestLocationProductId}-{splitService[1]}",
                                            ProductFamily = "Wireless Mobility",
                                            ProductType = "Feature",
                                            ProductGroup = "N/A",
                                            AccessType = "M2M/Iot",
                                            ProductDesc = "Data",
                                            ProductDetail1 = "Static IP"
                                        }
                                    );
                                } 
                                else if (StringHelper.CompareString(splitService[0], "Noverage", StringHelper.ComparisonType.Contains))
                                {
                                    _pimSearchList.Add(
                                        new PimSearch()
                                        {
                                            CallerQueryId = $"{product.QuoteRequestLocationProductId}-{splitService[1]}",
                                            ProductFamily = "Wireless Mobility",
                                            ProductType = "Feature",
                                            ProductGroup = "N/A",
                                            AccessType = "M2M/Iot",
                                            ProductDesc = "Data",
                                            ProductDetail1 = "Data Overage",
                                            ProductCodeDesc = "NOverage - Overage Protection Plan"
                                        }
                                    );
                                }
                            }
                        }
                    }
                }

                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response Edgeboot");

                #region Process the Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    pimResponseData.Where(x => StringHelper.CompareString(x.productFamily, "Wireless Mobility", StringHelper.ComparisonType.Contains) && StringHelper.CompareString(x.productType, "Feature", StringHelper.ComparisonType.Contains)).ForEach(v => {
                        var splitCallerQueryId = v.callerQueryId.Split("-", StringSplitOptions.TrimEntries);
                        if (splitCallerQueryId.Length == 2)
                        {
                            v.externalQuoteLocationProductID = splitCallerQueryId[1];
                        }
                    });

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                    if (Shared.IsA3OrDev(companyId))
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ProductandPricingPending.ToString()
                        );
                    }
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );

                    _pimResponse = null;
                    //comment = "PIM " + "Failed";
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error : " + product.ProductDesc
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                APM.spanCaptureException(span, ex);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (38e1c274-6761-4f85-ba16-84a143e23ad2) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                APM.spanCaptureException(span, ex);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (0ef18bca-ab23-4669-888c-d38bd10f41e8) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }
            return _pimResponse;
        }
        #endregion

        /// <summary>
        /// Determines whether the provided string represents a valid Managed Network Services (MNS) service type. The method checks if the input string matches
        /// specific valid MNS service types while ensuring it does not include the corresponding "false" variants.
        /// </summary>
        /// <param name="mainString">The object to be evaluated, which is expected to be a string representing the MNS service type.</param>
        /// <returns>
        /// A <see cref="bool"/> indicating whether the passed string contains a valid MNS service type and does not include the false variant. Returns <c>true</c> if valid, otherwise <c>false</c>.
        /// </returns>
        /// <remarks>
        /// This method cleans the input string by removing spaces and then checks if it contains one of the valid MNS service types without including the false variant.
        /// </remarks>

        public static bool IsValidMNSService(object mainString)
        {
            if (mainString is not string str || string.IsNullOrEmpty(str))
                return false;

            // Remove spaces from the main string
            string cleanedMainString = str.Replace(" ", "");

            // Define target strings
            string essential = "ManagedNetworkServices-Essentials";
            string essentialFalse = "ManagedNetworkServices-Essentials(false)";
            string enhanced = "ManagedNetworkServices-Enhanced";
            string enhancedFalse = "ManagedNetworkServices-Enhanced(false)";

            // Check if cleanedMainString contains valid target strings without the false variants

            bool isValid =
                (
                    StringHelper.CompareString(
                        cleanedMainString,
                        essential,
                        StringHelper.ComparisonType.Contains
                    )
                    && !StringHelper.CompareString(
                        cleanedMainString,
                        essentialFalse,
                        StringHelper.ComparisonType.Contains
                    )
                )
                || (
                    StringHelper.CompareString(
                        cleanedMainString,
                        enhanced,
                        StringHelper.ComparisonType.Contains
                    )
                    && !StringHelper.CompareString(
                        cleanedMainString,
                        enhancedFalse,
                        StringHelper.ComparisonType.Contains
                    )
                );

            return isValid;
        }

        /// <summary>
        /// Checks if the provided product description array meets the conditions for Edgeboot+.
        /// </summary>
        /// <param name="productDescription">A string containing the product description and IP quantity.</param>
        /// <returns>True if the product is a valid Managed Network Service and meet the IP quantity; otherwise, false.</returns>
        public static bool AddEdgebootPlus(string productDescription)
        {
            if (productDescription is not string str || string.IsNullOrEmpty(str))
                return false;

            var serviceDetailsArray = string.IsNullOrWhiteSpace(productDescription)
                ? Array.Empty<string>()
                : productDescription.Split(",", StringSplitOptions.TrimEntries);

            // First description and IP quantity
            var productInfo =
                serviceDetailsArray.FirstOrDefault()?.Split("||", StringSplitOptions.TrimEntries)
                ?? Array.Empty<string>();

            bool isManagedNetworkService =
                productInfo.Length > 0 && IsValidMNSService(productInfo[0])
                    ? IsValidMNSService(productInfo[0])
                    : false;
            var ipQuantity =
                (productInfo.Length > 1 && int.TryParse(productInfo[1], out var temp) && temp >= 0)
                    ? temp
                    : 0;

            if (isManagedNetworkService && ipQuantity >= 2)
            {
                return true; // Valid Managed Service with required IPs
            }

            return false;
        }

        /// <summary>
        /// Used for Managed Starlink
        /// </summary>
        /// <param name="quoteBusinessUnit">Standard or Wholesale</param>
        /// <param name="quoteRequestLocationProductId">The location product ID associated with the quote request.</param>
        /// <param name="product">Contains the Product information for the given location</param>
        /// <returns></returns>
        public async Task<PimResponse> QueryPIMApiForManagedStarlink(
            string quoteBusinessUnit,
            int quoteRequestLocationProductId,
            Product_DB product,
            string companyId = ""
        )
        {
            _logger.LogInformation(
                "PimService.QueryPIMApiForManagedStarlink {0} QuoteRequestLocationProductId - {1}",
                product.ProductDesc,
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("ManagedStarlink-PIM", "PIM");

            List<PimSearch> _pimSearchList = new();
            PimResponse _pimResponse = null;
            int countPimCall = 0;
            decimal additionalDataPlan = 0;

            try
            {
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ProductandPricingPending.ToString()
                );

                var _term = product.Term.ToLower().Contains("mtm")
                    ? product.Term.ToUpper()
                    : string.Concat(product.Term.Trim(), " YR");

                static string GetKitDetails(string productDesc)
                {
                    switch (productDesc.ToUpper())
                    {
                        case "ENTERPRISE KIT":
                            return "STARLINK-ENT-BUNDLE";

                        case "HIGH PERFORMANCE KIT":
                            return "STARLINK-HPERF-BUNDLE";

                        case "MINI KIT":
                            return "STARLINK-MINI-KIT";

                        default:
                            return "";
                    }
                }

                #region PIM Requests

                // Main Service.
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}-{2}",
                            product.QuoteRequestLocationProductId.ToString(),
                            "MAIN-SERVICE",
                            (++countPimCall)
                        ),
                        ProductFamily = "ACCESS",
                        ProductType = "PROFESSIONAL SERVICE",
                        ProductGroup = "MANAGED SERVICE",
                        AccessType = "ACCESS REMEDIATION",
                        ProductDesc = "MANAGED ACCESS",
                        ProductDetail1 = "MANAGED SERVICES",
                        ProductCode = "STARLINK-001",
                        ProductCodeDesc = "Managed Starlink",
                        ServiceLevelTier = StringHelper.CompareString(
                            product.MobilityPlan.Replace(" ", ""),
                            "Starlink-500GB",
                            StringHelper.ComparisonType.Equals
                        )
                            ? "Primary"
                            : "Backup",
                        ContractTerm = _term,
                    }
                );

                // Additional Data Plan.
                if (
                    !StringHelper.CompareString(
                        product.SecondarySIM,
                        "Starlink - None",
                        StringHelper.ComparisonType.Equals
                    )
                )
                {
                    string extractedNumber = Regex
                        .Match(product.SecondarySIM, @"(\d+(\.\d+)?)")
                        .Value;

                    additionalDataPlan = (
                        decimal.TryParse(new string(extractedNumber), out decimal result)
                            ? result
                            : 0
                    );

                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}-{2}",
                                product.QuoteRequestLocationProductId.ToString(),
                                "ADDITIONAL-DATA-PLAN",
                                (++countPimCall)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "PROFESSIONAL SERVICE",
                            ProductGroup = "MANAGED SERVICE",
                            AccessType = "ACCESS REMEDIATION",
                            ProductDesc = "MANAGED ACCESS",
                            ProductDetail1 = "USAGE",
                            ProductCode = "STARLINKDATA-001",
                            ProductCodeDesc = "Starlink Additional Data Plan",
                            DataPlan =
                                additionalDataPlan
                                + (product.SecondarySIM.Contains("GB") ? " GB" : " TB"),
                            ContractTerm = _term,
                        }
                    );
                }

                // Activation Details
                _pimSearchList.Add(
                    new PimSearch()
                    {
                        CallerQueryId = string.Format(
                            "{0}-{1}-{2}",
                            product.QuoteRequestLocationProductId.ToString(),
                            "ACTIVATION",
                            (++countPimCall)
                        ),
                        ProductFamily = "ACCESS",
                        ProductType = "PROFESSIONAL SERVICE",
                        ProductGroup = "MANAGED SERVICE",
                        AccessType = "ACCESS REMEDIATION",
                        ProductDesc = "MANAGED ACCESS",
                        ProductDetail1 = "INSTALLATION",
                        ProductCodeDesc = "Starlink Activation",
                        ProductCode = "STARLINKACT-001",
                        ContractTerm = _term,
                    }
                );

                if (
                    StringHelper.CompareString(
                        product.ProductDesc,
                        "Conversion",
                        StringHelper.ComparisonType.Contains
                    )
                )
                {
                    if (
                        !StringHelper.CompareString(
                            product.ProductDesc,
                            "false",
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    {
                        // EdgebootPro Device
                        _pimSearchList.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format(
                                    "{0}-{1}-{2}",
                                    product.QuoteRequestLocationProductId.ToString(),
                                    "EDGEBOOTPRO-EQUIPMENT",
                                    (++countPimCall)
                                ),
                                ProductFamily = "Access",
                                ProductType = "EQUIPMENT",
                                ProductGroup = "RENTAL",
                                AccessType = "N/A",
                                ProductDesc = "Managed PDU",
                                ProductDetail1 = "DEVICE",
                                ProductCode = "edgebootPro-Starlink",
                            }
                        );
                    }
                }
                else
                {
                    // Edgeboot Device & Service Bundle Details
                    _pimSearchList.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format(
                                "{0}-{1}-{2}",
                                product.QuoteRequestLocationProductId.ToString(),
                                "EDGEBOOT-DEVICE-AND-SERVICE",
                                (++countPimCall)
                            ),
                            ProductFamily = "ACCESS",
                            ProductType = "EQUIPMENT",
                            ProductGroup = "PURCHASED",
                            AccessType = "N/A",
                            ProductDetail1 = "DEVICE",
                            ProductCode = GetKitDetails(product.ProductDesc),
                        }
                    );
                }

                #endregion

                #region Get RequestID
                List<int> _quoteRequestLocationProductIDs = _pimSearchList
                    .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                    .ToList();

                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                    _quoteRequestLocationProductIDs,
                    Convert.ToInt32(InternalSourceType.PIM)
                );
                #endregion

                _pimResponse = await ConnectPIMApi(_pimSearchList);
                _logger.LogInformation("Received PIM Response ManagedStarlink");

                #region Process For Response

                if (_pimResponse.status == "success")
                {
                    List<PimProduct> pimResponseData = _pimResponse.data.ToList();

                    #region Zero out charges of Edgeboot records.

                    var edgebootRecords = pimResponseData
                        .Where(item =>
                            (
                                StringHelper.CompareString(
                                    item.productDetail1,
                                    "DEVICE",
                                    StringHelper.ComparisonType.Equals
                                )
                                && StringHelper.CompareString(
                                    item.productDesc,
                                    "ROUTER",
                                    StringHelper.ComparisonType.Equals
                                )
                                && StringHelper.CompareString(
                                    item.productCodeDesc,
                                    "edgebootPro Bundle",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                            || (
                                StringHelper.CompareString(
                                    item.productCodeDesc,
                                    "edgebootPro-Starlink",
                                    StringHelper.ComparisonType.Contains
                                )
                                && StringHelper.CompareString(
                                    item.productDesc,
                                    "MANAGED PDU",
                                    StringHelper.ComparisonType.Equals
                                )
                                && StringHelper.CompareString(
                                    item.productDetail1,
                                    "DEVICE",
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                        )
                        .ToList();

                    if (edgebootRecords.Any())
                    {
                        foreach (var item in edgebootRecords)
                        {
                            if (HelperClass.NotNull(item.price) && item.price.Value > 0)
                            {
                                item.price = 0;
                            }

                            if (
                                HelperClass.NotNull(item.price_wholesale)
                                && item.price_wholesale.Value > 0
                            )
                            {
                                item.price_wholesale = 0;
                            }

                            if (
                                HelperClass.NotNull(item.price_Channel_Rate)
                                && item.price_Channel_Rate.Value > 0
                            )
                            {
                                item.price_Channel_Rate = 0;
                            }
                        }
                    }

                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        GetPIMDetailResponseParameter(
                            quoteBusinessUnit: string.Empty,
                            quoteRequestLocationProductId,
                            pimResponseData.ToList(),
                            null,
                            HasPartnerResponse: false
                        )
                    );

                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.CompletedPIM.ToString()
                    );
                }
                else
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.ErrorPIM.ToString()
                    );
                    _pimResponse = null;
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(
                        RequestDbId,
                        null,
                        "Bad Request Error : " + product.ProductDesc
                    );
                }
                #endregion
            }
            catch (NullReferenceException ex)
            {
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (2b5b0b63-b6a4-47f4-b684-dc12f1f5a3ba) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorPIM.ToString()
                );
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (472f5e66-3a7e-4bc7-b2f5-0d3cf1d9ea2a) Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return _pimResponse;
        }
    }
}
