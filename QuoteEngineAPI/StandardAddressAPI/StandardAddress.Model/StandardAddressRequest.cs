using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StandardAddress.Model
{
    public partial class RequestAddress
    {
        public string requestRefernce { get; set; }
        public ICollection<Address> Addresses { get; set; }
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
