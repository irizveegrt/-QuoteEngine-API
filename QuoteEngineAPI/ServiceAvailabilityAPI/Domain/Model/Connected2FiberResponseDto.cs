using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    public class Connected2FiberResponseDto
    {
        public int PartnerResponseLocationProductID { get; set; }
        public int QuoteLocationProductID { get; set; }
        public string State { get; set; }
        public string ProviderName { get; set; }
        public string ProductName { get; set; }
        public string ProductType { get; set; }
        public int? A3IpQuantity { get; set; }
        public string IpType { get; set; }
        public string Term { get; set; }
        
        public decimal DownloadCircuitSpeedinMbps { get; set; }
        public decimal UploadCircuitSpeedinMbps { get; set; }

    
        public decimal? CarrierMaxDownloadSpeedInKbps { get; set; }
        public decimal? CarrierMaxUploadSpeedInKbps { get; set; }

        public string ProductFamily { get; set; }
        public string GraniteProductGroup { get; set; }
        public string GraniteAccessType { get; set; }
        public string GraniteVendor { get; set; }
        public string GraniteProductAlias { get; set; }
        public string Market { get; set; }

    }
}
