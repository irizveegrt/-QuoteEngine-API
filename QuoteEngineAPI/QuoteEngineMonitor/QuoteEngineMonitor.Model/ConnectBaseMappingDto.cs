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
        public int UpdatedBy { get; set; }
        public bool? EbondedCarrier { get; set; }
        public bool EditMapping { get; set; }

        public DateTime? ProviderInactiveDate { get; set; }
        public virtual DateTime? MappingInactiveDate { get; set; }      
        public DateTime? ProductInactiveDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }

    public class ConnectBaseMappingImport : ConnectBaseMappingUI
    {
        public bool IsSuccessful { get; set; }
        public string Result { get; set; }
        public new string MappingInactiveDate { get; set; }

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

    public class ConnectBaseMappingEdit
    {
        public int ProviderMappingID { get; set; }
        public string ProviderName { get; set; }
        public string ProductName { get; set; }
        public string ProductTech { get; set; }
        public string GraniteProvider { get; set; }
        public string GraniteProductGroup { get; set; }
        public string GraniteAccessType { get; set; }
        public string Notes { get; set; }
        public bool? EbondedCarrier { get; set; }
        public string CustomProducts { get; set; }
        public DateTime? InactiveDate { get; set; }       
        public int UpdatedBy { get; set; }       
        public bool EditMapping { get; set; }
     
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
        public int ProductCombinationID { get; set; }
        public string ConnectBaseProductName { get; set; }
        public string GraniteProductGroup { get; set; }
        public string GraniteAccessType { get; set; }
        public int CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? InactiveDate { get; set; }
        public string Notes { get; set; }
    }  

        public class SaveDetails
    {
        public bool IsSuccessful { get; set; }
        public string ErrorMessage { get; set; }

    }

    public class ConnectBaseProductUpdate
    {
        public int ProductCombinationID { get; set; }
        public string ConnectBaseProductName { get; set; }
        public string GraniteProductGroup { get; set; }
        public string GraniteAccessType { get; set; }
        public int CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public DateTime? InactiveDate { get; set; }
        public bool EditProduct { get; set; }
        public string Notes { get; set; }
    }
}
