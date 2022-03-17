using System;
using System.Collections.Generic;

namespace QE.Business.Entities
{
    public class QuoteDIAService
    {
    }
    public class MSRequest
    {
        public MSRequest()
        {
            locations = new List<LocationService>();
        }
        public customerInfo customerInfo { get; set; }
        public string productType { get; set; }
        public string config { get; set; }
        public string terms { get; set; }
        public List<LocationService> locations { get; set; }
    }

    public class customerInfo
    {
        public string company { get; set; }
        public string contact { get; set; }
        public string phone { get; set; }
        public string email { get; set; }
    }

    public class LocationService
    {
        public string location_name { get; set; }
        public string npanxx { get; set; }
        public string street { get; set; }
        public string city { get; set; }
        public string state { get; set; }
        public string zip { get; set; }
    }
}
