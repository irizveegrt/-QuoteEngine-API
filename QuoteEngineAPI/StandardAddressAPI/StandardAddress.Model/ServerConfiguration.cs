using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StandardAddressAPI.Models
{
    /// <summary>
    /// The ServerConfiguration class is used to store the configuration details for the Quoting Engine. 
    /// It includes the base URL for the Melissa Data Client, the URL for the Quote Engine (QE), and the URL for the Service Availability.
    /// </summary>
    public class ServerConfiguration
    {
        /// <summary>
        /// Gets or sets the connection string for the Quoting SQL Server.
        /// </summary>
        /// <value>
        /// The connection string for the Quoting SQL Server.
        /// </value>
        public string QuotingSqlServerConnectionString { get; set; }

        /// <summary>
        /// Gets or sets the base URL for the Melissa Data Client. 
        /// Melissa Data is used to standardize the address provided by the customer. 
        /// </summary>
        /// <value>
        /// The base URL for the Melissa Data Client.
        /// </value>
        public string MelissaDataClientBaseUrl { get; set; }

        /// <summary>
        /// The Customer ID for Melissa Data for Authentication
        /// </summary>
        public string MelissaDataCustomerID { get; set; }

        /// <summary>
        /// Gets or sets the URL for the Quote Engine (QE). 
        /// The QE is used to generate quotes for the customer based on the product requested. 
        /// </summary>
        /// <value>
        /// The URL for the Quote Engine.
        /// </value>
        public string QEUrl { get; set; }

        /// <summary>
        /// Gets or sets the URL for the Service Availability. 
        /// The Service Availability is used to check the availability of various carriers at the customer's address.
        /// </summary>
        /// <value>
        /// The URL for the Service Availability.
        /// </value>
        public string ServiceAvailabilityUrl { get; set; }

        /// <summary>
        /// Config class for Elastic APM
        /// </summary>
        public ElasticAPM ElasticAPMConfig { get; set; }
    }

    public class ElasticAPM
    {
        /// <summary>
        /// The name of the service to be tagged in Elastic, IE: QE-ServiceAvailability-API
        /// </summary>
        public string ServiceName { get; set; }

        /// <summary>
        /// Secret token for the APM Agent to use to authenticate
        /// </summary>
        public string SecretToken { get; set; }

        /// <summary>
        /// Elastic endpoint URL for the APM Agent
        /// </summary>
        public string ServerUrl { get; set; }

        /// <summary>
        /// UAT, Prod etc.
        /// </summary>
        public string Environment { get; set; }
    }
}
