namespace Domain.Model
{
    public class CmsApiRequest
    {
        public string CallerQueryId      { get; set; }
        public string ProductLayer       { get; set; }
        public string ProductType        { get; set; }
        public string ProductAccessType  { get; set; }
        public string ProductElementType { get; set; }
        public string VendorName         { get; set; }
        public string Term               { get; set; }
        public string IpType             { get; set; }
        public int?   DownloadSpeedInKb  { get; set; }
        public int?   UploadSpeedInKb    { get; set; }
        public int?   ElementQuantity    { get; set; }
        public string State              { get; set; }
        public string Country            { get; set; }
    }
}
