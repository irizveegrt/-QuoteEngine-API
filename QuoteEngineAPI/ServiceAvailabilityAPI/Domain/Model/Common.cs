using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
   
    public class ServiceAvailabilityRequest
    {
        public int RequestTypeID { get; set; }
        public int QuoteRequestLocationProductID { get; set; }
    }

    public enum ServiceRequestType
    {
        RFQEasyQuote = 1,
        AllQuoteDetailsPlus = 2
    }

    public enum InternalSourceType
    {
        PIM = 1,
        CMS = 2
    }
}
