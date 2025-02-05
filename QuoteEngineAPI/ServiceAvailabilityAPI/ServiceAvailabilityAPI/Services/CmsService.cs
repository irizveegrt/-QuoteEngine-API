using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using Domain.Repositories;
using DomainQE.Models;
using DomainQE.Repositories;
using Elastic.Apm.Api;
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Repositories;
using static DomainQE.Models.Shared;
using static DomainQE.Models.Shared.StringHelper;
using QuoteRepository = ServiceAvailabilityAPI.Repositories.QuoteRepository;

namespace ServiceAvailabilityAPI.Services
{
    /// <summary>
    /// The CmsService class provides methods to query the CMS API for various product details and update the SQL database with the responses.
    /// </summary>
    /// <remarks>
    /// This class contains methods to query the CMS API for broadband, equipment, Guardian, EPIK, Mobility, POTS, and VOIP product details.
    /// Each method retrieves CMS product details, filters the details based on various rules, sends requests to the CMS API, processes the responses,
    /// and updates the quote detail status in the SQL database.
    /// </remarks>
    public class CmsService
    {
        #region Fields
        /// <summary>
        /// Represents a type used to perform logging.
        /// </summary>
        private readonly ILogger<NetworkIntelligenceService> _logger;

        /// <summary>
        /// Represents the server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Represents the repository that contains quote data.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// Represents the repository that contains broadband data.
        /// </summary>
        private readonly BroadbandRepository _broadbandRepository;

        /// <summary>
        /// Represents the repository that contains POTS (Plain Old Telephone Service) data.
        /// </summary>
        private readonly POTSRepository _potsRepository;

        /// <summary>
        /// The repository used to get currency exchange values.
        /// </summary>
        private readonly CurrencyRespository _currencyRepository;

        /// <summary>
        /// Represents the client used to interact with the CMS (Cost Management System) API.
        /// </summary>
        private readonly CmsApiClient _cmsApiClient;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CmsService"/> class.
        /// </summary>
        /// <param name="logger">The logger used to perform logging.</param>
        /// <param name="config">The server configuration settings.</param>
        /// <param name="quoteRepository">The repository that contains quote data.</param>
        /// <param name="broadbandRepository">The repository that contains broadband data.</param>
        /// <param name="cmsApiClient">The client used to interact with the CMS API.</param>
        /// <param name="potsRepository">The repository that contains POTS data.</param>
        public CmsService(
            ILogger<NetworkIntelligenceService> logger,
            IOptionsMonitor<ServerConfiguration> config,
            QuoteRepository quoteRepository,
            BroadbandRepository broadbandRepository,
            CmsApiClient cmsApiClient,
            POTSRepository potsRepository,
            CurrencyRespository currencyRespository
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _quoteRepository = quoteRepository;
            _broadbandRepository = broadbandRepository;
            _cmsApiClient = cmsApiClient;
            _potsRepository = potsRepository;
            _currencyRepository = currencyRespository;
        }

        /// <summary>
        /// Validates if a carrier is found for the given quote request location product ID.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID to validate.</param>
        /// <returns>
        /// A task that represents the asynchronous operation.
        /// The task result contains a boolean value indicating whether a carrier is found (true) or not (false).
        /// </returns>
        /// <remarks>
        /// This method checks if there is a connected fiber response for the given quote request location product ID.
        /// If a connected fiber response is found, it returns true, indicating that a carrier is found.
        /// If no connected fiber response is found, it returns false, indicating that no carrier is found.
        /// </remarks>
        public async Task<bool> ValidateCarrierFound(int quoteRequestLocationProductId)
        {
            var _connectFiberResponseList = await _broadbandRepository.GetPIMDetails(
                quoteRequestLocationProductId
            );

            if (_connectFiberResponseList != null && _connectFiberResponseList.Count > 0)
            {
                //donothing: Already Proceed from PIM and now checking at CMS too
                return true;
            }
            else
            {
                //Update status: NoCarrierFound - already done in PIM call
                // _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.NoCarrierFound.ToString());
                return false;
            }
        }

        public List<CmsApiRequest> BuildBroadbandGuardianAddon(
            List<CmsProductDetailsDto> cmsProductDetailsDtos
        )
        {
            var cmsGdnRequests = new List<CmsApiRequest>();

            foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
            {
                CmsApiRequest cmsGdnRequest = new CmsApiRequest();
                cmsGdnRequest.CallerQueryId = cmsProductDetailsDto.PIMResponseId.ToString();
                cmsGdnRequest.ProductLayer = "Guardian";
                cmsGdnRequest.ProductElementType = "MANAGED SERVICES";
                cmsGdnRequest.VendorName = "Granite";
                cmsGdnRequests.Add(cmsGdnRequest);
            }

            return cmsGdnRequests;
        }

