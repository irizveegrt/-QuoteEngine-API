
using System;

namespace Domain.Configuration
{
    /// <summary>
    /// The ServerConfiguration class is used to set and get the server configuration details for the Quoting Engine.
    /// </summary>
    public class ServerConfiguration
    {
        /// <summary>
        /// Gets or sets the URL of the Quoting Engine.
        /// </summary>
        /// <value>
        /// A string representing the URL of the Quoting Engine.
        /// </value>
        public string QEUrl { get; set; }

        /// <summary>
        /// Gets or sets the URL of the MasterStream API.
        /// </summary>
        /// <value>
        /// A string representing the URL of the MasterStream API.
        /// </value>
        public string MasterStreamAPIUrl { get; set; }

        /// <summary>
        /// Gets or sets the first token for authentication.
        /// </summary>
        /// <value>
        /// A string representing the first token for authentication.
        /// </value>
        public string token1 { get; set; }

        /// <summary>
        /// Gets or sets the secret of the first token for authentication.
        /// </summary>
        /// <value>
        /// A string representing the secret of the first token for authentication.
        /// </value>
        public string tokenSecret1 { get; set; }

        /// <summary>
        /// Gets or sets the second token for authentication.
        /// </summary>
        /// <value>
        /// A string representing the second token for authentication.
        /// </value>
        public string token2 { get; set; }

        /// <summary>
        /// Gets or sets the secret of the second token for authentication.
        /// </summary>
        /// <value>
        /// A string representing the secret of the second token for authentication.
        /// </value>
        public string tokenSecret2 { get; set; }

        /// <summary>
        /// Gets or sets the configuration for the ExchangeAPI.
        /// </summary>
        /// <value>
        /// The configuration for the ExchangeAPI.
        /// </value>
        public ExchangeAPI ExchangeAPIConfig { get; set; }

        /// <summary>
        /// The configuration for the Redis connection
        /// </summary>
        public RedisAPIConfig RedisConfig { get; set; }

        /// <summary>
        /// Config class for Elastic APM
        /// </summary>
        public ElasticAPM ElastAPMConfig { get; set; }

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
            public string User {  get; set; }

            /// <summary>
            /// Password for Auth
            /// </summary>
            public string Password { get; set; }

            public bool Enabled { get; set; }
        }

        /// <summary>
        /// Represents the ExchangeAPI class which is used to interact with the external API.
        /// </summary>
        public class ExchangeAPI
        {
            /// <summary>
            /// Gets or sets the base URL of the API.
            /// </summary>
            /// <value>
            /// The base URL of the API.
            /// </value>
            public string BaseUrl { get; set; }

            /// <summary>
            /// Gets or sets the API key used for authentication.
            /// </summary>
            /// <value>
            /// The API key used for authentication.
            /// </value>
            public string APIKey { get; set; }
        }
        /// <summary>
        /// Gets or sets the configuration for the Network Intelligence API V6.
        /// </summary>
        /// <value>
        /// An object of type NetworkIntelligenceApiV6 representing the configuration for the Network Intelligence API V6.
        /// </value>
        public NetworkIntelligenceApiV6 NetworkIntelligenceApiV6Config { get; set; }

        /// <summary>
        /// Gets or sets the configuration for the Connected World Building Silver.
        /// </summary>
        /// <value>
        /// An object of type NetworkIntelligenceApiV6 representing the configuration for the Connected World Building Silver.
        /// </value>
        public NetworkIntelligenceApiV6 ConnectedWorldBuildingSilverConfig { get; set; }

        /// <summary>
        /// The NetworkIntelligenceApiV6 class is used to set and get the configuration details for the Network Intelligence API V6.
        /// </summary>
        public class NetworkIntelligenceApiV6
        {
            /// <summary>
            /// Gets or sets the base URL for the Network Intelligence API V6.
            /// </summary>
            /// <value>
            /// A string representing the base URL for the Network Intelligence API V6.
            /// </value>
            public string BaseUrl { get; set; }

