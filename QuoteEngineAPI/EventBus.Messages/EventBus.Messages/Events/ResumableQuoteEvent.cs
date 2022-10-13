using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Events
{
    public class ResumableQuoteEventList : IntegrationBaseEvent
    {
        public ResumableQuoteEventList()
        {
            eventlist = new List<ResumableQuoteEvent>();
        }
        public List<ResumableQuoteEvent> eventlist { get; set; }
    }
    public class ResumableQuoteEvent
    {
        public string QuoteID { get; set; }

    }
}
