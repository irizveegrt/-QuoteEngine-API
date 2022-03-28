#region Using
using System.Collections.Generic;
#endregion

namespace EventBus.Messages.Events
{ 
    public class ConnectedToFiberBroadbandEvent : IntegrationBaseEvent
    {
        public string QuoteRequestLocationId { get; set; }

        public List<NetworkIntelligenceApiV6Location> Locations { get; set; } = new List<NetworkIntelligenceApiV6Location>();

        public class NetworkIntelligenceApiV6Location
        {
            public string Street  { get; set; }
            public string City    { get; set; }
            public string State   { get; set; }
            public string Country { get; set; }
        }
    }
 }