            /// <summary>
            /// Gets or sets the primary key for the Network Intelligence API V6.
            /// </summary>
            /// <value>
            /// A string representing the primary key for the Network Intelligence API V6.
            /// </value>
            public string PrimaryKey { get; set; }

            /// <summary>
            /// Gets or sets the secondary key for the Network Intelligence API V6.
            /// </summary>
            /// <value>
            /// A string representing the secondary key for the Network Intelligence API V6.
            /// </value>
            public string SecondaryKey { get; set; }
        }

        /// <summary>
        /// Gets or sets the configuration for the PIM API.
        /// </summary>
        /// <value>
        /// An object of type PIMAPI representing the configuration for the PIM API.
        /// </value>
        public PIMAPI PIMAPIConfig { get; set; }

        /// <summary>
        /// The PIMAPI class is used to set and get the configuration details for the PIM API.
        /// </summary>
        public class PIMAPI
        {
            /// <summary>
            /// Gets or sets the authentication URL for the PIM API.
            /// </summary>
            /// <value>
            /// A string representing the authentication URL for the PIM API.
            /// </value>
            public string PimAuthUrl { get; set; }

            /// <summary>
            /// Gets or sets the base URL for the PIM API.
            /// </summary>
            /// <value>
            /// A string representing the base URL for the PIM API.
            /// </value>
            public string PimBaseUrl { get; set; }

            /// <summary>
            /// Gets or sets the client ID for the PIM API.
            /// </summary>
            /// <value>
            /// A string representing the client ID for the PIM API.
            /// </value>
            public string PimClientID { get; set; }

            /// <summary>
            /// Gets or sets the client secret for the PIM API.
            /// </summary>
            /// <value>
            /// A string representing the client secret for the PIM API.
            /// </value>
            public string PimClientSecret { get; set; }
        }

        /// <summary>
        /// Gets or sets the configuration for the CMS API.
        /// </summary>
        /// <value>
        /// An object of type CmsApi representing the configuration for the CMS API.
        /// </value>
        public CmsApi CmsApiConfig { get; set; }

        /// <summary>
        /// The CmsApi class is used to set and get the configuration details for the CMS API.
        /// </summary>
        public class CmsApi
        {
            /// <summary>
            /// Gets or sets the authentication URL for the CMS API.
            /// </summary>
            /// <value>
            /// A string representing the authentication URL for the CMS API.
            /// </value>
            public string CmsAuthUrl { get; set; }

            /// <summary>
            /// Gets or sets the base URL for the CMS API.
            /// </summary>
            /// <value>
            /// A string representing the base URL for the CMS API.
            /// </value>
            public string CmsBaseUrl { get; set; }

            /// <summary>
            /// Gets or sets the client ID for the CMS API.
            /// </summary>
            /// <value>
            /// A string representing the client ID for the CMS API.
            /// </value>
            public string CmsClientId { get; set; }

            /// <summary>
            /// Gets or sets the client secret for the CMS API.
            /// </summary>
            /// <value>
            /// A string representing the client secret for the CMS API.
            /// </value>
            public string CmsClientSecret { get; set; }
        }

        /// <summary>
        /// Gets or sets the configuration for the Comcast API.
        /// </summary>
        /// <value>
        /// An object of type ComastAPI representing the configuration for the Comcast API.
        /// </value>
        public ComcastAPI ComcastAPIConfig { get; set; }

        /// <summary>
        /// The ComastAPI class is used to set and get the configuration details for the Comcast API.
        /// </summary>
        public class ComcastAPI
        {
            /// <summary>
            /// Gets or sets the authentication URL for the Comcast API.
            /// </summary>
            /// <value>
            /// A string representing the authentication URL for the Comcast API.
            /// </value>
            public string ApiUrl { get; set; }

            /// <summary>
            /// Gets or sets the authentication token for the Comcast API.
            /// </summary>
            /// <value>
            /// A string representing the authentication token for the Comcast API.
            /// </value>
            public string AuthToken { get; set; }

