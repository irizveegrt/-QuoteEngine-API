using Domain.Model;
using DomainQE.Models;
using Elastic.Apm.Api;
using Microsoft.Extensions.Logging;
using MoreLinq;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Repositories;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static DomainQE.Models.Shared;

namespace ServiceAvailabilityAPI.Services.PIM
{
    public class Mobility
    {
        /// <summary>
        /// The logger used to log information, warnings, and errors.
        /// </summary>
        private readonly ILogger<Mobility> _logger;

        /// <summary>
        /// The repository used to manage and access quote data.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// The repository used to manage and access broadband data.
        /// </summary>
        private readonly BroadbandRepository _broadbandRepository;

        private readonly PimService _pimService;

        public Mobility(
            BroadbandRepository broadbandRepository,
            ILogger<Mobility> logger,
            PimService pimService,
            QuoteRepository quoteRepository
        )
        {
            _broadbandRepository = broadbandRepository;
            _logger = logger;
            _pimService = pimService;
            _quoteRepository = quoteRepository;
        }

        protected List<PimSearch> BuildAccessoriesSearch(
            ref int countPimCall,
            List<MobilityAccessory> mobilityAccessories,
            int QuoteRequestLocationProductId,
            string term
        )
        {
            List<PimSearch> result = new List<PimSearch>();

            foreach (var accessory in mobilityAccessories)
            {
                if (!string.IsNullOrEmpty(accessory.quoteOptionId) && !string.IsNullOrEmpty(accessory.productCode) && !string.IsNullOrEmpty(accessory.productGroup))
                {
                    result.Add(
                        new PimSearch()
                        {
                            CallerQueryId = $"{QuoteRequestLocationProductId}-{(++countPimCall)}",
                            ProductFamily = "Wireless Mobility",
                            ProductDetail1 = "Accessory",
                            ProductGroup = accessory.productGroup,
                            ProductCode = accessory.productCode,
                            ContractTerm = StringHelper.CompareString(accessory.productGroup, "Financed", StringHelper.ComparisonType.Equals) ? term: null
                        }    
                    );
                }
            }

            return result;
        }

