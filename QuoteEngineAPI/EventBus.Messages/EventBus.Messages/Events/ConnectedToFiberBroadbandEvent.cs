#region Using
using System.Collections.Generic;
#endregion

namespace EventBus.Messages.Events
{ 
    /// <summary>
    /// The ConnectedToFiberBroadbandEvent class represents an event that occurs when a connection to fiber broadband is established.
    /// This class inherits from the IntegrationBaseEvent class and implements the IBBRequest interface.
    /// </summary>
    public class ConnectedToFiberBroadbandEvent : IntegrationBaseEvent, IBBRequest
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
}
