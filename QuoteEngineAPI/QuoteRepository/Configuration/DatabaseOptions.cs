using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Configuration
{
    /// <summary>
    /// The DatabaseOptions class in the DomainQE.Configuration namespace.
    /// This class is used to store the configuration options for the database.
    /// </summary>
    /// <remarks>
    /// This class contains properties for the ApplicationName, ApplicationCode, and QuoteSqlServerConnectionString.
    /// </remarks>
    public class DatabaseOptions
    {
        /// <summary>
        /// Gets or sets the name of the application.
        /// </summary>
        /// <value>
        /// A string representing the name of the application.
        /// </value>
        public string ApplicationName { get; set; }

        /// <summary>
        /// Gets or sets the code of the application.
        /// </summary>
        /// <value>
        /// A string representing the code of the application.
        /// </value>
        public string ApplicationCode { get; set; }

        /// <summary>
        /// Gets or sets the SQL Server connection string for the Quote database.
        /// </summary>
        /// <value>
        /// A string representing the SQL Server connection string for the Quote database.
        /// </value>
        public string QuoteSqlServerConnectionString { get; set; }
    }
}