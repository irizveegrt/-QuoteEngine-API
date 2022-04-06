using QE.Business.Entities;


namespace EventBus.Messages.Events
{ 
    public class ServiceAvailabilityDIARequestEvent : IntegrationBaseEvent
    {
        public int QuoteRequesttId { get; set; }
        public int QuoteRequestLocationId { get; set; }

        public int QuoteRequestLocationProductId { get; set; }
        public MSRequest _msDiaRquest { get; set; }
        
    }

}
