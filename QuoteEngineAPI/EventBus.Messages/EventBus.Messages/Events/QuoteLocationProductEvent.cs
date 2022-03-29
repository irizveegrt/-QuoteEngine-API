using QE.Business.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
 

namespace EventBus.Messages.Events
{ 
    public class QuoteLocationProductEvent : IntegrationBaseEvent
    {
        public int QuoteRequestProductLocationID { get; set; }
        public MSRequest _msDiaRquest { get; set; }
        
    }

}