            /// <summary>
            /// Determines if the API outbound requests are Enabled, defaults to true.
            /// </summary>
            public bool Enabled { get; set; }
<<<<<<< HEAD
<<<<<<< HEAD
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)

            /// <summary>
            /// Determines last update done on this.
            /// </summary>
            public DateTime? LastUpdate { get; set; }
<<<<<<< HEAD
=======
>>>>>>> 5446584b (Adding logic to disable Ebonded Carrier APIs.)
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)
        }

        /// <summary>
        /// Gets or sets the configuration for the Verizon API.
        /// </summary>
        /// <value>
        /// An object of type VerizonAPI representing the configuration for the Verizon API.
        /// </value>
        public VerizonAPI VerizonAPIConfig { get; set; }

        /// <summary>
        /// Gets or sets the configuration for the Verizon V2 API.
        /// </summary>
        /// <value>
        /// An object of type VerizonAPI representing the configuration for the Verizon V2 API.
        /// </value>
        public VerizonAPI VerizonV2APIConfig { get; set; }

        /// <summary>
        /// For Verizon FWA (Wireless Broadband) prequalification
        /// </summary>
        public VerizonAPI VerizonFWAAPIConfig { get; set; }

        /// <summary>
        /// The VerizonAPI class is used to set and get the configuration details for the Verizon API.
        /// </summary>
        public class VerizonAPI
        {
            /// <summary>
            /// Gets or sets the API URL for the Verizon API.
            /// </summary>
            /// <value>
            /// A string representing the API URL for the Verizon API.
            /// </value>
            public string APIUrl { get; set; }

            /// <summary>
            /// Gets or sets the client certificate for the Verizon API.
            /// </summary>
            /// <value>
            /// A string representing the certificate name for the Verizon API.
            /// </value>
            public string CertName { get; set; }

            /// <summary>
            /// Gets or sets the apiKey for the Verizon API.
            /// </summary>
            /// <value>
            /// A string representing the apiKey for the Verizon API.
            /// </value>
            public string apiKey { get; set; }

            /// <summary>
            /// Gets or sets the authorization type for the Verizon API.
            /// </summary>
            /// <value>
            /// A string representing the authType for the Verizon API.
            /// </value>
            public string authType { get; set; }

            /// <summary>
            /// Determines if the API outbound requests are Enabled, defaults to true.
            /// </summary>
            public bool Enabled { get; set; }
<<<<<<< HEAD
<<<<<<< HEAD
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)

            /// <summary>
            /// Determines last update done on this.
            /// </summary>
            public DateTime? LastUpdate { get; set; }
