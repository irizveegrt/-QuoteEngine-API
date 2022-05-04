namespace Domain.Model
{
    public class CmsApiRequest
    {
        public CmsApiRequest( ) { }
        public CmsApiRequest(CmsApiRequest rhs) 
        {
            CallerQueryId      = rhs.CallerQueryId;
            ProductLayer       = rhs.ProductLayer;
            ProductType        = rhs.ProductType;
            ProductAccessType  = rhs.ProductAccessType;
            ProductElementType = rhs.ProductElementType;
            VendorName         = rhs.VendorName;
            Term               = rhs.Term;
            IpType             = rhs.IpType;
            DownloadSpeedInKb  = rhs.DownloadSpeedInKb;
            UploadSpeedInKb    = rhs.UploadSpeedInKb;
            ElementQuantity    = rhs.ElementQuantity;
            State              = rhs.State;
            CallerQueryId      = rhs.Country;
        }
        public CmsApiRequest(CmsProductDetailsDto cmsProductDetailsDto) 
        {
            CallerQueryId      = cmsProductDetailsDto.PIMResponseId.ToString();
            ProductLayer       = cmsProductDetailsDto.CMSProductLayer;
            ProductType        = cmsProductDetailsDto.CMSProductType;
            ProductAccessType  = cmsProductDetailsDto.AccessType;
            ProductElementType = cmsProductDetailsDto.CMSProductElementType;
            VendorName         = cmsProductDetailsDto.VendorName;
            IpType             = cmsProductDetailsDto.ProductDetail1;
            DownloadSpeedInKb  = cmsProductDetailsDto.DownloadSpeedInKbps;
            UploadSpeedInKb    = cmsProductDetailsDto.UploadSpeedInKbps;
            ElementQuantity    = cmsProductDetailsDto.IpQuantity;
            State              = cmsProductDetailsDto.StateCode;
            Country            = cmsProductDetailsDto.Country;
        }

        public string  CallerQueryId      { get; set; }
        public string  ProductLayer       { get; set; }
        public string  ProductType        { get; set; }
        public string  ProductAccessType  { get; set; }
        public string  ProductElementType { get; set; }
        public string  VendorName         { get; set; }
        public string  Term               { get; set; }
        public string  IpType             { get; set; }
        public decimal DownloadSpeedInKb  { get; set; }
        public decimal UploadSpeedInKb    { get; set; }
        public int     ElementQuantity    { get; set; }
        public string  State              { get; set; }
        public string  Country            { get; set; }
    }
}
