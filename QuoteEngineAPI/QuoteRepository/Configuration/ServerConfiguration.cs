using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DomainQE.Configuration
{
    public class ServerConfiguration
    {
        public ServerConfiguration()
        {
        }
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

        public string Env1_Name { get; set; }
        public string Env1_BaseUrl { get; set; }
        public string Env1_Username { get; set; }
        public string Env1_Password { get; set; }
        public string Env1_ClientID { get; set; }
        public string Env1_ClientSecret { get; set; }

        public string Env2_Name { get; set; }
        public string Env2_BaseUrl { get; set; }
        public string Env2_Username { get; set; }
        public string Env2_Password { get; set; }
        public string Env2_ClientID { get; set; }
        public string Env2_ClientSecret { get; set; }

        public string Env3_Name { get; set; }
        public string Env3_BaseUrl { get; set; }
        public string Env3_Username { get; set; }
        public string Env3_Password { get; set; }
        public string Env3_ClientID { get; set; }
        public string Env3_ClientSecret { get; set; }


    }

    
   
}
