#region Using
using System;
using Newtonsoft.Json;
using Location = EventBus.Messages.Events.NetworkIntelligenceApiV6Location;
#endregion

namespace ServiceAvailabilityAPI.Models
{
    public class NetworkIntelligenceResponseDto 
    {
        public NetworkIntelligenceResponseDto() { /* NOP */ }
        public NetworkIntelligenceResponseDto(int requestId,int quoteRequestId, int quoteRequestLocationId, Location location, string productType) 
        {
            RequestId = requestId;
            QuoteRequestId         = quoteRequestId;
            QuoteRequestLocationId = quoteRequestLocationId;

            Body.Location.Street   = location.Street;
            Body.Location.City     = location.City;
            Body.Location.State    = location.State;
            Body.Location.Country  = location.Country;

            ProductCallType = productType;

            Status = "PendingQuery";
        }

        public int RequestId { get; set; }
        public int    QuoteRequestId         { get; set; }
        public int    QuoteRequestLocationId { get; set; }
        public string ProductCallType { get; set; }
        public string Message { get; set; }
        public string Status  { get; set; }
        public NetworkIntelligenceResponseBody Body { get; set; } = new NetworkIntelligenceResponseBody();

        public bool IsSuccessful => !string.IsNullOrWhiteSpace(Status) && Status.Equals("success") && string.IsNullOrWhiteSpace(Message);

        public class NetworkIntelligenceResponseBody
        {
            public NetworkIntelligenceResponseLocation Location { get; set; } = new NetworkIntelligenceResponseLocation();
            public NetworkIntelligenceResponseData     Data     { get; set; } = new NetworkIntelligenceResponseData();

            public class NetworkIntelligenceResponseLocation
            {
                public string  Street    { get; set; }
                public string  City      { get; set; }
                public string  State     { get; set; }
                public string  Country   { get; set; }
                public string  Postal    { get; set; }
                public decimal Latitude  { get; set; }
                public decimal Longitude { get; set; }
            }

            public class NetworkIntelligenceResponseData
            {
                public NetworkIntelligenceResponseTelco     Telco     { get; set; } = new NetworkIntelligenceResponseTelco();
                public NetworkIntelligenceResponseCableCo   CableCo   { get; set; } = new NetworkIntelligenceResponseCableCo();
                public NetworkIntelligenceResponseWisp      Wisp      { get; set; } = new NetworkIntelligenceResponseWisp();
                public NetworkIntelligenceResponseBroadband Broadband { get; set; } = new NetworkIntelligenceResponseBroadband();
                public NetworkIntelligenceResponseOnnet     Onnet     { get; set; } = new NetworkIntelligenceResponseOnnet();
                public NetworkIntelligenceResponseNearnet   Nearnet   { get; set; } = new NetworkIntelligenceResponseNearnet(); 

                public class NetworkIntelligenceResponseTelco
                {
                    public string Type         { get; set; }
                    [JsonProperty(PropertyName = "building_clli")]
                    public string BuildingClli { get; set; }
                    [JsonProperty(PropertyName = "swc_clli")]
                    public string SwcClli      { get; set; }
                    public string Lata         { get; set; }
                    [JsonProperty(PropertyName = "lata_nm")]
                    public string LataName     { get; set; }
                    public string Ocn          { get; set; }
                    [JsonProperty(PropertyName = "ocn_name")]
                    public string OcnName      { get; set; }
                    public string State        { get; set; }
                    public string Npa          { get; set; }
                    public string Nxx          { get; set; }
                    [JsonProperty(PropertyName = "rate_center")]
                    public string RateCenter   { get; set; }
                    public string Lec          { get; set; }
                    [JsonProperty(PropertyName = "central_office_address")]
                    public NetworkIntelligenceResponseCentralOffice CentralOffice { get; set; } = new NetworkIntelligenceResponseCentralOffice();

                    public class NetworkIntelligenceResponseCentralOffice
                    {
                        public string Status  { get; set; }
                        public string Message { get; set; }
                        public string Address { get; set; }
                        public string City    { get; set; }
                        public string State   { get; set; }
                        public string Zip     { get; set; }

                        public bool IsSuccessful => !string.IsNullOrWhiteSpace(Status) && Status.Equals("success");
                    }
                }

                public class NetworkIntelligenceResponseCableCo
                {
                    public string Type          { get; set; }
                    [JsonProperty(PropertyName = "cable_provider")]
                    public string CableProvider { get; set; }
                    public string Phone         { get; set; }
                    public string Website       { get; set; }
                }

                public class NetworkIntelligenceResponseWisp
                {
                    public int      Count     { get; set; }
                    public string   Type      { get; set; }
                    public string[] Providers { get; set; }
                }

                public class NetworkIntelligenceResponseBroadband
                {
                    public string Type    { get; set; }
                    public int    Count   { get; set; }
                    public NetworkIntelligenceResponseBroadbandResult[] Result { get; set; } = { new NetworkIntelligenceResponseBroadbandResult() };

                    public class NetworkIntelligenceResponseBroadbandResult
                    {
                        [JsonProperty(PropertyName = "access_media")]
                        public string  AccessMedia  { get; set; }
                        public string  Tech         { get; set; }
                        [JsonProperty(PropertyName = "max_ad_down")]
                        public decimal MaxAdDown    { get; set; } = 0;
                        [JsonProperty(PropertyName = "max_ad_up")]
                        public decimal MaxAdUp      { get; set; } = 0;
                        [JsonProperty(PropertyName = "max_cir_down")]
                        public decimal MaxCirDown   { get; set; } = 0;
                        [JsonProperty(PropertyName = "max_cir_up")]
                        public decimal MaxCirUp     { get; set; } = 0;
                        [JsonProperty(PropertyName = "provider_name")]
                        public string  ProviderName { get; set; }
                    }
                }

                public class NetworkIntelligenceResponseOnnet
                {
                    public string    Type      { get; set; }
                    public int       Count     { get; set; }
                    public string [] Providers { get; set; }
                }

                public class NetworkIntelligenceResponseNearnet
                {
                    public string    Type      { get; set; }
                    public int       Count     { get; set; }
                    public string [] Providers { get; set; }
                }
            }
        }
    }
}