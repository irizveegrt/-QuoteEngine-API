using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// The IBBRequest interface defines the properties that a broadband request should have.
    /// </summary>
    public interface IEpikRequest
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
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Represent the term for the product
        /// </summary>
        public string Term { get; set; }

        /// <summary>
        /// Gets or sets the Locations property.
        /// </summary>
        public NetworkIntelligenceApiV6Location Locations { get; set; }
    }

    public class EpikEvent : IntegrationBaseEvent, IEpikRequest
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
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Used to set the access type for Epik products namely
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// Represents the Term on the quote: 1 Yr, 2 Yr, etc.
        /// </summary>
        public string Term { get; set; }

        /// <summary>
        /// The Product Code Description for the Epik Quote
        /// </summary>
        public string ProductCodeDesc { get; set; }


        /// <summary>
        /// IP Type for the quote, Dynamic or Static
        /// </summary>
        public string IpType { get; set; }

        /// <summary>
        /// When the Ip Type is Static, then the Ip Quantity is set here
        /// </summary>
        public float IpQuantity { get; set; }

        /// <summary>
        /// Gets or sets the Locations property. This property represents the location information from the NetworkIntelligenceApiV6Location class.
        /// </summary>
        /// <returns>
        /// The location information from the NetworkIntelligenceApiV6Location class.
        /// </returns>
        public NetworkIntelligenceApiV6Location Locations { get; set; } = new();
    }
}
