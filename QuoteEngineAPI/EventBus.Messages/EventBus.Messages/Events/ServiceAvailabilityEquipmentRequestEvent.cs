
using DomainQE.Models;
using System.Collections.Generic;


namespace EventBus.Messages.Events
{
    public class ServiceAvailabilityEquipRequestEvent : IntegrationBaseEvent
    {
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public int QuoteRequestLocationProductId { get; set; }
        public string QuoteBusinessUnit { get; set; }
        public Product_DB Product = new Product_DB();
    }
}
