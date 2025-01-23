#region Using
using DomainQE.Models;
using System.Collections.Generic;
#endregion

namespace EventBus.Messages.Events
{
    /// <summary>
    /// The ConnectedToFiberBroadbandHPEvent class represents a high priority event that occurs when a connection to fiber broadband is established.
    /// This class inherits from the IntegrationBaseEvent class and implements the IBBRequest interface.
    /// </summary>
    public class ConnectedToFiberBroadbandHPEvent : IntegrationBaseEvent, IBBRequest
    {
        /// <summary>
        /// Gets or sets the QuoteRequestId property. This property represents the unique identifier of the quote request.
        /// </summary>
        /// <returns>
        /// The unique identifier of the quote request.
        /// </returns>
        public int QuoteRequestId { get; set; }

        /// <summary>
        /// Gets or sets the Company ID property. This property represents the unique identifier of the company associated with the quote request
        /// </summary>
        /// <returns>
        /// The unique company identifier for the quote request.
        /// </returns>
        public string CompanyID { get; set; }

        /// <summary>
        /// Gets or sets the QuoteRequestLocationId property. This property represents the unique identifier of the location of the quote request.
        /// </summary>
        /// <returns>
        /// The unique identifier of the location of the quote request.
        /// </returns>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the QuoteBusinessUnit property. This property represents the business unit of the quote.
        /// </summary>
        /// <returns>
        /// The business unit of the quote.
        /// </returns>
        public string QuoteBusinessUnit { get; set; }

        /// <summary>
        /// Gets or sets the QuoteCurrencyType property. This property represents the currency Type of the quote.
        /// </summary>
        public string QuoteCurrencyType { get; set; }

        /// <summary>
        /// Gets or sets the QuoteRequestLocationProductIds property. This property represents a list of product identifiers associated with the location of the quote request.
        /// </summary>
        /// <returns>
        /// A list of product identifiers associated with the location of the quote request.
        /// </returns>
        public List<int> QuoteRequestLocationProductIds { get; set; } = new List<int>();

        /// <summary>
        /// Gets the isHighPriority property. This property indicates whether the event is of high priority.
        /// </summary>
        /// <returns>
        /// A boolean value indicating whether the event is of high priority.
        /// </returns>
        public bool isHighPriority { get; } = true;

        /// <summary>
        /// Gets or sets the Locations property. This property represents the location information from the NetworkIntelligenceApiV6Location class.
        /// </summary>
        /// <returns>
        /// The location information from the NetworkIntelligenceApiV6Location class.
        /// </returns>
        public NetworkIntelligenceApiV6Location Locations { get; set; } = new();
    }

    public class ConnectedToFiberBroadbandG360Event : IntegrationBaseEvent, IBBRequest
    {
        /// <summary>
        /// Gets or sets the QuoteRequestId property. This property represents the unique identifier of the quote request.
        /// </summary>
        /// <returns>
        /// The unique identifier of the quote request.
        /// </returns>
        public int QuoteRequestId { get; set; }

        /// <summary>
        /// Gets or sets the Company ID property. This property represents the unique identifier of the company associated with the quote request
        /// </summary>
        /// <returns>
        /// The unique company identifier for the quote request.
        /// </returns>
        public string CompanyID { get; set; }

        /// <summary>
        /// Gets or sets the QuoteRequestLocationId property. This property represents the unique identifier of the location of the quote request.
        /// </summary>
        /// <returns>
        /// The unique identifier of the location of the quote request.
        /// </returns>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the QuoteBusinessUnit property. This property represents the business unit of the quote.
        /// </summary>
        /// <returns>
        /// The business unit of the quote.
        /// </returns>
        public string QuoteBusinessUnit { get; set; }

        /// <summary>
        /// Gets or sets the QuoteCurrencyType property. This property represents the currency Type of the quote.
        /// </summary>
        public string QuoteCurrencyType { get; set; }

        /// <summary>
        /// Gets or sets the QuoteRequestLocationProductIds property. This property represents a list of product identifiers associated with the location of the quote request.
        /// </summary>
        /// <returns>
        /// A list of product identifiers associated with the location of the quote request.
        /// </returns>
        public List<int> QuoteRequestLocationProductIds { get; set; } = new List<int>();

        /// <summary>
        /// Gets or sets the Locations property. This property represents the location information from the NetworkIntelligenceApiV6Location class.
        /// </summary>
        /// <returns>
        /// The location information from the NetworkIntelligenceApiV6Location class.
        /// </returns>
        public NetworkIntelligenceApiV6Location Locations { get; set; } = new();
    }

