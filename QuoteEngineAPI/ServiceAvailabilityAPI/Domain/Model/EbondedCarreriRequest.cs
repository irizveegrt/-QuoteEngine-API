using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Models
{
    public class EbondedCarreriRequest
    {
        
        //Verion Rest Request
        public class Verizon
        {
            public string messageId { get; set; }
            public string interactionDate { get; set; }
            public string companyCode { get; set; }
            public string stateOrProvince { get; set; }
            public string workingTelephoneNumber { get; set; }
            public Address address  { get; set; }

            public class Address
            {
                public string addressId { get; set; }
                public string houseNumber { get; set; }
                public string houseNumberSuffix { get; set; }
                public string streetPrefix { get; set; }
                public string streetName { get; set; }
                public string streetSuffix { get; set; }
                public string horoughfare { get; set; }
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

    }
}
