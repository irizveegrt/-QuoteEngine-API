using System;

namespace QuoteEngineMonitor.Model
{ 

    public class ConnectBaseMappingUI
    {
        public int ProviderMappingID { get; set; }
        public string ProviderName { get; set; }
        public string ProductName { get; set; }
        public string ProductTech { get; set; }
        public string GraniteProvider { get; set; }
        public string GraniteProductGroup { get; set; }
        public string GraniteAccessType { get; set; }
        public string Notes { get; set; }
        public string CustomProducts { get; set; }        
        public DateTime? InactiveDate {
            get => MappingInactiveDate;
            set => MappingInactiveDate = value;
        }
        public int UpdatedBy { get; set; }
        public bool? EbondedCarrier { get; set; }
        public bool EditMapping { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public DateTime? MappingInactiveDate { get; set; }
    }

    public class ConnectBaseVendors
    {
        public int ProviderMappingID { get; set; }
        public string ProviderName { get; set; }
        public string GraniteProvider { get; set; }
        public string Notes { get; set; }
        public int CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? InactiveDate { get; set; }
    }

    public class ConnectBaseVendorUpdate
    {
        public int ProviderMappingID { get; set; }
        public string ProviderName { get; set; }
        public string GraniteProvider { get; set; }
        public string Notes { get; set; }
        public DateTime? InactiveDate { get; set; }
        public bool EditVendor { get; set; }
    }

    public class ConnectBaseProducts
    {
        public int ProductCombinatID { get; set; }
        public string ConnectBaseProductName { get; set; }
        public string GraniteProductGroup { get; set; }
        public string GraniteAccessType { get; set; }
        public int CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? InactiveDate { get; set; }        
    }

    public class SaveDetails
    {
        public bool IsSuccessful { get; set; }
        public string ErrorMessage { get; set; }

    }
}
