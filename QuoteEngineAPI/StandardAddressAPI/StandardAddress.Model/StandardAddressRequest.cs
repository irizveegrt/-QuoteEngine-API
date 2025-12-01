using EventBus.Messages.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StandardAddress.Model
{
    /// <summary>
    /// Represents a request for Melissa Data, a service for standardizing and validating addresses.
    /// </summary>
    public class MelisaDataRequest
    {
        /// <summary>
        /// The default Granite Customer License Key.
        /// </summary>
        public string CustomerID { get; set; }

        /// <summary>
        /// The reference for the transmission. Typically the RequestID.
        /// </summary>
        public string TransmissionReference = "";

        /// <summary>
        /// The format of the request. Defaults to JSON.
        /// </summary>
        public string Format = "JSON";

        /// <summary>
        /// The action to be performed by the request. Defaults to "Check".
        /// </summary>
        public string Actions = "Check";

        /// <summary>
        /// The additional columns to be included in the request.
        /// </summary>
        public string Columns = "AddressHouseNumber,AddressStreetName,AddressStreetSuffix,AddressPreDirection,AddressPostDirection,AddressSuiteName,AddressSuiteNumber,AddressExtras,Suite,CountryCode,CountryName,Latitude,Longitude";

        /// <summary>
        /// The records to be included in the request. Defaults to a single, empty Address.
        /// </summary>
        public Address[] Records = new Address[] { new Address() };
    }

    /// <summary>
    /// Represents a request for an address.
    /// </summary>
    public partial class RequestAddress
    {
        /// <summary>
        /// The reference for the request.
        /// </summary>
        public string requestRefernce { get; set; }

        /// <summary>
        /// The list of addresses included in the request.
        /// </summary>
        public List<Address> Addresses { get; set; }
    }

    /// <summary>
    /// Represents a test request for an address.
    /// </summary>
    public partial class RequestTestAddress
    {
        /// <summary>
        /// The URL of the proxy to be used in the request.
        /// </summary>
        public string proxyUrl { get; set; }

        /// <summary>
        /// The URL of the Melissa Data service to be used in the request.
        /// </summary>
        public string melissaDataUrl { get; set; }

        /// <summary>
        /// The reference for the request.
        /// </summary>
        public string requestRefernce { get; set; }

        /// <summary>
        /// The list of addresses included in the request.
        /// </summary>
        public List<Address> Addresses { get; set; }
    }

    /// <summary>
    /// Represents an address.
    /// </summary>
    public partial class Address
    {
        /// <summary>
        /// Default empty constructor
        /// </summary>
        public Address() { }

        /// <summary>
        /// Constructor to take an Address Event to an Address class for Melissa Data
        /// </summary>
        /// <param name="addressEvent"></param>
        public Address (AddressStandardizeEvent addressEvent)
        {
            this.RecordID = addressEvent.QuoteRequestLocationID;
            this.AddressLine1 = addressEvent.AddressLine1;
            this.AddressLine2 = addressEvent.AddressLine2;
            this.City = addressEvent.City;
            this.State = addressEvent.State;
            this.PostalCode = addressEvent.PostalCode;
        }

        /// <summary>
        /// The ID of the record.
        /// </summary>
        public string RecordID { get; set; }

        /// <summary>
        /// The first line of the address.
        /// </summary>
        public string AddressLine1 { get; set; }

        /// <summary>
        /// The second line of the address.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// The city of the address.
        /// </summary>
        public string City { get; set; }

        /// <summary>
        /// The state of the address.
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// The postal code of the address.
        /// </summary>
        public string PostalCode { get; set; }
    }
}