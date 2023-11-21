using QE.Business.Entities;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// Represents a service availability POTS (Plain Old Telephone Service) request event. This event is used to request the availability of a POTS service in the system.
    /// This class inherits from the IntegrationBaseEvent class.
    /// </summary>
    public class ServiceAvailabilityPOTSRequestEvent : IntegrationBaseEvent
    {
        /// <summary>
        /// Gets or sets the identifier for the quote request associated with this event.
        /// </summary>
        /// <value>
        /// The identifier for the quote request.
        /// </value>
        public int QuoteRequestId { get; set; }

        /// <summary>
        /// Gets or sets the Company ID property. This property represents the unique identifier of the company associated with the quote request
        /// </summary>
        /// <returns>
        /// The unique company identifier for the quote request.
        /// </returns>
        public string CompanyID { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the location of the quote request associated with this event.
        /// </summary>
        /// <value>
        /// The identifier for the location of the quote request.
        /// </value>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the business unit associated with the quote request.
        /// </summary>
        /// <value>
        /// The business unit associated with the quote request.
        /// </value>
        public string QuoteBusinessUnit { get; set; }

        /// <summary>
        /// Gets or sets the QuoteCurrencyType property. This property represents the currency Type of the quote.
        /// </summary>
        public string QuoteCurrencyType { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the product of the quote request location associated with this event.
        /// </summary>
        /// <value>
        /// The identifier for the product of the quote request location.
        /// </value>
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the phone number associated with the location of the quote request.
        /// </summary>
        /// <value>
        /// The phone number associated with the location of the quote request.
        /// </value>
        public string QuoteRequestLocationPhoneNumber { get; set; }

        /// <summary>
        /// Gets or sets the state of the location associated with the quote request.
        /// </summary>
        /// <value>
        /// The state of the location associated with the quote request.
        /// </value>
        public string QuoteLocationState { get; set; }

        /// <summary>
        /// Gets or sets the product family associated with the quote request.
        /// </summary>
        /// <value>
        /// The product family associated with the quote request.
        /// </value>
        public string productFamily { get; set; }

        /// <summary>
        /// Gets or sets the type of the product associated with the quote request.
        /// </summary>
        /// <value>
        /// The type of the product associated with the quote request.
        /// </value>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the description of the product associated with the quote request.
        /// </summary>
        /// <value>
        /// The description of the product associated with the quote request.
        /// </value>
        public string productDescription { get; set; }

        /// <summary>
        /// Gets or sets the product group associated with the quote request.
        /// </summary>
        /// <value>
        /// The product group associated with the quote request.
        /// </value>
        public string productGroup { get; set; }

        /// <summary>
        /// Gets or sets the term associated with the quote request.
        /// </summary>
        /// <value>
        /// The term associated with the quote request.
        /// </value>
        public string term { get; set; }

        /// <summary>
        /// Gets or sets the vendor associated with the quote request.
        /// </summary>
        /// <value>
        /// The vendor associated with the quote request.
        /// </value>
        public string vendor { get; set; }
    }
}



