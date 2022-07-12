using System;
using Newtonsoft.Json;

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
                public QualRequest qualRequest { get; set; }
            }

            [Serializable]
            public class Location
            {
                public string addressLine { get; set; }
                public string city { get; set; }
                public string state { get; set; }
                public string zipCode { get; set; }
                public string unitValue { get; set; }
                public string structureValue { get; set; }
                public string levelValue { get; set; }

            }

            [Serializable]
            public class QualRequest
            {
                public Location location { get; set; }
                public string phoneNumber { get; set; }
                public string siteName { get; set; }
            }

        }

        public  class Windstream
        {
            [Serializable]
            public class WindstreamRequest
            {
                [JsonProperty("userInfo")]
                public UserInfo UserInfo { get; set; }

                [JsonProperty("address")]
                public Address Address { get; set; }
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


        }
    }
}
