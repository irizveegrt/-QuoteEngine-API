using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DomainQE.Configuration
{
    public class ServerConfiguration
    {  
        public string AddressUrl { get; set; }
        public string ServiceAvailabilityUrl { get; set; }
        public string BaseUrl { get; set; }
        public string ServiceRoute { get; set; }
        public string AuthRoute { get; set; }
        public string GrantType { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string ClientID { get; set; }
        public string ClientSecret { get; set; }
        public string SFOrigin { get; set; }
        public string QuoteSubmissionRoute { get; set; }
    }
}
