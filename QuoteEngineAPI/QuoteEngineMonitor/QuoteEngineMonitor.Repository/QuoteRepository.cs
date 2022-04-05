#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuoteEngineMonitor.Model;
#endregion

namespace QuoteEngineMonitor.Repository
{
	public class QuoteRepository
	{ 
		public QuoteRepository(ILogger<QuoteRepository> logger, IOptions<DatabaseOptions> databaseOptions)
		{
			_logger = logger; _databaseOptions = databaseOptions.Value;
		}

		#region Fields
		private ILogger _logger;
		private readonly DatabaseOptions _databaseOptions;
		#endregion

	}
}
