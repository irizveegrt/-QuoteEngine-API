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

    #region MSResponse - Post Response
    public class MSPostResponse
    {
        public string rfqTrackNum { get; set; }
        public int? rfqId { get; set; }
        public string rfqNote { get; set; }
        public long? callRemaining { get; set; }
    }

    #endregion
    #region MSResponse- Get Response
    public class MSResponse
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
            public string quote_location_id { get; set; }
            public Quote_Location_Info quote_location_info { get; set; }
            public Location_Info location_info { get; set; }
            public string comments { get; set; }
            public Sku[] skus { get; set; }
        }

        public class Quote_Location_Info
        {
            public string quote_location_id { get; set; }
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
            public float discount { get; set; }
            public string total { get; set; }
            public string promotion_group { get; set; }
            public string promotion_name { get; set; }
            public string promotion_code { get; set; }
            public string comment_group { get; set; }
            public string t_c_group { get; set; }
        }

    #endregion




}
