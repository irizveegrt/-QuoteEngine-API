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
        AllQuoteDetailsPlus = 2,
        NetworkIntelligence =3,
        BuildingSilver =4,
        NationalAccountPrequal=5,
        VerizonPrequal = 6,
        AttPrequal = 7,
        SpectrumPrequal = 8,
        LumenPrequal = 9,
        Frontier = 10
    }

    public enum InternalSourceType
    {
        PIM = 1,
        CMS = 2
    }

    public enum AccessType
    {
        DIA,
        GSE,
        PIP
    }
}
