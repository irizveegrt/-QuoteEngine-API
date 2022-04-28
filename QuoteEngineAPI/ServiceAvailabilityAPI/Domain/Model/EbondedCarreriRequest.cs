using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Models
{
    public class EbondedCarreriRequest
    {
        

        public class ComcastRequest
        {
            string address1 { get; set; }
            string address2 { get; set; }
            string city { get; set; }
            string state { get; set; }
            string zip { get; set; }

        }

    }
}
