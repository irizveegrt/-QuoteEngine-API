using System;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace ServiceAvailabilityAPI.Models
{
    /// <summary>
    /// Represents a request to check the availability of services from various carriers.
    /// </summary>
    public class EbondedCarrierRequest
    {
        /// <summary>
        /// Represents a request to check the availability of services from Verizon.
        /// </summary>
        public class Verizon
        {
            /// <summary>
            /// Represents a prequalification request to Verizon.
            /// </summary>
            [Serializable]
            public class PrequalRequest
            {
                /// <summary>
                /// Gets or sets the message ID.
                /// </summary>
                public string messageId { get; set; }

                /// <summary>
                /// Gets or sets the interaction date.
                /// </summary>
                public string interactionDate { get; set; }

                /// <summary>
                /// Gets or sets the company code.
                /// </summary>
                public string companyCode { get; set; }

                /// <summary>
                /// Gets or sets the state or province.
                /// </summary>
                public string stateOrProvince { get; set; }

                /// <summary>
                /// Gets or sets the working telephone number.
                /// </summary>
                public string workingTelephoneNumber { get; set; }

                /// <summary>
                /// Gets or sets the address input.
                /// </summary>
                public AddressInput address { get; set; }
            }

            /// <summary>
            /// Represents the input address for a prequalification request to Verizon.
            /// </summary>
            [Serializable]
            public class AddressInput
            {
                /// <summary>
                /// Gets or sets the address ID.
                /// </summary>
                public string addressId { get; set; }

                /// <summary>
                /// Gets or sets the house number.
                /// </summary>
                public string houseNumber { get; set; }

                /// <summary>
                /// Gets or sets the house number suffix.
                /// </summary>
                public string houseNumberSuffix { get; set; }

                /// <summary>
                /// Gets or sets the street prefix.
                /// </summary>
                public string streetPrefix { get; set; }

                /// <summary>
                /// Gets or sets the street name.
                /// </summary>
                public string streetName { get; set; }

                /// <summary>
                /// Gets or sets the street suffix.
                /// </summary>
                public string streetSuffix { get; set; }

                /// <summary>
                /// Gets or sets the thoroughfare.
                /// </summary>
                public string thoroughfare { get; set; }

                /// <summary>
                /// Gets or sets the unit type.
                /// </summary>
                public string unitType { get; set; }

                /// <summary>
                /// Gets or sets the unit value.
                /// </summary>
                public string unitValue { get; set; }

                /// <summary>
                /// Gets or sets the elevation type.
                /// </summary>
                public string elevationType { get; set; }

                /// <summary>
                /// Gets or sets the elevation value.
                /// </summary>
                public string elevationValue { get; set; }

                /// <summary>
                /// Gets or sets the structure type.
                /// </summary>
                public string structureType { get; set; }

                /// <summary>
                /// Gets or sets the structure value.
                /// </summary>
                public string structureValue { get; set; }

                /// <summary>
                /// Gets or sets the city.
                /// </summary>
                public string city { get; set; }

                /// <summary>
                /// Gets or sets the zip code.
                /// </summary>
                public string zipCode { get; set; }
            }
        }

        /// <summary>
        /// Represents a request to check the availability of services from AT&amp;T.
        /// </summary>
        public class Att
        {
            /// <summary>
            /// Represents a prequalification request to AT&amp;T.
            /// </summary>
            [Serializable]
            public class AttPrequal
            {
                /// <summary>
                /// Gets or sets the external ID.
                /// </summary>
                public string externalId { get; set; }

                /// <summary>
                /// Gets or sets the list of sites.
                /// </summary>
                public List<Site> site { get; set; }
            }

            /// <summary>
            /// Represents a site for a prequalification request to AT&amp;T.
            /// </summary>
            [Serializable]
            public class Site
            {
                /// <summary>
                /// Gets or sets the ID.
                /// </summary>
                public string id { get; set; }

                /// <summary>
                /// Gets or sets the place.
                /// </summary>
                public Place place { get; set; }

                /// <summary>
                /// Gets or sets the list of services.
                /// </summary>
                public List<Service> service { get; set; }
            }

            /// <summary>
            /// Represents a place for a site in a prequalification request to AT&amp;T.
            /// </summary>
            [Serializable]
            public class Place
            {
                /// <summary>
                /// Gets or sets the location.
                /// </summary>
                public Location Location { get; set; }
            }

            /// <summary>
            /// Represents a location for a place in a site in a prequalification request to AT&amp;T.
            /// </summary>
            [Serializable]
            public class Location
            {
                /// <summary>
                /// Gets or sets the location options.
                /// </summary>
                public LocationOptions LocationOptions { get; set; }
            }

            /// <summary>
            /// Represents the location options for a location in a place in a site in a prequalification request to AT&amp;T.
            /// </summary>
            [Serializable]
            public class LocationOptions
            {
                /// <summary>
                /// Gets or sets the unfielded address.
                /// </summary>
                public UnfieldedAddress UnfieldedAddress { get; set; }
            }

            /// <summary>
            /// Represents an unfielded address for the location options in a location in a place in a site in a prequalification request to AT&amp;T.
            /// </summary>
            [Serializable]
            public class UnfieldedAddress
            {
                /// <summary>
                /// Gets or sets the address line.
                /// </summary>
                public string addressLine { get; set; }

                /// <summary>
                /// Gets or sets the city.
                /// </summary>
                public string city { get; set; }

                /// <summary>
                /// Gets or sets the postal code.
                /// </summary>
                public string postalCode { get; set; }

                /// <summary>
                /// Gets or sets the state.
                /// </summary>
                public string state { get; set; }
            }

            /// <summary>
            /// Represents a service for a site in a prequalification request to AT&amp;T.
            /// </summary>
            [Serializable]
            public class Service
            {
                /// <summary>
                /// Gets or sets the ID.
                /// </summary>
                public string id { get; set; }
            }
        }

        /// <summary>
        /// Represents a request to check the availability of services from Windstream.
        /// </summary>
        public class Windstream
        {
            /// <summary>
            /// Represents a request to Windstream.
            /// </summary>
            [Serializable]
            public class WindstreamRequest
            {
                /// <summary>
                /// Gets or sets the user info.
                /// </summary>
                [JsonProperty("userInfo")]
                public UserInfo UserInfo { get; set; }

                /// <summary>
                /// Gets or sets the address.
                /// </summary>
                [JsonProperty("address")]
                public Address Address { get; set; }

                /// <summary>
                /// Gets or sets the options.
                /// </summary>
                [JsonProperty("options")]
                public Options options { get; set; }
            }

            /// <summary>
            /// Represents the user info for a request to Windstream.
            /// </summary>
            [Serializable]
            public class UserInfo
            {
                /// <summary>
                /// Gets or sets the username.
                /// </summary>
                [JsonProperty("username")]
                public string Username { get; set; }

                /// <summary>
                /// Gets or sets the password.
                /// </summary>
                [JsonProperty("password")]
                public string Password { get; set; }
            }

            /// <summary>
            /// Represents the address for a request to Windstream.
            /// </summary>
            [Serializable]
            public class Address
            {
                /// <summary>
                /// Gets or sets the address line.
                /// </summary>
                [JsonProperty("addressLine")]
                public string AddressLine { get; set; }

                /// <summary>
                /// Gets or sets the city.
                /// </summary>
                [JsonProperty("city")]
                public string City { get; set; }

                /// <summary>
                /// Gets or sets the state.
                /// </summary>
                [JsonProperty("state")]
                public string State { get; set; }

                /// <summary>
                /// Gets or sets the zip code.
                /// </summary>
                [JsonProperty("zip")]
                public string Zip { get; set; }
            }

            /// <summary>
            /// Represents the options for a request to Windstream.
            /// </summary>
            [Serializable]
            public class Options
            {
                /// <summary>
                /// Gets or sets the modem rental option.
                /// </summary>
                [JsonProperty("modem_rental")]
                public string Modem_rental { get; set; }

                /// <summary>
                /// Gets or sets the static IPs option.
                /// </summary>
                [JsonProperty("static_ips")]
                public string Static_ips { get; set; }

                /// <summary>
                /// Gets or sets the bandwidth needed.
                /// </summary>
                [JsonProperty("bandwidth_needed")]
                public string Bandwidth_needed { get; set; }
            }
        }
    }
}