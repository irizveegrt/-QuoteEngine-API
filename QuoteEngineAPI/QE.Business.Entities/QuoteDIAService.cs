using System;
using System.Collections.Generic;

namespace QE.Business.Entities
{
    public class QuoteDIAService
    {
    }
    public class MSRequest
    {
        public MSRequest()
        {
            locations = new List<LocationService>();
        }
        public customerInfo customerInfo { get; set; }
        public string productType { get; set; }
        public string config { get; set; }
        public string terms { get; set; }
        public List<LocationService> locations { get; set; }
    }

    public class customerInfo
    {
        public string company { get; set; }
        public string contact { get; set; }
        public string phone { get; set; }
        public string email { get; set; }
    }

    public class LocationService
    {
        public string location_name { get; set; }
        public string npanxx { get; set; }
        public string street { get; set; }
        public string city { get; set; }
        public string state { get; set; }
        public string zip { get; set; }
    }



        public class Rootobject
        {
            public string rfqStatus { get; set; }
            public object rfqNotes { get; set; }
            public Quote[] quotes { get; set; }
        }

        public class Quote
        {
            public int term_months { get; set; }
            public Provider[] providers { get; set; }
        }

        public class Provider
        {
            public int provider_id { get; set; }
            public string provider_name { get; set; }
            public string provider_description { get; set; }
            public string quotedVsRequestedLocs { get; set; }
            public Location[] locations { get; set; }
        }

        public class Location
        {
            public int quote_location_id { get; set; }
            public Quote_Location_Info quote_location_info { get; set; }
            public Location_Info location_info { get; set; }
            public string comments { get; set; }
            public Sku[] skus { get; set; }
        }

        public class Quote_Location_Info
        {
            public int quote_location_id { get; set; }
            public string external_quote_id { get; set; }
            public string internal_comment { get; set; }
            public string proposal_comment { get; set; }
            public string show { get; set; }
        }

        public class Location_Info
        {
            public string id { get; set; }
            public string req_sq_id { get; set; }
            public string location_name { get; set; }
            public string npanxx { get; set; }
            public string address { get; set; }
            public string city { get; set; }
            public string state { get; set; }
            public string zip { get; set; }
            public string input_value_1 { get; set; }
            public string input_value_2 { get; set; }
            public string input_value_3 { get; set; }
            public string read { get; set; }
            public string service_status { get; set; }
            public string became_ready_on { get; set; }
            public string status_last_updated { get; set; }
            public string status_updated_by_id { get; set; }
            public string country { get; set; }
            public string international { get; set; }
            public string international_2 { get; set; }
            public string ma_company_id { get; set; }
            public string rfq_id { get; set; }
        }

        public class Sku
        {
            public string sku { get; set; }
            public string name { get; set; }
            public string _class { get; set; }
            public string subclass { get; set; }
            public string group { get; set; }
            public string subgroup { get; set; }
            public string type { get; set; }
            public string subtype { get; set; }
            public string distance { get; set; }
            public object per_loc_comments { get; set; }
            public string amount_type { get; set; }
            public string instance { get; set; }
            public string market { get; set; }
            public string submarket { get; set; }
            public string dist_min { get; set; }
            public string dist_max { get; set; }
            public string unit_min { get; set; }
            public string unit_max { get; set; }
            public string ext_sys_id { get; set; }
            public string ext_sys_name { get; set; }
            public int qty { get; set; }
            public string amount { get; set; }
            public float cost { get; set; }
            public float markup { get; set; }
            public int discount { get; set; }
            public string total { get; set; }
            public string promotion_group { get; set; }
            public string promotion_name { get; set; }
            public string promotion_code { get; set; }
            public string comment_group { get; set; }
            public string t_c_group { get; set; }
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
