using System;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    /// <summary>
    /// The QuotePOTSService class represents a quote for a Plain Old Telephone Service (POTS).
    /// </summary>
    public class QuotePOTSService
    {
    }

    /// <summary>
    /// The NPANXXResponse class represents the response from the NPANXX service, which includes details about the carrier, rate group, usage group, and other related information.
    /// </summary>
    public class NPANXXResponse
    {
        /// <summary>
        /// Gets or sets the quote location product ID.
        /// </summary>
        public int QuotelocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the carrier.
        /// </summary>
        public string Carrier { get; set; }

        /// <summary>
        /// Gets or sets the telephone number (TN).
        /// </summary>
        public string TN { get; set; }

        /// <summary>
        /// Gets or sets the carrier ID.
        /// </summary>
        public int CarrierId { get; set; }

        /// <summary>
        /// Gets or sets the state code.
        /// </summary>
        public string StateCode { get; set; }

        /// <summary>
        /// Gets or sets the rate group.
        /// </summary>
        public string RateGroup { get; set; }

        /// <summary>
        /// Gets or sets the usage group.
        /// </summary>
        public string UsageGroup { get; set; }

        /// <summary>
        /// Gets or sets the density zone.
        /// </summary>
        public string DensityZone { get; set; }

        /// <summary>
        /// Gets or sets the Operating Company Number (OCN).
        /// </summary>
        public string OCN { get; set; }

        /// <summary>
        /// Implicit operator that converts a Task of NPANXXResponse to NPANXXResponse.
        /// </summary>
        /// <param name="v">The Task of NPANXXResponse to convert.</param>
        /// <returns>The converted NPANXXResponse.</returns>
        /// <exception cref="NotImplementedException">Thrown when the method is not implemented.</exception>
        public static implicit operator NPANXXResponse(Task<NPANXXResponse> v)
        {
            throw new NotImplementedException();
        }
    }
}