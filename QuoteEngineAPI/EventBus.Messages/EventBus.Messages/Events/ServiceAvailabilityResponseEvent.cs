using QE.Business.Entities;


namespace EventBus.Messages.Events
{ 
    public class ServiceAvailabilityResponseEvent : IntegrationBaseEvent
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public int QuoteRequestLocationProductID { get; set; }
        public PimResponse _pimResponse { get; set; }
        public string comment { get; set; }
    }

}