        protected void FilterAccessoriesResponse
        (
            ref List<PimProduct> pimResponse,
            List<MobilityAccessory> mobilityAccessories
        )
        {
            if (pimResponse != null)
            {
                foreach (var accessory in mobilityAccessories)
                {
                    var pimItem = pimResponse.Where(x => StringHelper.CompareString(x.productCode, accessory.productCode, StringHelper.ComparisonType.Equals)).FirstOrDefault();

                    if (pimItem != null)
                    {
                        pimItem.externalQuoteLocationProductID = accessory.quoteOptionId;
                    }
                }
            }
        }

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
        /// <param name="type">The access type (such as Voice or Data) which impacts the translation logic.</param>
        /// <param name="IsOptionalService">A flag indicating if the service is an optional feature.</param>
        /// <returns>A vendor-specific identifier based on the provided SIM carrier name and access type.</returns>
        /// <remarks>
        /// Vendor identifiers are specific to certain SIM carrier names and may be different if the service is an optional feature.
        /// The method uses a series of conditional checks to determine the correct vendor identifier to return.
        /// </remarks>
        protected string MobilityTranslateVendor(
            string _simCarrierName,
            string type,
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
                    : _simCarrierName;

                return _vendor;
            }
            //No longer needed?
            if (StringHelper.CompareString(type, "Voice", StringHelper.ComparisonType.Equals)) //product.AccessType = Voice: Cellular - Smartphone and BasicPhone
            {
                _vendor =
                    _simCarrierName == "ATT" ? "APEX"
                    : _simCarrierName == "VERIZON WIRELESS" ? "READY WIRELESS"
                    : _simCarrierName == "TMOBILE" ? "TMOBILE@WORK"
                    : _simCarrierName;
            }
            else if (StringHelper.CompareString(type, "Data", StringHelper.ComparisonType.Contains)) // : product.AccessType = Data i.e M2M/IOT
            {
                _vendor = _simCarrierName;
            }
            else if (StringHelper.CompareString(type, "Wireless Broadband", StringHelper.ComparisonType.Equals))
            {
                _vendor =
                    _simCarrierName == "ATT" ? "P19WBB"
                    : _simCarrierName == "VERIZON WIRELESS" ? "VPP"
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
            bool IsDeviceAvailable = !string.IsNullOrEmpty(product.MobilityDevice) && !string.IsNullOrEmpty(product.MobilityDeviceGroupDesc) && !string.IsNullOrEmpty(product.MobilityDeviceProductDesc);

            try
            {
                string _ProductAccessType = string.Empty;

                if (StringHelper.CompareString(product.AccessType, "Wireless Network Devices", StringHelper.ComparisonType.Equals))
                {
                    _ProductAccessType = "M2M/Iot";
                }
                else
                {
                    _ProductAccessType = "Cellular";
                }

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

                var listOfAccessories = MobilityAccessoryParser.Deserialize(product.MobilityAccessories);
                #region Add PimSearch
                //A.Sim Card : Gets ALL Sim Card and filter by SmartPhone.packageDetail = ProductCode
                // Always added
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

                if (IsDeviceAvailable)
                {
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
                            ProductType = "Equipment",
                            ProductGroup = product.MobilityDeviceGroupDesc,
                            ProductDesc = product.MobilityDeviceProductDesc,
                            ProductDetail1 = "Device",
                            ProductCode = product.MobilityDevice,
                            ContractTerm = StringHelper.CompareString(product.MobilityDeviceGroupDesc, "Financed", StringHelper.ComparisonType.Equals) ? _term : null,
                            Country = "US",
                        }
                    );

                    if (
                            StringHelper.CompareString(product.AccessType, "Cellular", StringHelper.ComparisonType.Equals)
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
                                AccessType = product.AccessType,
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
                void AddMobilityPlan(string mobilityPlanDetail1, string compatibleServiceProviderName, string dataPlan, string productCodeDesc, string productAlias)
                {
                    string dataPlanTerm = _term;

                    if (
                        StringHelper.CompareString(dataPlan, "STANDBY", StringHelper.ComparisonType.Contains)
                        && !StringHelper.CompareString(compatibleServiceProviderName, "Granite Multi Carrier", StringHelper.ComparisonType.Contains)
                    )
                    {
                        dataPlanTerm = "MTM";
                    }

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
                        ProductDetail1 = mobilityPlanDetail1,
                        ProductDetail2 = "Monthly Service",
                        DataPlan = dataPlan,
                        ProductCodeDesc = productCodeDesc,
                        ProductAlias = productAlias,
                        ContractTerm = dataPlanTerm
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

                async Task<bool> AddWirelessBBPlan(string dataPlan, string mobilityPlan, string compatibleServiceProviderName, string productCodeDesc, string productAlias, bool prequalCheck = false)
                {
                    List<Connected2FiberResponseDto> wirelessBBPrequalDetails = prequalCheck
                        ? await _broadbandRepository.GetPIMDetails(
                            product.QuoteRequestLocationProductId
                        )
                        : null;

                    string dataPlanTerm = _term;

                    if (
                        StringHelper.CompareString(dataPlan, "STANDBY", StringHelper.ComparisonType.Contains)
                        && !StringHelper.CompareString(compatibleServiceProviderName, "Granite Multi Carrier", StringHelper.ComparisonType.Contains)
                    )
                    {
                        dataPlanTerm = "MTM";
                    }

                    string pattern = @"(\d+)\s?M/(\d+)\s?M";

                    Match match = Regex.Match(mobilityPlan, pattern);

                    decimal downloadSpeedKbps = 0;
                    decimal uploadSpeedKbps = 0;

                    if (match.Success)
                    {
                        string downloadSpeed = match.Groups[1].Value;
                        string uploadSpeed = match.Groups[2].Value;

                        if (prequalCheck == true && wirelessBBPrequalDetails != null && wirelessBBPrequalDetails.Count > 0)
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
                                    _pimService.ConvertToKBPS(exactSpeedRecord.GraniteSpeed)
                                );
                                uploadSpeedKbps = Convert.ToDecimal(
                                    _pimService.ConvertToKBPS(exactSpeedRecord.GraniteSpeed)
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
                                        _pimService.ConvertToKBPS(closestWirelessBBSpeed.GraniteSpeed)
                                    );
                                    uploadSpeedKbps = Convert.ToDecimal(
                                        _pimService.ConvertToKBPS(closestWirelessBBSpeed.GraniteSpeed)
                                    );
                                }
                            }
                        }
                        else if (prequalCheck == false && !StringHelper.CompareString(compatibleServiceProviderName, "Granite Multi Carrier SIM", StringHelper.ComparisonType.Contains))
                        {
                            downloadSpeedKbps = Convert.ToDecimal(_pimService.ConvertToKBPS(downloadSpeed));
                            uploadSpeedKbps = Convert.ToDecimal(_pimService.ConvertToKBPS(uploadSpeed));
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
                            DataPlan = dataPlan,
                            DownloadSpeedInKbps = downloadSpeedKbps == 0 ? null : downloadSpeedKbps,
                            UploadSpeedInKbps = uploadSpeedKbps == 0 ? null : downloadSpeedKbps,
                            ContractTerm = dataPlanTerm,
                            ProductCodeDesc = productCodeDesc,
                            ProductAlias = productAlias
                        }
                    );

