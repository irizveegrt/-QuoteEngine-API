namespace ServiceAvailabilityAPI.Models
{
    public class QuoteRequestLocationProduct
    {
        public int     QuoteRequestId                { get; set; }
        public int     QuoteRequestLocationId        { get; set; }
        public string  ExternalQuoteId               { get; set; }
        public string  ParentMacnum                  { get; set; }
        public int     QuoteRequestStatusId          { get; set; }
        public string  QuoteRequestStatus            { get; set; }
        public string  QuoteCustomerName             { get; set; }
        public string  QuoteContactName              { get; set; }
        public string  QuoteContactNumber            { get; set; }
        public string  QuoteContactEmail             { get; set; }
        public string  LocationName                  { get; set; }
        public string  LocationAddress               { get; set; }
        public string  City                          { get; set; }
        public string  State                         { get; set; }
        public string  ZipCode                       { get; set; }
        public string  BuildingApt                   { get; set; }
        public string  FloorSuite                    { get; set; }
        public string  PhoneNumber                   { get; set; }
        public string  StandardizedAddress1          { get; set; }
        public string  StandardizedAddress2          { get; set; }
        public string  StandardizedCity              { get; set; }
        public string  StandardizedState             { get; set; }
        public string  StandardizedZipCode           { get; set; }
        public int     QuoteRequestLocationProductId { get; set; }
        public int     QuoteLocationProductStatusId  { get; set; }
        public string  QuoteLocationProductStatus    { get; set; }
        public string  ProductFamily                 { get; set; }
        public string  ProductType                   { get; set; }
        public string  AccessType2                   { get; set; }
        public decimal DownloadCircuitSpeedinMbps    { get; set; }
        public string  CircuitSpeedUnit              { get; set; }
        public decimal UploadCircuitSpeedinMbps      { get; set; }
        public string  DisplaySpeed                  { get; set; }
        public string  IpType                        { get; set; }
        public int     IpQuantity                    { get; set; }
        public string  Term                          { get; set; }
    }
}
