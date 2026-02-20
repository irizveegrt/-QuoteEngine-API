using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;

namespace ServiceAvailabilityAPI.Models
{
    /// <summary>
    /// Represents the response from the Building Silver API.
    /// </summary>
    public class BuildingSilverResponseDto
    {
        /// <summary>
        /// Initializes a new instance of the BuildingSilverResponseDto class.
        /// </summary>
        public BuildingSilverResponseDto()
        { /* NOP */
        }

        /// <summary>
        /// Initializes a new instance of the BuildingSilverResponseDto class with the specified parameters.
        /// </summary>
        /// <param name="requestId">The ID of the request.</param>
        /// <param name="quoteRequestId">The ID of the quote request.</param>
        /// <param name="quoteRequestLocationId">The ID of the quote request location.</param>
        public BuildingSilverResponseDto(
            int requestId,
            int quoteRequestId,
            int quoteRequestLocationId
        )
        {
            RequestId = requestId;
            QuoteRequestId = quoteRequestId;
            QuoteRequestLocationId = quoteRequestLocationId;

            //Body.Location.Street = location.Street;
            //Body.Location.City = location.City;
            //Body.Location.State = location.State;
            //Body.Location.Country = location.Country;

            //Status = "PendingQuery";
        }

        /// <summary>
        /// Gets or sets the ID of the request.
        /// </summary>
        public int RequestId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request.
        /// </summary>
        public int QuoteRequestId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request location.
        /// </summary>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the message of the response.
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Gets or sets the status of the response.
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Gets or sets the body of the response.
        /// </summary>
        public BuildingSilverApiResponseBody Body { get; set; } =
            new BuildingSilverApiResponseBody();

        /// <summary>
        /// Gets a value indicating whether the response is successful.
        /// </summary>
        public bool IsSuccessful =>
            !string.IsNullOrWhiteSpace(Status)
            && Status.Equals("success")
            && string.IsNullOrWhiteSpace(Message);
    }

    /// <summary>
    /// Represents the body of the response from the Building Silver API.
    /// </summary>
    public class BuildingSilverApiResponseBody
    {
        /// <summary>
        /// Gets or sets the total number of results.
        /// </summary>
        public int total { get; set; }

        /// <summary>
        /// Gets or sets the current page of results.
        /// </summary>
        public int page { get; set; }

        /// <summary>
        /// Gets or sets the array of results.
        /// </summary>
        public BuildingSilverApiResponseResult[] results { get; set; }
    }

    /// <summary>
    /// Represents a single result from the Building Silver API response.
    /// </summary>
    public class BuildingSilverApiResponseResult
    {
        /// <summary>
        /// Gets or sets the building name.
        /// </summary>
        public string buildingname { get; set; }

        /// <summary>
        /// Gets or sets the street.
        /// </summary>
        public string street { get; set; }

        /// <summary>
        /// Gets or sets the country.
        /// </summary>
        public string country { get; set; }

