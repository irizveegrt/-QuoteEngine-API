using System;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace ServiceAvailabilityAPI.Models
{
    public class EbondedCarrierRequest
    {
        public class Verizon
        {
            //Verion Rest Request
            [Serializable]
            public class PrequalRequest //: AddressValidationRequest
            {
                public string messageId { get; set; }
                public string interactionDate { get; set; }
                public string companyCode { get; set; }
                public string stateOrProvince { get; set; }
                public string workingTelephoneNumber { get; set; }
                public AddressInput address { get; set; }
            }

            [Serializable]
            public class AddressInput //: AddressDetails
            {
                public string addressId { get; set; }
                public string houseNumber { get; set; }
                public string houseNumberSuffix { get; set; }
                public string streetPrefix { get; set; }
                public string streetName { get; set; }
                public string streetSuffix { get; set; }
                public string thoroughfare { get; set; }
                public string unitType { get; set; }
                public string unitValue { get; set; }
                public string elevationType { get; set; }
                public string elevationValue { get; set; }
                public string structureType { get; set; }
                public string structureValue { get; set; }
                public string city { get; set; }
                public string zipCode { get; set; }
            }
        }
        public class Att
        {

            [Serializable]
            public class AttPrequal
            {
                public string externalId { get; set; }
                public List<Site> site { get; set; }
            }

            [Serializable]
            public class Site
            {
                public string id { get; set; }
                public Place place { get; set; }
                public List<Service> service { get; set; }
            }
            [Serializable]
            public class Place
            {
                public Location Location { get; set; }
            }
            [Serializable]
            public class Location
            {
                public LocationOptions LocationOptions { get; set; }
            }
            [Serializable]
            public class LocationOptions
            {
                public UnfieldedAddress UnfieldedAddress { get; set; }
            }

            [Serializable]
            public class UnfieldedAddress
            {
                public string addressLine { get; set; }
                public string city { get; set; }
                public string postalCode { get; set; }
                public string state { get; set; }

            }
            [Serializable]
            public class Service
            {
                public string id { get; set; }
            }
        }

        public class Windstream
        {
            [Serializable]
            public class WindstreamRequest
            {
                [JsonProperty("userInfo")]
                public UserInfo UserInfo { get; set; }

                [JsonProperty("address")]
                public Address Address { get; set; }


                [JsonProperty("options")]
                public Options options { get; set; }
            }

            [Serializable]
            public class UserInfo
            {
                [JsonProperty("username")]
                public string Username { get; set; }

                [JsonProperty("password")]
                public string Password { get; set; }

            }

            [Serializable]
            public class Address
            {
                [JsonProperty("addressLine")]
                public string AddressLine { get; set; }

                [JsonProperty("city")]
                public string City { get; set; }

                [JsonProperty("state")]
                public string State { get; set; }

                [JsonProperty("zip")]
                public string Zip { get; set; }

            }

            [Serializable]
            public class Options
            {
                [JsonProperty("modem_rental")]
                public string Modem_rental { get; set; }

                [JsonProperty("static_ips")]
                public string Static_ips { get; set; }

                [JsonProperty("bandwidth_needed")]
                public string Bandwidth_needed { get; set; }

            }

        }
    }
}
