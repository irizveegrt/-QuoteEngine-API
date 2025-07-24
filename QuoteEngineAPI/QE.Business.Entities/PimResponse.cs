using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    /// <summary>
    /// Represents the response from the Product Information Management (PIM) system.
    /// </summary>
    public class PimResponse
    {
        /// <summary>
        /// Gets or sets the error object. If there is no error, this property will be null.
        /// </summary>
        public object error { get; set; }

        /// <summary>
        /// Gets or sets the status of the response.
        /// </summary>
        public string status { get; set; }

        /// <summary>
        /// Gets or sets the timestamp of the response.
        /// </summary>
        public DateTime timestamp { get; set; }

        /// <summary>
        /// Gets or sets the array of PimProduct objects.
        /// </summary>
        public PimProduct[] data { get; set; }
    }

    /// <summary>
    /// Represents a product in the Product Information Management (PIM) system.
    /// </summary>
    public class PimProduct
    {
        /// <summary>
        /// Gets or sets the index of the product.
        /// </summary>
        public int? index { get; set; }

        /// <summary>
        /// Gets or sets the currency of the product.
        /// </summary>
        public string currency { get; set; }

        /// <summary>
        /// Gets or sets the frequency of the product.
        /// </summary>
        public string frequency { get; set; }

        /// <summary>
        /// Gets or sets the pricing ID of the product.
        /// </summary>
        public int? pricingId { get; set; }

        /// <summary>
        /// Gets or sets the price of the product.
        /// </summary>
        public float? price { get; set; }

        /// <summary>
        /// Gets or sets the wholesale price of the product.
        /// </summary>
        public float? price_wholesale { get; set; }

        /// <summary>
        /// Gets or sets the channel rate price of the product.
        /// </summary>
        public float? price_Channel_Rate { get; set; }

        /// <summary>
        /// Standard System Availability. IE: Quoting, Ordering
        /// </summary>
        public string std_system_availability { get; set; }

        /// <summary>
        /// Gets or sets the std_utilities_id of the product- not pots
        /// </summary>
        public int? std_utilities_id { get; set; }

        /// <summary>
        /// Wholesale System Availability. IE: QUoting, Ordering
        /// </summary>
        public string whsl_system_availability { get; set; }

        /// <summary>
        /// Gets or sets the whsl_utilities_id of the product- not pots
        /// </summary>
        public int? whsl_utilities_id { get; set; }

        /// <summary>
        /// Gets or sets the array of error objects. If there are no errors, this property will be null.
        /// </summary>
        public object[] errors { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the product has errors.
        /// </summary>
        public bool hasErrors { get; set; }

        /// <summary>
        /// Gets or sets the caller query ID.
        /// </summary>
        public string callerQueryId { get; set; }

        /// <summary>
        /// Gets or sets the product family.
        /// </summary>
        public string productFamily { get; set; }

        /// <summary>
        /// Gets or sets the product type.
        /// </summary>
        public string productType { get; set; }

        /// <summary>
        /// Gets or sets the access type of the product.
        /// </summary>
        public string accessType { get; set; }

        /// <summary>
        /// Gets or sets the product group.
        /// </summary>
        public string productGroup { get; set; }

        /// <summary>
        /// Gets or sets the product description.
        /// </summary>
        public string productDesc { get; set; }

        /// <summary>
        /// Gets or sets the product code description.
        /// </summary>
        public string productCodeDesc { get; set; }

        /// <summary>
        /// Gets or sets the first product detail.
        /// </summary>
        public string productDetail1 { get; set; }

        /// <summary>
        /// Gets or sets the second product detail.
        /// </summary>
        public string productDetail2 { get; set; }

        /// <summary>
        /// Gets or sets the third product detail.
        /// </summary>
        public string productDetail3 { get; set; }

        /// <summary>
        /// Gets or sets the vendor name.
        /// </summary>
        public string vendorName { get; set; }

        /// <summary>
        /// Gets or sets the state code.
        /// </summary>
        public string stateCode { get; set; }

        /// <summary>
        /// Gets or sets the product code.
        /// </summary>
        public string productCode { get; set; }

        /// <summary>
        /// Gets or sets the product alias.
        /// </summary>
        public string productAlias { get; set; }

        /// <summary>
        /// Gets or sets the country of the product.
        /// </summary>
        public string country { get; set; }

        /// <summary>
        /// Gets or sets the IP quantity of the product.
        /// </summary>
        public float? ipQuantity { get; set; }

        /// <summary>
        /// Gets or sets the download speed in Kbps.
        /// </summary>
        public decimal? downloadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the upload speed in Kbps.
        /// </summary>
        public decimal? uploadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the download speed.
        /// </summary>
        public string downloadSpeed { get; set; }

        /// <summary>
        /// Gets or sets the upload speed.
        /// </summary>
        public string uploadSpeed { get; set; }

        /// <summary>
        /// Gets or sets the contract term.
        /// </summary>
        public string contractTerm { get; set; }

        /// <summary>
        /// Gets or sets the service level tier.
        /// </summary>
        public string serviceLevelTier { get; set; }

        /// <summary>
        /// Gets or sets the cost level tier.
        /// </summary>
        public string costLevelTier { get; set; }

        /// <summary>
        /// Gets or sets the volume tier.
        /// </summary>
        public string volumeTier { get; set; }

        /// <summary>
        /// Gets or sets the market of the product.
        /// </summary>
        public string market { get; set; }

        /// <summary>
        /// Gets or sets the data plan of the product.
        /// </summary>
        public string dataPlan { get; set; }

        /// <summary>
        /// Gets or sets the rate group of the product.
        /// </summary>
        public string rateGroup { get; set; }

        /// <summary>
        /// Gets or sets the usage group of the product.
        /// </summary>
        public string usageGroup { get; set; }

        /// <summary>
        /// Gets or sets the fixed attribute of the product.
        /// </summary>
        public string Fixed { get; set; }

        /// <summary>
        /// Gets or sets the package detail of the product.
        /// </summary>
        public string packageDetail { get; set; }

        /// <summary>
        /// Gets or sets the SIM carrier name of the product.
        /// </summary>
        public string simCarrierName { get; set; }

        /// <summary>
        /// Gets or sets the multi-SIM compatibility of the product.
        /// </summary>
        public string multiSimCompatible { get; set; }

        /// <summary>
        /// Gets or sets the compatible service provider name of the product.
        /// </summary>
        public string compatibleServiceProviderName { get; set; }

        /// <summary>
        /// Gets or sets the cost code of the product.
        /// </summary>
        public string CostCode { get; set; }

        /// <summary>
        /// Vendor Network: Primarily for Comast IE; Legacy, NextGen, PON
        /// </summary>
        public string VendorNetwork { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the product is a secondary SIM indicator. This is used for MobilityWireless to distinct secondary DataPlan [Smartphone].
        /// </summary>
        public bool secondarySimiIndicator { get; set; }

        /// <summary>
        /// Gets or sets the external quote location product ID. This is used to add ExternalQuoteLocationProductID send from A3 in ProductCode like in ePots.
        /// </summary>
        public string externalQuoteLocationProductID { get; set; }

        /// <summary>
        /// Set Default True or False updated from the proc
        /// Introduced in Edgeboot Bundle functionality in BB and DIA
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Set Default False that tells PIM speed as by filter rule
        /// True to refer that's the Additional speed availble from PIM
        /// True if means it is speed available and Default False
        /// </summary>
        public bool BBIsAdditionalSpeed { get; set; }
    }
}
