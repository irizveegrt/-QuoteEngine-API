using System.Collections.Generic;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// Represents a list of AddressStandardizeEvent objects for integration events. This class is derived from the IntegrationBaseEvent class.
    /// </summary>
    public class AddressStandardizeEventList : IntegrationBaseEvent
    {
        /// <summary>
        /// Initializes a new instance of the AddressStandardizeEventList class.
        /// </summary>
        public AddressStandardizeEventList()
        {
            eventlist = new List<AddressStandardizeEvent>();
        }

        /// <summary>
        /// Company ID for A3 if null otherwise External partner Company ID
        /// </summary>
        public string CompanyID { get; set; }

        public string SalesforceCompanyID { get; set; }

        /// <summary>
        /// For Elastic APM Tracking of Quote ID
        /// </summary>
        public int QuoteRequestID { get; set; }

        /// <summary>
        /// Gets or sets the list of AddressStandardizeEvent objects.
        /// </summary>
        /// <returns>
        /// The list of AddressStandardizeEvent objects.
        /// </returns>
        public List<AddressStandardizeEvent> eventlist { get; set; }
    }

    /// <summary>
    /// Represents an event that contains information about an address that needs to be standardized.
    /// </summary>
    public class AddressStandardizeEvent
    {
        /// <summary>
        /// Gets or sets the record ID of the address.
        /// </summary>
        /// <returns>
        /// The record ID of the address.
        /// </returns>
        public string QuoteRequestLocationID { get; set; }

        /// <summary>
        /// Gets or sets the first line of the address.
        /// </summary>
        /// <returns>
        /// The first line of the address.
        /// </returns>
        public string AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the address.
        /// </summary>
        /// <returns>
        /// The second line of the address.
        /// </returns>
        public string AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the address.
        /// </summary>
        /// <returns>
        /// The city of the address.
        /// </returns>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the state of the address.
        /// </summary>
        /// <returns>
        /// The state of the address.
        /// </returns>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the postal code of the address.
        /// </summary>
        /// <returns>
        /// The postal code of the address.
        /// </returns>
        public string PostalCode { get; set; }
    }
}