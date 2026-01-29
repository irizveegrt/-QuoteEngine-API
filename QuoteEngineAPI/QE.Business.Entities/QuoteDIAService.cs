using System;
using System.Collections.Generic;

namespace QE.Business.Entities
{
    /// <summary>
    /// Represents a service quote for Dedicated Internet Access (DIA).
    /// </summary>
    public class QuoteDIAService { }

    /// <summary>
    /// Represents a request to the Melissa Data service for standardizing addresses.
    /// </summary>
    public class MSRequest
    {
        /// <summary>
        /// Initializes a new instance of the MSRequest class.
        /// </summary>
        public MSRequest()
        {
            locations = new List<LocationService>();
        }

        /// <summary>
        /// Gets or sets the customer information.
        /// </summary>
        public customerInfo customerInfo { get; set; }

        /// <summary>
        /// Gets or sets the product type.
        /// </summary>
        public string productType { get; set; }

        /// <summary>
        /// Gets or sets the configuration.
        /// </summary>
        public string config { get; set; }

        /// <summary>
        /// Gets or sets the terms.
        /// </summary>
        public string terms { get; set; }

        /// <summary>
        /// Gets or sets the list of locations for the service.
        /// </summary>
        public List<LocationService> locations { get; set; }
    }

    /// <summary>
    /// Represents the customer information.
    /// </summary>
    public class customerInfo
    {
        /// <summary>
        /// Gets or sets the company name.
        /// </summary>
        public string company { get; set; }

        /// <summary>
        /// Gets or sets the contact name.
        /// </summary>
        public string contact { get; set; }

        /// <summary>
        /// Gets or sets the phone number.
        /// </summary>
        public string phone { get; set; }

        /// <summary>
        /// Gets or sets the email address.
        /// </summary>
        public string email { get; set; }
    }

    /// <summary>
    /// Represents a service location.
    /// </summary>
    public class LocationService
    {
        /// <summary>
        /// Gets or sets the location name.
        /// </summary>
        public string location_name { get; set; }

        /// <summary>
        /// Gets or sets the NPANXX code.
        /// </summary>
        public string npanxx { get; set; }

