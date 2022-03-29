#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SqlServer.Server;
using Domain.Configuration;
using Domain.SAModel;
using Domain.SARepositories.Extensions;
#endregion

namespace ServiceAvailabilityAPI.Repositories
{
    public class NetworkIntelligenceRepository
	{
		public NetworkIntelligenceRepository(ILogger<NetworkIntelligenceRepository> logger, IOptions<DatabaseOptions> databaseOptions)
		{
			_logger = logger;  _databaseOptions = databaseOptions.Value;
		}

        #region Fields
        private ILogger _logger;
		private DatabaseOptions _databaseOptions;
		#endregion
	}
}
