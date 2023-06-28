using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StandardAddressDataAccess.Configuration
{
    /// <summary>
    /// The DatabaseOptions class is used to set the connection string for the Quoting SQL Server.
    /// </summary>
    public class DatabaseOptions
    {
        //public string ApplicationName { get; set; }
        //public string ApplicationCode { get; set; }
        /// <summary>
        /// Gets or sets the connection string for the Quoting SQL Server.
        /// </summary>
        /// <value>
        /// The connection string for the Quoting SQL Server.
        /// </value>
        public string QuotingSqlServerConnectionString { get; set; }

    }
}
