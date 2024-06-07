using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Events
{
    public class UpdateBroadbandEvent : IntegrationBaseEvent
    {
        public string QuoteRequestID { get; set; }
        public List<UpdateBBLocationIDs> QuoteRequestLocations { get; set; }

    }

    public class UpdateBBLocationIDs
    {
        public string QuoteLocationID { get; set; }
        public List<UpdateBBLocationProducts> QuoteRequestLocationProducts { get; set; }
    }

    public class UpdateBBLocationProducts
    {
        public string QuoteLocationProductID { get; set; }
        public string Vendor { get; set; }
        public string DownloadSpeedInMbps { get; set; }
        public string UploadSpeedInMbps { get; set; }
    }
}
