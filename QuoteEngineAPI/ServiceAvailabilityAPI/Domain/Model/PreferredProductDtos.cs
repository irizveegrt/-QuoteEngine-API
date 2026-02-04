using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Model
{
    /// <summary>
    /// The PreferredProductDtos class is a data transfer object that represents the preferred product details for a quote.
    /// </summary>
    public class PreferredProductDtos
    {
        /// <summary>
        /// Gets or sets the partner response location product ID.
        /// </summary>
        /// <value>
        /// The partner response location product ID.
        /// </value>
        public int PartnerResponseLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the PimResponseID
        /// </summary>
        /// <value>
        /// The PimResponseID related to location product ID.
        /// </value>
        public int PimResponseID { get; set; }

        /// <summary>
        /// Gets or sets the first preferred product.
        /// </summary>
        /// <value>
        /// The first preferred product.
        /// </value>
        public string PerferredProduct1 { get; set; }

        /// <summary>
        /// Gets or sets the second preferred product.
        /// </summary>
        /// <value>
        /// The second preferred product.
        /// </value>
        public string PerferredProduct2 { get; set; }

        /// <summary>
        /// Gets or sets the requested download speed.
        /// </summary>
        /// <value>
        /// The requested download speed.
        /// </value>
        public decimal? RequestedDownloadSpeed { get; set; }

        /// <summary>
        /// Gets or sets the requested upload speed.
        /// </summary>
        /// <value>
        /// The requested upload speed.
        /// </value>
        public decimal? RequestedUploadSpeed { get; set; }

        /// <summary>
        /// Gets or sets the vendor name.
        /// </summary>
        /// <value>
        /// The vendor name.
        /// </value>
        public string VendorName { get; set; }

        /// <summary>
        /// Gets or sets the product group.
        /// </summary>
        /// <value>
        /// The product group.
        /// </value>
        public string ProductGroup { get; set; }

        /// <summary>
        /// Gets or sets the access type.
        /// </summary>
        /// <value>
        /// The access type.
        /// </value>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the download speed in Kbps.
        /// </summary>
        /// <value>
        /// The download speed in Kbps.
        /// </value>
        public decimal DownloadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the upload speed in Kbps.
        /// </summary>
        /// <value>
        /// The upload speed in Kbps.
        /// </value>
        public decimal UploadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the price.
        /// </summary>
        /// <value>
        /// The price.
        /// </value>
        public decimal Price { get; set; }

        /// <summary>
        /// Gets or sets the custom type.
        /// </summary>
        /// <value>
        /// The custom type.
        /// </value>
        public string customType { get; set; }

        /// <summary>
        /// Primarily used for addtional Fiber filtering, N/A (lower speeds), FTTI/FTTB (higher speeds)
        /// </summary>
        public string ProductAlias { get; set; }

        /// <summary>
        /// Primarily used for finding LocationServiceStatus - On Net, Off Net, Near Net etc.
        /// </summary>
        public string BuildingStatus { get; set; }

        /// <summary>
        /// Flag to determine if the quote is a Broadband Quote with a Specific Epik speed requested
        /// </summary>
        public bool EpikBB { get; set; }
    }
}
