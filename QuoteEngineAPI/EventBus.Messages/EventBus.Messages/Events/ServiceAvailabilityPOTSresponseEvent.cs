using QE.Business.Entities;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// Represents a service availability response event for POTS (Plain Old Telephone Service).
    /// This class inherits from the IntegrationBaseEvent class.
    /// </summary>
    public class ServiceAvailabilityPOTSResponseEvent : IntegrationBaseEvent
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
        /// Gets or sets the ID of the quote request location.
        /// </summary>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request location product.
        /// </summary>
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the quote request location.
        /// </summary>
        public string QuoteRequestLocationPhoneNumber { get; set; }

        /// <summary>
        /// Gets or sets the POTS response.
        /// </summary>
        public PotsResponse _potsResponse { get; set; }

        /// <summary>
        /// Gets or sets the PIM response.
        /// </summary>
        public PimResponse _pimResponse { get; set; }

        /// <summary>
        /// Gets or sets the comment.
        /// </summary>
        public string comment { get; set; }

        /// <summary>
        /// Gets or sets the state of the quote location.
        /// </summary>
        public string QuoteLocationState { get; set; }

        /// <summary>
        /// Gets or sets the QuoteCurrencyType property. This property represents the currency Type of the quote.
        /// </summary>
        public string QuoteCurrencyType { get; set; }
    }

    /// <summary>
    /// Represents a response for a POTS (Plain Old Telephone Service) request.
    /// </summary>
    public class PotsResponse
    {
        /// <summary>
        /// Gets or sets the ID of the quote request location product.
        /// </summary>
        public int QuoteRequestLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the vendor.
        /// </summary>
        public string Vendor { get; set; }

        /// <summary>
        /// Gets or sets the state.
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the USOC (Uniform Service Order Code).
        /// </summary>
        public string USOC { get; set; }

        /// <summary>
        /// Gets or sets the Granite product family.
        /// </summary>
        public string GraniteProductFamily { get; set; }

        /// <summary>
        /// Gets or sets the Granite product type.
        /// </summary>
        public string GraniteProductType { get; set; }

        /// <summary>
        /// Gets or sets the Granite product description.
        /// </summary>
        public string GraniteProductDescription { get; set; }

        /// <summary>
        /// Gets or sets the Granite product group.
        /// </summary>
        public string GraniteProductGroup { get; set; }

        /// <summary>
        /// Gets or sets the Granite vendor.
        /// </summary>
        public string GraniteVendor { get; set; }

        /// <summary>
        /// Gets or sets the rate group.
        /// </summary>
        public string RateGroup { get; set; }

        /// <summary>
        /// Gets or sets the usage group.
        /// </summary>
        public string UsageGroup { get; set; }

        /// <summary>
        /// Gets or sets the term.
        /// </summary>
        public string term { get; set; }
    }
}