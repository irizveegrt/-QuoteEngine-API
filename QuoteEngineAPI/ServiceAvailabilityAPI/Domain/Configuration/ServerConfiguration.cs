
namespace Domain.Configuration
{
    public class ServerConfiguration
    {
        public string MasterStreamAPIUrl { get; set; }
        public string token1             { get; set; }
        public string tokenSecret1       { get; set; }
        public string token2             { get; set; }
        public string tokenSecret2       { get; set; }

        public NetworkIntelligenceApiV6 NetworkIntelligenceApiV6Config { get; set; }

        public class NetworkIntelligenceApiV6
        {
            public string BaseUrl      { get; set; }
            public string PrimaryKey   { get; set; }
            public string SecondaryKey { get; set; }
        }

    }
}
