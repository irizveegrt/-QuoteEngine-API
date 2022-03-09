using System.Collections.Generic;

namespace EventBus.Messages.Events
{
    public class AddressStandardizeEventList : IntegrationBaseEvent
    {
        public AddressStandardizeEventList()
        {
            eventlist = new List<AddressStandardizeEvent>();
        }
        public List<AddressStandardizeEvent> eventlist { get; set; }
    }

    public class AddressStandardizeEvent
    {
        public string RecordID { get; set; }

        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }

        public string City { get; set; }

        public string State { get; set; }

        public string PostalCode { get; set; }


    }
}