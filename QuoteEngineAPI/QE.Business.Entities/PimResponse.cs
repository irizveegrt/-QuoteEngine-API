using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    public class PimResponse
    {
        public object error { get; set; }
        public string status { get; set; }
        public DateTime timestamp { get; set; }
        public PimProduct[] data { get; set; }
    }

    public class PimProduct
    {
        public int? index { get; set; }
        public string currency { get; set; }
        public string frequency { get; set; }
        public int? pricingId { get; set; }
        public float? price { get; set; }
        public float? price_wholesale { get; set; }
        public float? price_Channel_Rate { get; set; }
        public object[] errors { get; set; }
        public bool hasErrors { get; set; }
        public string callerQueryId { get; set; }
        public string productFamily { get; set; }
        public string productType { get; set; }
        public string accessType { get; set; }
        public string productGroup { get; set; }
        public string productDesc { get; set; }
        public string productCodeDesc { get; set; }
        public string productDetail1 { get; set; }
        public string productDetail2 { get; set; }
        public string productDetail3 { get; set; }
        public string vendorName { get; set; }
        public string stateCode { get; set; }
        public string productCode { get; set; }
        public string productAlias { get; set; }
        public string country { get; set; }
        public float? ipQuantity { get; set; }
        public decimal? downloadSpeedInKbps { get; set; }
        public decimal? uploadSpeedInKbps { get; set; }
        public string downloadSpeed { get; set; }
        public string uploadSpeed { get; set; }
        public string contractTerm { get; set; }
        public string serviceLevelTier { get; set; }
        public string costLevelTier { get; set; }
        public string volumeTier { get; set; }
        public string market { get; set; }
        public string dataPlan { get; set; }
        public string rateGroup { get; set; }
        public string usageGroup { get; set; }
        public string Fixed { get; set; }

        public string packageDetail { get; set; }
        public string simCarrierName { get; set; }
        public string multiSimCompatible { get; set; }
        public string compatibleServiceProviderName { get; set; }

        public string CostCode { get; set; }

        /// <summary>
        /// Used for MobilityWireless to distinct secondary DataPlan [Smartphone]
        /// </summary>
        public bool secondarySimiIndicator { get; set; }

        /// <summary>
        /// Purpose: Add ExternalQuoteLocationProductID send from A3 in ProductCode like in ePots
        /// </summary>
        public string externalQuoteLocationProductID { get; set; }
    }
}
