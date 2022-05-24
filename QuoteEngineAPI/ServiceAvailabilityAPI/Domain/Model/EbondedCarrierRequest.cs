using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
                public Site site { get; set; }
            }

            [Serializable]
            public class Site
            {
                public string id { get; set; }
                public LocationOptions location { get; set; }
                public Service service { get; set; }
            }

            [Serializable]
            public class Service
            {
                 public string id { get; set; }
            }

            [Serializable]
            public class LocationOptions
            {      
                public string addressLine { get; set; }
                public string city { get; set; }
                public string state { get; set; }
                public string zipCode { get; set; }
                public string unitValue { get; set; }
                public string structureValue { get; set; }
                public string levelValue { get; set; }

            }
        }
   
    }
}
