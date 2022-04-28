using QE.Business.Entities;


namespace EventBus.Messages.Events
{ 
    public class ConnectedToFiberBroadbandResponseEvent : IntegrationBaseEvent
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationID { get; set; }
        public object _networkIntelligenceResponse { get; set; }
        public object _buildingSilverResponse { get; set; }
        public object _gridResponse { get; set; }
        public object _carrierComcastResponse { get; set; }
        public PimResponse _pimResponse { get; set; }

    }

}
