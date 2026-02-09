using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ServiceAvailabilityAPI.Model;

namespace Domain.Model
{
    /// <summary>
    /// Represents the response from the Connected2Fiber API.
    /// </summary>
    public class Connected2FiberResponseDto
    {
        /// <summary>
        /// Gets or sets the ID of the product in the partner's response location.
        /// </summary>
        public int PartnerResponseLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the ID of the product in the quote location product.
        /// </summary>
        public int QuoteLocationProductID { get; set; }

        /// <summary>
        ///  Gets or sets the ProductDesc of the product in the quote location product.
        /// </summary>
        public string ProductDesc { get; set; }

        /// <summary>
        /// Namely for wether or not to add install charge for MNS bundled with BB
        /// </summary>
        public string ProductServiceLevelTier { get; set; }

        /// <summary>
        /// Gets or sets the state where the product is located.
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the name of the provider.
        /// </summary>
        public string ProviderName { get; set; }

        /// <summary>
        /// Gets or sets the name of the product.
        /// </summary>
        public string ProductName { get; set; }

        /// <summary>
        /// Gets or sets the type of the product.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the quantity of A3 IP.
        /// </summary>
        public int? A3IpQuantity { get; set; }

        /// <summary>
        /// Gets or sets the type of IP.
        /// </summary>
        public string IpType { get; set; }

        /// <summary>
        /// Gets or sets the term of the product.
        /// </summary>
        public string Term { get; set; }

        /// <summary>
        /// Gets or sets the download speed of the circuit in Mbps.
        /// </summary>
        public decimal? DownloadCircuitSpeedinMbps { get; set; }

        /// <summary>
        /// Gets or sets the upload speed of the circuit in Mbps.
        /// </summary>
        public decimal? UploadCircuitSpeedinMbps { get; set; }

        /// <summary>
        /// Gets or sets the maximum download speed of the carrier in Kbps.
        /// </summary>
        public decimal? CarrierMaxDownloadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the maximum upload speed of the carrier in Kbps.
        /// </summary>
        public decimal? CarrierMaxUploadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the product family.
        /// </summary>
        public string ProductFamily { get; set; }

        /// <summary>
        /// Gets or sets the Granite product group.
        /// </summary>
        public string GraniteProductGroup { get; set; }

        /// <summary>
        /// Gets or sets the type of access in Granite - this is the value returned from downstream APIs converted in access type for use in Granite PIM etc.
        /// </summary>
        public string GraniteAccessType { get; set; }

        /// <summary>
        /// The requested location product access type - primarily for use in Grid BB quote speeds
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the Granite vendor.
        /// </summary>
        public string GraniteVendor { get; set; }

        /// <summary>
        /// Gets or sets the Granite product alias.
        /// </summary>
        public string GraniteProductAlias { get; set; }

        /// <summary>
        /// Represents the Speed, IE 50. The Units are in GraniteSpeedUnits
        /// </summary>
        public string GraniteSpeed { get; set; }

        /// <summary>
        /// The Speed Unit for Granite Speed, IE MBPS - Granite Speed + Granite Speed Unit = 50 MBPS
        /// </summary>
        public string GraniteSpeedUnit { get; set; }

        /// <summary>
        /// From Partner Response Table, Primarily for Spectrum Symmetrical
        /// </summary>
        public string GraniteProductDetail3 { get; set; }

        /// <summary>
        /// Gets or sets the market of the product for Windstream Tiers
        /// </summary>
        public string Market { get; set; }

        /// <summary>
        /// The Broadband Market Type determined by the locations zip code
        /// </summary>
        public IEnumerable<MarketTypeDtos> MarketType { get; set; }

        /// <summary>
        /// The business unit of the quote to determine which rate to get from PIM, Standard, Wholesale, or Channels
        /// </summary>
        public string BusinessUnit { get; set; }

        /// <summary>
        /// The currency type for the quote, defaults to USD
        /// </summary>
        public string CurrencyType { get; set; }

        /// <summary>
        /// Gets or sets the Country for the product, eg: US or Canada.
        /// </summary>
        public string Country { get; set; }

        /// <summary>
        /// Gets or sets the GridLevelTier - Returned by BuildingSilver
        /// </summary>
        public string GridLevelTier { get; set; }

        /// <summary>
        /// Flag to determine if the quote is a Broadband Quote with a Specific Epik speed requested
        /// </summary>
        public bool EpikBB { get; set; }

        /// <summary>
        /// Gets or sets the Notes.
        /// </summary>
        public string Notes { get; set; }
    }
}
