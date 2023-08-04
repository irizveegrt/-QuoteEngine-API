using QE.Business.Entities;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// Represents a service availability request event for DIA (Direct Internet Access) with high priority.
    /// This class inherits from the IntegrationBaseEvent class and implements the IDIARequest interface.
    /// </summary>
    public class ServiceAvailabilityDIARequestHPEvent : IntegrationBaseEvent, IDIARequest
    {
        /// <summary>
        /// Gets or sets the ID of the quote request.
        /// </summary>
        public int QuoteRequesttId { get; set; }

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
        /// Gets or sets the business unit of the quote.
        /// </summary>
        public string QuoteBusinessUnit { get; set; }

        /// <summary>
        /// Gets or sets the product family.
        /// </summary>
        public string productFamily { get; set; }

        /// <summary>
        /// Gets or sets the type of the product.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the type of access.
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the speed in Mbps.
        /// </summary>
        public string SpeedInMbps { get; set; }

        /// <summary>
        /// Gets a value indicating whether this request is of high priority.
        /// </summary>
        public bool isHighPriority { get; } = true;

        /// <summary>
        /// Gets or sets the MS DIA request.
        /// </summary>
        public MSRequest _msDiaRquest { get; set; }

    }

    /// <summary>
    /// Defines the properties for a DIA (Direct Internet Access) request.
    /// </summary>
    public interface IDIARequest
    {
        /// <summary>
        /// Gets or sets the ID of the quote request.
        /// </summary>
        public int QuoteRequesttId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request location.
        /// </summary>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request location product.
        /// </summary>
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the business unit of the quote.
        /// </summary>
        public string QuoteBusinessUnit { get; set; }

        /// <summary>
        /// Gets or sets the product family.
        /// </summary>
        public string productFamily { get; set; }

        /// <summary>
        /// Gets or sets the type of the product.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the type of access.
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the speed in Mbps.
        /// </summary>
        public string SpeedInMbps { get; set; }

        /// <summary>
        /// Gets or sets the MS DIA request.
        /// </summary>
        public MSRequest _msDiaRquest { get; set; }
    }
}