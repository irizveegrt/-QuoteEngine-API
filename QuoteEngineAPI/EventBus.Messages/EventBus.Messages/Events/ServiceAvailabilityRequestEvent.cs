using DomainQE.Models;
using System.Collections.Generic;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// Represents a service availability request event. This event is used to request the availability of a service in the system.
    /// This class inherits from the IntegrationBaseEvent class.
    /// </summary>
    public class ServiceAvailabilityRequestEvent : IntegrationBaseEvent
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
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the business unit associated with the quote request.
        /// </summary>
        /// <value>
        /// The business unit associated with the quote request.
        /// </value>
        public string QuoteBusinessUnit { get; set; }

        /// <summary>
        /// Represents the product associated with the quote request.
        /// </summary>
        /// <value>
        /// The product associated with the quote request.
        /// </value>
        public Product_DB Product = new Product_DB();

        /// <summary>
        /// The Location for the Service Request containing Address information
        /// </summary>
        public Location_DB Location = new Location_DB();
    }
}
