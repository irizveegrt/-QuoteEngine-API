using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StandardAddress.Model
{
    public class MelisaDataRequest
    {
        public string CustomerID = "105119878"; //Default Granite Customer License Key
        public string TransmissionReference = "";//"RequestID";
        public string Format = "JSON";
        public string Actions = "Check";

        public Address[] Records = new Address[] { new Address() };
    }

    public partial class RequestAddress
    {
        public string requestRefernce { get; set; }
        public List<Address> Addresses { get; set; }
    }
    public partial class RequestTestAddress
    {
        public string pathForRawForwarding { get; set; }
        public bool FollowRedirects { get; set; }
        public bool ThrowOnAnyError  {get;set;}
        public string Timeout { get; set; }
        public string proxyUrl { get; set; }
        public string melissaDataUrl { get; set; }
        public string requestRefernce { get; set; }
        public List<Address> Addresses { get; set; }
    }
    public partial class Address
    {
        public string RecordID { get; set; }

        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }

        public string City { get; set; }

        public string State { get; set; }

        public string PostalCode { get; set; }


    }
}
