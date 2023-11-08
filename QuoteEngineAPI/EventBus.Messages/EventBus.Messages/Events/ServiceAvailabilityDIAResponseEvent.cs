using QE.Business.Entities;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// Represents a service availability response event for DIA (Direct Internet Access).
    /// This class inherits from the IntegrationBaseEvent class.
    /// </summary>
    public class ServiceAvailabilityDIAResponseEvent : IntegrationBaseEvent
    {
        /// <summary>
        /// Gets or sets the ID of the quote request.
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
        /// Gets or sets the QuoteCurrencyType property. This property represents the currency Type of the quote.
        /// </summary>
        public string QuoteCurrencyType { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request location.
        /// </summary>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request location product.
        /// </summary>
        public int QuoteRequestLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the MS response.
        /// </summary>
        public MSResponse _msResponse { get; set; }

        /// <summary>
        /// Gets or sets the PIM response.
        /// </summary>
        public PimResponse _pimResponse { get; set; }

        /// <summary>
        /// Gets or sets the comment.
        /// </summary>
        public string comment { get; set; }
    }

}
