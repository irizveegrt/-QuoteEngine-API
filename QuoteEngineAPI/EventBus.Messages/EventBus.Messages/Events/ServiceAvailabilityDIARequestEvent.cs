using QE.Business.Entities;


namespace EventBus.Messages.Events
{ 
    public class ServiceAvailabilityDIARequestEvent : IntegrationBaseEvent
    {
        public int QuoteRequestLocationID { get; set; }
        public MSRequest _msDiaRquest { get; set; }
        
    }

}