        /// <summary>
        /// Gets or sets the street address.
        /// </summary>
        public string street { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string city { get; set; }

        /// <summary>
        /// Gets or sets the state.
        /// </summary>
        public string state { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string zip { get; set; }

        /// <summary>
        /// Gets or sets the Country of the address, IE: CA or Canada
        /// </summary>
        public string country { get; set; }
    }

    #region MSResponse - Post Response

    /// <summary>
    /// Represents the response from the Melissa Data service after a post request.
    /// </summary>
    public class MSPostResponse
    {
        /// <summary>
        /// Gets or sets the RFQ tracking number.
        /// </summary>
        public string rfqTrackNum { get; set; }

        /// <summary>
        /// Gets or sets the RFQ ID.
        /// </summary>
        public int? rfqId { get; set; }

        /// <summary>
        /// Gets or sets the RFQ note.
        /// </summary>
        public string rfqNote { get; set; }

        /// <summary>
        /// Gets or sets the number of remaining calls.
        /// </summary>
        public long? callRemaining { get; set; }
    }

    #endregion

    #region MSResponse- Get Response

    public class MSBase
    {
        /// <summary>
        /// Gets or sets the RFQ status.
        /// </summary>
        public string rfqStatus { get; set; }
    }

    /// <summary>
    /// Represents the response from the Masterstream DIA prequal after a get request.
    /// </summary>
    public class MSResponse : MSBase
    {       
        /// <summary>
        /// Gets or sets the RFQ notes.
        /// </summary>
        public object rfqNotes { get; set; }

        /// <summary>
        /// Gets or sets the array of quotes.
        /// </summary>
        public Quote[] quotes { get; set; }
    }

    /// <summary>
    /// Represents a quote.
    /// </summary>
    public class Quote
    {
        /// <summary>
        /// Gets or sets the term in months.
        /// </summary>
        public int term_months { get; set; }

        /// <summary>
        /// Gets or sets the array of providers.
        /// </summary>
        public Provider[] providers { get; set; }
    }

    /// <summary>
    /// Represents a service provider.
    /// </summary>
    public class Provider
    {
        /// <summary>
        /// Gets or sets the provider ID.
        /// </summary>
        public int provider_id { get; set; }

        /// <summary>
        /// Gets or sets the provider name.
        /// </summary>
        public string provider_name { get; set; }

        /// <summary>
        /// Gets or sets the provider description.
        /// </summary>
        public string provider_description { get; set; }

        /// <summary>
        /// Gets or sets the quoted versus requested locations.
        /// </summary>
        public string quotedVsRequestedLocs { get; set; }

        /// <summary>
        /// Gets or sets the array of locations.
        /// </summary>
        public Location[] locations { get; set; }
    }

    /// <summary>
    /// Represents a location.
    /// </summary>
    public class Location
    {
        /// <summary>
        /// Gets or sets the quote location ID.
        /// </summary>
        public string quote_location_id { get; set; }

        /// <summary>
        /// Gets or sets the quote location information.
        /// </summary>
        public Quote_Location_Info quote_location_info { get; set; }

        /// <summary>
        /// Gets or sets the location information.
        /// </summary>
        public Location_Info location_info { get; set; }

        /// <summary>
        /// Gets or sets the comments.
        /// </summary>
        public string comments { get; set; }

        /// <summary>
        /// Gets or sets the LocationService status.
        /// </summary>
        public string net_status { get; set; }

        /// <summary>
        /// Gets or sets the array of SKUs.
        /// </summary>
        public Sku[] skus { get; set; }
    }

    /// <summary>
    /// Represents the quote location information.
    /// </summary>
    public class Quote_Location_Info
    {
        /// <summary>
        /// Gets or sets the quote location ID.
        /// </summary>
        public string quote_location_id { get; set; }

        /// <summary>
        /// Gets or sets the external quote ID.
        /// </summary>
        public string external_quote_id { get; set; }

        /// <summary>
        /// Gets or sets the internal comment.
        /// </summary>
        public string internal_comment { get; set; }

        /// <summary>
        /// Gets or sets the proposal comment.
        /// </summary>
        public string proposal_comment { get; set; }

        /// <summary>
        /// Gets or sets the show status.
        /// </summary>
        public string show { get; set; }
    }

    /// <summary>
    /// Represents the location information.
    /// </summary>
    public class Location_Info
    {
        /// <summary>
        /// Gets or sets the ID.
        /// </summary>
        public string id { get; set; }

        /// <summary>
        /// Gets or sets the request SQ ID.
        /// </summary>
        public string req_sq_id { get; set; }

        /// <summary>
        /// Gets or sets the location name.
        /// </summary>
        public string location_name { get; set; }

        /// <summary>
        /// Gets or sets the NPANXX code.
        /// </summary>
        public string npanxx { get; set; }

        /// <summary>
        /// Gets or sets the address.
        /// </summary>
        public string address { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string city { get; set; }

        /// <summary>
        /// Gets or sets the state.
        /// </summary>
        public string state { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string zip { get; set; }

        /// <summary>
        /// Gets or sets the input value 1.
        /// </summary>
        public string input_value_1 { get; set; }

        /// <summary>
        /// Gets or sets the input value 2.
        /// </summary>
        public string input_value_2 { get; set; }

        /// <summary>
        /// Gets or sets the input value 3.
        /// </summary>
        public string input_value_3 { get; set; }

        /// <summary>
        /// Gets or sets the read status.
        /// </summary>
        public string read { get; set; }

        /// <summary>
        /// Gets or sets the service status.
        /// </summary>
        public string service_status { get; set; }

        /// <summary>
        /// Gets or sets the date when the service became ready.
        /// </summary>
        public string became_ready_on { get; set; }

        /// <summary>
        /// Gets or sets the date when the status was last updated.
        /// </summary>
        public string status_last_updated { get; set; }

        /// <summary>
        /// Gets or sets the ID of the user who last updated the status.
        /// </summary>
        public string status_updated_by_id { get; set; }

        /// <summary>
        /// Gets or sets the country.
        /// </summary>
        public string country { get; set; }

        /// <summary>
        /// Gets or sets the international status.
        /// </summary>
        public string international { get; set; }

        /// <summary>
        /// Gets or sets the second international status.
        /// </summary>
        public string international_2 { get; set; }

        /// <summary>
        /// Gets or sets the MA company ID.
        /// </summary>
        public string ma_company_id { get; set; }

        /// <summary>
        /// Gets or sets the RFQ ID.
        /// </summary>
        public string rfq_id { get; set; }

        /// <summary>
        /// Gets or sets the Building Name.
        /// </summary>
        public string building_name { get; set; }
    }

    /// <summary>
    /// Represents a SKU.
    /// </summary>
    public class Sku
    {
        /// <summary>
        /// Gets or sets the SKU.
        /// </summary>
        public string sku { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string name { get; set; }

        /// <summary>
        /// Gets or sets the class.
        /// </summary>
        public string _class { get; set; }

        /// <summary>
        /// Gets or sets the subclass.
        /// </summary>
        public string subclass { get; set; }

        /// <summary>
        /// Gets or sets the group.
        /// </summary>
        public string group { get; set; }

        /// <summary>
        /// Gets or sets the subgroup.
        /// </summary>
        public string subgroup { get; set; }

        /// <summary>
        /// Gets or sets the type.
        /// </summary>
        public string type { get; set; }

        /// <summary>
        /// Gets or sets the subtype.
        /// </summary>
        public string subtype { get; set; }

        /// <summary>
        /// Gets or sets the distance.
        /// </summary>
        public string distance { get; set; }

        /// <summary>
        /// Gets or sets the per location comments.
        /// </summary>
        public object per_loc_comments { get; set; }

        /// <summary>
        /// Gets or sets the amount type.
        /// </summary>
        public string amount_type { get; set; }

        /// <summary>
        /// Gets or sets the instance.
        /// </summary>
        public string instance { get; set; }

        /// <summary>
        /// Gets or sets the market.
        /// </summary>
        public string market { get; set; }

        /// <summary>
        /// Gets or sets the submarket.
        /// </summary>
        public string submarket { get; set; }

        /// <summary>
        /// Gets or sets the minimum distance.
        /// </summary>
        public string dist_min { get; set; }

        /// <summary>
        /// Gets or sets the maximum distance.
        /// </summary>
        public string dist_max { get; set; }

        /// <summary>
        /// Gets or sets the minimum unit.
        /// </summary>
        public string unit_min { get; set; }

        /// <summary>
        /// Gets or sets the maximum unit.
        /// </summary>
        public string unit_max { get; set; }

        /// <summary>
        /// Gets or sets the external system ID.
        /// </summary>
        public string ext_sys_id { get; set; }

        /// <summary>
        /// Gets or sets the external system name.
        /// </summary>
        public string ext_sys_name { get; set; }

        /// <summary>
        /// Gets or sets the quantity.
        /// </summary>
        public int qty { get; set; }

        /// <summary>
        /// Gets or sets the amount.
        /// </summary>
        public string amount { get; set; }

        /// <summary>
        /// Gets or sets the cost.
        /// </summary>
        public float cost { get; set; }

        /// <summary>
        /// Gets or sets the markup.
        /// </summary>
        public float markup { get; set; }

        /// <summary>
        /// Gets or sets the discount.
        /// </summary>
        public float discount { get; set; }

        /// <summary>
        /// Gets or sets the total.
        /// </summary>
        public string total { get; set; }

        /// <summary>
        /// Gets or sets the promotion group.
        /// </summary>
        public string promotion_group { get; set; }

        /// <summary>
        /// Gets or sets the promotion name.
        /// </summary>
        public string promotion_name { get; set; }

        /// <summary>
        /// Gets or sets the promotion code.
        /// </summary>
        public string promotion_code { get; set; }

        /// <summary>
        /// Gets or sets the comment group.
        /// </summary>
        public string comment_group { get; set; }

        /// <summary>
        /// Gets or sets the T&amp;C group.
        /// </summary>
        public string t_c_group { get; set; }
    }

    #endregion
}
