using QE.Business.Entities;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// The ServiceAvailabilityDIARequestEvent class represents a request event for checking the availability of a Dedicated Internet Access (DIA) service.
    /// This class inherits from the IntegrationBaseEvent class and implements the IDIARequest interface.
    /// </summary>
    public class ServiceAvailabilityDIARequestEvent : IntegrationBaseEvent, IDIARequest
    {
        /// <summary>
        /// Gets or sets the QuoteRequesttId property. This property represents the unique identifier of the quote request.
        /// </summary>
        /// <returns>
        /// The unique identifier of the quote request.
        /// </returns>
        public int QuoteRequesttId { get; set; }

        /// <summary>
        /// Gets or sets the Company ID property. This property represents the unique identifier of the company associated with the quote request
        /// </summary>
        /// <returns>
        /// The unique company identifier for the quote request.
        /// </returns>
        public string CompanyID {  get; set; } 

        /// <summary>
        /// Gets or sets the QuoteRequestLocationId property. This property represents the unique identifier of the location of the quote request.
        /// </summary>
        /// <returns>
        /// The unique identifier of the location of the quote request.
        /// </returns>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the QuoteRequestLocationProductId property. This property represents the unique identifier of the product associated with the location of the quote request.
        /// </summary>
        /// <returns>
        /// The unique identifier of the product associated with the location of the quote request.
        /// </returns>
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the QuoteBusinessUnit property. This property represents the business unit associated with the quote.
        /// </summary>
        /// <returns>
        /// The business unit associated with the quote.
        /// </returns>
        public string QuoteBusinessUnit { get; set; }

        /// <summary>
        /// Gets or sets the QuoteCurrencyType property. This property represents the currency Type of the quote.
        /// </summary>
        public string QuoteCurrencyType { get; set; }

        /// <summary>
        /// Gets or sets the productFamily property. This property represents the product family associated with the quote.
        /// </summary>
        /// <returns>
        /// The product family associated with the quote.
        /// </returns>
        public string productFamily { get; set; }

        /// <summary>
        /// Gets or sets the ProductType property. This property represents the type of the product associated with the quote.
        /// </summary>
        /// <returns>
        /// The type of the product associated with the quote.
        /// </returns>
        public string ProductType { get; set; }

        public string ProductDesc { get; set; }

        /// <summary>
        /// Gets or sets the AccessType property. This property represents the type of access associated with the quote.
        /// </summary>
        /// <returns>
        /// The type of access associated with the quote.
        /// </returns>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the SpeedInMbps property. This property represents the speed in Mbps associated with the quote.
        /// </summary>
        /// <returns>
        /// The speed in Mbps associated with the quote.
        /// </returns>
        public string SpeedInMbps { get; set; }

        /// <summary>
        /// Gets or sets the _msDiaRquest property. This property represents the MS DIA request associated with the quote.
        /// </summary>
        /// <returns>
        /// The MS DIA request associated with the quote.
        /// </returns>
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