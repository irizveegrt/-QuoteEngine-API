using QE.Business.Entities;


namespace EventBus.Messages.Events
{ 
    public class ServiceAvailabilityDIARequestHPEvent : IntegrationBaseEvent, IDIARequest
    {
        public int QuoteRequesttId { get; set; }
        public int QuoteRequestLocationId { get; set; }

        public int QuoteRequestLocationProductId { get; set; }
        public string QuoteBusinessUnit { get; set; }
        public string productFamily { get; set; }
        public string ProductType { get; set; }
        public string AccessType { get; set; }
        public string SpeedInMbps { get; set; }
        public bool isHighPriority { get; } = true;
        public MSRequest _msDiaRquest { get; set; }
        
    }

    public interface IDIARequest
    {
        public int QuoteRequesttId { get; set; }
        public int QuoteRequestLocationId { get; set; }

        public int QuoteRequestLocationProductId { get; set; }
        public string QuoteBusinessUnit { get; set; }
        public string productFamily { get; set; }
        public string ProductType { get; set; }
        public string AccessType { get; set; }
        public string SpeedInMbps { get; set; }

        public MSRequest _msDiaRquest { get; set; }
    }
}
