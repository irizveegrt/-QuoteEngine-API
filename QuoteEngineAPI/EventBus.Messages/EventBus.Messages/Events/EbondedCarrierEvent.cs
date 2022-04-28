
using System.Collections.Generic;


namespace EventBus.Messages.Events
{
    public class EbondedCarrierEvent : IntegrationBaseEvent
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public int QuoteRequestLocationProductId { get; set; }

        public List<EbondingLocation> Locations { get; set; } = new List<EbondingLocation>();

        public class EbondingLocation
        {
            public string Street { get; set; }
            public string City { get; set; }
            public string State { get; set; }
            public string Zip { get; set; }
            public string Country { get; set; }
        }

    }
}
