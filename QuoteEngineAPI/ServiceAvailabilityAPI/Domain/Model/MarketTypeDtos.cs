using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Model
{
    /// <summary>
    /// The MarketTypeDtos class is a data transfer object (DTO) that represents the market type information for a specific carrier.
    /// This class is part of the Quoting Engine API, which is used to provide the best information based on the quote and product requested.
    /// </summary>
    public class MarketTypeDtos
    {
        /// <summary>
        /// Gets or sets the Carrier property.
        /// This property represents the name of the carrier (e.g., Comcast, AT&amp;T, Verizon, Windstream, etc.).
        /// </summary>
        /// <value>
        /// A string representing the name of the carrier.
        /// </value>
        public string Carrier { get; set; }

        /// <summary>
        /// Gets or sets the MarketType property.
        /// This property represents the type of market for the carrier (e.g., residential, business, etc.).
        /// </summary>
        /// <value>
        /// A string representing the type of market for the carrier.
        /// </value>
        public string MarketType { get; set; }
    }
}
