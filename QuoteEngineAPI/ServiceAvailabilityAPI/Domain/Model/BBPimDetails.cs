using DomainQE.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Domain.Model
{
    /// <summary>
    /// Broadband PIM Details for specific Vendor and Speeds
    /// </summary>
    public class BBPimDetails
    {
        /// <summary>
        /// The vendor for PIM, IE: Comcast
        /// </summary>
        public string vendor { get; set; }

        /// <summary>
        /// The download unit
        /// </summary>
        public GraniteSpeedAndUnit download { get; set; }

        /// <summary>
        /// The upload unit
        /// </summary>
        public GraniteSpeedAndUnit upload { get; set; }
    }
}
