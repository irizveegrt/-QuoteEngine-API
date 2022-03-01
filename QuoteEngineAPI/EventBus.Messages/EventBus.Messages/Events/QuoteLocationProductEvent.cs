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
        public int QuoteRequestLocationID { get; set; }
        public MSRequest _msDiaRquest { get; set; }
        //public MSDIARequest _msDiaRquest { get; set; }
        
    }

    //public class MSDIARequest
    //{
    //    public customerInfo customerInfo { get; set; }
    //    public string productType { get; set; }
    //    public string config { get; set; }
    //    public string terms { get; set; }
    //    public string IpType { get; set; }
    //    public Location[] locations { get; set; }

    //}
    //public class customerInfo
    //{
    //    public string company { get; set; }
    //    public string contact { get; set; }
    //    public string phone { get; set; }
    //    public string email { get; set; }
    //}

    //public class Location
    //{
    //    public string QuoteRequestLocationID { get; set; }
    //    public string location_name { get; set; }
    //    public string npanxx { get; set; }
    //    public string street { get; set; }
    //    public string city { get; set; }
    //    public string state { get; set; }
    //    public string zip { get; set; }

    //}


}
