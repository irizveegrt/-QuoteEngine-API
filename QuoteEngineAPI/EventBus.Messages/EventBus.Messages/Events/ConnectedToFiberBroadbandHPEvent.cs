#region Using
using System.Collections.Generic;
#endregion

namespace EventBus.Messages.Events
{ 
    public class ConnectedToFiberBroadbandHPEvent : IntegrationBaseEvent, IBBRequest
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public string QuoteBusinessUnit { get; set; }
        public List<int> QuoteRequestLocationProductIds { get; set; } = new List<int>();
        public bool isHighPriority { get; } = true;
        public NetworkIntelligenceApiV6Location Locations { get; set; } = new();

    }

    public interface IBBRequest
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public string QuoteBusinessUnit { get; set; }
        public List<int> QuoteRequestLocationProductIds { get; set; }

        public NetworkIntelligenceApiV6Location Locations { get; set; }
    }

    public class NetworkIntelligenceApiV6Location
    {
        public string Street { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Country { get; set; }
        public string Zip { get; set; }
        public string Bandwidth_needed { get; set; }
        public string IPQty { get; set; }

    }
}
