using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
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

    public class GraniteDefaultRateAndCost
    {
        public string IPBlock { get; set; }
        public decimal? Rate { get; set; }
        public decimal? Cost { get; set; }
    }
}
