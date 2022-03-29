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

        public NetworkIntelligenceApiV6 NetworkIntelligenceApiV6Config { get; set; }
        public class NetworkIntelligenceApiV6
        {
            public string BaseUrl { get; set; }
            public string PrimaryKey { get; set; }
            public string SecondaryKey { get; set; }
        }

        public NetworkIntelligenceApiV6 ConnectedWorldBuildingSilverConfig { get; set; }

        public PIMAPI PIMAPIConfig { get; set; }
        public class PIMAPI
        {
            public string PimAuthUrl { get; set; }
            public string PimBaseUrl { get; set; }
            public string PimClientID { get; set; }
            public string PimClientSecret { get; set; }
        }
        
    }
    //PIM
    
}
