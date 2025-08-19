using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    public class DIAPimDetails
    {
        public int PartnerResponseId { get; set; }

        public string LocationName { get; set; }

        public int PartnerResponseLocationProductID { get; set; }

        public int QuoteLocationProductID { get; set; }

        public string Npanxx {  get; set; }

        public string Address { get; set; }

        public string City { get; set; }

        public string State { get; set; }

        public string Zip {  get; set; }

        public string ReadFlag { get; set; }

        public string LocationServiceStatus { get; set; }

        public string LocationBecameReadyOn { get; set; }

        public string ProviderId { get; set; }

        public string ProviderName { get; set; }

        public string TermMonth { get; set; }

        public string ProductSku { get; set; }

        public string ProductName { get; set; }

        public string ProductClass { get; set; }

        public string ProductSubClass { get; set; }

        public string ProductGroup { get; set; }

        public string ProductSubGroup { get; set; }

        public string ProductType { get; set; }

        public string ProductSubType { get; set; }

        public string Distance {  get; set; }

        public string PerLocComments { get; set; }

        public string AmountType { get; set; }

        public string Instance {  get; set; }

        public string Market {  get; set; }

        public string SubMarket { get; set; }

        public string DistMin { get; set; }

        public string DistMax { get; set; }

        public string UnitMin { get; set; }

        public string UnitMax { get; set; }

        public string Quantity { get; set; }

        public string Amount { get; set; }

        public string Cost { get; set; }

        public string Markup { get; set; }

        public string Discount { get; set; }

        public string Total { get; set; }

        public string PromotionGroup { get; set; }

        public string PromotionName { get; set; }

        public string PromotionCode { get; set; }

        public int A3IpQuantity { get; set; }

        public string IpType { get; set; }

        public bool RouterRequested { get; set; }

        public string RouterPartNumber { get; set; }

        public string RouterModel { get; set; }

        public string ProductServiceLevelTier { get; set; }

        public string ProductDesc { get; set; }

        public string GraniteProductFamily { get; set; }

        public string GraniteProductType { get; set; }

        public string GraniteProductDescription { get; set; }

        public string GraniteProductGroup { get; set; }

        public string GraniteProductDetail1 { get; set; }

        public string GraniteProductDetail2 { get; set; }

        public string GraniteProductDetail3 { get; set; }

        public string GraniteAccessType { get; set; }

        public string GraniteVendor {  get; set; }

        public string GraniteSpeed { get; set; }

        public string GraniteSpeedUnit { get; set; }

        public decimal DownloadSpeed { get; set; }
    }
    /// <summary>
    /// The GraniteDefaultRateAndCost class represents the default rate and cost for a product in the Granite system.
    /// </summary>
    public class GraniteDefaultRateAndCost
    {
        /// <summary>
        /// The IP block of the product.
        /// </summary>
        public string IPBlock { get; set; }

        /// <summary>
        /// The rate of the product.
        /// </summary>
        public decimal? Rate { get; set; }

        /// <summary>
        /// The cost of the product.
        /// </summary>
        public decimal? Cost { get; set; }
    }
}
