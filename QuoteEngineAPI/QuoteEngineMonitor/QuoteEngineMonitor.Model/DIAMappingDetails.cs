using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteEngineMonitor.Model
{
    public class DIAMappingDetails
    {
        public int id { get; set; }

        /// <summary>
        /// Gets or sets the name of the provider or vendor.
        /// </summary>
        public string ProviderName { get; set; }

        /// <summary>
        /// The Standardized name for Granite
        /// </summary>
        public string StandardizedName { get; set; }

        /// <summary>
        /// Gets or sets the current network status. 
        /// </summary>
        public string NetworkStatus { get; set; }

        /// <summary>
        /// Gets or sets the type of product provider offers.        
        /// </summary>
        public string ProductType { get; set; }

        public bool IsActive { get; set; }
    }
}
