using System;
using System.Collections.Generic;

namespace StandardAddress.Model
{
    public partial class ResponseAddress
    {
        public string requestRefernce { get; set; }
        public ICollection<StandardAddressResponse> Addresses { get; set; }
    }
    public class StandardAddressResponse
    {
        public string RecordID { get; set; }
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }

        public string City { get; set; }
        public string State { get; set; }

        public string PostalCode { get; set; }

        public string Results { get; set; }
        public string MelissaAddressKey { get; set; }
        public string AddressHouseNumber { get; set; }
        public string AddressStreetName { get; set; }
        public string AddressStreetSuffix { get; set; }
        public string AddressPreDirection { get; set; }
        public string AddressPostDirection { get; set; }
        public string AddressSuiteName { get; set; }
        public string AddressSuiteNumber { get; set; }
        public string AddressExtras { get; set; }
    }


}
