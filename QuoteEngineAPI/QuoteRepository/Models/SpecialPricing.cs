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

        [JsonProperty("term")]
        public string Term { get; set; }
    }

    public class CPSRequestState : CPSRequest
    {
        [JsonProperty("state_code")]
        public string StateCode { get; set; }
    }

    public class CPSCircuitRequest : CPSRequestState
    {
        [JsonProperty("carrier")]
        public string Carrier { get; set; }

        [JsonProperty("circuit_speed")]
        public float CircuitSpeed { get; set; }

        [JsonProperty("circuit_speed_unit")]
        public string CircuitSpeedUnit { get; set; }

        [JsonProperty("service_type")]
        public string ServiceType { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public string PimProductPricingID { get; set; }
    }

    public class CPSUtilitiesRequest : CPSRequestState
    {
        [JsonProperty("utilities_id")]
        public int UtilitiesID { get; set; }
    }

    public class CPSVocRequest : CPSRequest
    {
        [JsonProperty("carrier")]
        public string Carrier { get; set; }

        [JsonProperty("category")]
        public string Category { get; set; }
    }

    public abstract class CPSResponse
    {
        public int index { get; set; }

        public string status { get; set; }

        public string? message { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public string StateCode { get; set; }

        #nullable enable
        public List<Surcharge>? surcharges { get; set; }
        #nullable disable
    }

    public class CPSUtilitiesResponse : CPSResponse 
    {
        [Newtonsoft.Json.JsonIgnore]
        public string UtilityID { get; set; }

        public UtilitySpecialItemPrice data { get; set; }
    }

    public class CPSVoCResponse : CPSResponse
    {
        public VoCSpecialItemPrice data { get; set; }
    }

    public class CPSCircuitResponse : CPSResponse
    {
        [Newtonsoft.Json.JsonIgnore]
        public string PimProductPricingID { get; set; }

        public CircuitSpecialItemPrice data { get; set; }
    }

    public class Surcharge
    {
        public string sfcompanyid { get; set; }

        public string term_type_desc { get; set; }

        public int term_id { get; set; }

        public int parent {  get; set; }

        public DateTime? effective_start_date { get; set; }

        public decimal fixed_discount_amount { get; set; }

        public string state_code { get; set; }

        public string carrier {  get; set; }

        public string term_status_desc { get; set; }

        public bool has_multiple_prices { get; set; }
    }

    public class SpecialItemPrice
    {
        public int id { get; set; }

        public string sfcompanyid { get; set; }

        public int term_id { get; set; }

        public int parent { get; set; }

        public int? macnum { get; set; }        

        public string term { get; set; }

        public decimal rate { get; set; }

        public int term_weight { get; set; }

        public string effective_start_date { get; set; }

        public bool has_multiple_prices { get; set; }
    }

    public class UtilitySpecialItemPrice : SpecialItemPrice 
    {
        public int utilities_id { get; set; }
    }

    public class VoCSpecialItemPrice : SpecialItemPrice
    {
        public string carrier { get; set; }
        
        public string vendor_code { get; set; }

        public string category { get; set; }
    }

    public class CircuitSpecialItemPrice : SpecialItemPrice 
    {
        public string service_type { get; set; }

        public string carrier {  get; set; }

        public string access_type { get; set; }

        public int circuit_speed { get; set; }

        public string circuit_speed_unit { get; set; }
    }

    public class CPSDatabaseRecord
    {
        public int QuoteRequestID { get; set; }

        public int QuoteRequestLocationID { get; set; }

        public int QuoteRequestLocationProductID { get; set; }

        public int PIMProductPricingID { get; set; }

        public int UtilitiesID { get; set; }

        public int? SPItemID { get; set; }

        public string SalesforceCompanyID { get; set; }

        public string SPParentMacnum { get; set; }

        public string SPChildMacnum { get; set; }

        public string SPTerm { get; set; }

        public int SPTermID { get; set; }        

        public int? SPTermWeight { get; set; }

        public decimal? SPRate { get; set; }

        public string SPEffectiveStartDate { get; set; }

        public string SPStatus { get; set; }

        public decimal? Surcharge { get; set; }

        public string SurchargeDesc { get; set; }
    }
}
