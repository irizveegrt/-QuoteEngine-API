using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Domain.Configuration
{
    public class ServerConfiguration
    {
        //public string PartnerAPILinkUrl { get; set; }
        public string MasterStreamAPIUrl { get; set; }
        public string token1 { get; set; }
        public string tokenSecret1 { get; set; }
        public string token2 { get; set; }
        public string tokenSecret2 { get; set; }

        //PIM
        public string PimAuthUrl { get; set; }
        public string PimBaseUrl { get; set; }
        public string PimClientID { get; set; }
        public string PimClientSecret { get; set; }

    }
}
