namespace Domain.Model
{
    /// <summary>
    /// Represents the details of a product in the CMS (Content Management System).
    /// </summary>
    public class CmsProductDetailsDto
    {
        /// <summary>
        /// Gets or sets the ID of the quote request location product.
        /// </summary>
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request location.
        /// </summary>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the response.
        /// </summary>
        public int ResponseId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the partner response location product.
        /// </summary>
        public int PartnerResponseLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the PIM (Product Information Management) response.
        /// </summary>
        public int? PIMResponseId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the PIM product pricing.
        /// </summary>
        public int? PimProductPricingId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the PIM has an error.
        /// </summary>
        public bool PimHasError { get; set; }

        /// <summary>
        /// Gets or sets the PIM error message.
        /// </summary>
        public string PimError { get; set; }

        /// <summary>
        /// Gets or sets the currency of the product price.
        /// </summary>
        public string Currency { get; set; }

        /// <summary>
        /// Gets or sets the price of the product.
        /// </summary>
        public decimal Price { get; set; }

        /// <summary>
        /// Gets or sets the product family.
        /// </summary>
        public string ProductFamily { get; set; }

        /// <summary>
        /// Gets or sets the type of the product.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the access type of the product.
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the access type of the product in A3.
        /// </summary>
        public string A3AccessType { get; set; }

        /// <summary>
        /// Gets or sets the product group.
        /// </summary>
        public string ProductGroup { get; set; }

        /// <summary>
        /// Gets or sets the product description.
        /// </summary>
        public string ProductDesc { get; set; }

        /// <summary>
        /// Gets or sets the first product detail.
        /// </summary>
        public string ProductDetail1 { get; set; }

        /// <summary>
        /// Gets or sets the second product detail.
        /// </summary>
        public string ProductDetail2 { get; set; }

        /// <summary>
        /// Gets or sets the CMS product element type.
        /// </summary>
        public string CMSProductElementType { get; set; }

        /// <summary>
        /// Gets or sets the CMS product layer.
        /// </summary>
        public string CMSProductLayer { get; set; }

        /// <summary>
        /// Gets or sets the CMS product type.
        /// </summary>
        public string CMSProductType { get; set; }

        /// <summary>
        /// Gets or sets the vendor name.
        /// </summary>
        public string VendorName { get; set; }

        /// <summary>
        /// Gets or sets the state code.
        /// </summary>
        public string StateCode { get; set; }

        /// <summary>
        /// Gets or sets the product code.
        /// </summary>
        public string ProductCode { get; set; }

        /// <summary>
        /// Gets or sets the product code description.
        /// </summary>
        public string ProductCodeDesc { get; set; }

        /// <summary>
        /// Gets or sets the product alias.
        /// </summary>
        public string ProductAlias { get; set; }

        /// <summary>
        /// Gets or sets the country of the product.
        /// </summary>
        public string Country { get; set; }

        /// <summary>
        /// Gets or sets the quantity of IP addresses.
        /// </summary>
        public int IpQuantity { get; set; }

        /// <summary>
        /// Gets or sets the download speed in Kbps.
        /// </summary>
        public decimal DownloadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the upload speed in Kbps.
        /// </summary>
        public decimal UploadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the contract term.
        /// </summary>
        public string ContractTerm { get; set; }

        /// <summary>
        /// Gets or sets the service level tier.
        /// </summary>
        public string ServiceLevelTier { get; set; }

        /// <summary>
        /// Gets or sets the cost level tier.
        /// </summary>
        public string CostLevelTier { get; set; }

        /// <summary>
        /// Gets or sets the volume tier.
        /// </summary>
        public string VolumeTier { get; set; }

        /// <summary>
        /// Gets or sets the market of the product.
        /// </summary>
        public string Market { get; set; }

        /// <summary>
        /// Gets or sets the data plan of the product.
        /// </summary>
        public string DataPlan { get; set; }

        /// <summary>
        /// Gets or sets the rate group of the product.
        /// </summary>
        public string RateGroup { get; set; }

        /// <summary>
        /// Gets or sets the usage group of the product.
        /// </summary>
        public string UsageGroup { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the product is fixed.
        /// </summary>
        public string Fixed { get; set; }
    }
}
