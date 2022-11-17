
using QE.Business.Entities;

namespace EventBus.Messages.Events
{
    public class ServiceAvailabilityPOTSRequestEvent : IntegrationBaseEvent
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public string QuoteBusinessUnit { get; set; }
        public int QuoteRequestLocationProductId { get; set; }
        public string QuoteRequestLocationPhoneNumber { get; set; }
        public string QuoteLocationState { get; set; }

        public string productFamily { get; set; }
        public string ProductType { get; set; }
        public string productDescription { get; set;}
        public string productGroup { get; set; }
        public string term { get; set; }
        public string vendor { get; set; }
      

    }

}



