using System;
using System.Collections.Generic;
using Newtonsoft.Json;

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

            /// <summary>
            /// Represents a prequalification request to Verizon.
            /// </summary>
            [Serializable]
            public class V2PrequalRequest
            {
                /// <summary>
                /// Gets or sets the message ID.
                /// </summary>
                public string messageId { get; set; }

                /// <summary>
                /// Gets or sets the company code.
                /// </summary>
                /// <value>B2B</value>
                public string originIndicator { get; set; }

                /// <summary>
                /// External ID for Verizon request/response tracking
                /// </summary>
                public string externalId { get; set; }

                public string apiVersion = "202504";

                [JsonProperty("@baseType")]
                public string baseType = "ProductOfferingQualification";

                [JsonProperty("@type")]
                public string type = "ProductOfferingQualification";

                [JsonProperty("@schemaLocation")]
                public string schemaLocation = "ProductOfferingQualification";

                /// <summary>
                /// Gets or sets the interaction date.
                /// </summary>
                public string productOfferingQualificationDate { get; set; }

                /// <summary>
                /// Description of the Verizon Request
                /// </summary>
                /// <value>ProductOfferingQualification for FTTI</value>
                public string description { get; set; }

                public List<V2ProductOfferingQualificationItem> productOfferingQualificationItem { get; set; }

                /// <summary>
                /// Related Party, IE Granite
                /// </summary>
                public List<RelatedParty> relatedParty { get; set; }
            }

            [Serializable]
            public class V2ProductOfferingQualificationItem
            {
                public string id { get; set; }

                public V2Product product { get; set; }

                public V2ProductOffering productOffering { get; set; }
            }

            [Serializable]
            public class V2Product
            {
                public string id { get; set; }

                public string name { get; set; }

                public List<V2Place> place { get; set; }
            }

            [Serializable]
            public class V2Place
            {
                public string role { get; set; }

                public V2AddressInput geographicAddress { get; set; }
            }

            /// <summary>
            /// Represents the input address for a prequalification request to Verizon.
            /// </summary>
            [Serializable]
            public class V2AddressInput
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

                public List<GeographicSubLocationAddress> geographicSubAddress { get; set; }

                public class GeographicSubLocationAddress
                {
                    /// <summary>
                    /// Sub Location Address ID
                    /// </summary>
                    public string addressId { get; set; }

                    /// <summary>
                    /// Gets or sets the unit type.
                    /// </summary>
                    public string subUnitType { get; set; }

                    /// <summary>
                    /// Gets or sets the unit value.
                    /// </summary>
                    public string subUnitValue { get; set; }

                    /// <summary>
                    /// Gets or sets the elevation type.
                    /// </summary>
                    public string levelType { get; set; }

                    /// <summary>
                    /// Gets or sets the elevation value.
                    /// </summary>
                    public string levelNumber { get; set; }

                    /// <summary>
                    /// Gets or sets the structure type.
                    /// </summary>
                    public string structureType { get; set; }

                    /// <summary>
                    /// Gets or sets the structure value.
                    /// </summary>
                    public string structureValue { get; set; }
                }                

                /// <summary>
                /// Gets or sets the city.
                /// </summary>
                public string city { get; set; }

                /// <summary>
                /// Gets or sets the zip code.
                /// </summary>
                public string zipCode { get; set; }

                public string country { get; set; }

                public string stateOrProvince { get; set; }
            }

            [Serializable]
            public class V2ProductOffering
            {
                /// <summary>
                /// ID of the Verizon V2 Product Offering
                /// </summary>
                /// <value>PRO_BRO_FTTI</value>
                public string id { get; set; }

                /// <summary>
                /// Name of the Verizon V2 Product Offering
                /// </summary>
                /// <value>Fiber to the Internet (FTTI)</value>
                public string name { get; set; }
            }

            /// <summary>
            /// The Company related information specific to Granite
            /// </summary>
            [Serializable]
            public class RelatedParty
            {
                /// <summary>
                /// ID of the related Company: GIM
                /// </summary>
                public string id { get; set; }

                /// <summary>
                /// Granite
                /// </summary>
                public string name { get; set; }

                /// <summary>
                /// Company or Acna
                /// </summary>
                public string role { get; set; }
            }

            /// <summary>
            /// Represents a prequalification request for FWA to Verizon.
            /// </summary>
            [Serializable]
            public class FWAPrequalRequest
            {
                /// <summary>
                /// Message ID for the Verizon Request
                /// </summary>
                public string messageId { get; set; }

                /// <summary>
                /// External ID - Granite Quote Location Product ID
                /// </summary>
                public string externalId { get; set; }

                /// <summary>
                /// The Date Time of the Product Offering Qualification Request
                /// </summary>
                public string productOfferingQualificationDateTime { get; set; }

                /// <summary>
                /// Qualification for WIRELESSACCESS Product Offering
                /// </summary>
                public string description { get; set; }

                /// <summary>
                /// True will tell the Verizon API to specifiy why an offering is unavailable
                /// </summary>
                public bool provideUnavailabilityReason { get; set; }

                /// <summary>
                /// The Network and Location Inputs for the Verizon FWA API Request
                /// </summary>
                public ProductOfferingQualificationItem productOfferingQualificationItem { get; set; }

                /// <summary>
                /// The Company related info specific to Granite
                /// </summary>
                public List<RelatedParty> relatedParty { get; set; }

                /// <summary>
                /// B2B
                /// </summary>
                public string originIndicator { get; set; }

                /// <summary>
                /// The product information, IE: FWA
                /// </summary>
                public Product product { get; set; }

                /// <summary>
                /// Wrapper class for the type of product network and location qualification inputs
                /// </summary>
                [Serializable]
                public class ProductOfferingQualificationItem
                {
                    public ProductOffering productOffering { get; set; }

                    /// <summary>
                    ///
                    /// </summary>
                    [Serializable]
                    public class ProductOffering
                    {
                        /// <summary>
                        /// The Product Name: FWA
                        /// </summary>
                        public string name { get; set; }

                        /// <summary>
                        /// List of Place/Locations to send to Verizon FWA for prequalification
                        /// </summary>
                        public List<Place> place { get; set; }

                        /// <summary>
                        /// The Place/Location class containing address info etc
                        /// </summary>
                        [Serializable]
                        public class Place
                        {
                            /// <summary>
                            /// installationAddress
                            /// </summary>
                            public string role { get; set; }

                            /// <summary>
                            /// Contains the address information etc
                            /// </summary>
                            public GeographicAddress geographicAddress { get; set; }

                            /// <summary>
                            /// Standardized Address on one line IE: 61 Siberts Old River Road, Avery, Idaho 83802
                            /// </summary>
                            public string uspsAddress { get; set; }

                            /// <summary>
                            /// Class containg the geographic address info, house number, streen name etc.
                            /// </summary>
                            [Serializable]
                            public class GeographicAddress
                            {
                                /// <summary>
                                ///
                                /// </summary>
                                public string newAddress { get; set; }

                                /// <summary>
                                /// The street/house number IE: 35
                                /// </summary>
                                public string houseNumber { get; set; }

                                /// <summary>
                                /// Name of the street IE: Maple
                                /// </summary>
                                public string streetName { get; set; }

                                /// <summary>
                                /// The type of thoroughfare IE: RD, AVE, ST, PKWY etc.
                                /// </summary>
                                public string thoroughfare { get; set; }

                                /// <summary>
                                ///
                                /// </summary>
                                public List<GeographicSubAddress> geographicSubAddress { get; set; }

                                /// <summary>
                                /// The city for the address IE: Boston
                                /// </summary>
                                public string city { get; set; }

                                /// <summary>
                                /// State or Provincal Code IE: MA, BC etc
                                /// </summary>
                                public string stateOrProvince { get; set; }

                                /// <summary>
                                /// The Zip or Postal Code
                                /// </summary>
                                public string zipCode { get; set; }

                                /// <summary>
                                /// USA or CA
                                /// </summary>
                                public string country { get; set; }

                                /// <summary>
                                /// Sub address info like STE or BLDING info etc
                                /// </summary>
                                [Serializable]
                                public class GeographicSubAddress
                                {
                                    public string addressId { get; set; }
                                    public string subUnitType { get; set; }
                                    public string subUnitValue { get; set; }
                                    public string levelType { get; set; }
                                    public string levelNumber { get; set; }
                                    public string structureType { get; set; }
                                    public string structureValue { get; set; }
                                }
                            }
                        }
                    }
                }

                /// <summary>
                /// The Product wrapper class with ID and Name
                /// </summary>
                [Serializable]
                public class Product
                {
                    /// <summary>
                    /// FWA
                    /// </summary>
                    public string id { get; set; }

                    /// <summary>
                    /// FWA
                    /// </summary>
                    public string name { get; set; }
                }
            }
        }

        public class ATTV2WholesaleRequest
        {
            [Serializable]
            public class PrequalRequest
            {
                public string requestId { get; set; }

                [JsonProperty("channel")]
                public const string channel = "Wholesale";

                [JsonProperty("requestedProduct")]
                public static readonly List<string> requestedProduct = new List<string> { "IPBB", "HSIAE" };

                public List<PrequalAddressRequest> addresses { get; set; }

                public PrequalRequest()
                {
                    addresses = new List<PrequalAddressRequest>();
                }
            }

            [Serializable]
            public class PrequalAddressRequest
            {
                public string addresssName { get; set; }

                public string address { get; set; }

                public string city { get; set; }

                public string state { get; set; }

                public string zip { get; set; }

                public int order { get; set; }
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
