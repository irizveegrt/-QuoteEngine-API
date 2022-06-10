using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Configuration
{
	public class DatabaseOptions
	{
		public string ApplicationName { get; set; }
		public string ApplicationCode { get; set; }
		public string QuotingConnectionString { get; set; }
		public string CornerstoneConnectionString { get; set; }
		public string CornerstoneServerConnectionString { get; set; }
	}
}