<<<<<<< HEAD
=======
>>>>>>> 5446584b (Adding logic to disable Ebonded Carrier APIs.)
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)
        }

        /// <summary>
        /// The configuration settings for the Telus API
        /// </summary>
        public TelusAPI TelusAPIConfig { get; set; }

        /// <summary>
        /// The TelusAPI class is used to set and get the configuration details for the Telus API.
        /// </summary>
        public class TelusAPI
        {
            /// <summary>
            /// The certificate name from the appsettings for Telus
            /// </summary>
            public string CertName { get; set; }

            /// <summary>
            /// The API Key used for Authentication
            /// </summary>
            public string APIKey { get; set; }

            /// <summary>
            /// Telus Address API url
            /// </summary>
            public string AddressValidationUrl { get; set; }

            /// <summary>
            /// Telus Service Qualification API url
            /// </summary>
            public string ServiceQualificationUrl { get; set; }
        }

        /// <summary>
        /// Gets or sets the configuration for the AT&amp;T API.
        /// </summary>
        /// <value>
        /// An object of type AttAPI representing the configuration for the AT&amp;T API.
        /// </value>
        public AttAPI AttAPIConfig { get; set; }

        /// <summary>
        /// ATT V2 API Config
        /// </summary>
        public ATTV2API ATTV2APIConfig { get; set; }

        /// <summary>
        /// The AttAPI class is used to set and get the configuration details for the AT&amp;T API.
        /// </summary>
        public class AttAPI
        {
            /// <summary>
            /// Gets or sets the API URL for the AT&amp;T API.
            /// </summary>
            /// <value>
            /// A string representing the API URL for the AT&amp;T API.
            /// </value>
            public string APIUrl { get; set; }

            /// <summary>
            /// Gets or sets the token URL for the AT&amp;T API.
            /// </summary>
            /// <value>
            /// A string representing the token URL for the AT&amp;T API.
            /// </value>
            public string TokenUrl { get; set; }

            /// <summary>
            /// Gets or sets the client ID for the AT&amp;T API.
            /// </summary>
            /// <value>
            /// A string representing the client ID for the AT&amp;T API.
            /// </value>
            public string ClientId { get; set; }

            /// <summary>
            /// Gets or sets the client secret for the AT&amp;T API.
            /// </summary>
            /// <value>
            /// A string representing the client secret for the AT&amp;T API.
            /// </value>
            public string ClientSecret { get; set; }

            /// <summary>
            /// Gets or sets the scope for the AT&amp;T API.
            /// </summary>
            /// <value>
            /// A string representing the scope for the AT&amp;T API.
            /// </value>
            public string Scope { get; set; }

            /// <summary>
            /// Gets or sets the grant type for the AT&amp;T API.
            /// </summary>
            /// <value>
            /// A string representing the grant type for the AT&amp;T API.
            /// </value>
            public string GrantType { get; set; }
        }

        /// <summary>
        /// Values for the ATT V2 API
        /// </summary>
        public class ATTV2API
        {
            /// <summary>
            /// API Endpoint URL
            /// </summary>
            public string APIUrl { get; set; }

            /// <summary>
            /// The Client ID for ATT
            /// </summary>
            public string ClientId { get; set; }

            /// <summary>
            /// The Client Secret for ATT
            /// </summary>
            public string ClientSecret { get; set; }

            /// <summary>
            /// Source used in the request for Company/Application Tracking
            /// </summary>
            public string Source { get; set; }

            /// <summary>
            /// Determines if the API outbound requests are enabled
            /// </summary>
            public bool Enabled { get; set; }
<<<<<<< HEAD
<<<<<<< HEAD
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)

            /// <summary>
            /// Determines last update done on this.
            /// </summary>
            public DateTime? LastUpdate { get; set; }
