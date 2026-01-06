using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DomainQE.Configuration
{
    /// <summary>
    /// The ServerConfiguration class is used to store configuration details for a server.
    /// </summary>
    /// <remarks>
    /// This class contains properties for the server's address URL, service availability URL, base URL, service route, authentication route, grant type, username, password, client ID, client secret, SF origin, and quote submission route.
    /// It also contains properties for three different environments, each with their own name, base URL, username, password, client ID, and client secret.
    /// </remarks>
    public class ServerConfiguration
    {
        /// <summary>
        /// Initializes a new instance of the ServerConfiguration class.
        /// </summary>
        public ServerConfiguration()
        {
        }

        /// <summary>
        /// Gets or sets the server's address URL.
        /// </summary>
        public string AddressUrl { get; set; }

        /// <summary>
        /// Gets or sets the server's service availability URL.
        /// </summary>
        public string ServiceAvailabilityUrl { get; set; }

        /// <summary>
        /// Gets or sets the server's base URL.
        /// </summary>
        public string BaseUrl { get; set; }

        /// <summary>
        /// Gets or sets the server's service route.
        /// </summary>
        public string ServiceRoute { get; set; }

        /// <summary>
        /// Gets or sets the server's authentication route.
        /// </summary>
        public string AuthRoute { get; set; }

        /// <summary>
        /// Gets or sets the server's grant type.
        /// </summary>
        public string GrantType { get; set; }

        /// <summary>
        /// Gets or sets the server's username.
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Gets or sets the server's password.
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// Gets or sets the server's client ID.
        /// </summary>
        public string ClientID { get; set; }

        /// <summary>
        /// Gets or sets the server's client secret.
        /// </summary>
        public string ClientSecret { get; set; }

        /// <summary>
        /// Gets or sets the server's SF origin.
        /// </summary>
        public string SFOrigin { get; set; }

        /// <summary>
        /// Gets or sets the server's quote submission route.
        /// </summary>
        public string QuoteSubmissionRoute { get; set; }

        /// <summary>
        /// The route in SF to submit the status of a quote after sending all batches to A3
        /// </summary>
        public string QuoteStatusRoute {  get ; set; }

        /// <summary>
        /// Gets or sets the name of the first environment.
        /// </summary>
        public string Env1_Name { get; set; }

        /// <summary>
        /// Gets or sets the base URL of the first environment.
        /// </summary>
        public string Env1_BaseUrl { get; set; }

        /// <summary>
        /// Gets or sets the username of the first environment.
        /// </summary>
        public string Env1_Username { get; set; }

        /// <summary>
        /// Gets or sets the password of the first environment.
        /// </summary>
        public string Env1_Password { get; set; }

        /// <summary>
        /// Gets or sets the client ID of the first environment.
        /// </summary>
        public string Env1_ClientID { get; set; }

        /// <summary>
        /// Gets or sets the client secret of the first environment.
        /// </summary>
        public string Env1_ClientSecret { get; set; }

        /// <summary>
        /// Gets or sets the name of the second environment.
        /// </summary>
        public string Env2_Name { get; set; }

        /// <summary>
        /// Gets or sets the base URL of the second environment.
        /// </summary>
        public string Env2_BaseUrl { get; set; }

        /// <summary>
        /// Gets or sets the username of the second environment.
        /// </summary>
        public string Env2_Username { get; set; }

        /// <summary>
        /// Gets or sets the password of the second environment.
        /// </summary>
        public string Env2_Password { get; set; }

        /// <summary>
        /// Gets or sets the client ID of the second environment.
        /// </summary>
        public string Env2_ClientID { get; set; }

        /// <summary>
        /// Gets or sets the client secret of the second environment.
        /// </summary>
        public string Env2_ClientSecret { get; set; }

        /// <summary>
        /// Gets or sets the name of the third environment.
        /// </summary>
        public string Env3_Name { get; set; }

        /// <summary>
        /// Gets or sets the base URL of the third environment.
        /// </summary>
        public string Env3_BaseUrl { get; set; }

        /// <summary>
        /// Gets or sets the username of the third environment.
        /// </summary>
        public string Env3_Username { get; set; }

        /// <summary>
        /// Gets or sets the password of the third environment.
        /// </summary>
        public string Env3_Password { get; set; }

        /// <summary>
        /// Gets or sets the client ID of the third environment.
        /// </summary>
        public string Env3_ClientID { get; set; }

        /// <summary>
        /// Gets or sets the client secret of the third environment.
        /// </summary>
        public string Env3_ClientSecret { get; set; }

        //
        /// <summary>
        /// Gets or sets the name of the fourth environment.
        /// </summary>
        public string Env4_Name { get; set; }

        /// <summary>
        /// Gets or sets the base URL of the fourth environment.
        /// </summary>
        public string Env4_BaseUrl { get; set; }

        /// <summary>
        /// Gets or sets the username of the fourth environment.
        /// </summary>
        public string Env4_Username { get; set; }

        /// <summary>
        /// Gets or sets the password of the fourth environment.
        /// </summary>
        public string Env4_Password { get; set; }

        /// <summary>
        /// Gets or sets the client ID of the fourth environment.
        /// </summary>
        public string Env4_ClientID { get; set; }

        /// <summary>
        /// Gets or sets the client secret of the fourth environment.
        /// </summary>
        public string Env4_ClientSecret { get; set; }

        /// <summary>
        /// Config class for Elastic APM
        /// </summary>
        public ElasticAPM ElastAPMConfig { get; set; }

        public CPSConfig CPSAPIConfig { get; set; }

        /// <summary>
        /// The configuration for the Redis connection
        /// </summary>
        public RedisAPIConfig RedisConfig { get; set; }

        /// <summary>
        /// Class for Elastic Application Performance Metrics configuration to send metrics to Elastic
        /// </summary>
        public class ElasticAPM
        {
            /// <summary>
            /// The name of the service to be tagged in Elastic, IE: QE-ServiceAvailability-API
            /// </summary>
            public string ServiceName { get; set; }

            /// <summary>
            /// Secret token for the APM Agent to use to authenticate
            /// </summary>
            public string SecretToken { get; set; }

            /// <summary>
            /// Elastic endpoint URL for the APM Agent
            /// </summary>
            public string ServerUrl { get; set; }

            /// <summary>
            /// UAT, Prod etc.
            /// </summary>
            public string Environment { get; set; }
        }

        public class CPSConfig
        {
            public string BaseUrl { get; set; }

            public string UtilitiesRoute { get; set; }

            public string VoCRoute { get; set; }

            public string CircuitSpeedRoute { get; set; }

            public bool SaveRequestResponse { get; set; }
        }

        /// <summary>
        /// The specific config to connect to the Redis API
        /// </summary>
        public class RedisAPIConfig
        {
            /// <summary>
            /// URL to reach Redis
            /// </summary>
            public string Url { get; set; }

            /// <summary>
            /// Username for Auth
            /// </summary>
            public string User { get; set; }

            /// <summary>
            /// Password for Auth
            /// </summary>
            public string Password { get; set; }

            public bool Enabled { get; set; }
        }
    }
}