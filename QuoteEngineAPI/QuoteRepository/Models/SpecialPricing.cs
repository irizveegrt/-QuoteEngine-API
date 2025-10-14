using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Models.SpecialPricing
{
    public class CPSRequest
    {
        [JsonProperty("sfcompanyid")]
        public string SalesforceCompanyID { get; set; }

        [JsonProperty("macnum")]
        public string Macnum { get; set; }

        [JsonProperty("utilities_id")]
        public int UtilitiesID { get; set; }

        [JsonProperty("term")]
        public string Term {  get; set; }
    }

    public class CPSResponse
    {
        public int index { get; set; }

        public string status { get; set; }

        public string? message { get; set; }

        public SpecialItemPrice? data { get; set; }
    }

    public class SpecialItemPrice
    {
        public int id { get; set; }

        public string sfcompanyid { get; set; }

        public int term_id { get; set; }

        public int parent { get; set; }

        public int? macnum { get; set; }

        public int utilities_id { get; set; }

        public string term { get; set; }

        public decimal rate { get; set; }

        public int term_weight { get; set; }

        public string effective_start_date { get; set; }

        public bool has_multiple_prices { get; set; }
    }

    public class CPSDatabaseRecord
    {
        public int QuoteRequestID { get; set; }

        public int QuoteRequestLocationID { get; set; }

        public int QuoteRequestLocationProductID { get; set; }

        public int PIMProductPricingID { get; set; }

        public int UtilitiesID { get; set; }

        public int SPItemID { get; set; }

        public string SalesforceCompanyID { get; set; }

        public string SPParentMacnum { get; set; }

        public string SPChildMacnum { get; set; }

        public string SPTerm { get; set; }

        public int SPTermID { get; set; }        

        public int SPTermWeight { get; set; }

        public decimal SPRate { get; set; }

        public string SPEffectiveStartDate { get; set; }

        public string SPStatus { get; set; }
    }
}
