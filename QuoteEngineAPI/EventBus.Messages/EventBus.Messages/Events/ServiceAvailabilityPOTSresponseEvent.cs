using QE.Business.Entities;


namespace EventBus.Messages.Events
{
    public class ServiceAvailabilityPOTSResponseEvent : IntegrationBaseEvent
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public int QuoteRequestLocationProductId { get; set; }
        public string QuoteRequestLocationPhoneNumber { get; set; }
        public PotsResponse _potsResponse { get; set; }
        public PimResponse _pimResponse { get; set; }
        public string comment { get; set; }
        public string QuoteLocationState { get; set; }


    }

    public class PotsResponse
    {
        public int QuoteRequestLocationProductID { get; set; }
        public string Vendor { get; set; }
        public string State { get; set; }
        public string USOC { get; set; }
        public string GraniteProductFamily { get; set; }
        public string GraniteProductType { get; set; }
        public string GraniteProductDescription { get; set; }
        public string GraniteProductGroup { get; set; }
        public string GraniteVendor { get; set; }
        public string RateGroup { get; set; }
        public string UsageGroup { get; set; }
        public string term { get; set; }

    }

}
