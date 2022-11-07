#region Using
using System.Collections.Generic;
#endregion

namespace EventBus.Messages.Events
{ 
    public class ConnectedToFiberBroadbandEvent : IntegrationBaseEvent, IBBRequest
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public string QuoteBusinessUnit { get; set; }
        public List<int> QuoteRequestLocationProductIds { get; set; } = new List<int>();

        public NetworkIntelligenceApiV6Location Locations { get; set; } = new();
    }
 }
