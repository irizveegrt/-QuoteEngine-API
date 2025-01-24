using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    /// <summary>
    /// Represents the response from the A3/Salesforce system after a quote request has been processed.
    /// </summary>
    public class A3Response
    {
        /// <summary>
        /// Gets or sets a value indicating whether the response contains errors.
        /// </summary>
        /// <value>
        ///   <c>true</c> if the response contains errors; otherwise, <c>false</c>.
        /// </value>
        public bool hasErrors { get; set; }

        /// <summary>
        /// Gets or sets the results of the quote request.
        /// </summary>
        /// <value>
        /// The results of the quote request.
        /// </value>
        public A3Result[] results { get; set; }
    }

    /// <summary>
    /// Represents a single result from a quote request to the A3/Salesforce system.
    /// </summary>
    public class A3Result
    {
        /// <summary>
        /// Gets or sets the reference ID of the quote request.
        /// </summary>
        /// <value>
        /// The reference ID of the quote request.
        /// </value>
        public string referenceId { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request.
        /// </summary>
        /// <value>
        /// The ID of the quote request.
        /// </value>
        public string id { get; set; }
    }
}
