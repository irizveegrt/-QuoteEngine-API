using System.Collections.Generic;

namespace EventBus.Messages.Events
{
    public class UpdateDIAEvent : IntegrationBaseEvent
    {
        public string QuoteRequestID { get; set; }
        public List<UpdateDIALocationIDs> QuoteRequestLocations { get; set; }

    }

    public class UpdateDIALocationIDs
    {
        public string QuoteLocationID { get; set; }
        public List<UpdateDIALocationProducts> QuoteRequestLocationProducts { get; set; }
    }

    public class UpdateDIALocationProducts
    {
        public string QuoteLocationProductID { get; set; }
        public string Vendor { get; set; }
        public string DownloadSpeedInMbps { get; set; }
        public string UploadSpeedInMbps { get; set; }

        public string ProductType { get; set; }
    }
}
