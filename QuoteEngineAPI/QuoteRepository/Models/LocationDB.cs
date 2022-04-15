using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Models
{
    
    public class LocationDB
    {
        public int QuoteRequestLocationID { get; set; }
        public string LocationName { get; set; }
        public string LocationAddress { get; set; }
        public string BuildingApt { get; set; }
        public string FloorSuite { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string ZipCode { get; set; }
    }


}
