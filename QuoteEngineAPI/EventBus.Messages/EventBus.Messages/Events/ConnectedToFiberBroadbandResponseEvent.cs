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

        /// <summary>
        /// Gets or sets the _networkIntelligenceResponse property. This property represents the response from the network intelligence.
        /// </summary>
        /// <returns>
        /// The response from the network intelligence.
        /// </returns>
        public object _networkIntelligenceResponse { get; set; }

        /// <summary>
        /// Gets or sets the _buildingSilverResponse property. This property represents the response from the building silver.
        /// </summary>
        /// <returns>
        /// The response from the building silver.
        /// </returns>
        public object _buildingSilverResponse { get; set; }

        /// <summary>
        /// Gets or sets the _gridResponse property. This property represents the response from the grid.
        /// </summary>
        /// <returns>
        /// The response from the grid.
        /// </returns>
        public object _gridResponse { get; set; }

        /// <summary>
        /// Gets or sets the _carrierResponse property. This property represents the response from the carrier.
        /// </summary>
        /// <returns>
        /// The response from the carrier.
        /// </returns>
        public object _carrierResponse { get; set; }

        /// <summary>
        /// Gets or sets the _pimResponse property. This property represents the response from the PIM (Product Information Management).
        /// </summary>
        /// <returns>
        /// The response from the PIM (Product Information Management).
        /// </returns>
        public PimResponse _pimResponse { get; set; }
    }
}
