using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Configuration
{
	public class DatabaseOptions
	{
		public string ApplicationName { get; set; }
		public string ApplicationCode { get; set; }
		public string QuoteSqlServerConnectionString { get; set; }
	}
}
