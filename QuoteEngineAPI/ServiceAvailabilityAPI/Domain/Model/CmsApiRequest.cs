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
            ProductAccessSubType = rhs.ProductAccessSubType;
            ProductElementType = rhs.ProductElementType;
            VendorName         = rhs.VendorName;
            Term               = rhs.Term;
            IpType             = rhs.IpType;
            DownloadSpeedInKb  = rhs.DownloadSpeedInKb;
            UploadSpeedInKb    = rhs.UploadSpeedInKb;
            ElementQuantity    = rhs.ElementQuantity;
            State              = rhs.State;
            CallerQueryId      = rhs.Country;
            ProductPartNumber = rhs.ProductPartNumber;
        }
        public CmsApiRequest(CmsProductDetailsDto cmsProductDetailsDto) 
        {
            CallerQueryId      = cmsProductDetailsDto.PIMResponseId.ToString();
            ProductLayer       = NaToNull(cmsProductDetailsDto.CMSProductLayer);
            ProductType        = NaToNull(cmsProductDetailsDto.CMSProductType);

            ProductAccessType  = NaToNull(cmsProductDetailsDto.ProductGroup);
            ProductAccessSubType = null;// NaToNull(cmsProductDetailsDto.AccessType);
            
            ProductElementType = NaToNull(cmsProductDetailsDto.CMSProductElementType);
            VendorName         = NaToNull(cmsProductDetailsDto.VendorName);
            Term               = NaToNull(cmsProductDetailsDto.ContractTerm);
            IpType             = NaToNull(cmsProductDetailsDto.ProductDetail1);
            DownloadSpeedInKb  = cmsProductDetailsDto.DownloadSpeedInKbps;
            UploadSpeedInKb    = cmsProductDetailsDto.UploadSpeedInKbps;
            ElementQuantity    = cmsProductDetailsDto.IpQuantity;
            State              = NaToNull(cmsProductDetailsDto.StateCode);
            Country            = NaToNull(cmsProductDetailsDto.Country);
            
        }

        public string NaToNull(string s) => s == "N/A" ? null : s;

        public string  CallerQueryId      { get; set; }
        public string  ProductLayer       { get; set; }
        public string  ProductType        { get; set; }
        public string  ProductAccessType  { get; set; }
        public string ProductAccessSubType { get; set; }
        public string  ProductElementType { get; set; }
        public string  VendorName         { get; set; }
        public string  Term               { get; set; }
        public string  IpType             { get; set; }
        public decimal? DownloadSpeedInKb  { get; set; }
        public decimal? UploadSpeedInKb    { get; set; }
        public int?     ElementQuantity    { get; set; }
        public string  State              { get; set; }
        public string  Country            { get; set; }
        public string ProductPartNumber { get; set; }
        public string DensityZone { get; set; }
        public string OperatingCompanyNumber { get; set; }
        public string OrderType { get; set; }
        public string DataPlanUnit { get; set; }
        public decimal DataPlanValue { get; set; }

        public string BundleProductType { get; set; }
        public string BundleProductDescription { get; set; }
        public string BundleProductCodeDescription { get; set; }
        public string BundleVendorName { get; set; }

    }

    public class CmsApiRequestVendorMap
    {
        public CmsApiRequestVendorMap() { }
        public CmsApiRequestVendorMap(CmsApiRequestVendorMap rhs)
        {
            VendorStreamName = rhs.VendorStreamName;
        }

        public string NaToNull(string s) => s == "N/A" ? null : s;
        public string VendorStreamName { get; set; }
     
    }
}