<<<<<<< HEAD
=======
>>>>>>> 5446584b (Adding logic to disable Ebonded Carrier APIs.)
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)
        }

        /// <summary>
        /// Gets or sets the configuration for the Spectrum API.
        /// </summary>
        /// <value>
        /// An object of type SpectrumAPI representing the configuration for the Spectrum API.
        /// </value>
        public SpectrumAPI SpectrumAPIConfig { get; set; }

        /// <summary>
        /// The SpectrumAPI class is used to set and get the configuration details for the Spectrum API.
        /// </summary>
        public class SpectrumAPI
        {
            /// <summary>
            /// Gets or sets the API URL for the Spectrum API.
            /// </summary>
            /// <value>
            /// A string representing the API URL for the Spectrum API.
            /// </value>
            public string APIUrl { get; set; }

            /// <summary>
            /// Gets or sets the token URL for the Spectrum API.
            /// </summary>
            /// <value>
            /// A string representing the token URL for the Spectrum API.
            /// </value>
            public string TokenUrl { get; set; }

            /// <summary>
            /// Gets or sets the client ID for the Spectrum API.
            /// </summary>
            /// <value>
            /// A string representing the client ID for the Spectrum API.
            /// </value>
            public string ClientId { get; set; }

            /// <summary>
            /// Gets or sets the client password for the Spectrum API.
            /// </summary>
            /// <value>
            /// A string representing the client password for the Spectrum API.
            /// </value>
            public string ClientPwd { get; set; }

            /// <summary>
            /// Gets or sets the TokenClientId used for generating the token.
            /// </summary>
            /// <value>
            /// A string representing the TokenClientId used for generating the token.
            /// </value>
            public string TokenClientId { get; set; }

            /// <summary>
            /// Gets or sets the TokenClientPwd used for generating the token.
            /// </summary>
            /// <value>
            /// A string representing the TokenClientPwd used for generating the token.
            /// </value>
            public string TokenClientPwd { get; set; }

            /// <summary>
            /// Gets or sets the scope for the Spectrum API.
            /// </summary>
            /// <value>
            /// A string representing the scope for the Spectrum API.
            /// </value>
            public string Scope { get; set; }

            /// <summary>
            /// Gets or sets the grant type for the Spectrum API.
            /// </summary>
            /// <value>
            /// A string representing the grant type for the Spectrum API.
            /// </value>
            public string GrantType { get; set; }

            /// <summary>
            /// Gets or sets the TokenValidityInSeconds for the Spectrum API.
            /// </summary>
            /// <value>
            /// A int representing the TokenValidityInSeconds for the Spectrum API.
            /// </value>
            public int TokenValidityInSeconds { get; set; }

            /// <summary>
            /// Temporary enabled variable to turn on/off the Spectrum API while Granite/Spectrum sort out connectivity issues
            /// </summary>
            public bool Enabled { get; set; }

            /// <summary>
            /// Determines last update done on this.
            /// </summary>
            public DateTime? LastUpdate { get; set; }
        }

        /// <summary>
        /// Gets or sets the configuration for the Lumen API.
        /// </summary>
        /// <value>
        /// An object of type LumenAPI representing the configuration for the Lumen API.
        /// </value>
        public LumenAPI LumenAPIConfig { get; set; }

        /// <summary>
        /// The LumenAPI class is used to set and get the configuration details for the Lumen API.
        /// </summary>
        public class LumenAPI
        {
            /// <summary>
            /// Gets or sets the API URL for the Lumen API.
            /// </summary>
            /// <value>
            /// A string representing the API URL for the Lumen API.
            /// </value>
            public string APIUrl { get; set; }

            /// <summary>
            /// Gets or sets the token URL for the Lumen API.
            /// </summary>
            /// <value>
            /// A string representing the token URL for the Lumen API.
            /// </value>
            public string TokenUrl { get; set; }

            /// <summary>
            /// Gets or sets the client ID for the Lumen API.
            /// </summary>
            /// <value>
            /// A string representing the client ID for the Lumen API.
            /// </value>
            public string ClientId { get; set; }

            /// <summary>
            /// Gets or sets the client secret for the Lumen API.
            /// </summary>
            /// <value>
            /// A string representing the client secret for the Lumen API.
            /// </value>
            public string ClientSecret { get; set; }

            /// <summary>
            /// Gets or sets the grant type for the Lumen API.
            /// </summary>
            /// <value>
            /// A string representing the grant type for the Lumen API.
            /// </value>
            public string GrantType { get; set; }

            /// <summary>
            /// Determines if the outbound API requests are enabled
            /// </summary>
            public bool Enabled { get; set; }
<<<<<<< HEAD
<<<<<<< HEAD
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)

            /// <summary>
            /// Determines last update done on this.
            /// </summary>
            public DateTime? LastUpdate { get; set; }
