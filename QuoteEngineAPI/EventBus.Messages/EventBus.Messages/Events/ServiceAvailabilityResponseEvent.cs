using QE.Business.Entities;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// Represents a service availability response event. This event is used to respond to a service availability request in the system.
    /// This class inherits from the IntegrationBaseEvent class.
    /// </summary>
    public class ServiceAvailabilityResponseEvent : IntegrationBaseEvent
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
        /// Gets or sets the identifier for the product of the quote request location associated with this event.
        /// </summary>
        /// <value>
        /// The identifier for the product of the quote request location.
        /// </value>
        public int QuoteRequestLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the PIM (Product Information Management) response associated with this event.
        /// </summary>
        /// <value>
        /// The PIM response associated with this event.
        /// </value>
        public PimResponse _pimResponse { get; set; }

        /// <summary>
        /// Gets or sets the comment associated with this event.
        /// </summary>
        /// <value>
        /// The comment associated with this event.
        /// </value>
        public string comment { get; set; }

        /// <summary>
        /// Flag for wether the response event is or is not an update quote
        /// </summary>
        public bool IsUpdateQuote { get; set; }
    }
}
