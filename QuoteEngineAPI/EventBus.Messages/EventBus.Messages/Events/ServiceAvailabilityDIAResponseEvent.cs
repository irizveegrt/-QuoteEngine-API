using QE.Business.Entities;


namespace EventBus.Messages.Events
{ 
    public class ServiceAvailabilityDIAResponseEvent : IntegrationBaseEvent
    {
        public int QuoteRequestLocationID { get; set; }
        public MSResponse? _msResponse { get; set; }

        public PimResponse? _pimResponse { get; set; }

    }

}