                    return true;
                }

                if (
                    StringHelper.CompareString(product.MobilityPrimaryProductDesc, "Wireless Broadband", StringHelper.ComparisonType.Equals)
                )
                {
                    bool prequalCheck = false;
                    if (!string.IsNullOrEmpty(product.MobilityPrimaryDataPlan) && !string.IsNullOrEmpty(product.MobilityPlan) && !string.IsNullOrEmpty(product.MobilityPrimaryCompatibleServiceProviderName))
                    {
                        /*if (StringHelper.CompareString(product.SimCarrierName, "Verizon", StringHelper.ComparisonType.Contains))
                        {
                            prequalCheck = true;
                        }*/

                        await AddWirelessBBPlan(product.MobilityPrimaryDataPlan, product.MobilityPlan, product.MobilityPrimaryCompatibleServiceProviderName, product.MobilityPrimaryDataPlanProductCodeDesc, product.MobilityPrimaryDataPlanAlias, prequalCheck);
                    }
                    if (!string.IsNullOrEmpty(product.MobilitySecondaryDataPlan) && !string.IsNullOrEmpty(product.MobilityPlan2) && !string.IsNullOrEmpty(product.MobilitySecondaryCompatibleServiceProviderName))
                    {
                        /*if (StringHelper.CompareString(product.SecondarySIMCarrierName, "Verizon", StringHelper.ComparisonType.Contains))
                        {
                            prequalCheck = true;
                        }*/

                        await AddWirelessBBPlan(product.MobilitySecondaryDataPlan, product.MobilityPlan2, product.MobilitySecondaryCompatibleServiceProviderName, product.MobilitySecondaryDataPlanProductCodeDesc, product.MobilitySecondaryDataPlanAlias, prequalCheck);
                    }
                }
                else if (
                    StringHelper.CompareString(product.MobilityPrimaryProductDesc, "Data", StringHelper.ComparisonType.Equals)
                )
                {
                    if (!string.IsNullOrEmpty(product?.MobilityPrimaryPlanType) && !string.IsNullOrEmpty(product?.MobilityPrimaryCompatibleServiceProviderName) && !string.IsNullOrEmpty(product?.MobilityPrimaryDataPlan))
                    {
                        AddMobilityPlan(product.MobilityPrimaryPlanType, product.MobilityPrimaryCompatibleServiceProviderName, product.MobilityPrimaryDataPlan, product.MobilityPrimaryDataPlanProductCodeDesc, product.MobilityPrimaryDataPlanAlias);
                    }

                    if (!string.IsNullOrEmpty(product?.MobilitySecondaryPlanType) && !string.IsNullOrEmpty(product?.MobilitySecondaryCompatibleServiceProviderName) && !string.IsNullOrEmpty(product?.MobilitySecondaryDataPlan))
                    {
                        AddMobilityPlan(product.MobilitySecondaryPlanType, product.MobilitySecondaryCompatibleServiceProviderName, product.MobilitySecondaryDataPlan, product.MobilitySecondaryDataPlanProductCodeDesc, product.MobilitySecondaryDataPlanAlias);
                    }
                }
                #endregion

