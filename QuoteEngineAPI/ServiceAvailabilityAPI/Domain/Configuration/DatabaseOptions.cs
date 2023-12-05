using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Configuration
{
    /// <summary>
    /// The DatabaseOptions class is used to set and get the database connection strings and application details for the Quoting Engine.
    /// </summary>
    public class DatabaseOptions
    {
        /// <summary>
        /// Gets or sets the name of the application.
        /// </summary>
        /// <value>
        /// A string representing the application name.
        /// </value>
        public string ApplicationName { get; set; }

        /// <summary>
        /// Gets or sets the code of the application.
        /// </summary>
        /// <value>
        /// A string representing the application code.
        /// </value>
        public string ApplicationCode { get; set; }

        /// <summary>
        /// Gets or sets the connection string for the Quoting Engine.
        /// </summary>
        /// <value>
        /// A string representing the connection string for the Quoting Engine.
        /// </value>
        public string QuotingConnectionString { get; set; }

        /// <summary>
        /// Gets or sets the connection string for the Cornerstone database.
        /// </summary>
        /// <value>
        /// A string representing the connection string for the Cornerstone database.
        /// </value>
        public string CornerstoneConnectionString { get; set; }

        /// <summary>
        /// Gets or sets the server connection string for the Cornerstone database.
        /// </summary>
        /// <value>
        /// A string representing the server connection string for the Cornerstone database.
        /// </value>
        public string CornerstoneServerConnectionString { get; set; }

        /// <summary>
        /// Gets or sets the server connection string for the Cornerstone database for Canada
        /// </summary>
        public string CanadaCornerstoneServerConnectionString { get; set; }
    }
}