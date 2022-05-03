#region Using
using System.Collections.Generic;
#endregion

namespace EventBus.Messages.Events
{ 
    public class ConnectedToFiberBroadbandEvent : IntegrationBaseEvent
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public List<int> QuoteRequestLocationProductIds { get; set; } = new List<int>();

        public List<NetworkIntelligenceApiV6Location> Locations { get; set; } = new List<NetworkIntelligenceApiV6Location>();

        public class NetworkIntelligenceApiV6Location
        {
            public string Street  { get; set; }
            public string City    { get; set; }
            public string State   { get; set; }
            public string Country { get; set; }
            public string Zip     { get; set; }
        }
    }
 }
