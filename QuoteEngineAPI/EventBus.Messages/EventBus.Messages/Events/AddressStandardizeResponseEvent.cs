using System.Collections.Generic;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// Represents a list of AddressStandardizeResponseEvent objects. This class inherits from the IntegrationBaseEvent class.
    /// </summary>
    /// <remarks>
    /// This class is used to group multiple AddressStandardizeResponseEvent objects into a single event.
    /// </remarks>
    public class AddressStandardizeResponseEventList : IntegrationBaseEvent
    {
        /// <summary>
        /// Initializes a new instance of the AddressStandardizeResponseEventList class.
        /// </summary>
        /// <remarks>
        /// The constructor initializes the eventlist property with an empty list of AddressStandardizeResponseEvent objects.
        /// </remarks>
        public AddressStandardizeResponseEventList()
        {
            eventlist = new List<AddressStandardizeResponseEvent>();
        }

        /// <summary>
        /// Gets or sets the list of AddressStandardizeResponseEvent objects.
        /// </summary>
        public List<AddressStandardizeResponseEvent> eventlist { get; set; }
    }

    /// <summary>
    /// Represents a response event for address standardization.
    /// </summary>
    /// <remarks>
    /// This class is used to store the results of an address standardization operation.
    /// </remarks>
    public class AddressStandardizeResponseEvent
    {
        /// <summary>
        /// Empty default constructor
        /// </summary>
        public AddressStandardizeResponseEvent() { }

        /// <summary>
        /// Constructor for Melissa Data successful Response constructor
        /// </summary>
        /// <param name="RecordID"></param>
        /// <param name="AddressLine1"></param>
        /// <param name="AddressLine2"></param>
        /// <param name="City"></param>
        /// <param name="State"></param>
        /// <param name="PostalCode"></param>
        /// <param name="CountryCode"></param>
        /// <param name="CountryName"></param>
        /// <param name="melissaDataKey"></param>
        /// <param name="companyID"></param>
        /// <param name="salesforceCompanyID"></param>
        /// <param name="Results"></param>
        public AddressStandardizeResponseEvent(
            string RecordID,
            string AddressLine1,
            string AddressLine2,
            string City,
            string State,
            string PostalCode,
            string CountryCode,
            string CountryName,
            string melissaDataKey,
            string companyID,
            string salesforceCompanyID,
            string Results
        )
        {
            this.QuoteRequestLocationID = RecordID;
            this.AddressLine1 = AddressLine1;
            this.AddressLine2 = AddressLine2;
            this.City = City;
            this.State = State;
            this.PostalCode = PostalCode;
            this.CountryCode = CountryCode;
            this.CountryName = CountryName;
            this.MelissaDataKey = melissaDataKey;
            this.CompanyID = companyID;
            this.SalesforceCompanyID = salesforceCompanyID;
            this.Results = Results;
        }

        /// <summary>
        /// Unsuccessful Melissa Data Response constructor
        /// </summary>
        /// <param name="RecordID"></param>
        /// <param name="AddressLine1"></param>
        /// <param name="AddressLine2"></param>
        /// <param name="City"></param>
        /// <param name="State"></param>
        /// <param name="PostalCode"></param>
        public AddressStandardizeResponseEvent(
            string RecordID,
            string AddressLine1,
            string AddressLine2,
            string City,
            string State,
            string PostalCode
        )
        {
            this.QuoteRequestLocationID = RecordID;
            this.AddressLine1 = AddressLine1;
            this.AddressLine2 = AddressLine2;
            this.City = City;
            this.State = State;
            this.PostalCode = PostalCode;
        }

        /// <summary>
        /// Gets or sets the record ID.
        /// </summary>
        public string QuoteRequestLocationID { get; set; }

        /// <summary>
        /// Gets or sets the first line of the address.
        /// </summary>
        public string AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the address.
        /// </summary>
        public string AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the address.
        /// </summary>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the state of the address.
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the postal code of the address.
        /// </summary>
        public string PostalCode { get; set; }

        /// <summary>
        /// Gets or sets the country code of the address.
        /// </summary>
        public string CountryCode { get; set; }

        /// <summary>
        /// Gets or sets the Country Name of the address, IE: United States of America, Canada
        /// </summary>
        public string CountryName { get; set; }

        public string MelissaDataKey { get; set; }

        public string CompanyID { get; set; }

        public string SalesforceCompanyID { get; set; }

        /// <summary>
        /// Gets or sets the results of the address standardization operation.
        /// </summary>
        public string Results { get; set; }
    }
}