using System.Collections.Generic;
using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;
namespace ServiceAvailabilityAPI.Controllers
{
    public class RequestTestC2FTest
    {
        public string proxyUrl { get; set; }
        public string connectedUrl { get; set; }
        public string requestReference { get; set; }
        public List<Location> Locations { get; set; }
    }


}