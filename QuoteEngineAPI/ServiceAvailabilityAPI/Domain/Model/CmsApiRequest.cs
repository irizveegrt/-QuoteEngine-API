
namespace Domain.Model
{
    /// <summary>
    /// Represents a request to the CMS API.
    /// </summary>
    public class CmsApiRequest
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CmsApiRequest"/> class.
        /// </summary>
        public CmsApiRequest() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="CmsApiRequest"/> class with the values from the specified instance.
        /// </summary>
        /// <param name="rhs">The <see cref="CmsApiRequest"/> instance whose values are copied to the new instance.</param>
        public CmsApiRequest(CmsApiRequest rhs)
        {
            CallerQueryId = rhs.CallerQueryId;
            ProductLayer = rhs.ProductLayer;
            ProductType = rhs.ProductType;
            ProductAccessType = rhs.ProductAccessType;
            AccessSubType = rhs.AccessSubType;
            ProductElementType = rhs.ProductElementType;
            VendorName = rhs.VendorName;
            Term = rhs.Term;
            IpType = rhs.IpType;
            DownloadSpeedInKb = rhs.DownloadSpeedInKb;
            UploadSpeedInKb = rhs.UploadSpeedInKb;
            ElementQuantity = rhs.ElementQuantity;
            State = rhs.State;
            CallerQueryId = rhs.Country;
            ProductPartNumber = rhs.ProductPartNumber;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CmsApiRequest"/> class with the values from the specified DTO.
        /// </summary>
        /// <param name="cmsProductDetailsDto">The <see cref="CmsProductDetailsDto"/> instance whose values are copied to the new instance.</param>
        public CmsApiRequest(CmsProductDetailsDto cmsProductDetailsDto)
        {
            CallerQueryId = cmsProductDetailsDto.PIMResponseId.ToString();
            ProductLayer = NaToNull(cmsProductDetailsDto.CMSProductLayer);
            ProductType = NaToNull(cmsProductDetailsDto.CMSProductType);
            ProductAccessType = NaToNull(cmsProductDetailsDto.ProductGroup);
            AccessSubType = null;
            ProductElementType = NaToNull(cmsProductDetailsDto.CMSProductElementType);
            VendorName = NaToNull(cmsProductDetailsDto.VendorName);
            Term = NaToNull(cmsProductDetailsDto.ContractTerm);
            IpType = NaToNull(cmsProductDetailsDto.ProductDetail1);
            DownloadSpeedInKb = cmsProductDetailsDto.DownloadSpeedInKbps;
            UploadSpeedInKb = cmsProductDetailsDto.UploadSpeedInKbps;
            ElementQuantity = cmsProductDetailsDto.IpQuantity;
            State = NaToNull(cmsProductDetailsDto.StateCode);
            Country = NaToNull(cmsProductDetailsDto.Country);
        }

        /// <summary>
        /// Converts the specified string to null if it is "N/A".
        /// </summary>
        /// <param name="s">The string to convert.</param>
        /// <returns>The original string, or null if the original string is "N/A".</returns>
        public string NaToNull(string s) => s == "N/A" ? null : s;

        /// <summary>
        /// Gets or sets the caller query ID.
        /// </summary>
        public string CallerQueryId { get; set; }

        /// <summary>
        /// Gets or sets the product layer.
        /// </summary>
        public string ProductLayer { get; set; }

        /// <summary>
        /// Gets or sets the product type.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the product access type.
        /// </summary>
        public string ProductAccessType { get; set; }

        /// <summary>
        /// Gets or sets the product access subtype.
        /// </summary>
        public string AccessSubType { get; set; }

        /// <summary>
        /// Gets or sets the product element type.
        /// </summary>
        public string ProductElementType { get; set; }

        /// <summary>
        /// Gets or sets the vendor name.
        /// </summary>
        public string VendorName { get; set; }

        /// <summary>
        /// Gets or sets the term.
        /// </summary>
        public string Term { get; set; }

        /// <summary>
        /// Gets or sets the IP type.
        /// </summary>
        public string IpType { get; set; }

        /// <summary>
        /// Gets or sets the download speed in Kb.
        /// </summary>
        public decimal? DownloadSpeedInKb { get; set; }

        /// <summary>
        /// Gets or sets the upload speed in Kb.
        /// </summary>
        public decimal? UploadSpeedInKb { get; set; }

        /// <summary>
        /// Gets or sets the element quantity.
        /// </summary>
        public int? ElementQuantity { get; set; }

        /// <summary>
        /// Gets or sets the state.
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the country.
        /// </summary>
        public string Country { get; set; }

        /// <summary>
        /// Gets or sets the product part number.
        /// </summary>
        public string ProductPartNumber { get; set; }

        /// <summary>
        /// Gets or sets the density zone.
        /// </summary>
        public string DensityZone { get; set; }

        /// <summary>
        /// Gets or sets the operating company number.
        /// </summary>
        public string OperatingCompanyNumber { get; set; }

        /// <summary>
        /// Gets or sets the bundle product type.
        /// </summary>
        public string BundleProductType { get; set; }

        /// <summary>
        /// Gets or sets the bundle product description.
        /// </summary>
        public string BundleProductDescription { get; set; }

        /// <summary>
        /// Gets or sets the bundle product code description.
        /// </summary>
        public string BundleProductCodeDescription { get; set; }

        /// <summary>
        /// Gets or sets the bundle vendor name.
        /// </summary>
        public string BundleVendorName { get; set; }

        /// <summary>
        /// Gets or sets the data plan unit.
        /// </summary>
        public string DataPlanUnit { get; set; }

        /// <summary>
        /// Gets or sets the data plan value.
        /// </summary>
        public decimal DataPlanValue { get; set; }

        /// <summary>
        /// Gets or sets the order type.
        /// </summary>
        public string OrderType { get; set; }

        /// <summary>
        /// ContractType for Mobility
        /// </summary>
        public string ContractType { get; set; }
    }
}