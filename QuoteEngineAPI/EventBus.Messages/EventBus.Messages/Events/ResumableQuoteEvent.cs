using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Events
{
    /// <summary>
    /// The ResumableQuoteEventList class represents a list of resumable quote events.
    /// This class inherits from the IntegrationBaseEvent class.
    /// </summary>
    public class ResumableQuoteEventList : IntegrationBaseEvent
    {
        /// <summary>
        /// Default constructor for the ResumableQuoteEventList class. 
        /// It initializes a new instance of the ResumableQuoteEventList class with an empty list of ResumableQuoteEvent.
        /// </summary>
        public ResumableQuoteEventList()
        {
            eventlist = new List<ResumableQuoteEvent>();
        }

        /// <summary>
        /// Gets or sets the eventlist property. This property represents a list of resumable quote events.
        /// </summary>
        /// <returns>
        /// A list of resumable quote events.
        /// </returns>
        public List<ResumableQuoteEvent> eventlist { get; set; }
    }

    /// <summary>
    /// The ResumableQuoteEvent class represents a resumable quote event.
    /// </summary>
    public class ResumableQuoteEvent
    {
        /// <summary>
        /// Gets or sets the QuoteID property. This property represents the unique identifier of the quote.
        /// </summary>
        /// <returns>
        /// The unique identifier of the quote.
        /// </returns>
        public string QuoteID { get; set; }
    }
}