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
        public DateTime? InactiveDate { get; set; }
        public int UpdatedBy { get; set; }

    }
}