                #region Optional Services
                List<string> OptionalServices = product
                    .OptionalServices?.Split(",", StringSplitOptions.TrimEntries)
                    .ToList();

                if (OptionalServices != null && OptionalServices.Count > 0)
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

                if (listOfAccessories != null && listOfAccessories.Count > 0)
                {
                    _pimSearchList.AddRange(
                        BuildAccessoriesSearch(
                            ref countPimCall,
                            listOfAccessories,
                            product.QuoteRequestLocationProductId,
                            _term
                        )
                    );
                }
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

                _pimResponse = await _pimService.ConnectPIMApi(_pimSearchList);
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
                        && PimService.IsValidMNSService(p.productCodeDesc)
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
                                    product.MobilityDeviceProductDesc,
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
                                        StringHelper.CompareString(p.productType, "Equipment", StringHelper.ComparisonType.Equals)
                                        && StringHelper.CompareString(p.productDetail1, "Device", StringHelper.ComparisonType.Equals)
                                        && StringHelper.CompareString(p.productDesc, product.MobilityDeviceProductDesc, StringHelper.ComparisonType.Equals)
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
                        else if (__MobilityDeviceList?.Count == 0)
                        {
                            //No Equipement Found with no errors, pick error record
                            var itemNoMatchEquipment = pimResponseData
                                .Where(p =>
                                    p.productDesc.ToUpper() == product.MobilityDeviceProductDesc.ToUpper()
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
                                    !string.IsNullOrEmpty(product.SimCarrierName)
                                )
                                {
                                    var _simCarrier1 = filteredSimCard
                                        .Where(sim1 =>
                                            sim1.compatibleServiceProviderName.Equals(
                                                product.SimCarrierName,
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        )
                                        .FirstOrDefault();
                                    if (!string.IsNullOrEmpty(_simCarrier1?.vendorName))
                                        _simCarrierSelected.Add(_simCarrier1);
                                }

                                if (
                                    !string.IsNullOrEmpty(product.SecondarySIMCarrierName)
                                )
                                {
                                    var _simCarrier2 = filteredSimCard
                                        .Where(sim2 =>
                                            sim2.compatibleServiceProviderName.Equals(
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
                                                !secondaryDataPlanIndicatorFlag ? product.MobilityPrimaryProductDesc : product.MobilitySecondaryProductDesc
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
                            !string.IsNullOrEmpty(product?.SimCarrierName)
                            && !string.IsNullOrEmpty(product?.MobilityPrimaryProductDesc)
                        )
                        {
                            string _carrierVendor = MobilityTranslateVendor(
                                product.SimCarrierName,
                                product.MobilityPrimaryProductDesc
                            );
                            _simCarrierVendorList.Add(_carrierVendor);
                        }

                        if (
                            !string.IsNullOrEmpty(product?.SecondarySIMCarrierName)
                            && !string.IsNullOrEmpty(product?.MobilitySecondaryProductDesc)
                        )
                        {
                            string _carrierVendor = MobilityTranslateVendor(
                                product.SecondarySIMCarrierName,
                                product.MobilitySecondaryProductDesc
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

                    #region Optional Services and Accessories : Updated externalQuoteLocationProductID
                    if (!string.IsNullOrEmpty(product.OptionalServices))
                    {
                        FilterMobilityOptionalPIMResponse(
                            OptionalServices,
                            ref pimResponseData,
                            product.SimCarrierName,
                            _ProductAccessType
                        );
                    }

                    if (listOfAccessories != null && listOfAccessories.Count > 0) 
                    {
                        FilterAccessoriesResponse(
                                ref pimResponseData,
                                listOfAccessories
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
                        _pimService.GetPIMDetailResponseParameter(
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
        public async Task<PimResponse> QueryPIMApiForMobility_SimOnly(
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

                _pimResponse = await _pimService.ConnectPIMApi(_pimSearchList);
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
                        _pimService.GetPIMDetailResponseParameter(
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
        public async Task<PimResponse> QueryPIMApiForMobility_GraniteUnmatched(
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

                _pimResponse = await _pimService.ConnectPIMApi(_pimSearchList);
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
                        _pimService.GetPIMDetailResponseParameter(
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
    }
}
