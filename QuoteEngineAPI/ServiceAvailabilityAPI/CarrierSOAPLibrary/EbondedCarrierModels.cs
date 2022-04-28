using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CarrierSOAPLibrary
{
   public class EbondedCarrierModels
    {

        public class ComcastRequest
        {
           public string address1 { get; set; }
           public string address2 { get; set; }
           public string city { get; set; }
           public string state { get; set; }
           public string zip { get; set; }

        }
    }
}
