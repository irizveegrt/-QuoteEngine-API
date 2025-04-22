using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    /// <summary>
    /// Represents a standardized address as provided by Melissa Data address standardization.
    /// This class contains detailed address information including street, city, state, and country details.
    /// </summary>
    public class StandardizedAddress
    {
        /// <summary>
        /// Gets or sets the primary address line.
        /// </summary>
        /// <value>
        /// The primary address line, typically including the house number and street name.
        /// </value>
        public string Address1 { get; set; }

        /// <summary>
        /// Gets or sets the secondary address line.
        /// </summary>
        /// <value>
        /// The secondary address line, typically used for apartment, suite, or unit numbers.
        /// </value>
        public string Address2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the address.
        /// </summary>
        /// <value>
        /// The city where the address is located.
        /// </value>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the state of the address.
        /// </summary>
        /// <value>
        /// The state where the address is located.
        /// </value>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the ZIP code of the address.
        /// </summary>
        /// <value>
        /// The ZIP code for the address.
        /// </value>
        public string ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country code of the address.
        /// </summary>
        /// <value>
        /// The country code where the address is located.
        /// </value>
        public string Country { get; set; }

        /// <summary>
        /// Gets or sets the full country name of the address.
        /// </summary>
        /// <value>
        /// The full name of the country where the address is located.
        /// </value>
        public string CountryName { get; set; }

        /// <summary>
        /// Gets or sets the house number of the address.
        /// </summary>
        /// <value>
        /// The house number of the address.
        /// </value>
        public string HouseNumber { get; set; }

        /// <summary>
        /// Gets or sets the street name of the address.
        /// </summary>
        /// <value>
        /// The street name of the address.
        /// </value>
        public string StreetName { get; set; }

        /// <summary>
        /// Gets or sets the street suffix of the address.
        /// </summary>
        /// <value>
        /// The street suffix, such as "Ave", "Blvd", etc.
        /// </value>
        public string StreetSuffix { get; set; }

        /// <summary>
        /// Gets or sets the pre-direction of the street.
        /// </summary>
        /// <value>
        /// The pre-direction of the street, such as "N", "S", "E", "W".
        /// </value>
        public string PreDirection { get; set; }

        /// <summary>
        /// Gets or sets the post-direction of the street.
        /// </summary>
        /// <value>
        /// The post-direction of the street, such as "N", "S", "E", "W".
        /// </value>
        public string PostDirection { get; set; }

        /// <summary>
        /// Gets or sets the suite name of the address.
        /// </summary>
        /// <value>
        /// The suite name, such as "Apt", "Suite", etc.
        /// </value>
        public string SuiteName { get; set; }

        /// <summary>
        /// Gets or sets the suite number of the address.
        /// </summary>
        /// <value>
        /// The suite number of the address.
        /// </value>
        public string SuiteNumber { get; set; }

        /// <summary>
        /// Address Extras from Melissa Data
        /// </summary>
        public string AddressExtras { get; set; }
    }
}
