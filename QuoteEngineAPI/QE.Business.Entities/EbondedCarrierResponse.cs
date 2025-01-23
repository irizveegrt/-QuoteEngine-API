using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    /// <summary>
    /// The ComcastResponse class represents the response received from Comcast when checking for service availability.
    /// </summary>
    public class ComcastResponse
    {
        /// <summary>
        /// Gets or sets the error object. This object contains information about any errors that occurred while processing the request.
        /// </summary>
        public object error { get; set; }

        /// <summary>
        /// Gets or sets the status of the response. This is a string representation of the status of the request.
        /// </summary>
        public string status { get; set; }

        /// <summary>
        /// Gets or sets the timestamp of the response. This is the date and time when the response was generated.
        /// </summary>
        public DateTime timestamp { get; set; }

        /// <summary>
        /// Gets or sets the data of the response. This is an array of ComcastResponse objects that contains the data returned in the response.
        /// </summary>
        public ComcastResponse[] data { get; set; }
    }

    /// <summary>
    /// The ComcastPrequalResponse class represents the prequalification response received from Comcast when checking for service availability.
    /// </summary>
    public class ComcastPrequalResponse
    {
        /// <summary>
        /// Gets or sets the index of the response. This is an optional integer that represents the index of the response in the array of responses.
        /// </summary>
        public int? index { get; set; }

        /// <summary>
        /// Gets or sets the serviceability ID field. This is an optional integer that represents the serviceability ID of the response.
        /// </summary>
        public int? serviceabilityIdField { get; set; }

        /// <summary>
        /// Gets or sets the prequalification results field. This is a string that represents the prequalification results of the response.
        /// </summary>
        public string prequalResultsField { get; set; }
    }
}
