namespace EventBus.Messages.Events
{
    public class AddressStandardizeEvent : IntegrationBaseEvent
    {
        public string RecordID { get; set; }

        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }

        public string City { get; set; }

        public string State { get; set; }

        public string PostalCode { get; set; }

        public int QuoteID { get; set; }
        public int TotalRecords { get; set; }
    }
}