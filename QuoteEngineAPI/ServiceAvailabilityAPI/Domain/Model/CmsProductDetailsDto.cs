
namespace Domain.Model
{
    public class CmsProductDetailsDto
    {
        public int     QuoteRequestLocationProductId    { get; set; }
        public int     QuoteRequestLocationId           { get; set; }
        public int     ResponseId                       { get; set; }
        public int     PartnerResponseLocationProductId { get; set; }
        public int?     PIMResponseId                    { get; set; }
        public int?     PimProductPricingId              { get; set; }
        public bool    PimHasError                      { get; set; }
        public string  PimError                         { get; set; }
        public string  Currency                         { get; set; }
        public decimal Price                            { get; set; }
        public string  ProductFamily                    { get; set; }
        public string  ProductType                      { get; set; }
        public string  AccessType                       { get; set; }
        public string  ProductGroup                     { get; set; }
        public string  ProductDesc                      { get; set; }
        public string  ProductDetail1                   { get; set; }
        public string  ProductDetail2                   { get; set; }
        public string  CMSProductElementType            { get; set; }
        public string  CMSProductLayer                  { get; set; }
        public string  CMSProductType                   { get; set; }
        public string  VendorName                       { get; set; }
        public string  StateCode                        { get; set; }
        public string  ProductCode                      { get; set; }
        public string ProductCodeDesc { get; set; }
        public string  ProductAlias                     { get; set; }
        public string  Country                          { get; set; }
        public int     IpQuantity                       { get; set; }
        public decimal DownloadSpeedInKbps              { get; set; }
        public decimal UploadSpeedInKbps                { get; set; }
        public string  ContractTerm                     { get; set; }
        public string  ServiceLevelTier                 { get; set; }
        public string  CostLevelTier                    { get; set; }
        public string  VolumeTier                       { get; set; }
        public string  Market                           { get; set; }
        public string  DataPlan                         { get; set; }
        public string  RateGroup                        { get; set; }
        public string  UsageGroup                       { get; set; }
        public string  Fixed                            { get; set; }
        public string SimCarrierName { get; set; }
        
    }
}
