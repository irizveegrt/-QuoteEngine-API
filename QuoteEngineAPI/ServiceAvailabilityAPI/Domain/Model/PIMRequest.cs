using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    /// <summary>
    /// The PimRequest class is used to create a new instance of a PIM (Product Information Management) search request.
    /// </summary>
    public class PimRequest
    {
        /// <summary>
        /// An array of PimSearch objects, initialized with a single new PimSearch object.
        /// </summary>
        public PimSearch[] pimSearch = new PimSearch[] { new PimSearch() };
    }

    /// <summary>
    /// The PimSearch class represents a single PIM (Product Information Management) search request.
    /// It contains various properties that define the parameters of the search.
    /// </summary>
    public class PimSearch
    {
        /// <summary>
        /// The unique identifier for the caller's query.
        /// </summary>
        public string CallerQueryId { get; set; }

        /// <summary>
        /// The family of the product being searched for.
        /// </summary>
        public string ProductFamily { get; set; }

        /// <summary>
        /// The type of the product being searched for.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// The access type of the product being searched for.
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// The group of the product being searched for.
        /// </summary>
        public string ProductGroup { get; set; }

        /// <summary>
        /// The description of the product being searched for.
        /// </summary>
        public string ProductDesc { get; set; }

        /// <summary>
        /// The description of the product code.
        /// </summary>
        public string ProductCodeDesc { get; set; }

        /// <summary>
        /// Additional detail about the product.
        /// </summary>
        public string ProductDetail1 { get; set; }

        /// <summary>
        /// Additional detail about the product.
        /// </summary>
        public string ProductDetail2 { get; set; }

        /// <summary>
        /// Additional detail about the product.
        /// </summary>
        public string ProductDetail3 { get; set; }

        /// <summary>
        /// The name of the vendor for the product.
        /// </summary>
        public string VendorName { get; set; }

        /// <summary>
        /// The state code for the product.
        /// </summary>
        public string StateCode { get; set; }

        /// <summary>
        /// The code of the product.
        /// </summary>
        public string ProductCode { get; set; }

        /// <summary>
        /// The alias of the product.
        /// </summary>
        public string ProductAlias { get; set; }

        /// <summary>
        /// The country of the product.
        /// </summary>
        public string Country { get; set; }

        /// <summary>
        /// The quantity of IP addresses for the product.
        /// </summary>
        public decimal? IpQuantity { get; set; }

        /// <summary>
        /// The download speed of the product in Kbps.
        /// </summary>
        public decimal? DownloadSpeedInKbps { get; set; }

        /// <summary>
        /// The upload speed of the product in Kbps.
        /// </summary>
        public decimal? UploadSpeedInKbps { get; set; }

        /// <summary>
        /// The contract term for the product.
        /// </summary>
        public string ContractTerm { get; set; }

        /// <summary>
        /// The service level tier of the product.
        /// </summary>
        public string ServiceLevelTier { get; set; }

        /// <summary>
        /// The cost level tier of the product.
        /// </summary>
        public string CostLevelTier { get; set; }

        /// <summary>
        /// The volume tier of the product.
        /// </summary>
        public string VolumeTier { get; set; }

        /// <summary>
        /// The market of the product.
        /// </summary>
        public string Market { get; set; }

        /// <summary>
        /// The data plan of the product.
        /// </summary>
        public string DataPlan { get; set; }

        /// <summary>
        /// The rate group of the product.
        /// </summary>
        public string RateGroup { get; set; }

        /// <summary>
        /// The usage group of the product.
        /// </summary>
        public string UsageGroup { get; set; }

        /// <summary>
        /// The fixed property of the product.
        /// </summary>
        public string Fixed { get; set; }
    }

    /// <summary>
    /// The GraniteDefaultRateAndCost class represents the default rate and cost for a product in the Granite system.
    /// </summary>
    public class GraniteDefaultRateAndCost
    {
        /// <summary>
        /// The IP block of the product.
        /// </summary>
        public string IPBlock { get; set; }

        /// <summary>
        /// The rate of the product.
        /// </summary>
        public decimal? Rate { get; set; }

        /// <summary>
        /// The cost of the product.
        /// </summary>
        public decimal? Cost { get; set; }
    }
}
