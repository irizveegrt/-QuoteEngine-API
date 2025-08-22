using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    /// <summary>
    /// Represents the class for managing Ebonded Carriers from UI.
    /// </summary>
    public class EbondedCarriersManage
    {
        /// <summary>
        /// Gets or sets the EbondedCarrierMappingID.
        /// </summary>
        public string EbondedCarrierMappingID { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Name.
        /// </summary>
        public string CarrierName { get; set; }

        /// <summary>
        /// Gets or sets the whether ebonded carrier is enabled/disabled.
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// Gets or sets the whether ebonded carrier is enabled/disabled.
        /// </summary>
        public DateTime? LastUpdate { get; set; }
    }
}
