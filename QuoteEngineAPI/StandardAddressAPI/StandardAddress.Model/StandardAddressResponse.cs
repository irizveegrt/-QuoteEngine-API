using System;
using System.Collections.Generic;

namespace StandardAddress.Model
{
    /// <summary>
    /// Represents a response from the Melssa Data standard address service.
    /// </summary>
    public class MelissaDataAddressResponse
    {
        /// <summary>
        /// The total number of records/addresses returned form Melissa Data
        /// </summary>
        public string TotalRecords { get; set; }

        /// <summary>
        /// Reference ID from Melissa Data
        /// </summary>
        public string TransmissionReference { get; set; }

        /// <summary>
        /// Results of the transmission, not the address but the transmission
        /// </summary>
        public string TransmissionResults { get; set; }

        /// <summary>
        /// API Version from Melissa Data
        /// </summary>
        public string Version { get; set; }

        /// <summary>
        /// Gets or sets the collection of standard address responses.
        /// </summary>
        public List<StandardAddressResponse> Records { get; set; }
    }

    /// <summary>
    /// Represents a standard address response.
    /// </summary>
    public class StandardAddressResponse
    {
        /// <summary>
        /// Gets or sets the record ID.
        /// </summary>
        public string RecordID { get; set; }

        /// <summary>
        /// Gets or sets the first line of the address.
        /// </summary>
        public string AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the address.
        /// </summary>
        public string AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the state.
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the postal code.
        /// </summary>
        public string PostalCode { get; set; }

        /// <summary>
        /// Gets or sets the results.
        /// </summary>
        public string Results { get; set; }

        /// <summary>
        /// Gets or sets the Melissa address key.
        /// </summary>
        public string MelissaAddressKey { get; set; }

        /// <summary>
        /// Gets or sets the house number of the address.
        /// </summary>
        public string AddressHouseNumber { get; set; }

        /// <summary>
        /// Gets or sets the street name of the address.
        /// </summary>
        public string AddressStreetName { get; set; }

        /// <summary>
        /// Gets or sets the street suffix of the address.
        /// </summary>
        public string AddressStreetSuffix { get; set; }

        /// <summary>
        /// Gets or sets the pre-direction of the address.
        /// </summary>
        public string AddressPreDirection { get; set; }

        /// <summary>
        /// Gets or sets the post-direction of the address.
        /// </summary>
        public string AddressPostDirection { get; set; }

        /// <summary>
        /// Gets or sets the suite name of the address.
        /// </summary>
        public string AddressSuiteName { get; set; }

        /// <summary>
        /// Gets or sets the suite number of the address.
        /// </summary>
        public string AddressSuiteNumber { get; set; }

        /// <summary>
        /// Gets or sets the suite of the address, ex: Ste 2A.
        /// </summary>
        public string Suite { get; set; }


        /// <summary>
        /// Gets or sets the extras of the address.
        /// </summary>
        public string AddressExtras { get; set; }

        /// <summary>
        /// Gets or sets the Country Code of the address, IE: USA, CA
        /// </summary>
        public string CountryCode { get; set; }

        /// <summary>
        /// Gets or sets the Country Name of the address, IE: United States of America, Canada
        /// </summary>
        public string CountryName { get; set; }

        public string Latitude { get; set; }

        public string Longitude { get; set; }
    }
}