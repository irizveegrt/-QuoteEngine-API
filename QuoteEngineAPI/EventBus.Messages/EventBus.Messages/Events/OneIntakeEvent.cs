using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventBus.Messages.Events
{
    public class OneIntakeDIAEvent : ConnectedToFiberBroadbandEvent
    {
        /// <summary>
        /// Represents the BB Circuit details
        /// </summary>
        public List<OneIntakeNetworkIntelligenceApiV6Location> Locations { get; set; } = new();
    }

    /// <summary>
    /// Override for the basic Broadband Event for OneIntake quotes
    /// </summary>
    public class OneIntakeBroadbandEvent : ConnectedToFiberBroadbandEvent
    {
        /// <summary>
        /// Represents the BB Circuit details
        /// </summary>
        public List<OneIntakeNetworkIntelligenceApiV6Location> Locations { get; set; } = new();        
    }

    /// <summary>
    /// The specific BB Location information for OneIntake locations
    /// </summary>
    public class OneIntakeNetworkIntelligenceApiV6Location : NetworkIntelligenceApiV6Location
    {
        /// <summary>
        /// The vendor the OneIntake requested
        /// </summary>
        public string vendor { get; set; }

        /// <summary>
        /// For MNS Bundles in the Product Desc field
        /// </summary>
        public string ProductDesc { get; set; }

        /// <summary>
        /// Primarily for DIA, GSE, PIP
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// The Quote Request Location Product ID
        /// </summary>
        public int QuoteRequestLocationProductId { get; set; }
    }
}
