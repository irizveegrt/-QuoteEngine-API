using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Models
{

    public class QuoteServicableDB
    {
        public int QuoteRequestID { get; set; }
        public string QuoteRequestStatus { get; set; }
        public customerInfo_DB customerInfo { get; set; }
        public string QuoteBusinessUnit { get; set; }
        public Location_DB location { get; set; }
        public Product_DB product { get; set; }
    }

    public class customerInfo_DB
    {
        public string company { get; set; }
        public string contact { get; set; }
        public string phone { get; set; }
        public string email { get; set; }
    }

    public class Location_DB
    {
        public int QuoteRequestLocationID { get; set; }
        
        public string location_name { get; set; }
        public string npanxx { get; set; }
        public string street { get; set; }
        public string city { get; set; }
        public string state { get; set; }
        public string zip { get; set; }

    }

    public class Product_DB
    {
        public int QuoteRequestLocationProductId { get; set; }
        public string QuoteLocationProductStatus { get; set; }
        public string ProductFamily { get; set; }
        public string ProductType { get; set; }
        public string AccessType { get; set; }
        public string DownloadCircuitSpeedinMbps { get; set; }
        public string UploadCircuitSpeedinMbps { get; set; }
        public string DisplaySpeed { get; set; }
        public string IpType { get; set; }
        public string IpQuantity { get; set; }
        public string Term { get; set; }

        public string ProductDesc { get; set; }
        public string ProductVendor { get; set; }
        public string ProductBillingType { get; set; }
        public string ProductCodeDesc { get; set; }

        public string ProductDetail { get; set; }

        //Router Info
        public string RouterRequested { get; set; }
        public string RouterPartNumber { get; set; }
        public string RouterModel { get; set; }

        //MobilityInfo
        public string SimCarrierName { get; set; }
        public string ConversionType { get; set; }
        public string MobilityPlan { get; set; }
        public string MobilityDevice { get; set; }
        public string SecondarySIM { get; set; }
        public string SecondarySIMCarrierName { get; set; }
        public string OptionalServices { get; set; }
        public string ServiceLevelTier { get; set; }
    }

}