        /// <summary>
        /// Gets or sets the state.
        /// </summary>
        public string state { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string city { get; set; }

        /// <summary>
        /// Gets or sets the postal code.
        /// </summary>
        public string postal { get; set; }

        /// <summary>
        /// Gets or sets the Metropolitan Statistical Area (MSA) name.
        /// </summary>
        public string msaname { get; set; }

        /// <summary>
        /// Gets or sets the latitude.
        /// </summary>
        public string latitude { get; set; }

        /// <summary>
        /// Gets or sets the longitude.
        /// </summary>
        public string longitude { get; set; }

        /// <summary>
        /// Gets or sets the building notes.
        /// </summary>
        public string building_notes { get; set; }

        /// <summary>
        /// Gets or sets the building category.
        /// </summary>
        public string[] buildingCategory { get; set; }

        /// <summary>
        /// Gets or sets the network build status.
        /// </summary>
        public string networkBuildStatus { get; set; }

        /// <summary>
        /// Gets or sets the building connection status.
        /// </summary>
        public string buildingConnectionStatus { get; set; }

        /// <summary>
        /// Gets or sets the Common Language Location Identifier (CLLI) code.
        /// </summary>
        public string cllicode { get; set; }

        /// <summary>
        /// Gets or sets the Local Access and Transport Area (LATA) code.
        /// </summary>
        public string lata { get; set; }

        /// <summary>
        /// Gets or sets the access mediums.
        /// </summary>
        public string[] accessMediums { get; set; }

        /// <summary>
        /// Gets or sets the elevation.
        /// </summary>
        public float elevation { get; set; }

        /// <summary>
        /// Gets or sets the provider.
        /// </summary>
        public string provider { get; set; }

        /// <summary>
        /// Gets or sets the Numbering Plan Area (NPA) code.
        /// </summary>
        public string npa { get; set; }

        /// <summary>
        /// Gets or sets the Central Office (CO) code.
        /// </summary>
        public string nxx { get; set; }

        /// <summary>
        /// Gets or sets the NPA-NXX code.
        /// </summary>
        public string npanxx { get; set; }

        /// <summary>
        /// Gets or sets the install interval value.
        /// </summary>
        public int installIntervalValue { get; set; }

        /// <summary>
        /// Gets or sets the unique key.
        /// </summary>
        public string uniqueKey { get; set; }

        /// <summary>
        /// Gets or sets the global location ID.
        /// </summary>
        public string globalLocationId { get; set; }

        /// <summary>
        /// Gets or sets the custom field.
        /// </summary>
        public Customfield customField { get; set; }

        /// <summary>
        /// Gets or sets the service speed list.
        /// </summary>
        public Servicespeedlist[] serviceSpeedList { get; set; }

        /// <summary>
        /// Gets or sets the primary number.
        /// </summary>
        public string primaryNumber { get; set; }

        /// <summary>
        /// Gets or sets the street name.
        /// </summary>
        public string streetName { get; set; }

        /// <summary>
        /// Gets or sets the street suffix.
        /// </summary>
        public string streetSuffix { get; set; }

        /// <summary>
        /// Gets or sets the demarc code.
        /// </summary>
        public string demarccode { get; set; }

        /// <summary>
        /// Gets or sets the fiber ownership.
        /// </summary>
        public string fiberOwnership { get; set; }

        /// <summary>
        /// Gets or sets the minimum quantity.
        /// </summary>
        public int minimumQuantity { get; set; }

        /// <summary>
        /// Gets or sets the distance band value.
        /// </summary>
        public string distanceBandValue { get; set; }

        /// <summary>
        /// Gets or sets the plus 4 code.
        /// </summary>
        public string plus4Code { get; set; }

        /// <summary>
        /// Gets or sets the customer key.
        /// </summary>
        public string customerKey { get; set; }

        /// <summary>
        /// Gets or sets the Level 3 pricing zone.
        /// </summary>
        public string level3PricingZone { get; set; }

        /// <summary>
        /// Gets or sets the Sprint pricing zone.
        /// </summary>
        public string sprintPricingZone { get; set; }

        /// <summary>
        /// Gets or sets the Custom Pricing Zone (Service Level Tier in PIM).
        /// </summary>
        public string customPricingZone { get; set; }
    }

    /// <summary>
    /// Represents a custom field in the Building Silver API response.
    /// </summary>
    public class Customfield
    {
        /// <summary>
        /// Gets or sets the custom products.
        /// </summary>
        public string customproducts { get; set; }

        /// <summary>
        /// Gets or sets the Locations Type of Grid Details.
        /// </summary>
        public string locationstype { get; set; }        

        /// <summary>
        /// Gets or sets the Max Bandwidth.
        /// </summary>
        public decimal max_bandwidth { get; set; }

        /// <summary>
        /// Gets or sets the PON.
        /// </summary>
        public string pon { get; set; }

        /// <summary>
        /// Gets or sets the Access medium detail.
        /// </summary>
        public string access_medium_detail { get; set; }

        /// <summary>
        /// Gets or sets the Sparklight Network.
        /// </summary>
        public string sparklight_network { get; set; }

        /// <summary>
        /// For Altice Cable to determine if Limited network or not
        /// </summary>
        public string market_type { get; set; }

        /// <summary>
        /// For Ziply Fiber
        /// </summary>
        public string product { get; set; }

        /// <summary>
        /// Ziply Fiber Speeds
        /// </summary>
        public string max_serviceable_speed { get; set; }
    }

    /// <summary>
    /// Represents a service speed list in the Building Silver API response.
    /// </summary>
    public class Servicespeedlist
    {
        /// <summary>
        /// Gets or sets the service name.
        /// </summary>
        public string serviceName { get; set; }

        /// <summary>
        /// Gets or sets the speed name.
        /// </summary>
        public string speedName { get; set; }

        /// <summary>
        /// Gets or sets the building speed option.
        /// </summary>
        public string buildingSpeedOption { get; set; }

        /// <summary>
        /// Gets or sets the pricing channel.
        /// </summary>
        public string pricingChannel { get; set; }

        /// <summary>
        /// Gets or sets the network connection status.
        /// </summary>
        public string networkConnectionStatus { get; set; }

        /// <summary>
        /// Gets or sets the building connection status.
        /// </summary>
        public string buildingConnectionStatus { get; set; }

        /// <summary>
        /// Gets or sets the currency type.
        /// </summary>
        public string currencyType { get; set; }
    }
}
