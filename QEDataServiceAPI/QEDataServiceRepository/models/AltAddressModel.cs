using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QEDataServiceRepository.Models
{
    public class AltAddressRequest
    {
    public string ExternalQuoteLocationProductID { get; set; }
    }

    public class AltAddressModel
    {
        public string Address { get; set; }
        public string houseNumber { get; set; }
        public string houseNumberSuffix { get; set; }
        public string streetPrefix { get; set; }
        public string streetName { get; set; }
        public string streetSuffix { get; set; }
        public string Thoroughfare { get; set; }
        public string unitType { get; set; }
        public string unitValue { get; set; }
        public string elevationType { get; set; }
        public string elevationValue { get; set; }
        public string structureType { get; set; }
        public string structureValue { get; set; }
        public string rangeStartNumber { get; set; }
        public string rangeEndNumber { get; set; }
        public string rangeSideType { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string ZipCode { get; set; }

    }
}