<<<<<<< HEAD
=======
>>>>>>> 5446584b (Adding logic to disable Ebonded Carrier APIs.)
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)
        }

        /// <summary>
        /// Gets or sets the configuration for the Frontier API.
        /// </summary>
        /// <value>
        /// An object of type FrontierAPI representing the configuration for the Frontier API.
        /// </value>
        public FrontierAPI FrontierAPIConfig { get; set; }

        /// <summary>
        /// The FrontierAPI class is used to set and get the configuration details for the Frontier API.
        /// </summary>
        public class FrontierAPI
        {
            /// <summary>
            /// Gets or sets the API URL for the Frontier API.
            /// </summary>
            /// <value>
            /// A string representing the API URL for the Frontier API.
            /// </value>
            public string APIUrl { get; set; }

            /// <summary>
            /// Gets or sets the token URL for the Frontier API.
            /// </summary>
            /// <value>
            /// A string representing the token URL for the Frontier API.
            /// </value>
            public string TokenUrl { get; set; }

            /// <summary>
            /// Gets or sets the certificate name for the Frontier API.
            /// </summary>
            /// <value>
            /// A string representing the certificate name for the Frontier API.
            /// </value>
            public string CertName { get; set; }

            /// <summary>
            /// Determines if the API outbound requests are enabled
            /// </summary>
            public bool Enabled { get; set; }
<<<<<<< HEAD
<<<<<<< HEAD
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)

            /// <summary>
            /// Determines last update done on this.
            /// </summary>
            public DateTime? LastUpdate { get; set; }
<<<<<<< HEAD
=======
>>>>>>> 5446584b (Adding logic to disable Ebonded Carrier APIs.)
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)
        }
        

        /// <summary>
        /// Gets or sets the configuration for the Windstream API.
        /// </summary>
        /// <value>
        /// An object of type WindstreamAPI representing the configuration for the Windstream API.
        /// </value>
        public WindstreamAPI WindstreamAPIConfig { get; set; }

        /// <summary>
        /// The WindstreamAPI class is used to set and get the configuration details for the Windstream API.
        /// </summary>
        public class WindstreamAPI
        {
            /// <summary>
            /// Gets or sets the API URL for the Windstream API.
            /// </summary>
            /// <value>
            /// A string representing the API URL for the Windstream API.
            /// </value>
            public string APIUrl { get; set; }

            /// <summary>
            /// Gets or sets the client username for the Windstream API.
            /// </summary>
            /// <value>
            /// A string representing the client username for the Windstream API.
            /// </value>
            public string ClientUN { get; set; }

            /// <summary>
            /// Gets or sets the client password for the Windstream API.
            /// </summary>
            /// <value>
            /// A string representing the client password for the Windstream API.
            /// </value>
            public string ClientPwd { get; set; }

            /// <summary>
            /// Determines if the API outbound requests are enabled
            /// </summary>
            public bool Enabled { get; set; }
<<<<<<< HEAD
<<<<<<< HEAD
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)

            /// <summary>
            /// Determines last update done on this.
            /// </summary>
            public DateTime? LastUpdate { get; set; }
<<<<<<< HEAD
=======
>>>>>>> 5446584b (Adding logic to disable Ebonded Carrier APIs.)
=======
>>>>>>> 05150a05 (US # 153808 - Manually Disable Endpoint)
        }

        #region Mobility Gateway
        /// <summary>
        /// Gets or sets the configuration form MobilityGateway API.
        /// </summary>
        public MobilityGatewayAPI MobilityGatewayConfig { get; set; }

        /// <summary>
        /// The MobilityGatewayAPI class is used to set and get the configuration details for the MobilityGateway API.
        /// </summary>
        public class MobilityGatewayAPI
        {
            /// <summary>
            /// Gets or sets the API URL for the MobilityGateway API.
            /// </summary>
            /// <value>
            /// A string representing the API URL for the MobilityGateway API.
            /// </value>
            public string APIUrl { get; set; }

            /// <summary>
            /// Gets or sets the token URL for the MobilityGateway API.
            /// </summary>
            /// <value>
            /// A string representing the token URL for the MobilityGateway API.
            /// </value>
            public string TokenUrl { get; set; }

            /// <summary>
            /// Gets or sets the Email ID for the MobilityGateway API.
            /// </summary>
            /// <value>
            /// A string representing the Email ID for the MobilityGateway API.
            /// </value>
            public string Email { get; set; }

            /// <summary>
            /// Gets or sets the client secret for the MobilityGateway API.
            /// </summary>
            /// <value>
            /// A string representing the password for the MobilityGateway API.
            /// </value>
            public string Password { get; set; }

           
        }
        #endregion

    }
}
