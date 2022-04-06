using QE.Business.Entities;


namespace EventBus.Messages.Events
{ 
    public class ServiceAvailabilityDIAResponseEvent : IntegrationBaseEvent
    {
        public int QuoteRequesttId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public int QuoteRequestLocationProductID { get; set; }
        public MSResponse _msResponse { get; set; }
        public PimResponse _pimResponse { get; set; }
        public string comment { get; set; }
    }

}
