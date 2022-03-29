using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core
{
    public class PimRequest
    {
        public PimSearch[] pimSearch = new PimSearch[] { new PimSearch() };
    }
    public class PimSearch
    {
        public string CallerQueryId { get; set; }
        public string ProductFamily { get; set; }
        public string ProductType { get; set; }
        public string AccessType { get; set; }
        public string ProductGroup { get; set; }
        public string ProductDesc { get; set; }
        public string ProductCodeDesc { get; set; }
        public string ProductDetail1 { get; set; }
        public string ProductDetail2 { get; set; }
        public string ProductDetail3 { get; set; }
        public string VendorName { get; set; }
        public string StateCode { get; set; }
        public string ProductCode { get; set; }
        public string ProductAlias { get; set; }
        public string Country { get; set; }
        public decimal? IpQuantity { get; set; }
        public decimal? DownloadSpeedInKbps { get; set; }
        public decimal? UploadSpeedInKbps { get; set; }
        public string ContractTerm { get; set; }
        public string ServiceLevelTier { get; set; }
        public string CostLevelTier { get; set; }
        public string VolumeTier { get; set; }
        public string Market { get; set; }
        public string DataPlan { get; set; }
        public string RateGroup { get; set; }
        public string UsageGroup { get; set; }
        public string Fixed { get; set; }
    }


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
        public object[] errors { get; set; }
        public bool hasErrors { get; set; }
        public string callerQueryId { get; set; }
        public string productFamily { get; set; }
        public string productType { get; set; }
        public string accessType { get; set; }
        public string productGroup { get; set; }
        public string productDesc { get; set; }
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
        public string contractTerm { get; set; }
        public string serviceLevelTier { get; set; }
        public string costLevelTier { get; set; }
        public string volumeTier { get; set; }
        public string market { get; set; }
        public string dataPlan { get; set; }
        public string rateGroup { get; set; }
        public string usageGroup { get; set; }
        public string Fixed { get; set; }


    }
}
