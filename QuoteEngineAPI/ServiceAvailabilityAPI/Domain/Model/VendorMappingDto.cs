using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Models
{
    /// <summary>
    /// The VendorMappingDto class is a Data Transfer Object (DTO) that represents the mapping between the quote request location product and the Granite vendor.
    /// </summary>
    public class VendorMappingDto
    {
        /// <summary>
        /// Gets or sets the ID of the quote request location product. This is typically the unique identifier of the product for which a quote is being requested.
        /// </summary>
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the Granite vendor. This is the name of the vendor as recognized in the Granite system.
        /// </summary>
        public string GraniteVendor { get; set; }
        /// <summary>
        /// Get Product Type 
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Get Granite Product Group 
        /// </summary>
        public string GraniteProductGroup { get; set; }
    }
}
