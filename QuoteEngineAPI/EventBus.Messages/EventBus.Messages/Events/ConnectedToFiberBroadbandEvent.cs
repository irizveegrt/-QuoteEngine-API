#region Using
using System.Collections.Generic;
#endregion

namespace EventBus.Messages.Events
{ 
    public class ConnectedToFiberBroadbandEvent : IntegrationBaseEvent
    {
        public int QuoteRequestLocationId { get; set; }

        public List<NetworkIntelligenceApiV6Address> Addresses { get; set; } = new List<NetworkIntelligenceApiV6Address>();

        public class NetworkIntelligenceApiV6Address
        {
            public string Address    { get; set; }
            public string City       { get; set; }
            public string State      { get; set; }
            public string Country    { get; set; }
        }
    }
 }
