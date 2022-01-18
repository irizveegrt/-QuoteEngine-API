using System;
using System.Collections.Generic;

namespace StandardAddress.Model
{
    public class StandardAddressResponse
    {
        public string RecordID { get; set; }
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }

        public string City { get; set; }
        public string State { get; set; }

        public string PostalCode { get; set; }

        public string Results { get; set; }
    }


}