        /// <summary>
        /// Builds a list of CmsApiRequest objects specific to 'edgeboot' product code from a list of CmsProductDetailsDto objects.
        /// </summary>
        /// <param name="cmsProductDetailsDtos">List of CmsProductDetailsDto objects containing product details to be processed.</param>
        /// <returns>List of CmsApiRequest objects constructed for edgeboot product requests.</returns>
        /// <remarks>
        /// The method iterates through the list of CmsProductDetailsDto objects and checks for the 'edgeboot' product code.
        /// Based on the product group type being 'Managed Service' or 'Rental', it creates and configures distinct CmsApiRequest objects,
        /// and adds them to the resulting list. This method specifically differentiates the processing of 'Managed Service' and 'Rental' product groups.
        /// </remarks>
        public List<CmsApiRequest> BuildEdgebootRequests(
            List<CmsProductDetailsDto> cmsProductDetailsDtos
        )
        {
            var cmsEdgebootApiRequests = new List<CmsApiRequest>();

            foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
            {
                // Edgeboot
                if (
                    cmsProductDetailsDto.ProductCode.Contains(
                        "edgeboot",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    CmsApiRequest cmsEdgebootRequest = new CmsApiRequest();
                    if (
                        cmsProductDetailsDto.ProductGroup.Equals(
                            "Managed Service",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || StringHelper.CompareString(
                            cmsProductDetailsDto.CMSProductElementType,
                            "Managed Service",
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    {
                        // Main Service
                        cmsEdgebootRequest.CallerQueryId =
                            cmsProductDetailsDto.PIMResponseId.ToString();
                        cmsEdgebootRequest.ProductLayer = "Access";
                        cmsEdgebootRequest.ProductType = "Managed PDU";
                        cmsEdgebootRequest.ProductAccessType = "Access Remediation";
                        cmsEdgebootRequest.VendorName = "Granite";
                        cmsEdgebootApiRequests.Add(cmsEdgebootRequest);
                    }
                    else if (
                        cmsProductDetailsDto.ProductGroup.Equals(
                            "Rental",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    {
                        // Equip
                        cmsEdgebootRequest.CallerQueryId =
                            cmsProductDetailsDto.PIMResponseId.ToString();
                        cmsEdgebootRequest.ProductLayer = "Equipment";
                        cmsEdgebootRequest.ProductType = "Managed PDU";
                        cmsEdgebootRequest.ProductAccessType = "N/A";
                        cmsEdgebootRequest.ProductElementType = "Device";
                        cmsEdgebootRequest.VendorName = "Granite";
                        cmsEdgebootApiRequests.Add(cmsEdgebootRequest);
                    }
                }
            }

            return cmsEdgebootApiRequests;
        }

        public List<CmsApiResponse> FilterBBGuardianResponse(
            List<CmsApiRequest> cmsGuardianApiRequests,
            CmsApiResponseWrapper cmsGuardianApiResponseWrapper,
            CmsProductDetailsDto mainItem
        )
        {
            List<CmsApiResponse> response = new List<CmsApiResponse>();

            foreach (CmsApiRequest cmsRequest in cmsGuardianApiRequests)
            {
                var cmsRecord = cmsGuardianApiResponseWrapper
                    .Data.Where(x =>
                        x.CallerQueryId == cmsRequest.CallerQueryId
                        && !x.HasErrors
                        && !string.IsNullOrEmpty(x.ProductName)
                        && x.ProductName.Equals(
                            "Advanced Monitoring - Access",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    .FirstOrDefault();

                if (cmsRecord != null)
                {
                    if (mainItem != null && mainItem.Price > 0)
                    {
                        cmsRecord.Cost = calculateGuardianCost(cmsRecord.Cost, mainItem.Price);
                    }
                    response.Add(cmsRecord);
                }
            }

            return response;
        }

        /// <summary>
        /// Filters the edgeboot product responses based on the provided requests and a wrapper containing response data.
        /// </summary>
        /// <param name="cmsEdgebootApiRequests">List of CmsApiRequest objects representing the edgeboot requests to match with responses.</param>
        /// <param name="cmsEdgebootApiResponseWrapper">Wrapper object containing list of CmsApiResponse which needs to be filtered.</param>
        /// <param name="A3AccessType">This variable tells if request is for Edgeboot or EdgebootPro by having 'pro' keyword for EdgebootPro</param>
        /// <param name="zeroOutEdgebootCharges">This variable tells if edgeboot charges to be zero out.</param>
        /// <returns>List of CmsApiResponse objects filtered based on the provided requests matching specific criteria.</returns>
        /// <remarks>
        /// This method processes the responses wrapped in CmsApiResponseWrapper based on the requests made.
        /// It looks for the 'Access' or 'Equipment' product layer within the requests and finds the matching responses without errors,
        /// then aggregates their costs or modifies the costs based on predefined rules before adding them to the final response list.
        /// </remarks>
        public List<CmsApiResponse> FilterEdgebootResponse(
            List<CmsApiRequest> cmsEdgebootApiRequests,
            CmsApiResponseWrapper cmsEdgebootApiResponseWrapper,
            string A3AccessType = "",
            bool zeroOutEdgebootCharges = false
        )
        {
            List<CmsApiResponse> response = new List<CmsApiResponse>();
            foreach (CmsApiRequest cmsRequest in cmsEdgebootApiRequests)
            {
                if (
                    cmsRequest.ProductLayer.Equals(
                        "Access",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    List<CmsApiResponse> serviceList = cmsEdgebootApiResponseWrapper
                        .Data.Where(x =>
                            !x.HasErrors
                            && x.ProductAccessType.Equals(
                                "Access Remediation",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && x.CallerQueryId == cmsRequest.CallerQueryId
                        )
                        .ToList();

                    if (serviceList.Count > 0)
                    {
                        CmsApiResponse serviceToAdd = serviceList[0];
                        serviceList.RemoveAt(0);

                        foreach (var service in serviceList)
                        {
                            serviceToAdd.Cost += service.Cost;
                        }

                        response.Add(serviceToAdd);
                    }
                }
                else if (
                    cmsRequest.ProductLayer.Equals(
                        "Equipment",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                )
                {
                    CmsApiResponse equipmentToAdd = null;

                    if (
                        !string.IsNullOrEmpty(A3AccessType)
                        && A3AccessType.Contains("pro", StringComparison.InvariantCultureIgnoreCase)
                    )
                    {
                        equipmentToAdd = cmsEdgebootApiResponseWrapper
                            .Data.Where(x =>
                                !x.HasErrors
                                && x.ProductName.Replace(" ", "")
                                    .Equals(
                                        "edgeboot PRO - Device NRC".Replace(" ", ""),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                && x.CallerQueryId == cmsRequest.CallerQueryId
                            )
                            .FirstOrDefault();
                    }
                    else
                    {
                        equipmentToAdd = cmsEdgebootApiResponseWrapper
                            .Data.Where(x =>
                                !x.HasErrors
                                && x.ProductName.Equals(
                                    "edgeboot One - Device NRC",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                && x.CallerQueryId == cmsRequest.CallerQueryId
                            )
                            .FirstOrDefault();
                    }

                    if (equipmentToAdd != null)
                    {
                        if (equipmentToAdd.Cost != 0)
                            equipmentToAdd.Cost /= 36;
                        response.Add(equipmentToAdd);
                    }
                }
            }

            #region Zero out charges of edgeboot records

            if (zeroOutEdgebootCharges)
            {
                response.ForEach(item =>
                {
                    if (
                        StringHelper.CompareString(
                            item.ProductType,
                            "MANAGED PDU",
                            StringHelper.ComparisonType.Contains
                        )
                        && item.Cost > 0
                    )
                    {
                        item.Cost = 0;
                    }
                });
            }

            #endregion

            return response;
        }

        /// <summary>
        /// Queries the CMS API for broadband products by a given quote request location product ID.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID to query for.</param>
        /// <param name="quoteCurrencyType">The Currency Type, CAD or USD, that the Quote requested</param>
        /// <param name="quoteType">The Quote Type to determine how to build CMS Details</param>
        /// <returns>A boolean value indicating whether the query was successful or not.</returns>
        /// <remarks>
        /// This function performs the following tasks:
        /// 1. Validates if the carrier is found for the given quote request location product ID.
        /// 2. Retrieves CMS product details from the broadband repository.
        /// 3. Filters and processes the CMS product details based on various rules and conditions.
        /// 4. Sends a request to the CMS API client and processes the response.
        /// 5. Saves the CMS API response to the database and updates the quote detail status.
        /// 6. Handles exceptions and logs errors.
        /// </remarks>
        public async Task<bool> QueryCmsApiForBroadBandByProduct(
            int quoteRequestLocationProductId,
            string quoteCurrencyType,
            QuoteType quoteType = QuoteType.A3
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApi LocationID - {0}",
                quoteRequestLocationProductId.ToString()
            );

            var curTrans = Elastic.Apm.Agent.Tracer.CurrentTransaction;
            ISpan span = null;

            if (curTrans != null)
            {
                span = curTrans.StartSpan("BB-CMS", "custom");
            }

            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsBBApiResponseWrapper = null;
            CmsApiResponseWrapper cmsEdgebootApiResponseWrapper = null;
            CmsApiResponseWrapper cmsGuardianApiResponseWrapper = null;
            var cmsBBApiRequests = new List<CmsApiRequest>();
            var cmsEdgebootApiRequests = new List<CmsApiRequest>();
            var cmsGuardianApiRequests = new List<CmsApiRequest>();

            try
            {
                //foreach (int quoteRequestLocationProductId in QuoteRequestLocationProductId)
                {
                    if (
                        quoteType != QuoteType.QuoteUpdate
                        && quoteType != QuoteType.OneIntake
                        && !await ValidateCarrierFound(quoteRequestLocationProductId)
                    )
                        return false; //continue //validate next product

                    cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                        quoteRequestLocationProductId,
                        quoteType
                    );

                    if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                    {
                        string _term = null;

                        //Request
                        //Advanced Monitoring - Access
                        cmsEdgebootApiRequests.AddRange(
                            BuildEdgebootRequests(
                                cmsProductDetailsDtos
                                    .Where(x =>
                                        !string.IsNullOrEmpty(x.ProductCode)
                                        && x.ProductCode.Equals(
                                            "edgeboot",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                    .ToList()
                            )
                        );
                        var guardianDetails = cmsProductDetailsDtos
                            .Where(x =>
                                !string.IsNullOrEmpty(x.ProductCodeDesc)
                                && (
                                    x.ProductCodeDesc.Equals(
                                        "Advanced Monitoring - Access",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    || x.ProductCodeDesc.Contains(
                                        "Managed Network Services",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            .ToList();
                        var mainGuardianItem = guardianDetails.FirstOrDefault();
                        cmsGuardianApiRequests.AddRange(
                            BuildBroadbandGuardianAddon(guardianDetails)
                        );

                        var bbCmsProductDetails = cmsProductDetailsDtos
                            .Where(x =>
                                (
                                    !string.IsNullOrEmpty(x.ProductCode)
                                    && !x.ProductCode.Equals(
                                        "edgeboot",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                && (
                                    !string.IsNullOrEmpty(x.ProductCodeDesc)
                                    && !x.ProductCodeDesc.Equals(
                                        "Advanced Monitoring - Access",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    && !x.ProductCodeDesc.Contains(
                                        "Managed Network Services",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            .ToList();

                        foreach (var cmsProductDetailsDto in bbCmsProductDetails)
                        {
                            CmsApiRequest cmsRequest = new CmsApiRequest(cmsProductDetailsDto);

                            #region Apply Request Filter: update from above db resultset

                            //Rule : Main Service
                            if (
                                cmsProductDetailsDto.CMSProductElementType.ToUpper()
                                == "MAIN SERVICE"
                            )
                            {
                                if (
                                    cmsProductDetailsDto.VendorName.ToUpper() == "VERIZON"
                                    || cmsProductDetailsDto.VendorName.ToUpper() == "FAIRPOINT"
                                    || cmsProductDetailsDto.VendorName.ToUpper() == "LUMEN"
                                )
                                {
                                    cmsRequest.AccessSubType =
                                        cmsProductDetailsDto.AccessType == "N/A"
                                            ? null
                                            : cmsProductDetailsDto.AccessType;
                                }

                                //Find by closet speed - Main Service
                                cmsRequest.DownloadSpeedInKb = null;
                                cmsRequest.UploadSpeedInKb = null;
                            }
                            //Rule : Main Service and IP
                            else if (cmsProductDetailsDto.CMSProductElementType.ToUpper() == "IP")
                            {
                                cmsRequest.ElementQuantity = null;
                            }
                            //Rule3 : Installation
                            else if (
                                cmsProductDetailsDto.CMSProductElementType.ToUpper() == "INSTALL"
                            )
                            {
                                _term = cmsProductDetailsDto.ContractTerm;
                                cmsRequest.Term = null;
                            }
                            //Rule4: Equipment: Modem
                            else if (cmsProductDetailsDto.ProductType.ToUpper() == "EQUIPMENT")
                            {
                                //Reassigned as new cmsRequest to make irrelevant field to null
                                cmsRequest = new CmsApiRequest()
                                {
                                    CallerQueryId = cmsProductDetailsDto.PIMResponseId.ToString(),
                                    ProductLayer = cmsProductDetailsDto.CMSProductLayer,
                                    ProductType = cmsProductDetailsDto.CMSProductType,
                                    ProductAccessType = cmsProductDetailsDto.ProductGroup,
                                    ProductElementType = cmsProductDetailsDto.CMSProductElementType,
                                    VendorName = cmsProductDetailsDto.VendorName,
                                };
                                if (
                                    cmsProductDetailsDto.VendorName.ToUpper() == "VERIZON"
                                    || cmsProductDetailsDto.VendorName.ToUpper() == "FAIRPOINT"
                                    || cmsProductDetailsDto.VendorName.ToUpper() == "LUMEN"
                                )
                                {
                                    cmsRequest.AccessSubType =
                                        cmsProductDetailsDto.AccessType == "N/A"
                                            ? null
                                            : cmsProductDetailsDto.AccessType;
                                }
                            }
                            #endregion

                            cmsBBApiRequests.Add(cmsRequest);
                        }

                        //RequestID
                        List<int> _PIMResponseIds = cmsBBApiRequests
                            .Select(i => Convert.ToInt32(i.CallerQueryId))
                            .ToList();
                        if (cmsEdgebootApiRequests.Count > 0)
                        {
                            _PIMResponseIds.AddRange(
                                cmsEdgebootApiRequests
                                    .Select(i => Convert.ToInt32(i.CallerQueryId))
                                    .ToList()
                            );
                        }

                        if (cmsGuardianApiRequests.Count > 0)
                        {
                            _PIMResponseIds.AddRange(
                                cmsGuardianApiRequests
                                    .Select(i => Convert.ToInt32(i.CallerQueryId))
                                    .ToList()
                            );
                        }

                        int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                            _PIMResponseIds,
                            Convert.ToInt32(InternalSourceType.CMS)
                        );

                        //Response
                        _logger.LogDebug(
                            "CmsService.QueryCmsApiForBroadBand Query Request for Product {0}",
                            quoteRequestLocationProductId
                        );
                        cmsBBApiResponseWrapper = await _cmsApiClient.Query(
                            cmsBBApiRequests,
                            callType: "Broadband"
                        );
                        cmsEdgebootApiResponseWrapper = await _cmsApiClient.Query(
                            cmsEdgebootApiRequests,
                            callType: "EDGEBOOT"
                        );
                        cmsGuardianApiResponseWrapper = await _cmsApiClient.Query(
                            cmsGuardianApiRequests,
                            callType: "Guardian"
                        );

                        #region Response Filter
                        List<CmsApiResponse> dto = cmsBBApiResponseWrapper.Data.ToList();

                        //Rule1:Product Name logic - filter out teleworker and other rules for ALL different carriers.
                        dto.RemoveAll(s =>
                            s.ProductName == "TELEWORKER" || s.ProductName == "CTWI - TELEWORKER"
                        );

                        //Rule for Spectrum: User Story 43691: Serviceability Provider: [BB]Filter NEW order type for BB Cost
                        dto.RemoveAll(c =>
                            c.VendorName.ToUpper() == "SPECTRUM" && c.OrderType?.ToUpper() != "NEW"
                        );

                        // BB Filter
                        var distinctPimResponseId = cmsBBApiResponseWrapper
                            .Data.Select(x => x.CallerQueryId)
                            .Distinct();
                        foreach (var id in distinctPimResponseId)
                        {
                            var _cmsProductDetailsDto = cmsProductDetailsDtos
                                .Where(c => c.PIMResponseId == Convert.ToInt32(id))
                                .FirstOrDefault();

                            //Rule1.A :Product Name logic - For ATT
                            if (_cmsProductDetailsDto.VendorName == "ATT")
                            {
                                if (_cmsProductDetailsDto.ProductAlias == "FTTB")
                                {
                                    //: ProductAlias = FTTB then vallid cms is with ProductName = BROADBAND II
                                    dto.RemoveAll(s =>
                                        s.CallerQueryId == id
                                        && s.VendorName == "ATT"
                                        && s.ProductName != "BROADBAND II"
                                    );
                                }
                                else if (_cmsProductDetailsDto.ProductAlias == "N/A")
                                {
                                    dto.RemoveAll(s =>
                                        s.CallerQueryId == id
                                        && s.VendorName == "ATT"
                                        && s.ProductName != "BROADBAND"
                                    );
                                }
                            }

                            //Rule Main Service
                            if (
                                dto.Exists(s =>
                                    s.CallerQueryId == id
                                    && s.HasErrors == false
                                    && _cmsProductDetailsDto.CMSProductElementType.ToUpper()
                                        == "MAIN SERVICE"
                                )
                            )
                            {
                                var list = dto.Where(s =>
                                        s.CallerQueryId == id
                                        && _cmsProductDetailsDto.DownloadSpeedInKbps
                                            >= s.DownloadSpeedInKb
                                        && _cmsProductDetailsDto.UploadSpeedInKbps
                                            >= s.UploadSpeedInKb
                                    )
                                    .OrderByDescending(dw => dw.DownloadSpeedInKb)
                                    .ThenByDescending(up => up.UploadSpeedInKb)
                                    .ThenBy(c => c.Cost);
                                var item = list.FirstOrDefault();

                                if (item == null)
                                {
                                    item = dto.Where(s =>
                                            s.CallerQueryId == id
                                            && _cmsProductDetailsDto.DownloadSpeedInKbps
                                                >= s.DownloadSpeedInKb
                                        )
                                        .OrderByDescending(dw => dw.DownloadSpeedInKb)
                                        .ThenByDescending(up => up.UploadSpeedInKb)
                                        .ThenBy(c => c.Cost)
                                        .FirstOrDefault();

                                    //if No greater than or Equal found pick lowest closet rule : Worst Case
                                    if (item == null)
                                    {
                                        item = dto.Where(r =>
                                                r.CallerQueryId == id
                                                && _cmsProductDetailsDto.DownloadSpeedInKbps
                                                    > r.DownloadSpeedInKb
                                            )
                                            .OrderByDescending(dw => dw.DownloadSpeedInKb)
                                            .ThenByDescending(up => up.UploadSpeedInKb)
                                            .ThenBy(c => c.Cost)
                                            .FirstOrDefault();
                                    }
                                }

                                if (item != null)
                                {
                                    dto.RemoveAll(s =>
                                        s.CallerQueryId == id && s.Index != item.Index
                                    );
                                }
                                else
                                {
                                    item = dto.Where(r => r.CallerQueryId == id && r.HasErrors)
                                        .FirstOrDefault();

                                    if (item != null)
                                    {
                                        dto.RemoveAll(s =>
                                            s.CallerQueryId == id && s.Index != item.Index
                                        );
                                    }
                                    else
                                    {
                                        dto.RemoveAll(s => s.CallerQueryId == id);
                                    }
                                }
                            }
                            //Rule:RuleATT_IP : Filter by quantity + other carriers too
                            else if (
                                dto.Exists(s =>
                                    s.CallerQueryId == id
                                    && s.HasErrors == false
                                    && _cmsProductDetailsDto.CMSProductElementType == "IP"
                                )
                            )
                            {
                                var item = dto.Where(s =>
                                        s.CallerQueryId == id
                                        && s.ElementQuantity >= _cmsProductDetailsDto.IpQuantity
                                    )
                                    .OrderBy(i => i.ElementQuantity)
                                    .ThenBy(c => c.Cost)
                                    .ToList()
                                    .FirstOrDefault();
                                if (item == null)
                                    item = dto.Where(s => s.CallerQueryId == id)
                                        .OrderBy(i => i.ElementQuantity)
                                        .OrderBy(c => c.Cost)
                                        .FirstOrDefault();

                                dto.RemoveAll(s => s.CallerQueryId == id && s.Index != item.Index);
                            }
                            //Rule3 for Install
                            else if (
                                dto.Exists(s =>
                                    s.CallerQueryId == id
                                    && s.HasErrors == false
                                    && s.ProductElementType.ToUpper() == "INSTALL"
                                )
                            )
                            {
                                var listFilteredInstall = dto.Where(s =>
                                    s.CallerQueryId == id
                                    && s.ProductElementType.ToUpper() == "INSTALL"
                                );
                                CmsApiResponse _itemFiltered = new();

                                if (listFilteredInstall.Count() == 1)
                                    _itemFiltered = listFilteredInstall.FirstOrDefault();
                                else
                                {
                                    _itemFiltered = listFilteredInstall
                                        .Where(s => s.Term == null)
                                        .OrderBy(c => c.Cost)
                                        .FirstOrDefault();
                                    if (_itemFiltered == null)
                                        _itemFiltered = listFilteredInstall
                                            .Where(s =>
                                                s.Term
                                                == (
                                                    String.IsNullOrEmpty(
                                                        _cmsProductDetailsDto.ContractTerm
                                                    )
                                                        ? null
                                                        : _cmsProductDetailsDto.ContractTerm
                                                )
                                            )
                                            .OrderBy(c => c.Cost)
                                            .FirstOrDefault();
                                }

                                //Skip other if more returned
                                if (_itemFiltered != null)
                                    dto.RemoveAll(s =>
                                        s.CallerQueryId == id && s.Index != _itemFiltered.Index
                                    );
                            }
                            //Rule4: Equipment - Modem
                            else if (
                                dto.Exists(s =>
                                    s.CallerQueryId == id
                                    && s.HasErrors == false
                                    && s.ProductElementType.ToUpper() == "MODEM"
                                )
                            )
                            {
                                var listFilteredModem = dto.Where(s =>
                                        s.CallerQueryId == id
                                        && s.ProductElementType.ToUpper() == "MODEM"
                                    )
                                    .OrderBy(c => c.Cost);
                                CmsApiResponse _itemFiltered = new();
                                if (listFilteredModem != null)
                                {
                                    if (
                                        _cmsProductDetailsDto.VendorName.ToUpper()
                                            == "Verizon".ToUpper()
                                        || _cmsProductDetailsDto.VendorName.ToUpper()
                                            == "Frontier".ToUpper()
                                    )
                                    {
                                        //Should be seeing all ProductName including should also be seeing FTTI – Wholesale , VOL Service (Bulkbill),WHOLESALE ADVANTAGE
                                        _itemFiltered = listFilteredModem
                                            .OrderBy(c => c.Cost)
                                            .FirstOrDefault();
                                    }
                                    else
                                    {
                                        //First Priority : Wholsesame adv and wholsale advantage
                                        _itemFiltered = listFilteredModem
                                            .Where(s =>
                                                s.ProductName != null
                                                && (
                                                    s.ProductName.Equals("WHOLESALE ADV")
                                                    || s.ProductName.Equals("WHOLESALE ADVANTAGE")
                                                )
                                            )
                                            .OrderBy(c => c.Cost)
                                            .FirstOrDefault();
                                        if (_itemFiltered == null)
                                        {
                                            _itemFiltered = listFilteredModem
                                                .OrderBy(c => c.Cost)
                                                .FirstOrDefault();
                                        }
                                    }

                                    dto.RemoveAll(s =>
                                        s.CallerQueryId == id && s.Index != _itemFiltered.Index
                                    );
                                }
                            }

                            //Lastly again //Filter one if still exists more for same id - For ALL incase
                            {
                                var item = dto.Where(s => s.CallerQueryId == id)
                                    .OrderBy(c => c.Cost)
                                    .FirstOrDefault();
                                if (dto.Where(s => s.CallerQueryId == id).Count() > 1)
                                    dto.RemoveAll(s =>
                                        s.CallerQueryId == id && s.Index != item.Index
                                    );
                            }
                        }

                        // Edgeboot filter
                        if (cmsEdgebootApiResponseWrapper.Data.Count > 0)
                        {
                            dto.AddRange(
                                FilterEdgebootResponse(
                                    cmsEdgebootApiRequests,
                                    cmsEdgebootApiResponseWrapper,
                                    zeroOutEdgebootCharges: true
                                )
                            );
                        }

                        if (cmsGuardianApiResponseWrapper.Data.Count > 0)
                        {
                            dto.AddRange(
                                FilterBBGuardianResponse(
                                    cmsGuardianApiRequests,
                                    cmsGuardianApiResponseWrapper,
                                    mainGuardianItem
                                )
                            );
                        }
                        #endregion


                        if (
                            RequestDbId != -1
                            || cmsBBApiResponseWrapper != null
                            || cmsEdgebootApiResponseWrapper != null
                        )
                        {
                            cmsBBApiResponseWrapper.Data = dto;

                            #region Currency Exchange

                            // Converting currency if needed
                            if (
                                quoteCurrencyType.Equals(
                                    CurrencyTypeEnum.CAD.ToString(),
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                && cmsBBApiResponseWrapper.Data.Any(x =>
                                    !string.IsNullOrEmpty(x.Currency)
                                    && x.Currency.Equals(
                                        CurrencyTypeEnum.USD.ToString(),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            {
                                decimal cadToUsdRate = await _currencyRepository.GetCADToUSDRate();
                                if (cadToUsdRate > 0)
                                {
                                    // USD to CAD - multiplication
                                    foreach (
                                        var item in cmsBBApiResponseWrapper.Data.Where(x =>
                                            !string.IsNullOrEmpty(x.Currency)
                                            && x.Currency.Equals(
                                                CurrencyTypeEnum.USD.ToString(),
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                    )
                                    {
                                        if (item?.Cost > 0)
                                        {
                                            item.Cost = item.Cost * cadToUsdRate;
                                            item.Currency = CurrencyTypeEnum.CAD.ToString();
                                        }
                                    }
                                }
                            }
                            else if (
                                quoteCurrencyType.Equals(
                                    CurrencyTypeEnum.USD.ToString(),
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                && cmsBBApiResponseWrapper.Data.Any(x =>
                                    !string.IsNullOrEmpty(x.Currency)
                                    && x.Currency.Equals(
                                        CurrencyTypeEnum.CAD.ToString(),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            {
                                decimal cadToUsdRate = await _currencyRepository.GetCADToUSDRate();
                                if (cadToUsdRate > 0)
                                {
                                    // CAD to USD - division
                                    foreach (
                                        var item in cmsBBApiResponseWrapper.Data.Where(x =>
                                            !string.IsNullOrEmpty(x.Currency)
                                            && x.Currency.Equals(
                                                CurrencyTypeEnum.CAD.ToString(),
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                    )
                                    {
                                        if (item?.Cost > 0)
                                        {
                                            item.Cost = item.Cost / cadToUsdRate;
                                            item.Currency = CurrencyTypeEnum.USD.ToString();
                                        }
                                    }
                                }
                            }

                            #endregion

                            if (
                                await _broadbandRepository.SaveCmsApiResponse(
                                    RequestDbId,
                                    cmsBBApiResponseWrapper
                                )
                            )
                            {
                                await _quoteRepository.UpdateQuoteDetailStatus(
                                    quoteRequestLocationProductId,
                                    QuoteDetailStatus.CompletedCMS.ToString()
                                );
                                await _quoteRepository.UpdateQuoteDetailStatus(
                                    quoteRequestLocationProductId,
                                    QuoteDetailStatus.CompletedPIM.ToString()
                                );
                                return true;
                            }
                            else //saved failed
                            { }
                        }
                        //else //No returned from CMS Api or save failed
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.ErrorCMS.ToString()
                            );
                        }
                    }
                    else
                    {
                        _logger.LogInformation(
                            "Carrier found But No PIM Product Details found [InternalService].[GetCMSDetailsByLocationProduct]("
                                + quoteRequestLocationProductId
                                + "), skipping..."
                        );

                        //Update status - Final : Already Default flag should be marked as 't'
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.NoPIMProductFound.ToString()
                        );
                    }
                } //end for loop
            }
            catch (NullReferenceException ex)
            {
                cmsBBApiResponseWrapper = new CmsApiResponseWrapper(cmsBBApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (f0952ef9-5578-4e7e-9223-da079a21c90c) Exception: {ex.Message} | Stack Trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );

                if (span != null)
                {
                    span.CaptureException(ex);
                }
            }
            catch (Exception ex)
            {
                cmsBBApiResponseWrapper = new CmsApiResponseWrapper(cmsBBApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8e023fc8-cf70-442f-b64f-cb8f02ea3793) Exception: {ex.Message}"
                );

                if (span != null)
                {
                    span.CaptureException(ex);
                }

                return false;
            }
            finally
            {
                if (span != null)
                {
                    span.End();
                }
            }

            _logger.LogInformation(
                "QueryCmsApi(" + quoteRequestLocationProductId + ") resulted : ",
                cmsBBApiResponseWrapper
            );

            return true;
        }

        /// <summary>
        /// Queries the CMS API for broadband information related to the provided IBBRequest object.
        /// </summary>
        /// <param name="connectedToFiberBroadbandEvent">An IBBRequest object containing information about the broadband connection.</param>
        /// <param name="updateSql">Optional parameter to update the SQL database with the results of the query. Default value is true.</param>
        /// <returns>A Task&lt;bool&gt; representing the success or failure of the query.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the location ID of the connectedToFiberBroadbandEvent.
        /// 2. Initializes necessary variables and collections.
        /// 3. Loops through each quoteRequestLocationProductId in the connectedToFiberBroadbandEvent.
        /// 4. Validates the carrier found for the quoteRequestLocationProductId.
        /// 5. Retrieves CMS product details for the quoteRequestLocationProductId.
        /// 6. Applies request filters based on the CMS product details.
        /// 7. Sends the CMS API request and processes the response.
        /// 8. Applies response filters based on the CMS product details.
        /// 9. Saves the CMS API response to the database.
        /// 10. Updates the quote detail status based on the results of the query.
        /// 11. Catches any exceptions that occur during the process and logs the error.
        /// </remarks>
        public async Task<bool> QueryCmsApiForBroadBand(
            IBBRequest connectedToFiberBroadbandEvent,
            bool updateSql = true
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApi LocationID - {0}",
                connectedToFiberBroadbandEvent.QuoteRequestLocationId.ToString()
            );

            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            var cmsApiRequests = new List<CmsApiRequest>();

            try
            {
                foreach (
                    int quoteRequestLocationProductId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds
                )
                {
                    if (!await ValidateCarrierFound(quoteRequestLocationProductId))
                        continue; //validate next product

                    cmsApiRequests = new List<CmsApiRequest>();
                    try
                    {
                        cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                            quoteRequestLocationProductId
                        );

                        if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                        {
                            string _term = null;
                            //Request
                            foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                            {
                                CmsApiRequest cmsRequest = new CmsApiRequest(cmsProductDetailsDto);

                                #region Apply Request Filter: update from above db resultset
                                //Rule : Main Service
                                if (
                                    cmsProductDetailsDto.CMSProductElementType.ToUpper()
                                    == "MAIN SERVICE"
                                )
                                {
                                    if (
                                        cmsProductDetailsDto.VendorName.ToUpper() == "VERIZON"
                                        || cmsProductDetailsDto.VendorName.ToUpper() == "FAIRPOINT"
                                        || cmsProductDetailsDto.VendorName.ToUpper() == "LUMEN"
                                    )
                                    {
                                        cmsRequest.AccessSubType =
                                            cmsProductDetailsDto.AccessType == "N/A"
                                                ? null
                                                : cmsProductDetailsDto.AccessType;
                                    }

                                    //Find by closet speed - Main Service
                                    cmsRequest.DownloadSpeedInKb = null;
                                    cmsRequest.UploadSpeedInKb = null;
                                }
                                //Rule : Main Service and IP
                                else if (
                                    cmsProductDetailsDto.CMSProductElementType.ToUpper() == "IP"
                                )
                                {
                                    cmsRequest.ElementQuantity = null;
                                    //if (cmsProductDetailsDto.VendorName == "ATT")
                                    //{
                                    //    if (cmsProductDetailsDto.CMSProductElementType.ToUpper() == "IP")
                                    //         //Apply later if response is more Rule:RuleATT_IP
                                    //}
                                }
                                //Rule3 : Installation
                                else if (
                                    cmsProductDetailsDto.CMSProductElementType.ToUpper()
                                    == "INSTALL"
                                )
                                {
                                    _term = cmsProductDetailsDto.ContractTerm;
                                    cmsRequest.Term = null;
                                }
                                //Rule4: Equipment: Modem
                                else if (cmsProductDetailsDto.ProductType.ToUpper() == "EQUIPMENT")
                                {
                                    //Reassigned as new cmsRequest to make irrelevant field to null
                                    cmsRequest = new CmsApiRequest()
                                    {
                                        CallerQueryId =
                                            cmsProductDetailsDto.PIMResponseId.ToString(),
                                        ProductLayer = cmsProductDetailsDto.CMSProductLayer,
                                        ProductType = cmsProductDetailsDto.CMSProductType,
                                        ProductAccessType = cmsProductDetailsDto.ProductGroup,
                                        ProductElementType =
                                            cmsProductDetailsDto.CMSProductElementType,
                                        VendorName = cmsProductDetailsDto.VendorName,
                                    };
                                    if (
                                        cmsProductDetailsDto.VendorName.ToUpper() == "VERIZON"
                                        || cmsProductDetailsDto.VendorName.ToUpper() == "FAIRPOINT"
                                        || cmsProductDetailsDto.VendorName.ToUpper() == "LUMEN"
                                    )
                                    {
                                        cmsRequest.AccessSubType =
                                            cmsProductDetailsDto.AccessType == "N/A"
                                                ? null
                                                : cmsProductDetailsDto.AccessType;
                                    }
                                }
                                #endregion

                                cmsApiRequests.Add(cmsRequest);
                            }

                            //RequestID
                            List<int> _PIMResponseIds = cmsApiRequests
                                .Select(i => Convert.ToInt32(i.CallerQueryId))
                                .ToList();
                            int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                                _PIMResponseIds,
                                Convert.ToInt32(InternalSourceType.CMS)
                            );

                            //Response
                            _logger.LogDebug(
                                "CmsService.QueryCmsApiForBroadBand Query Request for Product {0}",
                                quoteRequestLocationProductId
                            );
                            cmsApiResponseWrapper = await _cmsApiClient.Query(
                                cmsApiRequests,
                                callType: "Broadband"
                            );

                            #region Response Filter

                            List<CmsApiResponse> dto = cmsApiResponseWrapper.Data.ToList();

                            //Rule1:Product Name logic - filter out teleworker and other rules for ALL different carriers.
                            dto.RemoveAll(s =>
                                s.ProductName == "TELEWORKER"
                                || s.ProductName == "CTWI - TELEWORKER"
                            );

                            //Rule for Spectrum: User Story 43691: Serviceability Provider: [BB]Filter NEW order type for BB Cost
                            dto.RemoveAll(c =>
                                c.VendorName.ToUpper() == "SPECTRUM"
                                && c.OrderType?.ToUpper() != "NEW"
                            );

                            var distinctPimResponseId = cmsApiResponseWrapper
                                .Data.Select(x => x.CallerQueryId)
                                .Distinct();
                            foreach (var id in distinctPimResponseId)
                            {
                                var _cmsProductDetailsDto = cmsProductDetailsDtos
                                    .Where(c => c.PIMResponseId == Convert.ToInt32(id))
                                    .FirstOrDefault();

                                //Rule1.A :Product Name logic - For ATT
                                if (_cmsProductDetailsDto.VendorName == "ATT")
                                {
                                    if (_cmsProductDetailsDto.ProductAlias == "FTTB")
                                    {
                                        //: ProductAlias = FTTB then vallid cms is with ProductName = BROADBAND II
                                        dto.RemoveAll(s =>
                                            s.CallerQueryId == id
                                            && s.VendorName == "ATT"
                                            && s.ProductName != "BROADBAND II"
                                        );
                                    }
                                    else if (_cmsProductDetailsDto.ProductAlias == "N/A")
                                    {
                                        dto.RemoveAll(s =>
                                            s.CallerQueryId == id
                                            && s.VendorName == "ATT"
                                            && s.ProductName != "BROADBAND"
                                        );
                                    }
                                }

                                //Rule Main Service
                                if (
                                    dto.Exists(s =>
                                        s.CallerQueryId == id
                                        && s.HasErrors == false
                                        && _cmsProductDetailsDto.CMSProductElementType.ToUpper()
                                            == "MAIN SERVICE"
                                    )
                                )
                                {
                                    var item = dto.Where(s =>
                                            s.CallerQueryId == id
                                            && s.DownloadSpeedInKb
                                                >= _cmsProductDetailsDto.DownloadSpeedInKbps
                                            && s.UploadSpeedInKb
                                                >= _cmsProductDetailsDto.UploadSpeedInKbps
                                        )
                                        .OrderBy(dw => dw.DownloadSpeedInKb)
                                        .ThenBy(up => up.UploadSpeedInKb)
                                        .ThenBy(c => c.Cost)
                                        .FirstOrDefault();

                                    if (item == null)
                                    {
                                        item = dto.Where(s =>
                                                s.CallerQueryId == id
                                                && s.DownloadSpeedInKb
                                                    >= _cmsProductDetailsDto.DownloadSpeedInKbps
                                            )
                                            .OrderBy(dw => dw.DownloadSpeedInKb)
                                            .ThenBy(up => up.UploadSpeedInKb)
                                            .ThenBy(c => c.Cost)
                                            .FirstOrDefault();

                                        //if No greater than or Equal found pick lowest closet rule : Worst Case
                                        if (item == null)
                                        {
                                            item = dto.Where(r =>
                                                    r.DownloadSpeedInKb
                                                    < _cmsProductDetailsDto.DownloadSpeedInKbps
                                                )
                                                .OrderByDescending(dw => dw.DownloadSpeedInKb)
                                                .ThenBy(up => up.UploadSpeedInKb)
                                                .ThenBy(c => c.Cost)
                                                .GroupBy(data => data.CallerQueryId)
                                                .Select(x => x.FirstOrDefault())
                                                .ToList()
                                                .FirstOrDefault();
                                        }
                                    }
                                    dto.RemoveAll(s =>
                                        s.CallerQueryId == id && s.Index != item.Index
                                    );
                                }
                                //Rule:RuleATT_IP : Filter by quantity + other carriers too
                                else if (
                                    dto.Exists(s =>
                                        s.CallerQueryId == id
                                        && s.HasErrors == false
                                        && _cmsProductDetailsDto.CMSProductElementType == "IP"
                                    )
                                )
                                {
                                    var item = dto.Where(s =>
                                            s.CallerQueryId == id
                                            && s.ElementQuantity >= _cmsProductDetailsDto.IpQuantity
                                        )
                                        .OrderBy(i => i.ElementQuantity)
                                        .ThenBy(c => c.Cost)
                                        .ToList()
                                        .FirstOrDefault();
                                    if (item == null)
                                        item = dto.Where(s => s.CallerQueryId == id)
                                            .OrderBy(i => i.ElementQuantity)
                                            .OrderBy(c => c.Cost)
                                            .FirstOrDefault();

                                    dto.RemoveAll(s =>
                                        s.CallerQueryId == id && s.Index != item.Index
                                    );
                                }
                                //Rule3 for Install
                                else if (
                                    dto.Exists(s =>
                                        s.CallerQueryId == id
                                        && s.HasErrors == false
                                        && s.ProductElementType.ToUpper() == "INSTALL"
                                    )
                                )
                                {
                                    var listFilteredInstall = dto.Where(s =>
                                        s.CallerQueryId == id
                                        && s.ProductElementType.ToUpper() == "INSTALL"
                                    );
                                    CmsApiResponse _itemFiltered = new();

                                    if (listFilteredInstall.Count() == 1)
                                        _itemFiltered = listFilteredInstall.FirstOrDefault();
                                    else
                                    {
                                        _itemFiltered = listFilteredInstall
                                            .Where(s => s.Term == null)
                                            .OrderBy(c => c.Cost)
                                            .FirstOrDefault();
                                        if (_itemFiltered == null)
                                            _itemFiltered = listFilteredInstall
                                                .Where(s =>
                                                    s.Term
                                                    == (
                                                        String.IsNullOrEmpty(
                                                            _cmsProductDetailsDto.ContractTerm
                                                        )
                                                            ? null
                                                            : _cmsProductDetailsDto.ContractTerm
                                                    )
                                                )
                                                .OrderBy(c => c.Cost)
                                                .FirstOrDefault();
                                    }

                                    //Skip other if more returned
                                    if (_itemFiltered != null)
                                        dto.RemoveAll(s =>
                                            s.CallerQueryId == id && s.Index != _itemFiltered.Index
                                        );
                                }
                                //Rule4: Equipment - Modem
                                else if (
                                    dto.Exists(s =>
                                        s.CallerQueryId == id
                                        && s.HasErrors == false
                                        && s.ProductElementType.ToUpper() == "MODEM"
                                    )
                                )
                                {
                                    var listFilteredModem = dto.Where(s =>
                                            s.CallerQueryId == id
                                            && s.ProductElementType.ToUpper() == "MODEM"
                                        )
                                        .OrderBy(c => c.Cost);
                                    CmsApiResponse _itemFiltered = new();
                                    if (listFilteredModem != null)
                                    {
                                        if (
                                            _cmsProductDetailsDto.VendorName.ToUpper()
                                                == "Verizon".ToUpper()
                                            || _cmsProductDetailsDto.VendorName.ToUpper()
                                                == "Frontier".ToUpper()
                                        )
                                        {
                                            //Should be seeing all ProductName including should also be seeing FTTI – Wholesale , VOL Service (Bulkbill),WHOLESALE ADVANTAGE
                                            _itemFiltered = listFilteredModem
                                                .OrderBy(c => c.Cost)
                                                .FirstOrDefault();
                                        }
                                        else
                                        {
                                            //First Priority : Wholsesame adv and wholsale advantage
                                            _itemFiltered = listFilteredModem
                                                .Where(s =>
                                                    s.ProductName != null
                                                    && (
                                                        s.ProductName.Equals("WHOLESALE ADV")
                                                        || s.ProductName.Equals(
                                                            "WHOLESALE ADVANTAGE"
                                                        )
                                                    )
                                                )
                                                .OrderBy(c => c.Cost)
                                                .FirstOrDefault();
                                            if (_itemFiltered == null)
                                            {
                                                _itemFiltered = listFilteredModem
                                                    .OrderBy(c => c.Cost)
                                                    .FirstOrDefault();
                                            }
                                        }

                                        dto.RemoveAll(s =>
                                            s.CallerQueryId == id && s.Index != _itemFiltered.Index
                                        );
                                    }
                                }

                                //Lastly again //Filter one if still exists more for same id - For ALL incase
                                {
                                    var item = dto.Where(s => s.CallerQueryId == id)
                                        .OrderBy(c => c.Cost)
                                        .FirstOrDefault();
                                    if (dto.Where(s => s.CallerQueryId == id).Count() > 1)
                                        dto.RemoveAll(s =>
                                            s.CallerQueryId == id && s.Index != item.Index
                                        );
                                }
                            }
                            #endregion


                            if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                            {
                                cmsApiResponseWrapper.Data = dto;

                                #region Currency Exchange

                                // Converting currency if needed
                                if (
                                    connectedToFiberBroadbandEvent.QuoteCurrencyType.Equals(
                                        CurrencyTypeEnum.CAD.ToString(),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    && cmsApiResponseWrapper.Data.Any(x =>
                                        !string.IsNullOrEmpty(x.Currency)
                                        && x.Currency.Equals(
                                            CurrencyTypeEnum.USD.ToString(),
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                )
                                {
                                    decimal cadToUsdRate =
                                        await _currencyRepository.GetCADToUSDRate();
                                    if (cadToUsdRate > 0)
                                    {
                                        // USD to CAD - multiplication
                                        foreach (
                                            var item in cmsApiResponseWrapper.Data.Where(x =>
                                                !string.IsNullOrEmpty(x.Currency)
                                                && x.Currency.Equals(
                                                    CurrencyTypeEnum.USD.ToString(),
                                                    StringComparison.InvariantCultureIgnoreCase
                                                )
                                            )
                                        )
                                        {
                                            if (item?.Cost > 0)
                                            {
                                                item.Cost = item.Cost * cadToUsdRate;
                                                item.Currency = CurrencyTypeEnum.CAD.ToString();
                                            }
                                        }
                                    }
                                }
                                else if (
                                    connectedToFiberBroadbandEvent.QuoteCurrencyType.Equals(
                                        CurrencyTypeEnum.USD.ToString(),
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    && cmsApiResponseWrapper.Data.Any(x =>
                                        !string.IsNullOrEmpty(x.Currency)
                                        && x.Currency.Equals(
                                            CurrencyTypeEnum.CAD.ToString(),
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                )
                                {
                                    decimal cadToUsdRate =
                                        await _currencyRepository.GetCADToUSDRate();
                                    if (cadToUsdRate > 0)
                                    {
                                        // CAD to USD - division
                                        foreach (
                                            var item in cmsApiResponseWrapper.Data.Where(x =>
                                                !string.IsNullOrEmpty(x.Currency)
                                                && x.Currency.Equals(
                                                    CurrencyTypeEnum.CAD.ToString(),
                                                    StringComparison.InvariantCultureIgnoreCase
                                                )
                                            )
                                        )
                                        {
                                            if (item?.Cost > 0)
                                            {
                                                item.Cost = item.Cost / cadToUsdRate;
                                                item.Currency = CurrencyTypeEnum.USD.ToString();
                                            }
                                        }
                                    }
                                }

                                #endregion

                                if (
                                    await _broadbandRepository.SaveCmsApiResponse(
                                        RequestDbId,
                                        cmsApiResponseWrapper
                                    )
                                )
                                {
                                    await _quoteRepository.UpdateQuoteDetailStatus(
                                        quoteRequestLocationProductId,
                                        QuoteDetailStatus.CompletedCMS.ToString()
                                    );
                                    await _quoteRepository.UpdateQuoteDetailStatus(
                                        quoteRequestLocationProductId,
                                        QuoteDetailStatus.CompletedPIM.ToString()
                                    );
                                    continue; // Iterate to next quoteLocationProductID
                                }
                                else //saved failed
                                { }
                            }
                            //else //No returned from CMS Api or save failed
                            {
                                await _quoteRepository.UpdateQuoteDetailStatus(
                                    quoteRequestLocationProductId,
                                    QuoteDetailStatus.ErrorCMS.ToString()
                                );
                            }
                        }
                        else
                        {
                            _logger.LogInformation(
                                "Carrier found But No PIM Product Details found [InternalService].[GetCMSDetailsByLocationProduct]("
                                    + quoteRequestLocationProductId
                                    + "), skipping..."
                            );

                            //Update status - Final : Already Default flag should be marked as 't'
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.NoPIMProductFound.ToString()
                            );
                        }
                    }
                    catch (NullReferenceException ex)
                    {
                        cmsApiResponseWrapper = new CmsApiResponseWrapper(
                            cmsApiRequests,
                            ex.Message
                        );
                        _logger.LogError(
                            $"{LoggingUtils.GetCallerName()} (cd171afb-99b3-4652-afa8-1ae6d765e0dd) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                        );
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorCMS.ToString()
                        );
                    }
                    catch (Exception ex)
                    {
                        cmsApiResponseWrapper = new CmsApiResponseWrapper(
                            cmsApiRequests,
                            ex.Message
                        );
                        _logger.LogError(
                            $"{LoggingUtils.GetCallerName()} (f0952ef9-5578-4e7e-9223-da079a21c90c) Exception: {ex.Message}"
                        );
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorCMS.ToString()
                        );
                    }
                } //end for loop
            }
            catch (NullReferenceException ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (d7802d5f-9f6b-4d4d-975a-88ab02adb197) Null Reference Exception: {ex.Message}"
                );
                return false;
            }
            catch (Exception ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8e023fc8-cf70-442f-b64f-cb8f02ea3793) Exception: {ex.Message}"
                );
                return false;
            }

            _logger.LogInformation(
                "QueryCmsApi("
                    + String.Join(
                        ",",
                        connectedToFiberBroadbandEvent
                            .QuoteRequestLocationProductIds.Select(x => x.ToString())
                            .ToArray()
                    )
                    + ") resulted",
                cmsApiResponseWrapper
            );

            return true;
        }

        /// <summary>
        /// //Amortized cost: US 59634 Serviceability Provider: Calculate amortized cost for RENTAL/FINANCED HPBX Equipment and Standalone Equipment
        /// User Story 55767: Serviceability provider: Get Smartphone cost from CMS, User Story 55925: Serviceability provider: Get Basic Phone cost from CMS
        /// </summary>
        /// <param name="cost"></param>
        /// <param name="product_billingType"></param>
        /// <param name="term">e.g MTM, 1 YR</param>
        /// <returns></returns>
        private decimal CalcuateEquipmentAmorizedCost(
            decimal cost,
            string product_billingType,
            string term
        )
        {
            if (cost == 0)
                return cost;

            if (product_billingType == "FINANCED")
            {
                cost =
                    (cost)
                    / (
                        12
                        * Convert.ToInt32(HelperClass.GetSpeedAndUnit(term.Replace(" ", "")).Item1)
                    );
            }
            else if (product_billingType == "RENTAL")
            {
                cost = (cost / (12 * 3));
            }
            else //is: PURCHASED
            {
                // use cms cost
            }
            return cost;
        }

        /// <summary>
        /// Queries the CMS API for equipment information based on the provided quote request location product ID.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID to query the CMS API for equipment information.</param>
        /// <param name="updateSql">Optional parameter to update the SQL database with the results of the CMS API query. Default value is true.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation. Returns true if the query and update operations are successful, otherwise returns false.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the quote request location product ID.
        /// 2. Retrieves CMS product details from the broadband repository.
        /// 3. Creates CMS API requests based on the retrieved product details.
        /// 4. Applies request filters to the CMS API requests.
        /// 5. Saves the internal service request to the quote repository.
        /// 6. Queries the CMS API for equipment information.
        /// 7. Applies response filters to the CMS API response.
        /// 8. Saves the CMS API response to the broadband repository.
        /// 9. Updates the quote detail status in the quote repository.
        /// 10. Handles exceptions and logs error messages.
        /// </remarks>
        public async Task<bool> QueryCmsApiForEquipment(
            int quoteRequestLocationProductId,
            bool updateSql = true
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApi Equipment ProductLocationID - {0}",
                quoteRequestLocationProductId
            );
            ISpan childSpan = APM.getChildSpan("Equipment-CMS", "CMS");
            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;

            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    quoteRequestLocationProductId
                );

                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    var product_billingType = string.Empty;
                    var product_term = string.Empty;

                    foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                    {
                        CmsApiRequest cmsRequest = new(); // CmsApiRequest(cmsProductDetailsDto);
                        #region Apply Request Filter: update from above db resultset

                        //RuleE1 : Equipment : Always only one
                        if (cmsProductDetailsDto.ProductType.ToUpper() == "EQUIPMENT")
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.ProductPartNumber = cmsProductDetailsDto.ProductCode;
                            cmsRequest.ProductLayer = "Equipment";
                            cmsRequest.ProductType = cmsProductDetailsDto.ProductDesc;
                            cmsRequest.IpType = null;

                            product_billingType = cmsProductDetailsDto.ProductGroup?.ToUpper();
                            product_term = cmsProductDetailsDto.ContractTerm?.ToUpper();
                        }
                        #endregion

                        cmsApiRequests.Add(cmsRequest);
                    }

                    //RequestID
                    List<int> _PIMResponseIds = cmsApiRequests
                        .Select(i => Convert.ToInt32(i.CallerQueryId))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _PIMResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );

                    cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests, "Equipment");

                    if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                    {
                        #region Response Filter

                        List<CmsApiResponse> dto = cmsApiResponseWrapper.Data.ToList();

                        //Rule1:Product Name logic - filter out teleworker and other rules for ALL different carriers.
                        dto.RemoveAll(s => s.ProductName == "TELEWORKER");

                        //Lastly again //Filter one if still exists more for same id - For ALL incase
                        {
                            var item = dto.OrderBy(c => c.Cost).FirstOrDefault();
                            dto.RemoveAll(s => s.Index != item.Index);
                        }

                        if (dto.Count == 0)
                        {
                            _logger.LogInformation(
                                $"CMSService:QueryCmsApiForGuardian ProductLocationID - {quoteRequestLocationProductId} NoCMSCostFound "
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.NoCMSCostFound.ToString()
                            );
                            return false;
                        }
                        else
                        {
                            var item = dto.FirstOrDefault();

                            item.Cost = CalcuateEquipmentAmorizedCost(
                                item.Cost,
                                product_billingType,
                                product_term
                            );
                        }

                        #endregion

                        cmsApiResponseWrapper.Data = dto;
                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapper
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            throw new Exception("CMS Save Failed RequestID- " + RequestDbId);
                        }
                    }

                    //No returned from CMS Api or save failed
                    {
                        throw new Exception("CMS Response Error RequestID- " + RequestDbId);
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct]("
                            + quoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (d5efd70a-fd14-4955-ab76-89495211a0a5) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.spanCaptureException(childSpan, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (d5efd70a-fd14-4955-ab76-89495211a0a5) Exception: {ex.Message}"
                );
                APM.spanCaptureException(childSpan, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            finally
            {
                APM.endSpan(childSpan);
            }

            return true;
        }

        protected decimal calculateGuardianCost(decimal cost, decimal price)
        {
            decimal result = cost;

            if (result > 0)
            {
                result = price * (result / 100);
            }

            return result;
        }

        /// <summary>
        /// Queries the CMS API for Guardian product details and updates the SQL database if specified.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID to query the CMS API for.</param>
        /// <param name="updateSql">Optional parameter to specify whether to update the SQL database with the results. Default is true.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation. Returns true if the operation is successful, false otherwise.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Logs the quote request location product ID.
        /// 2. Retrieves CMS product details from the broadband repository.
        /// 3. Creates CMS API requests for each product detail.
        /// 4. Saves the internal service request to the quote repository.
        /// 5. Queries the CMS API client with the created requests.
        /// 6. Filters the CMS API response based on various rules.
        /// 7. Calculates the cost for each product in the response.
        /// 8. Saves the CMS API response to the broadband repository.
        /// 9. Updates the quote detail status in the quote repository.
        /// 10. Handles any exceptions that may occur during the process.
        /// </remarks>
        public async Task<bool> QueryCmsApiForGuardian(
            int quoteRequestLocationProductId,
            bool updateSql = true
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApi Guardian ProductLocationID - {0}",
                quoteRequestLocationProductId.ToString()
            );
            ISpan childSpan = APM.getChildSpan("Guardian-CMS", "CMS");
            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;

            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    quoteRequestLocationProductId
                );
                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    if (
                        cmsProductDetailsDtos.Count == 1
                        && StringHelper.CompareString(
                            cmsProductDetailsDtos[0].ProductCode,
                            "Edgeboot",
                            StringHelper.ComparisonType.Equals
                        )
                    )
                    {
                        return await QueryCmsApiForEdgeboot(quoteRequestLocationProductId);
                    }

                    foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                    {
                        CmsApiRequest cmsRequest = new CmsApiRequest(cmsProductDetailsDto); // ProductLayer,ProductElementType, VendorName

                        cmsApiRequests.Add(cmsRequest);
                    }

                    //RequestID
                    List<int> _ResponseIds = cmsApiRequests
                        .Select(i => Convert.ToInt32(i.CallerQueryId))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _ResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );

                    cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests, "Guardian");

                    if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                    {
                        #region Response Filter

                        List<CmsApiResponse> dto = cmsApiResponseWrapper.Data.ToList();

                        //Rule1:Product Name logic - filter out teleworker and other rules for ALL different carriers.
                        dto.RemoveAll(s =>
                            s.ProductName == "TELEWORKER" && s.ProductName == "CTWI - TELEWORKER"
                        );

                        //Consider only "costUnit": "Percentage"
                        dto.RemoveAll(s => s.CostUnit != "Percentage");

                        dto.RemoveAll(s =>
                            !cmsProductDetailsDtos.Any(cms => cms.ProductCodeDesc == s.ProductName)
                            || s.HasErrors
                        );

                        var mainService = cmsProductDetailsDtos.FirstOrDefault();

                        if (mainService != null)
                        {
                            var mainCostItem = dto.Where(s =>
                                    s.CallerQueryId == mainService.PIMResponseId.ToString()
                                    && s.ProductName == mainService.ProductCodeDesc
                                )
                                .FirstOrDefault();
                            dto.RemoveAll(s =>
                                s.CallerQueryId == mainService.PIMResponseId.ToString()
                                && s.ProductName != mainService.ProductCodeDesc
                            );

                            if (mainCostItem != null)
                            {
                                mainCostItem.Cost = calculateGuardianCost(
                                    mainCostItem.Cost,
                                    mainService.Price
                                );

                                cmsProductDetailsDtos.Remove(mainService);

                                // Add Optional Services
                                foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                                {
                                    var optionalCostItem = dto.Where(s =>
                                            s.CallerQueryId
                                                == cmsProductDetailsDto.PIMResponseId.ToString()
                                            && s.ProductName == cmsProductDetailsDto.ProductCodeDesc
                                        )
                                        .FirstOrDefault();
                                    dto.RemoveAll(s =>
                                        s.CallerQueryId
                                            == cmsProductDetailsDto.PIMResponseId.ToString()
                                        && s.ProductName != cmsProductDetailsDto.ProductCodeDesc
                                    );

                                    if (optionalCostItem != null)
                                    {
                                        optionalCostItem.Cost = calculateGuardianCost(
                                            optionalCostItem.Cost,
                                            cmsProductDetailsDto.Price
                                        );
                                    }
                                    else
                                    {
                                        dto.RemoveAll(x =>
                                            x.CallerQueryId
                                            == cmsProductDetailsDto.PIMResponseId.ToString()
                                        );
                                    }
                                }
                            }
                            else
                            {
                                // Didn't get main service item, clearing any optional items possibly returned
                                dto.Clear();
                            }
                        }

                        if (dto.Count == 0)
                        {
                            _logger.LogInformation(
                                $"CMSService:QueryCmsApiForGuardian ProductLocationID - {quoteRequestLocationProductId} NoCMSCostFound "
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.NoCMSCostFound.ToString()
                            );
                            return false;
                        }
                        #endregion

                        cmsApiResponseWrapper.Data = dto;
                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapper
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            return false;
                        }
                    }

                    //No returned from CMS Api or save failed
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorCMS.ToString()
                        );
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct]("
                            + quoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                APM.spanCaptureException(childSpan, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (2b39eb1a-07a8-4b6d-b75e-43943fc013b9) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(childSpan, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (9fd9ed38-c4f9-4f78-8d9f-37c92bee71be) Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            finally
            {
                APM.endSpan(childSpan);
            }

            return true;
        }

        public async Task<bool> QueryCmsApiForGuardianDIAAddon(
            int quoteRequestLocationProductId,
            bool updateSql = true
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApiFor Guardian DIA Addon ProductLocationID - {0}",
                quoteRequestLocationProductId.ToString()
            );

            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;

            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    quoteRequestLocationProductId
                );
                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    var guardianDetails = cmsProductDetailsDtos
                        .Where(x =>
                            !string.IsNullOrEmpty(x.ProductCodeDesc)
                            && (
                                x.ProductCodeDesc.Equals(
                                    "Advanced Monitoring - Access",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                || x.ProductCodeDesc.Contains(
                                    "Managed Network Services",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                        )
                        .ToList();
                    var mainGuardianItem = guardianDetails.FirstOrDefault();
                    cmsApiRequests.AddRange(BuildBroadbandGuardianAddon(guardianDetails));

                    //RequestID
                    List<int> _ResponseIds = cmsApiRequests
                        .Select(i => Convert.ToInt32(i.CallerQueryId))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _ResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );

                    cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests, "Guardian");

                    if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                    {
                        #region Response Filter

                        List<CmsApiResponse> dto = new List<CmsApiResponse>();

                        dto.AddRange(
                            FilterBBGuardianResponse(
                                cmsApiRequests,
                                cmsApiResponseWrapper,
                                mainGuardianItem
                            )
                        );

                        if (dto.Count == 0)
                        {
                            _logger.LogInformation(
                                $"CMSService:QueryCmsApiFor Guardian DIA Addon ProductLocationID - {quoteRequestLocationProductId} NoCMSCostFound "
                            );

                            return false;
                        }
                        #endregion

                        cmsApiResponseWrapper.Data = dto;
                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapper
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            return false;
                        }
                    }

                    //No returned from CMS Api or save failed
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorCMS.ToString()
                        );
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct]("
                            + quoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (735f3267-800e-4b3e-a358-007396b3ac5a) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            catch (Exception ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a15935f5-7180-4cc7-8573-c7132022854b) Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }

            return true;
        }

        /// <summary>
        /// This asynchronous method queries the CMS API for Edgeboot product details based on the provided quote request location product ID.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product to be queried.</param>
        /// <param name="needToZeroOutEdgebootCharges">This will zero out charges of edgeboot records in subequent call to CMS.</param>
        /// <returns>
        /// Returns a boolean value indicating the success or failure of the operation.
        /// True if the operation is successful and false if it fails or encounters an exception.
        /// </returns>
        /// <remarks>
        /// This method first logs the operation, then retrieves the CMS product details from the broadband repository.
        /// If the details are found, it applies a request filter to the details and saves the request to the quote repository.
        /// It then queries the CMS API client and applies a response filter to the received data.
        /// If the response is valid, it saves the response to the broadband repository and updates the quote detail status.
        /// If the operation fails at any point, it logs the error and updates the quote detail status to indicate an error.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered in the operation.</exception>
        /// <exception cref="Exception">Thrown when an unspecified error occurs during the operation.</exception>
        public async Task<bool> QueryCmsApiForEdgeboot(
            int quoteRequestLocationProductId,
            bool needToZeroOutEdgebootCharges = true
        )
        {
            ISpan span = APM.getSpan("Edgeboot-CMS", "CMS");
            _logger.LogInformation(
                "CMSService:QueryCmsApi Edgeboot ProductLocationID - {0}",
                quoteRequestLocationProductId
            );
            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    quoteRequestLocationProductId
                );
                // This is for identifying whether quote is for edgeboot or edgebootPro
                var A3AccessType = (
                    cmsProductDetailsDtos
                        .FirstOrDefault(x =>
                            !string.IsNullOrEmpty(x.A3AccessType)
                            && x.A3AccessType.Contains(
                                "pro",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        ?.A3AccessType ?? ""
                ).ToString();

                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    cmsApiRequests.AddRange(BuildEdgebootRequests(cmsProductDetailsDtos));

                    //RequestID
                    List<int> _PIMResponseIds = cmsApiRequests
                        .Select(i => Convert.ToInt32(i.CallerQueryId))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _PIMResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );
                    cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests, "EDGEBOOT");

                    if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                    {
                        #region Response Filter
                        List<CmsApiResponse> dto = new();
                        dto.AddRange(
                            FilterEdgebootResponse(
                                cmsApiRequests,
                                cmsApiResponseWrapper,
                                A3AccessType,
                                zeroOutEdgebootCharges: needToZeroOutEdgebootCharges
                            )
                        );
                        #endregion

                        cmsApiResponseWrapper.Data = dto;
                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapper
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            return false;
                        }
                    }
                    //No returned from CMS Api or save failed
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorCMS.ToString()
                        );
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct]("
                            + quoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (5c054f4e-dd20-4a7c-86b9-eb9249938137) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            catch (Exception ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (73fccce5-54ca-48f8-a1a0-d93efa5ad3bc) Exception: {ex.Message}"
                );
                APM.spanCaptureException(span, ex);
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            finally
            {
                APM.endSpan(span);
            }
            return true;
        }

        /// <summary>
        /// Queries the CMS API for EPIK product details based on the provided quote request location product ID.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID to query for EPIK product details.</param>
        /// <param name="updateSql">Optional parameter to update the SQL database with the results. Default value is true.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation. Returns true if the query and update operations are successful, otherwise returns false.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the quote request location product ID.
        /// 2. Retrieves CMS product details from the broadband repository.
        /// 3. If CMS product details are found, creates CMS API requests and applies request filters.
        /// 4. Sends the CMS API requests and processes the responses.
        /// 5. If the responses are valid, saves the responses to the broadband repository and updates the quote detail status.
        /// 6. If any errors occur during the process, logs the errors and updates the quote detail status accordingly.
        /// </remarks>
        public async Task<bool> QueryCmsApiForEpik(
            int quoteRequestLocationProductId,
            bool updateSql = true
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApi Epik ProductLocationID - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("EpikEdge-CMS", "CMS");
            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    quoteRequestLocationProductId
                );

                cmsProductDetailsDtos.RemoveAll(item =>
                    !StringHelper.CompareString(
                        item.ProductFamily,
                        "Wireless Mobility",
                        ComparisonType.Equals
                    )
                );

                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    int numTerm = 0;
                    foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                    {
                        CmsApiRequest cmsRequest = new CmsApiRequest(cmsProductDetailsDto);
                        #region Apply Request Filter: update from above db resultset
                        if (numTerm == 0)
                        {
                            string[] split = cmsProductDetailsDto.ContractTerm.Split(' ');
                            if (split.Length > 0)
                            {
                                Int32.TryParse(split[0], out numTerm);
                            }
                        }
                        cmsRequest.CallerQueryId = cmsProductDetailsDto.PIMResponseId.ToString();
                        cmsRequest.ProductLayer = "Voice";
                        cmsRequest.ProductType = "Epik Edge";
                        cmsRequest.ProductAccessType = "Cellular";
                        cmsRequest.VendorName = "GRANITE";
                        if (
                            cmsProductDetailsDto.ProductType.Contains(
                                "Software",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        {
                            cmsRequest.ProductElementType = "Per Line";
                        }
                        else
                        {
                            cmsRequest.ProductElementType = "Per Box";
                        }
                        #endregion
                        cmsApiRequests.Add(cmsRequest);
                    }
                    //RequestID
                    List<int> _PIMResponseIds = cmsApiRequests
                        .Select(i => Convert.ToInt32(i.CallerQueryId))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _PIMResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );
                    cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests, "EPIK");
                    if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                    {
                        #region Response Filter
                        List<CmsApiResponse> dto = new();

                        foreach (var item in cmsProductDetailsDtos)
                        {
                            if (
                                cmsApiResponseWrapper.Data.Exists(s =>
                                    s.CallerQueryId == item.PIMResponseId.ToString()
                                    && s.HasErrors == false
                                    && s.ProductName == item.CMSProductType
                                )
                            )
                            {
                                var response = cmsApiResponseWrapper
                                    .Data.Where(s =>
                                        s.CallerQueryId == item.PIMResponseId.ToString()
                                        && s.HasErrors == false
                                        && s.ProductName == item.CMSProductType
                                    )
                                    .FirstOrDefault();
                                if (!string.IsNullOrEmpty(response.ProductName))
                                {
                                    decimal quantity;
                                    if (Decimal.TryParse(item.ProductDesc, out quantity))
                                    {
                                        if (
                                            response.ProductName.Contains(
                                                "4PTL0/A",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                        {
                                            response.Cost =
                                                (response.Cost / 36) * Math.Ceiling(quantity / 4);
                                        }
                                        else if (
                                            response.ProductName.Contains(
                                                "Install",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                        {
                                            if (numTerm != 0)
                                            {
                                                response.Cost =
                                                    (response.Cost / (numTerm * 12))
                                                    * Math.Ceiling(quantity / 4);
                                            }
                                            else
                                            {
                                                _logger.LogInformation(
                                                    "CMSService: QueryCmsApiForEpik("
                                                        + quoteRequestLocationProductId
                                                        + "), could not calculate cost for ProductName: Install, the term value was 0"
                                                );
                                            }
                                        }
                                        else if (
                                            response.ProductName.Contains(
                                                "Wireless Cost",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                        {
                                            response.Cost =
                                                response.Cost * Math.Ceiling(quantity / 4);
                                        }
                                        else if (
                                            response.ProductName.Contains(
                                                "DID",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                        {
                                            response.Cost = response.Cost * quantity;
                                        }
                                    }
                                    else
                                    {
                                        if (
                                            response.ProductName.Contains(
                                                "4PTL0/A",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                        {
                                            response.Cost = response.Cost / 36;
                                        }
                                        else if (
                                            response.ProductName.Contains(
                                                "Install",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                        {
                                            if (numTerm != 0)
                                            {
                                                response.Cost = response.Cost / (numTerm * 12);
                                            }
                                            else
                                            {
                                                _logger.LogInformation(
                                                    "CMSService: QueryCmsApiForEpik("
                                                        + quoteRequestLocationProductId
                                                        + "), could not calculate cost for ProductName: Install, the term value was 0"
                                                );
                                            }
                                        }
                                    }
                                }
                                dto.Add(response);
                            }
                        }
                        #endregion
                        cmsApiResponseWrapper.Data = dto;
                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapper
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            return false;
                        }
                    }
                    //No returned from CMS Api or save failed
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorCMS.ToString()
                        );
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct]("
                            + quoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (6d6b742e-4317-4001-836c-73cf2a206d24) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (dbca6c8c-625f-40c9-8e25-d2ab37750239) Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            finally
            {
                APM.endSpan(span);
            }

            return true;
        }

        /// <summary>
        /// Queries the CMS API for Mobility product details, filters the response, and saves the filtered results to the database.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The Quote Request Location Product ID for which the CMS API is queried.</param>
        /// <param name="productDesc"> ProductDesc is Mobility ProductDesc from Quote </param>
        /// <param name="conversionType">The type of conversion for the data plan (either "New Install" or "Conversion").</param>
        /// <param name="accessType">accessType is Mobility accessType from Quote </param>
        /// <returns>A boolean value indicating whether the operation was successful or not.</returns>
        public async Task<bool> QueryCmsApiForMobility(
            int quoteRequestLocationProductId,
            string productDesc,
            string conversionType,
            string accessType
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApi Mobility ProductLocationID - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("Mobility-CMS", "CMS");
            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapperDataPlan = null;
            CmsApiResponseWrapper cmsApiResponseWrapperEquipment = null;
            var cmsApiRequestsDataPlan = new List<CmsApiRequest>();
            var cmsApiRequestsEquipment = new List<CmsApiRequest>();

            var product_billingType = string.Empty;
            var product_term = string.Empty;

            var isGraniteUnmatchedAccessType = StringHelper.CompareString(
                accessType,
                "Granite Unmatched",
                StringHelper.ComparisonType.Equals
            );

            string VPP_ProductDesc = string.Empty;
            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    quoteRequestLocationProductId
                );
                if (!string.IsNullOrEmpty(conversionType))
                {
                    conversionType = conversionType.Contains(
                        "New",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                        ? "New"
                        : "Conversion";
                }

                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    var cmsRequestsData =
                        new List<(
                            CmsApiRequest request,
                            bool isBundle,
                            (string Unit, decimal Value) DataPlan
                        )>();

                    #region Helper functions

                    bool getIsBundle(
                        string vendorName,
                        string requestType,
                        decimal dataPlanValue,
                        string dataPlanUnit
                    )
                    {
                        // True = Bundle : Plan less than 20GB or Unlimited for EOD and VPP
                        // False = Individual Plan
                        if (
                            vendorName == "APEX"
                            || vendorName == "P19WBB"
                            || vendorName == "TMOBILE@WORK"
                            || vendorName == "NAPCO"
                            || vendorName == "GRANITE WIRELESS - VZW"
                        )
                        {
                            return false;
                        }
                        else
                        {
                            if (
                                requestType == "Data"
                                && (
                                    (dataPlanUnit == "GB" && dataPlanValue > 20)
                                    || dataPlanUnit == "Unlimited"
                                )
                                && (vendorName == "EOD" || vendorName == "VPP")
                            )
                            {
                                return false;
                            }
                            else
                            {
                                return true;
                            }
                        }
                    }

                    Tuple<decimal, string> GetDatPlanValueAndUnit(string _dataPlan)
                    {
                        #region Data plan calculation
                        var dataPlanUnit = string.Empty;
                        decimal dataPlanValue = 0;

                        var dataPlanStringValues = new List<string>();
                        if (
                            !_dataPlan.Contains(
                                "UNLIMITED",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && !_dataPlan.Contains(
                                "N/A",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && !_dataPlan.Contains(
                                "STANDBY",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        {
                            dataPlanStringValues = _dataPlan.Split(" ").ToList();
                            if (dataPlanStringValues.Count == 2)
                            {
                                dataPlanUnit = dataPlanStringValues[1];
                                decimal tempDataPlanValue;
                                if (
                                    decimal.TryParse(dataPlanStringValues[0], out tempDataPlanValue)
                                )
                                {
                                    dataPlanValue = tempDataPlanValue;
                                }
                            }
                        }
                        else if (
                            _dataPlan.Contains(
                                "UNLIMITED",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        {
                            dataPlanUnit = "Unlimited";
                        }
                        #endregion

                        return new Tuple<decimal, string>(dataPlanValue, dataPlanUnit);
                    }
                    #endregion

                    foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                    {
                        CmsApiRequest cmsRequestDataPlan = new CmsApiRequest();
                        CmsApiRequest cmsRequestEquipment = new CmsApiRequest();

                        var isGraniteUmatchedRouter =
                            StringHelper.CompareString(
                                cmsProductDetailsDto.ProductCodeDesc,
                                "Granite Unmatched Router",
                                StringHelper.ComparisonType.Equals
                            ) && isGraniteUnmatchedAccessType;

                        var isGraniteUmatchedTablet =
                            StringHelper.CompareString(
                                cmsProductDetailsDto.ProductCodeDesc,
                                "Granite Unmatched Tablet",
                                StringHelper.ComparisonType.Equals
                            ) && isGraniteUnmatchedAccessType;

                        #region Apply Request Filter: update from above db resultset

                        //Collect DataPlan
                        if (
                            cmsProductDetailsDto.ProductDesc.Contains(
                                "Wireless Broadband",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                                && cmsProductDetailsDto.ProductType.Equals(
                                    "Service",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            || isGraniteUmatchedRouter
                        )
                        {
                            var dataPlanUnit = "";
                            decimal dataPlanValue = 0;

                            if (!isGraniteUmatchedRouter)
                            {
                                Tuple<decimal, string> dataPlanUnitAndValue =
                                    GetDatPlanValueAndUnit(cmsProductDetailsDto.DataPlan);
                                dataPlanUnit = dataPlanUnitAndValue.Item2;
                                dataPlanValue = dataPlanUnitAndValue.Item1;
                            }

                            cmsRequestDataPlan.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();
                            cmsRequestDataPlan.ProductElementType = "Individual Connection";
                            cmsRequestDataPlan.ProductType = cmsProductDetailsDto.CMSProductType; //: Wireless Broadband
                            cmsRequestDataPlan.ProductAccessType = cmsProductDetailsDto.AccessType; //: M2M
                            cmsRequestDataPlan.VendorName =
                                cmsProductDetailsDto.VendorName == "P19WBB"
                                    ? "POD19"
                                    : cmsProductDetailsDto.VendorName;

                            if (!isGraniteUmatchedRouter)
                            {
                                cmsRequestDataPlan.ContractType = "Quote Book";
                            }

                            cmsRequestDataPlan.OrderType = null;

                            //Adding in collection
                            cmsRequestDataPlan.DownloadSpeedInKb =
                                cmsProductDetailsDto.DownloadSpeedInKbps; //notUsed in CMS query
                            cmsRequestDataPlan.UploadSpeedInKb =
                                cmsProductDetailsDto.UploadSpeedInKbps; //notUsed in CMS query
                            cmsRequestsData.Add(
                                (
                                    cmsRequestDataPlan,
                                    false,
                                    (Unit: dataPlanUnit, Value: dataPlanValue)
                                )
                            );
                            cmsApiRequestsDataPlan.Add(cmsRequestDataPlan);
                        }
                        else if (
                            cmsProductDetailsDto.ProductDesc.Contains(
                                "Data",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && cmsProductDetailsDto.ProductType.Equals(
                                "Service",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        {
                            Tuple<decimal, string> dataPlanUnitAndValue = GetDatPlanValueAndUnit(
                                cmsProductDetailsDto.DataPlan
                            );
                            var dataPlanUnit = dataPlanUnitAndValue.Item2;
                            decimal dataPlanValue = dataPlanUnitAndValue.Item1;
                            bool isBundle = false;
                            if (!isGraniteUmatchedTablet)
                            {
                                isBundle = getIsBundle(
                                    cmsProductDetailsDto.VendorName,
                                    "Data",
                                    dataPlanValue,
                                    dataPlanUnit
                                );
                            }

                            cmsRequestDataPlan.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();
                            cmsRequestDataPlan.ProductElementType = "Individual Connection";
                            cmsRequestDataPlan.ProductType = cmsProductDetailsDto.CMSProductType; //: Wireless Data  OR 'Wireless Voice & Data'
                            cmsRequestDataPlan.ProductAccessType = cmsProductDetailsDto.AccessType; //: Wireless Data has Cellular or M2M | Wireless Voice & Data has M2M
                            cmsRequestDataPlan.VendorName =
                                cmsProductDetailsDto.VendorName == "P19WBB"
                                    ? "POD19"
                                    : cmsProductDetailsDto.VendorName;
                            if (!isGraniteUmatchedTablet)
                            {
                                cmsRequestDataPlan.ContractType = "Quote Book";
                            }

                            if (isBundle)
                            {
                                cmsRequestDataPlan.BundleProductType = "Wireless Data";
                                cmsRequestDataPlan.BundleProductDescription = "Data";
                                cmsRequestDataPlan.BundleVendorName =
                                    cmsProductDetailsDto.VendorName ?? null;
                            }
                            else
                            {
                                if (
                                    cmsProductDetailsDto
                                        .AccessType.ToUpper()
                                        .Equals(
                                            "CELLULAR",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                )
                                {
                                    cmsRequestDataPlan.OrderType = conversionType ?? null;
                                    if (!string.IsNullOrEmpty(dataPlanUnit))
                                    {
                                        cmsRequestDataPlan.DataPlanUnit = dataPlanUnit;
                                        if (dataPlanValue != 0)
                                        {
                                            cmsRequestDataPlan.DataPlanValue = dataPlanValue;
                                        }
                                    }
                                }
                                else if (
                                    cmsProductDetailsDto
                                        .AccessType.ToUpper()
                                        .Equals(
                                            "M2M/Iot",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                ) //: only for Wireless Data
                                {
                                    // Use VolumeMin and VolumeMax in response
                                    cmsRequestDataPlan.OrderType = null;
                                    //cmsRequestDataPlan.DataPlanValue = null;
                                }
                            }

                            if (cmsProductDetailsDto.VendorName.Equals("VPP"))
                                VPP_ProductDesc =
                                    productDesc.Contains(
                                        "ROUTER",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                        ? "ROUTER"
                                    : productDesc.Contains(
                                        "TABLET",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                        ? "TABLET"
                                    : null;

                            //Adding in collection
                            cmsRequestsData.Add(
                                (
                                    cmsRequestDataPlan,
                                    isBundle,
                                    (Unit: dataPlanUnit, Value: dataPlanValue)
                                )
                            );
                            cmsApiRequestsDataPlan.Add(cmsRequestDataPlan);
                        }
                        //Collect Equipment Device for Smartphone and Basic Phone
                        else if (
                            cmsProductDetailsDto.ProductType.Contains(
                                "Equipment",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                                && (
                                    cmsProductDetailsDto.ProductDesc.Contains(
                                        "Smart Phone",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    || cmsProductDetailsDto.ProductDesc.Contains(
                                        "Basic Cell Phone",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            || StringHelper.CompareString(
                                cmsProductDetailsDto.ProductDesc,
                                "Router",
                                StringHelper.ComparisonType.Contains
                            )
                            || StringHelper.CompareString(
                                cmsProductDetailsDto.ProductDesc.Replace(" ", ""),
                                "HotSpot",
                                StringHelper.ComparisonType.Contains
                            )
                            || StringHelper.CompareString(
                                cmsProductDetailsDto.ProductDesc,
                                "Modem",
                                StringHelper.ComparisonType.Contains
                            )
                            || StringHelper.CompareString(
                                cmsProductDetailsDto.ProductDesc,
                                "Tablet",
                                StringHelper.ComparisonType.Contains
                            )
                            || StringHelper.CompareString(
                                cmsProductDetailsDto.ProductDesc.Replace(" ", ""),
                                "SimCard",
                                StringHelper.ComparisonType.Contains
                            )
                        )
                        {
                            cmsRequestEquipment.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();
                            cmsRequestEquipment.ProductLayer =
                                cmsProductDetailsDto.ProductType.ToUpper(); //:is Equipment
                            cmsRequestEquipment.ProductType =
                                cmsProductDetailsDto.ProductDesc.ToUpper(); //:is Basic Cell Phone or Smart Phone
                            cmsRequestEquipment.ProductElementType =
                                cmsProductDetailsDto.CMSProductElementType.ToUpper(); //:is Device
                            cmsRequestEquipment.ProductPartNumber =
                                cmsProductDetailsDto.ProductCode.ToString();

                            product_billingType = cmsProductDetailsDto.ProductGroup?.ToUpper();
                            product_term = cmsProductDetailsDto.ContractTerm?.ToUpper();

                            cmsApiRequestsEquipment.Add(cmsRequestEquipment);
                        }

                        #endregion
                    }

                    //RequestID : include dataplan and phone PIMResponseID
                    List<int> _PIMResponseIds = cmsApiRequestsDataPlan
                        .Select(i => Convert.ToInt32(i.CallerQueryId))
                        .ToList();
                    _PIMResponseIds.AddRange(
                        cmsApiRequestsEquipment.Select(i => Convert.ToInt32(i.CallerQueryId))
                    );

                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _PIMResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );

                    cmsApiResponseWrapperDataPlan = await _cmsApiClient.Query(
                        cmsApiRequestsDataPlan,
                        "MOBILITY"
                    );
                    cmsApiResponseWrapperEquipment = await _cmsApiClient.Query(
                        cmsApiRequestsEquipment,
                        "Equipment"
                    );

                    if (RequestDbId != -1)
                    {
                        List<CmsApiResponse> dtoDataPlan = new();
                        List<CmsApiResponse> dtoEquipment = new();

                        #region Response Filter - Data
                        if (
                            cmsApiResponseWrapperDataPlan.Data != null
                            && cmsApiResponseWrapperDataPlan.Data.Count > 0
                        )
                        {
                            foreach (var item in cmsRequestsData)
                            {
                                var dataPlanValue = item.DataPlan.Value;
                                if (
                                    item.DataPlan.Unit.Equals(
                                        "MB",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                {
                                    dataPlanValue /= 1024; // Convert MB to GB
                                }

                                if (item.isBundle)
                                {
                                    var groupedResponse = cmsApiResponseWrapperDataPlan
                                        .Data.Where(s =>
                                            !s.HasErrors
                                            && s.CallerQueryId == item.request.CallerQueryId
                                        )
                                        .GroupBy(r => r.CallerQueryId)
                                        .Select(g => new
                                        {
                                            CallerQueryId = g.Key,
                                            Responses = g.GroupBy(r =>
                                                    r.BundleProductCodeDescription
                                                )
                                                .Select(bundleGroup => bundleGroup.ToList())
                                                .ToList(),
                                        })
                                        .ToList();
                                    foreach (var group in groupedResponse)
                                    {
                                        var callerQueryId = group.CallerQueryId;

                                        // Loop through the bundles in the group
                                        foreach (
                                            List<CmsApiResponse> bundleGroup in group.Responses
                                        )
                                        {
                                            decimal totalCost = 0;
                                            foreach (CmsApiResponse cmsResponse in bundleGroup)
                                            {
                                                if (
                                                    cmsResponse.CostUnit.Equals(
                                                        "GB",
                                                        StringComparison.InvariantCultureIgnoreCase
                                                    )
                                                    && dataPlanValue != 0
                                                )
                                                {
                                                    cmsResponse.Cost =
                                                        dataPlanValue * cmsResponse.Cost;
                                                }
                                                //And other CostUnit is "Fixed"
                                                totalCost += cmsResponse.Cost;
                                            }
                                            if (bundleGroup.Count() > 0)
                                            {
                                                var itemToAdd = bundleGroup.FirstOrDefault();
                                                itemToAdd.Cost = totalCost;
                                                dtoDataPlan.Add(itemToAdd);
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    CmsApiResponse singleItem = null;
                                    if (
                                        item.request.ProductType.Equals(
                                            "Wireless Broadband",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                    {
                                        singleItem = cmsApiResponseWrapperDataPlan
                                            .Data.Where(x =>
                                                !x.HasErrors
                                                && x.CallerQueryId == item.request.CallerQueryId
                                                && (
                                                    (
                                                        string.IsNullOrEmpty(x.BundleProductType)
                                                        && x.DownloadSpeedInKb
                                                            == item.request.DownloadSpeedInKb
                                                        && x.UploadSpeedInKb
                                                            == item.request.UploadSpeedInKb
                                                    )
                                                    || (
                                                        StringHelper.CompareString(
                                                            x.ProductName,
                                                            "Granite Unmatched Router",
                                                            StringHelper.ComparisonType.Equals
                                                        ) && isGraniteUnmatchedAccessType
                                                    )
                                                )
                                            )
                                            .FirstOrDefault();

                                        if (singleItem != null)
                                        {
                                            dtoDataPlan.Add(singleItem); // : CostUnit here is always 'Fixed'
                                        }
                                    }
                                    else if (
                                        item.request.ProductAccessType.Equals(
                                            "Cellular",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    ) //: is Data but can be 'Wireless Data'  OR 'Wireless Voice & Data'
                                    {
                                        //TO Test to Confirm: //CostUnit: seeing onlu FIXED
                                        singleItem = cmsApiResponseWrapperDataPlan
                                            .Data.Where(x =>
                                                !x.HasErrors
                                                && x.CallerQueryId == item.request.CallerQueryId
                                                && string.IsNullOrEmpty(x.BundleProductType)
                                            )
                                            .FirstOrDefault();

                                        if (singleItem != null)
                                        {
                                            //DataPlanValue can be Unlimited or other
                                            if (
                                                singleItem.ProductType.Equals(
                                                    "Wireless Data",
                                                    StringComparison.InvariantCultureIgnoreCase
                                                )
                                                && singleItem.CostUnit.Equals(
                                                    "GB",
                                                    StringComparison.InvariantCultureIgnoreCase
                                                )
                                                && dataPlanValue >= 20
                                            )
                                            {
                                                singleItem.Cost = dataPlanValue * singleItem.Cost;
                                            }
                                            dtoDataPlan.Add(singleItem);
                                        }
                                    }
                                    else if (
                                        item.request.ProductAccessType.Equals(
                                            "M2M/Iot",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    ) //: is Data , will be only 'Wireless Data'
                                    {
                                        //CostUnit: GB+ FIXED
                                        var _lstItems = cmsApiResponseWrapperDataPlan
                                            .Data.Where(x =>
                                                !x.HasErrors
                                                    && x.CallerQueryId == item.request.CallerQueryId
                                                    && (
                                                        string.IsNullOrEmpty(x.BundleProductType)
                                                        && x.CostUnit.Equals("GB")
                                                    )
                                                || (
                                                    StringHelper.CompareString(
                                                        x.ProductName,
                                                        "Granite Unmatched Tablet",
                                                        StringHelper.ComparisonType.Equals
                                                    ) && isGraniteUnmatchedAccessType
                                                )
                                            )
                                            .ToList();

                                        if (item.request.VendorName.Equals("VPP"))
                                        {
                                            if (string.IsNullOrEmpty(VPP_ProductDesc))
                                                singleItem = _lstItems
                                                    .Where(x => x.AccessSubType == null)
                                                    .FirstOrDefault();
                                            else
                                                singleItem = _lstItems
                                                    .Where(x =>
                                                        x.AccessSubType?.ToUpper()
                                                            == VPP_ProductDesc.ToUpper()
                                                        && (dataPlanValue >= x.VolumeMin)
                                                    )
                                                    .FirstOrDefault();
                                        }
                                        else
                                        {
                                            singleItem = _lstItems
                                                .Where(x =>
                                                    (
                                                        x.VolumeMin > 0
                                                        && dataPlanValue >= x.VolumeMin
                                                    )
                                                )
                                                .LastOrDefault();
                                        }

                                        if (singleItem != null)
                                        {
                                            singleItem.Cost = dataPlanValue * singleItem.Cost;
                                            dtoDataPlan.Add(singleItem);
                                        }

                                        if (isGraniteUnmatchedAccessType)
                                        {
                                            dtoDataPlan.Add(_lstItems.LastOrDefault());
                                        }
                                    }
                                }
                            }
                        }
                        #endregion

                        if (
                            cmsApiResponseWrapperEquipment.Data != null
                            && cmsApiResponseWrapperEquipment.Data.Count > 0
                        )
                        {
                            dtoEquipment = cmsApiResponseWrapperEquipment.Data.ToList();
                            //Remove duplicate by callerId and order by cost
                            {
                                var listCallerQueryID = dtoEquipment
                                    .GroupBy(s => s.CallerQueryId)
                                    .ToList();
                                foreach (var itemgroup in listCallerQueryID)
                                {
                                    var item = itemgroup.OrderBy(s => s.Cost).FirstOrDefault();
                                    dtoEquipment.RemoveAll(i =>
                                        i.CallerQueryId == item.CallerQueryId
                                        && i.Index != item.Index
                                    );

                                    var _item = dtoEquipment
                                        .Where(i => i.CallerQueryId == itemgroup.Key)
                                        .FirstOrDefault();

                                    item.Cost = CalcuateEquipmentAmorizedCost(
                                        _item.Cost,
                                        product_billingType,
                                        product_term
                                    ); //is: Smart/Basic Phone: billingtype: Financed and term: null
                                }
                            }
                        }

                        if (dtoDataPlan.Count == 0 && dtoEquipment.Count == 0)
                        {
                            _logger.LogInformation(
                                $"CMSService:QueryCmsApiForMobility ProductLocationID - {quoteRequestLocationProductId} NoCMSCostFound "
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.NoCMSCostFound.ToString()
                            );
                            return false;
                        }

                        //Combine both DataPlan and Equipment if exists for saving at once
                        cmsApiResponseWrapperDataPlan.Data = dtoDataPlan;
                        cmsApiResponseWrapperDataPlan.Data.AddRange(dtoEquipment);

                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapperDataPlan
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            return false;
                        }
                    }

                    //No returned from CMS Api or save failed
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorCMS.ToString()
                        );
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct]("
                            + quoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (414b27bc-ac7e-45b3-92ac-0cf4de1b0103) Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            finally
            {
                APM.endSpan(span);
            }

            return true;
        }

        /// <summary>
        /// Queries the CMS API for POTS (Plain Old Telephone Service) product details and updates the quote detail status accordingly.
        /// </summary>
        /// <param name="serviceAvailabilityPOTSResponseEvent">The ServiceAvailabilityPOTSResponseEvent object containing the quote request location product ID.</param>
        /// <param name="quoteCurrencyType">The Currency Type, CAD or USD, that the Quote requested</param>
        /// <param name="updateSql">Optional parameter to update the SQL database, default value is true.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, returning true if the query is successful and false otherwise.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Retrieves CMS product details from the broadband repository.
        /// 2. Filters the product details based on various rules.
        /// 3. Sends a request to the CMS API and processes the response.
        /// 4. Updates the quote detail status based on the response.
        /// 5. Handles exceptions and logs errors.
        /// </remarks>
        public async Task<bool> QueryCmsApiForPOTS(
            ServiceAvailabilityPOTSResponseEvent serviceAvailabilityPOTSResponseEvent,
            string quoteCurrencyType,
            bool updateSql = true
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApiForPOTS ProductLocationID - {0}",
                serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("POTS-CMS", "CMS");
            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId
                );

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
                    .Where(x =>
                        x.Contains(
                            serviceAvailabilityPOTSResponseEvent.QuoteLocationState.ToUpper()
                        )
                    )
                    .Any();

                var getStateIlecByTN = await _potsRepository.GetStateIlecByTN(
                    serviceAvailabilityPOTSResponseEvent,
                    isCanada
                );
                var vendorName = string.Empty;

                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    //POTS
                    foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                    {
                        CmsApiRequest cmsRequest = new CmsApiRequest();

                        #region Apply Request Filter: update from above db resultset

                        if (cmsProductDetailsDto.CMSProductType.ToUpper() == "POTS")
                        {
                            cmsRequest = new CmsApiRequest()
                            {
                                CallerQueryId = cmsProductDetailsDto.PIMResponseId.ToString(),
                                ProductLayer = cmsProductDetailsDto.CMSProductLayer,
                                ProductType = cmsProductDetailsDto.CMSProductType,
                                ProductAccessType = null,
                                ProductElementType = null,
                                State = cmsProductDetailsDto.StateCode, //  == getStateIlecByTN.StateCode)
                                DensityZone = null, //getStateIlecByTN.DensityZone - filtering in response
                                OperatingCompanyNumber = getStateIlecByTN.OCN,
                                ContractType = "Quote Book",
                            };

                            if (string.IsNullOrEmpty(vendorName))
                            {
                                vendorName = cmsProductDetailsDto.VendorName ?? string.Empty;
                            }
                        }
                        #endregion

                        cmsApiRequests.Add(cmsRequest);
                    }

                    //RequestID
                    List<int> _PIMResponseIds = cmsApiRequests
                        .Select(i => Convert.ToInt32(i.CallerQueryId))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _PIMResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );

                    //Response
                    _logger.LogDebug(
                        "CmsService.QueryCmsApiForPOTS Query Request for Product {0}",
                        serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId
                    );
                    cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests, "POTS");

                    if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                    {
                        #region Response Filter

                        List<CmsApiResponse> dto = cmsApiResponseWrapper.Data.ToList();

                        //Rule1:ProductName logic - Only required is Wholesale Access Line
                        dto.RemoveAll(s =>
                            s.HasErrors || s.ProductName.ToUpper() != "WHOLESALE ACCESS LINE"
                        );

                        //Rule2: ProductElementType should be ONLY Port, Loop or Loop & port
                        dto.RemoveAll(s =>
                            s.HasErrors
                            || (
                                s.ProductElementType != "Port"
                                && s.ProductElementType != "Loop"
                                && s.ProductElementType != "Loop & Port"
                                && s.ProductElementType != "Loop & Port & Port Surcharge"
                            )
                        );

                        if (dto.Count == 0)
                        {
                            _logger.LogInformation(
                                $"CMSService:QueryCmsApiForPOTS ProductLocationID - {serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId} NoCMSCostFound "
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId,
                                QuoteDetailStatus.NoCMSCostFound.ToString()
                            );
                            return false;
                        }

                        List<CmsApiResponse> items = new();
                        //Rule3: Filter by DensityZone, if not found use DensityNull = null
                        items = dto.Where(s => (s.DensityZone == getStateIlecByTN.DensityZone))
                            .ToList();

                        if (items == null || items.Count == 0)
                        {
                            items = dto.Where(s => s.DensityZone == null).ToList();
                        }
                        if (items != null)
                        {
                            dto = dto.Intersect(items).ToList(); // Hold only that are filtered from above.
                        }

                        //Rule: Order by Date: StartDate and EndDate
                        dto.Where(d => d.EndDate == null)
                            .ToList()
                            .ForEach(s => s.EndDate = DateTime.MaxValue); //Update endDate = null to max Date

                        var item = dto.Where(s =>
                                DateTime.Now >= s.StartDate && DateTime.Now <= s.EndDate
                            )
                            .OrderByDescending(sd => sd.StartDate)
                            .FirstOrDefault();

                        //Final item:
                        dto.RemoveAll(s => s.Index != item.Index);

                        #endregion

                        cmsApiResponseWrapper.Data = dto;

                        #region Currency Exchange

                        // Converting currency if needed
                        if (
                            quoteCurrencyType.Equals(
                                CurrencyTypeEnum.CAD.ToString(),
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && cmsApiResponseWrapper.Data.Any(x =>
                                x.Currency.Equals(
                                    CurrencyTypeEnum.USD.ToString(),
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                        )
                        {
                            decimal cadToUsdRate = await _currencyRepository.GetCADToUSDRate();
                            if (cadToUsdRate > 0)
                            {
                                // USD to CAD - multiplication
                                foreach (
                                    var _item in cmsApiResponseWrapper.Data.Where(x =>
                                        !string.IsNullOrEmpty(x.Currency)
                                        && x.Currency.Equals(
                                            CurrencyTypeEnum.USD.ToString(),
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                )
                                {
                                    if (_item?.Cost > 0)
                                    {
                                        _item.Cost = item.Cost * cadToUsdRate;
                                        _item.Currency = CurrencyTypeEnum.CAD.ToString();
                                    }
                                }
                            }
                        }
                        else if (
                            quoteCurrencyType.Equals(
                                CurrencyTypeEnum.USD.ToString(),
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && cmsApiResponseWrapper.Data.Any(x =>
                                x.Currency.Equals(
                                    CurrencyTypeEnum.CAD.ToString(),
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                        )
                        {
                            decimal cadToUsdRate = await _currencyRepository.GetCADToUSDRate();
                            if (cadToUsdRate > 0)
                            {
                                // CAD to USD - division
                                foreach (
                                    var _item in cmsApiResponseWrapper.Data.Where(x =>
                                        !string.IsNullOrEmpty(x.Currency)
                                        && x.Currency.Equals(
                                            CurrencyTypeEnum.CAD.ToString(),
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                )
                                {
                                    if (_item?.Cost > 0)
                                    {
                                        _item.Cost = item.Cost / cadToUsdRate;
                                        _item.Currency = CurrencyTypeEnum.USD.ToString();
                                    }
                                }
                            }
                        }

                        #endregion

                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapper
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            return false;
                        }
                    }

                    //No returned from CMS Api or save failed
                    {
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId,
                            QuoteDetailStatus.ErrorCMS.ToString()
                        );
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct]("
                            + serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (db9b9d3b-d195-4808-8ac9-d7ecec0d8f63) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1bd866dc-d9a1-4188-ab47-7375deb749fd) Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    serviceAvailabilityPOTSResponseEvent.QuoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            finally
            {
                APM.endSpan(span);
            }

            return false;
        }

        /// <summary>
        /// Queries the CMS API for all VOIP products and updates the SQL database with the response.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID to query for VOIP products.</param>
        /// <param name="updateSql">Optional parameter to update the SQL database with the response. Default value is true.</param>
        /// <returns>A boolean value indicating whether the operation was successful or not.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Retrieves CMS product details for the given quote request location product ID.
        /// 2. Filters the product details based on various conditions and creates CMS API requests.
        /// 3. Sends the CMS API requests and processes the responses.
        /// 4. Updates the quote detail status based on the success or failure of the operation.
        /// </remarks>
        public async Task<bool> QueryCmsApiForAllVOIPs(
            int quoteRequestLocationProductId,
            bool updateSql = true
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApi VOIP ProductLocationID - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("VOIP-CMS", "CMS");
            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            var cmsApiRequests = new List<CmsApiRequest>();

            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    quoteRequestLocationProductId
                );
                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                    {
                        CmsApiRequest cmsRequest = null;

                        #region Apply Request Filter

                        //1.HPBX
                        if (
                            cmsProductDetailsDto.AccessType == "HOSTED PBX"
                            && cmsProductDetailsDto.ProductType.ToUpper() == "SERVICE"
                        ) //: Includes Base seat, business seat, executive seat, seat seat
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "HOSTED PBX";
                            cmsRequest.BundleProductCodeDescription =
                                cmsProductDetailsDto.ProductCodeDesc;
                            cmsRequest.ProductAccessType = null;
                        }
                        else if (
                            cmsProductDetailsDto.ProductType.ToUpper() == "SERVICE"
                            && (
                                cmsProductDetailsDto.ProductCodeDesc
                                    == "Merged Voice - Executive Seat w/25 Particpants"
                                || cmsProductDetailsDto.ProductCodeDesc
                                    == "Merged Voice - Executive Seat w/100 Particpants"
                            )
                        ) //: Includes 25/100 executive seat
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "HOSTED PBX";
                            cmsRequest.BundleProductCodeDescription =
                                cmsProductDetailsDto.ProductCodeDesc;
                            cmsRequest.ProductAccessType = null;
                        }
                        else if (
                            cmsProductDetailsDto.ProductCodeDesc == "Multi-Line Hunt Group Pilot"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "HOSTED PBX";
                            cmsRequest.BundleProductCodeDescription = "Multi-Line Hunt Group Pilot";
                            cmsRequest.ProductAccessType = null;
                        }
                        else if (cmsProductDetailsDto.ProductDesc == "AUTO ATTENDANT") //Easy Auto Attendant , Premium Auto Attendant
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "AUTO ATTENDANT";
                            cmsRequest.BundleProductCodeDescription =
                                cmsProductDetailsDto.ProductCodeDesc;
                            cmsRequest.ProductAccessType = null;
                        }
                        else if (
                            cmsProductDetailsDto.ProductCodeDesc.ToUpper() == "STANDALONE VOICEMAIL"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "VOICEMAIL";
                            cmsRequest.BundleProductCodeDescription = "Voicemail";
                            cmsRequest.ProductAccessType = null;
                        }
                        //2. Business SIP
                        else if (
                            cmsProductDetailsDto.ProductType.ToUpper() == "SERVICE"
                            && cmsProductDetailsDto.ProductCodeDesc == "Business SIP Trunking"
                            && cmsProductDetailsDto.ProductDetail1 == "CALL PATH"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "BUSINESS SIP TRUNK";
                            cmsRequest.BundleProductCodeDescription = "Business SIP Trunking";
                            cmsRequest.ProductAccessType = null;
                        }
                        else if (
                            cmsProductDetailsDto.ProductType == "ENHANCED FEATURE"
                            && cmsProductDetailsDto.ProductDetail1 == "E911"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "BUSINESS SIP TRUNK";
                            cmsRequest.BundleProductCodeDescription = "Business SIP Trunking";
                            cmsRequest.ProductAccessType = "Additional Services";
                            cmsRequest.ProductElementType = "E911";
                        }
                        else if (
                            cmsProductDetailsDto.ProductType.ToUpper() == "SERVICE"
                            && cmsProductDetailsDto.ProductDesc == "BUSINESS SIP TRUNK"
                            && cmsProductDetailsDto.ProductCodeDesc == "Direct Inward Dialing"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "BUSINESS SIP TRUNK";
                            cmsRequest.BundleProductCodeDescription = "Business SIP Trunking";
                            cmsRequest.ProductAccessType = "Additional Services";
                            cmsRequest.ProductElementType = "DID";
                        }
                        else if (
                            cmsProductDetailsDto.ProductType.ToUpper() == "SERVICE"
                            && cmsProductDetailsDto.ProductDesc == "BUSINESS SIP TRUNK"
                            && cmsProductDetailsDto.ProductCodeDesc.ToUpper()
                                == "SIP TRUNK Direct ROUTING".ToUpper()
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "BUSINESS SIP TRUNK";
                            cmsRequest.BundleProductCodeDescription = "SIP Trunk Direct Routing";
                            cmsRequest.ProductAccessType = null; // "Additional Services";
                            cmsRequest.ProductElementType = null; // "Microsoft Teams License";
                        }
                        //3. Epots
                        else if (
                            cmsProductDetailsDto.ProductType.ToUpper() == "SERVICE"
                            && cmsProductDetailsDto.ProductDesc == "EMULATED POTS"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "EMULATED POTS";
                            cmsRequest.BundleProductCodeDescription =
                                "Merged Voice - Emulated POTS";
                            cmsRequest.ProductAccessType = null; // "Metaswitch License";
                        }
                        //4. OC MS Teams
                        else if (
                            cmsProductDetailsDto.ProductType.ToUpper() == "SERVICE"
                            && cmsProductDetailsDto.ProductDesc == "OC MS TEAMS"
                            && cmsProductDetailsDto.ProductDetail1 == "STEERING NUMBER"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "OC MS TEAMS";
                            cmsRequest.BundleProductCodeDescription =
                                "Operator Connect for Microsoft Teams";
                            cmsRequest.ProductElementType = "STEERING NUMBER";
                        }
                        else if (
                            cmsProductDetailsDto.ProductType.ToUpper() == "FEATURE"
                            && cmsProductDetailsDto.ProductDesc == "OC MS TEAMS"
                            && cmsProductDetailsDto.ProductDetail1 == "USAGE"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "OC MS TEAMS";
                            cmsRequest.BundleProductCodeDescription =
                                "Operator Connect for Microsoft Teams";
                            cmsRequest.ProductAccessType = "USAGE";
                        }

                        // For Equipments
                        if (cmsProductDetailsDto.ProductType.ToUpper() == "EQUIPMENT")
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.ProductPartNumber = cmsProductDetailsDto.ProductCode; //equipment code
                            cmsRequest.ProductLayer = "Equipment";
                            cmsRequest.ProductType = cmsProductDetailsDto.ProductDesc; // else e.g Wireless Router
                            cmsRequest.IpType = null;
                            //No need Vendor cmsRequest.VendorName = cmsProductDetailsDto?.VendorName;
                        }

                        #endregion

                        if (cmsRequest != null)
                        {
                            cmsApiRequests.Add(cmsRequest);
                        }
                    }
                    //RequestID
                    List<int> _PIMResponseIds = cmsApiRequests
                        .Select(i => int.Parse(i.CallerQueryId.Split('-')[0]))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _PIMResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );

                    //First Call - VOIP
                    CmsApiResponseWrapper cmsApiResponseWrapper1 = await _cmsApiClient.Query(
                        (
                            cmsApiRequests
                                .Where(r => r.ProductLayer?.ToUpper() != "EQUIPMENT")
                                .ToList()
                        ),
                        "VOIP"
                    );
                    //Second Call - Equipmenet only
                    CmsApiResponseWrapper cmsApiResponseWrapper2 = await _cmsApiClient.Query(
                        (
                            cmsApiRequests
                                .Where(r => r.ProductLayer?.ToUpper() == "EQUIPMENT")
                                .ToList()
                        ),
                        "Equipment"
                    );

                    if (
                        RequestDbId != -1
                        || cmsApiResponseWrapper1 != null
                        || cmsApiResponseWrapper2 != null
                    )
                    {
                        #region Response Filter
                        #region Response Filter  - other than Equipment
                        //Note: No Duplicate CallerQueryId should be removed. It will all be used to Summing in the final Output Procedure.
                        #endregion

                        #region Response Filter - Equipment
                        //Rule: Remove Product Name logic - filter out teleworker
                        if (cmsApiResponseWrapper2 != null && cmsApiResponseWrapper2.Data.Count > 0)
                        {
                            List<CmsApiResponse> dto2 = cmsApiResponseWrapper2.Data.ToList();
                            dto2.RemoveAll(s => s.ProductName == "TELEWORKER");

                            //Remove duplicate by callerId and order by cost, Additional Perform cost Amortization for equipments
                            {
                                var listCallerQueryID = dto2.GroupBy(s => s.CallerQueryId).ToList();
                                foreach (var itemgroup in listCallerQueryID)
                                {
                                    var item = itemgroup.OrderBy(s => s.Cost).FirstOrDefault();
                                    dto2.RemoveAll(i =>
                                        i.CallerQueryId == item.CallerQueryId
                                        && i.Index != item.Index
                                    );

                                    var _cmsProductDetailsDto = cmsProductDetailsDtos
                                        .Where(p =>
                                            p.PIMResponseId.ToString()
                                            == item.CallerQueryId.ToString()
                                        )
                                        .FirstOrDefault();
                                    var _product_billingType =
                                        _cmsProductDetailsDto.ProductGroup?.ToUpper();
                                    var _product_term =
                                        _cmsProductDetailsDto.ContractTerm?.ToUpper();

                                    item.Cost = CalcuateEquipmentAmorizedCost(
                                        item.Cost,
                                        _product_billingType,
                                        _product_term
                                    );
                                }
                            }

                            //Update Equipment result
                            cmsApiResponseWrapper2.Data = dto2;

                            #region Combine both cmsApiResponseWrappers into 1, where cmsApiResponseWrapper1.data couple by multiple for one single PimResponseID that we sum up in quote final response in db proc.
                            cmsApiResponseWrapper1.Data.AddRange(cmsApiResponseWrapper2?.Data);
                            #endregion
                        }
                        #endregion


                        #endregion
                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapper1
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            throw new Exception("CMS Save Failed RequestID- " + RequestDbId);
                        }
                    }
                    //No returned from CMS Api or save failed
                    {
                        throw new Exception("CMS Response Error RequestID- " + RequestDbId);
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct] for Voip ("
                            + quoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (0080027d-8685-4468-96c2-043f3f1730b8) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (5dee6750-03ef-47e4-aa06-7d60150b4dc2) Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            finally
            {
                APM.endSpan(span);
            }

            return true;
        }

        /// <summary>
        /// Queries CMS API for VOC bundle and individual cost, updates the request and response in Sql database
        /// </summary>
        /// <param name="quoteRequestLocationProductId"></param>
        /// <param name="updateSql"></param>
        /// <returns></returns>
        public async Task<bool> QueryCmsApiForVOC(
            int quoteRequestLocationProductId,
            bool updateSql = true
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApi VOC ProductLocationID - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("VOC-CMS", "CMS");
            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            var cmsApiRequests = new List<CmsApiRequest>();

            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    quoteRequestLocationProductId
                );
                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                    {
                        CmsApiRequest cmsRequest = null;

                        #region Apply Request Filter

                        //MainLine cms request
                        if (
                            cmsProductDetailsDto.ProductFamily == "VoIP"
                            && cmsProductDetailsDto.ProductType.ToUpper() == "SERVICE"
                            && cmsProductDetailsDto.ProductCodeDesc.ToUpper() == "MAIN LINE"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            //For Bundle Product : here Comcast
                            if (cmsProductDetailsDto.VendorName.ToUpper() == "COMCAST")
                            {
                                cmsRequest.ProductLayer = "Voice";
                                cmsRequest.ProductType = "VOIP";
                                cmsRequest.ProductAccessType = "CABLE";
                                cmsRequest.ProductElementType = "MAIN LINE";

                                cmsRequest.BundleProductType = "VOIP";
                                cmsRequest.BundleProductDescription = "VOICE OVER CABLE"; //is ProductDesc
                                cmsRequest.BundleProductCodeDescription = "MAIN LINE"; //is ProductCodeDesc
                                cmsRequest.ProductAccessType = "CABLE"; //is AccessType

                                cmsRequest.VendorName = cmsProductDetailsDto.VendorName;
                                cmsRequest.Term = cmsProductDetailsDto.ContractTerm;
                            }
                            else // : For Individual Cost Vendor: cox and spectrum
                            {
                                cmsRequest.ProductLayer = "Voice";
                                cmsRequest.ProductType = "VOIP";
                                cmsRequest.ProductAccessType = "CABLE";
                                cmsRequest.ProductElementType = "MAIN LINE";
                                cmsRequest.VendorName =
                                    cmsProductDetailsDto.VendorName.Contains(
                                        "Spectrum",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                        ? "SPECTRUM"
                                    : cmsProductDetailsDto.VendorName.Contains(
                                        "Cox",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                        ? "COX"
                                    : cmsProductDetailsDto.VendorName;
                                //Tier Filter with tier= 3
                            }

                            cmsApiRequests.Add(cmsRequest);
                        }
                        //VoiceMail
                        else if (
                            cmsProductDetailsDto.ProductFamily == "VoIP"
                            && cmsProductDetailsDto.ProductCodeDesc.ToUpper()
                                == "STANDALONE VOICEMAIL"
                        )
                        {
                            cmsRequest = new();
                            cmsRequest.CallerQueryId =
                                cmsProductDetailsDto.PIMResponseId.ToString();

                            cmsRequest.BundleProductType = "VOIP";
                            cmsRequest.BundleProductDescription = "VOICEMAIL";
                            cmsRequest.BundleProductCodeDescription = "Voicemail";
                            cmsRequest.ProductAccessType = "Additional Services";
                            cmsRequest.ProductElementType = "DID";

                            cmsApiRequests.Add(cmsRequest);
                        }

                        #endregion
                    }
                    //RequestID
                    List<int> _PIMResponseIds = cmsApiRequests
                        .Select(i => Convert.ToInt32(i.CallerQueryId))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _PIMResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );

                    //Call - CMS VOC API
                    cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests, "VOIP");

                    if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                    {
                        List<CmsApiResponse> dto = cmsApiResponseWrapper.Data.ToList();
                        #region Response - Filter

                        //ProductName ='Voice Over Cable - Business Voice Mobility Line' from Comcast MainLine
                        dto.RemoveAll(r =>
                            r.BundleProductCodeDescription?.ToUpper() == "MAIN LINE"
                            && r.VendorName.ToUpper() == "COMCAST"
                            && r.ProductName?.ToUpper()
                                != "VOICE OVER CABLE - BUSINESS VOICE MOBILITY LINE"
                        );

                        //ProductName ='Voice Over Cable' and Tier 3  from Cox and Spectrum [Individual] MainLine
                        dto.RemoveAll(r =>
                            r.ProductElementType.ToUpper() == "MAIN LINE"
                            && (r.VendorName.ToUpper() != "COMCAST")
                            && r.ProductName?.ToUpper() == "VOICE OVER CABLE"
                            && r.Tier?.ToString() != "3"
                        );

                        //Duplicate remove : For all cases
                        {
                            var listCallerQueryID = dto.GroupBy(s => s.CallerQueryId).ToList();
                            foreach (var itemgroup in listCallerQueryID)
                            {
                                var item = itemgroup.FirstOrDefault();
                                dto.RemoveAll(i =>
                                    i.CallerQueryId == item.CallerQueryId && i.Index != item.Index
                                );
                            }
                        }
                        #endregion

                        if (dto.Count == 0)
                        {
                            _logger.LogInformation(
                                $"CMSService:QueryCmsApiForVoc ProductLocationID - {quoteRequestLocationProductId} NoCMSCostFound "
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.NoCMSCostFound.ToString()
                            );
                            return false;
                        }

                        cmsApiResponseWrapper.Data = dto;
                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapper
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            throw new Exception("CMS Save Failed RequestID- " + RequestDbId);
                        }
                    }
                    //No returned from CMS Api or save failed
                    {
                        throw new Exception("CMS Response Error RequestID- " + RequestDbId);
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct] for Voip ("
                            + quoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (B3C3CE2B-F7DB-4A31-8A21-A0D3366B6237) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (214EAD34-6943-4067-B53D-E9BC0826AD3F) Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            finally
            {
                APM.endSpan(span);
            }

            return true;
        }

        public async Task<bool> QueryCmsApiForEpikWireline(
            int quoteRequestLocationProductId,
            bool updateSql = true
        )
        {
            _logger.LogInformation(
                "CMSService:QueryCmsApi Epik Wireline Access ProductLocationID - {0}",
                quoteRequestLocationProductId
            );
            ISpan span = APM.getSpan("Epik-CMS", "CMS");
            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>();
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            var cmsApiRequests = new List<CmsApiRequest>();

            try
            {
                cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(
                    quoteRequestLocationProductId
                );
                if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                {
                    foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                    {
                        CmsApiRequest cmsRequest = new CmsApiRequest();

                        #region Apply Request Filter

                        if (
                            cmsProductDetailsDto.ProductFamily.Equals(
                                "Broadband",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        {
                            if (
                                cmsProductDetailsDto.ProductDetail2.Equals(
                                    "MONTHLY SERVICE",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            {
                                // Main Service
                                cmsRequest.CallerQueryId =
                                    cmsProductDetailsDto.PIMResponseId.ToString();
                                cmsRequest.ProductAccessType = "Coax";
                                cmsRequest.ProductElementType = "Main Service";
                                cmsRequest.ProductLayer = "Access";
                                cmsRequest.ProductType = "Broadband";
                                cmsRequest.VendorName = cmsProductDetailsDto.VendorName;
                                cmsRequest.Term = cmsProductDetailsDto.ContractTerm;
                                cmsApiRequests.Add(cmsRequest);
                            }
                            else if (
                                cmsProductDetailsDto.ProductDetail2.Equals(
                                    "INSTALLATION",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            {
                                // Install
                                cmsRequest.CallerQueryId =
                                    cmsProductDetailsDto.PIMResponseId.ToString();
                                cmsRequest.ProductAccessType = "Coax";
                                cmsRequest.ProductElementType = "Install";
                                cmsRequest.ProductLayer = "Access";
                                cmsRequest.ProductType = "Broadband";
                                cmsRequest.VendorName = cmsProductDetailsDto.VendorName;
                                cmsApiRequests.Add(cmsRequest);
                            }
                        }

                        #endregion
                    }
                    //RequestID
                    List<int> _PIMResponseIds = cmsApiRequests
                        .Select(i => Convert.ToInt32(i.CallerQueryId))
                        .ToList();
                    int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(
                        _PIMResponseIds,
                        Convert.ToInt32(InternalSourceType.CMS)
                    );

                    //Call - CMS Broadband API
                    cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests, "Broadband");

                    if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                    {
                        List<CmsApiResponse> dto = cmsApiResponseWrapper.Data.ToList();
                        List<CmsApiResponse> mrcToRemove = new List<CmsApiResponse>();
                        List<CmsApiResponse> installToRemove = new List<CmsApiResponse>();
                        #region Response - Filter

                        foreach (var cmsRequest in cmsApiRequests)
                        {
                            if (
                                cmsRequest.ProductElementType.Equals(
                                    "Main Service",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            {
                                if (
                                    cmsRequest.VendorName.Contains(
                                        "Comcast",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                {
                                    var comcastMrc = dto.Where(x =>
                                            x.CallerQueryId == cmsRequest.CallerQueryId
                                            && !string.IsNullOrEmpty(x.ContractName)
                                            && x.ContractName.Equals(
                                                "Comcast EPIK Wireline Quote Book Rate",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && x.ContractType.Equals(
                                                "Quote Book",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && !x.HasErrors
                                        )
                                        .FirstOrDefault();

                                    if (comcastMrc != null)
                                    {
                                        mrcToRemove.AddRange(
                                            dto.Where(z =>
                                                    z.CallerQueryId == cmsRequest.CallerQueryId
                                                    && z.Index != comcastMrc.Index
                                                )
                                                .ToList()
                                        );
                                    }
                                }
                                else if (
                                    cmsRequest.VendorName.Contains(
                                        "Spectrum",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                {
                                    var spectrumMrc = dto.Where(x =>
                                            x.CallerQueryId == cmsRequest.CallerQueryId
                                            && !string.IsNullOrEmpty(x.ContractName)
                                            && x.ContractName.Equals(
                                                "Epik Wireline Cost",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && x.ContractType.Equals(
                                                "Quote Book",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && !x.HasErrors
                                        )
                                        .FirstOrDefault();

                                    if (spectrumMrc != null)
                                    {
                                        mrcToRemove.AddRange(
                                            dto.Where(z =>
                                                    z.CallerQueryId == cmsRequest.CallerQueryId
                                                    && z.Index != spectrumMrc.Index
                                                )
                                                .ToList()
                                        );
                                    }
                                }
                                else if (
                                    cmsRequest.VendorName.Contains(
                                        "Cox",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                {
                                    var coxMrc = dto.Where(x =>
                                            x.CallerQueryId == cmsRequest.CallerQueryId
                                            && !string.IsNullOrEmpty(x.ContractName)
                                            && x.ContractName.Equals(
                                                "Cox Low Cost BB for EPIK Wireline",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && x.ContractType.Equals(
                                                "Standard",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && !x.HasErrors
                                        )
                                        .FirstOrDefault();

                                    if (coxMrc != null)
                                    {
                                        mrcToRemove.AddRange(
                                            dto.Where(z =>
                                                    z.CallerQueryId == cmsRequest.CallerQueryId
                                                    && z.Index != coxMrc.Index
                                                )
                                                .ToList()
                                        );
                                    }
                                }
                            }
                            else if (
                                cmsRequest.ProductElementType.Equals(
                                    "Install",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            {
                                if (
                                    cmsRequest.VendorName.Contains(
                                        "Comcast",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    || cmsRequest.VendorName.Contains(
                                        "Cox",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                {
                                    var installItem = dto.Where(x =>
                                            x.CallerQueryId == cmsRequest.CallerQueryId
                                            && !string.IsNullOrEmpty(x.ContractName)
                                            && x.ContractName.Contains(
                                                $"{cmsRequest.VendorName} Low Cost BB for EPIK Wireline",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && x.ContractType.Equals(
                                                "Standard",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && !x.HasErrors
                                        )
                                        .FirstOrDefault();

                                    if (installItem != null)
                                    {
                                        installToRemove.AddRange(
                                            dto.Where(z =>
                                                    z.CallerQueryId == cmsRequest.CallerQueryId
                                                    && z.Index != installItem.Index
                                                )
                                                .ToList()
                                        );
                                    }
                                }
                                else if (
                                    cmsRequest.VendorName.Contains(
                                        "Spectrum",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                {
                                    var spectrumInstall = dto.Where(x =>
                                            x.CallerQueryId == cmsRequest.CallerQueryId
                                            && !string.IsNullOrEmpty(x.ContractName)
                                            && x.ContractName.Equals(
                                                "VAR Low Cost Loops - EPIK Wireline",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && x.ContractType.Equals(
                                                "Standard",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                            && !x.HasErrors
                                        )
                                        .FirstOrDefault();

                                    if (spectrumInstall != null)
                                    {
                                        installToRemove.AddRange(
                                            dto.Where(z =>
                                                    z.CallerQueryId == cmsRequest.CallerQueryId
                                                    && z.Index != spectrumInstall.Index
                                                )
                                                .ToList()
                                        );
                                    }
                                }
                            }
                        }

                        if (mrcToRemove.Count > 0)
                        {
                            foreach (var cmsMrc in mrcToRemove)
                            {
                                dto.Remove(cmsMrc);
                            }
                        }

                        if (installToRemove.Count > 0)
                        {
                            foreach (var cmsInstall in installToRemove)
                            {
                                dto.Remove(cmsInstall);
                            }
                        }

                        #endregion

                        if (dto.Count == 0)
                        {
                            _logger.LogInformation(
                                $"CMSService:QueryCmsApiForEpikWireline ProductLocationID - {quoteRequestLocationProductId} NoCMSCostFound "
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.NoCMSCostFound.ToString()
                            );
                            return false;
                        }

                        cmsApiResponseWrapper.Data = dto;
                        if (
                            await _broadbandRepository.SaveCmsApiResponse(
                                RequestDbId,
                                cmsApiResponseWrapper
                            )
                        )
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedCMS.ToString()
                            );
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                quoteRequestLocationProductId,
                                QuoteDetailStatus.CompletedPIM.ToString()
                            );
                            return true;
                        }
                        else //saved failed
                        {
                            throw new Exception("CMS Save Failed RequestID- " + RequestDbId);
                        }
                    }
                    //No returned from CMS Api or save failed
                    {
                        throw new Exception("CMS Response Error RequestID- " + RequestDbId);
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct] for Epik Wireline Access ("
                            + quoteRequestLocationProductId
                            + "), skipping..."
                    );
                    //update status- Final
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.NoPIMProductFound.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (ab47dd55-80d2-455b-940a-890db337047f) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (95f1d268-2eb2-4fc4-b2e7-3e819c541394) Exception: {ex.Message}"
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.ErrorCMS.ToString()
                );
                return false;
            }
            finally
            {
                APM.endSpan(span);
            }

            return true;
        }
    }
}
