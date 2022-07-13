
namespace Domain.Configuration
{
    public class ServerConfiguration
    {
        public string QEUrl { get; set; }
        public string MasterStreamAPIUrl { get; set; }
        public string token1 { get; set; }
        public string tokenSecret1 { get; set; }
        public string token2 { get; set; }
        public string tokenSecret2 { get; set; }

        public NetworkIntelligenceApiV6 NetworkIntelligenceApiV6Config { get; set; }
        public NetworkIntelligenceApiV6 ConnectedWorldBuildingSilverConfig { get; set; }
        public class NetworkIntelligenceApiV6
        {
            public string BaseUrl { get; set; }
            public string PrimaryKey { get; set; }
            public string SecondaryKey { get; set; }
        }

        public PIMAPI PIMAPIConfig { get; set; }
        public class PIMAPI
        {
            public string PimAuthUrl { get; set; }
            public string PimBaseUrl { get; set; }
            public string PimClientID { get; set; }
            public string PimClientSecret { get; set; }
        }

        public CmsApi CmsApiConfig { get; set; }
        public class CmsApi
        {
            public string CmsAuthUrl      { get; set; }
            public string CmsBaseUrl      { get; set; }
            public string CmsClientId     { get; set; }
            public string CmsClientSecret { get; set; }
        }

        public ComastAPI ComastAPIConfig { get; set; }
        public class ComastAPI
        {
            public string AuthUrl { get; set; }
            public string AuthToken { get; set; }

        }

        public VerizonAPI VerizonAPIConfig { get; set; }
        public class VerizonAPI
        {
            public string APIUrl { get; set; }
            public string TokenUrl { get; set; }
            public string ClientId { get; set; }
            public string ClientSecret { get; set; }
            public string Scope { get; set; }
            public string GrantType { get; set; }
        }
        public AttAPI AttAPIConfig { get; set; }
        public class AttAPI
        {
            public string APIUrl { get; set; }
            public string TokenUrl { get; set; }
            public string ClientId { get; set; }
            public string ClientSecret { get; set; }
            public string Scope { get; set; }
            public string GrantType { get; set; }
        }
        public SpectrumAPI SpectrumAPIConfig { get; set; }
        public class SpectrumAPI
        {
            public string APIUrl { get; set; }
            public string TokenUrl { get; set; }
            public string ClientId { get; set; }
            public string ClientPwd { get; set; }
            public string Scope { get; set; }
            public string GrantType { get; set; }
        }
        public LumenAPI LumenAPIConfig { get; set; }
        public class LumenAPI
        {
            public string APIUrl { get; set; }
            public string TokenUrl { get; set; }
            public string ClientId { get; set; }
            public string ClientSecret { get; set; }
            public string GrantType { get; set; }
        }
        public FrontierAPI FrontierAPIConfig { get; set; }
        public class FrontierAPI
        {
            public string APIUrl { get; set; }
            public string TokenUrl { get; set; }
            public string CertName { get; set; }

        }

        public ZiplyAPI ZiplyAPIConfig { get; set; }
        public class ZiplyAPI
        {
            public string APIUrl { get; set; }
            public string TokenUrl { get; set; }
            public string CertName { get; set; }

        }

        public WindstreamAPI WindstreamAPIConfig { get; set; }
        public class WindstreamAPI
        {
            public string APIUrl { get; set; }
            public string ClientUN { get; set; }
            public string ClientPwd { get; set; }

        }

    }
}
