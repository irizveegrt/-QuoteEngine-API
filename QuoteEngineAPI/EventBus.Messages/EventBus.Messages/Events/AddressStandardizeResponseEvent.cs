using System.Collections.Generic;

namespace EventBus.Messages.Events
{
    public class AddressStandardizeResponseEventList : IntegrationBaseEvent
    {
        public AddressStandardizeResponseEventList()
        {
            eventlist = new List<AddressStandardizeResponseEvent>();
        }
        public List<AddressStandardizeResponseEvent> eventlist { get; set; }
    }

    public class AddressStandardizeResponseEvent
    {
        public string RecordID { get; set; }

        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }

        public string City { get; set; }

        public string State { get; set; }

        public string PostalCode { get; set; }

        public string Results { get; set; }
    }
}