    /// <summary>
    /// The IBBRequest interface defines the properties that a broadband request should have.
    /// </summary>
    public interface IBBRequest
    {
        /// <summary>
        /// Gets or sets the QuoteRequestId property.
        /// </summary>
        public int QuoteRequestId { get; set; }

        /// <summary>
        /// Gets or sets the Company ID property. This property represents the unique identifier of the company associated with the quote request
        /// </summary>
        /// <returns>
        /// The unique company identifier for the quote request.
        /// </returns>
        public string CompanyID { get; set; }

        /// <summary>
        /// Gets or sets the QuoteRequestLocationId property.
        /// </summary>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the QuoteCurrencyType property.
        /// </summary>
        public string QuoteCurrencyType { get; set; }

        /// <summary>
        /// Gets or sets the QuoteBusinessUnit property.
        /// </summary>
        public string QuoteBusinessUnit { get; set; }

        /// <summary>
        /// Gets or sets the QuoteRequestLocationProductIds property.
        /// </summary>
        public List<int> QuoteRequestLocationProductIds { get; set; }

        /// <summary>
        /// Gets or sets the Locations property.
        /// </summary>
        public NetworkIntelligenceApiV6Location Locations { get; set; }
    }

    /// <summary>
    /// The NetworkIntelligenceApiV6Location class represents the location information used in the network intelligence API version 6.
    /// </summary>
    public class NetworkIntelligenceApiV6Location
    {

        /// <summary>
        /// Default constructor
        /// </summary>
        public NetworkIntelligenceApiV6Location()
        {

        }

        /// <summary>
        /// Constructor to load a Location_DB object accordingly
        /// </summary>
        /// <param name="location"></param>
        public NetworkIntelligenceApiV6Location(Location_DB location)
        {
            Street = location.street;
            Street2 = location.street2;
            City = location.city;
            State = location.state;
            Zip = location.zip;
            Country = location.country;
            CountryName = location.countryName;
        }

        /// <summary>
        /// Gets or sets the Street property. This property represents the street of the location, e.g. Address Line 1.
        /// </summary>
        /// <returns>
        /// The street of the location.
        /// </returns>
        public string Street { get; set; }

        /// <summary>
        /// Gets or sets the Street property. This property represents the street of the location, e.g. Address Line 2.
        /// </summary>
        /// <returns>
        /// The street of the location, generally BLDG/Floor/Suite.
        /// </returns>
        public string Street2 { get; set; }

        /// <summary>
        /// Gets or sets the City property. This property represents the city of the location.
        /// </summary>
        /// <returns>
        /// The city of the location.
        /// </returns>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the State property. This property represents the state of the location.
        /// </summary>
        /// <returns>
        /// The state of the location.
        /// </returns>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the Country property. This property represents the country of the location.
        /// </summary>
        /// <returns>
        /// The country of the location, eg: CA, USA
        /// </returns>
        public string Country { get; set; }

        /// <summary>
        /// Gets or sets the Country Name property. This property represents the country of the location.
        /// </summary>
        /// <returns>
        /// The country of the location, eg: Canada or United States of America.
        /// </returns>
        public string CountryName { get; set; }

        /// <summary>
        /// Gets or sets the Zip property. This property represents the zip code of the location.
        /// </summary>
        /// <returns>
        /// The zip code of the location.
        /// </returns>
        public string Zip { get; set; }

        /// <summary>
        /// Gets or sets the UploadCircuitSpeedinMbps property. This property represents the UploadCircuitSpeedinMbps needed at the location.
        /// </summary>
        /// <returns>
        /// The UploadCircuitSpeedinMbps needed at the location.
        /// </returns>
        public string UploadCircuitSpeedinMbps { get; set; }

        /// <summary>
        /// Gets or sets the DownloadCircuitSpeedinMbps property. This property represents the DownloadCircuitSpeedinMbps needed at the location.
        /// </summary>
        /// <returns>
        /// The DownloadCircuitSpeedinMbps needed at the location.
        /// </returns>
        public string DownloadCircuitSpeedinMbps { get; set; }

        /// <summary>
        /// Gets or sets the IPQty property. This property represents the quantity of IP addresses at the location.
        /// </summary>
        /// <returns>
        /// The quantity of IP addresses at the location.
        /// </returns>
        public string IPQty { get; set; }
    }
}
