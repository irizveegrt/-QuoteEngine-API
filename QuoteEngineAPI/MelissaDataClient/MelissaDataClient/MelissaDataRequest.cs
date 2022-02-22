using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MelissaDataClient
{
    public class Address
    {
        public string RecordID { get; set; }
        public string AddressLine1 { get; set; }

        public string AddressLine2 { get; set; }

        public string City { get; set; }
        public string State { get; set; }

        public string PostalCode { get; set; }
    }


    public class MelisaDataRequest
    {
        public string CustomerID = "105119878"; //Default Granite Customer License Key
        public string TransmissionReference = "";//"RequestID";
        public string Format = "JSON";
        public string Actions = "Check";

        public Address[] Records = new Address[] { new Address() };
    }

    public class RequestAddress
    {
        public string requestRefernce { get; set; }
        public Address[] addresses { get; set; }


    }

}
