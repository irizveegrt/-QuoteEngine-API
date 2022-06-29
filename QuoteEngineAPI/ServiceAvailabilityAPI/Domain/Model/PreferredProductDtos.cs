using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Model
{
    public class PreferredProductDtos
    {                 
        public int PartnerResponseLocationProductID { get; set; }
        public string PerferredProduct1 { get; set; }
        public string PerferredProduct2 { get; set; }
        public decimal RequestedDownloadSpeed { get; set; }
        public decimal RequestedUploadSpeed { get; set; }
        public string VendorName { get; set; }
        public string ProductGroup { get; set; }
        public string AccessType{ get; set; }
        public decimal DownloadSpeedInKbps { get; set; }

        public decimal UploadSpeedInKbps { get; set; }
        public decimal Price { get; set; }

        public string customType { get; set; }
    }
}
