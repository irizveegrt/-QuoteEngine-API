using QE.Business.Entities;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// The ConnectedToFiberBroadbandResponseEvent class represents a response event that occurs after a connection to fiber broadband is established.
    /// This class inherits from the IntegrationBaseEvent class.
    /// </summary>
    public class ConnectedToFiberBroadbandResponseEvent : IntegrationBaseEvent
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
        /// Gets or sets the QuoteRequestLocationID property. This property represents the unique identifier of the location of the quote request.
        /// </summary>
        /// <returns>
        /// The unique identifier of the location of the quote request.
        /// </returns>
        public int QuoteRequestLocationID { get; set; }
    }
}
