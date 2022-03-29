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
    public class QuoteRepository
    {
		public QuoteRepository(ILogger<NetworkIntelligenceRepository> logger, IOptions<DatabaseOptions> databaseOptions)
		{
			_logger = logger;  _databaseOptions = databaseOptions.Value;
		}


        public async Task<int> GetQuoteProductIdFromLocationId(int quoteRequestLocationId)
        {
            int quoteRequestLocationProductId = 0;

            try
            {

                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.ServiceAvailabilitySqlServerConnectionString))
                using (SqlCommand cmd = new SqlCommand("[Quote].[GetLocationProductsByLocation]", sqlConnection) { CommandType = CommandType.StoredProcedure })
                {
                    cmd.Parameters.Add(new SqlParameter("SessionID", 0));
                    cmd.Parameters.Add(new SqlParameter("QuoteRequestLocationID", quoteRequestLocationId));
                    cmd.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
                    cmd.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
                    cmd.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 100 });
                    var errInfoOut = cmd.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
                    var returnCodeOut = cmd.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

                    await sqlConnection.OpenAsync();
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync()) quoteRequestLocationProductId = reader.GetInt32("QuoteRequestLocationProductId");
                    }

                    if (quoteRequestLocationProductId < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                        throw new Exception(errInfoOut.Value.ToString());
                }
            } 
            catch (Exception ex) { _logger.LogError("GetQuoteProductIdFromLocationId ["+ quoteRequestLocationProductId +"]", ex); }

            return quoteRequestLocationProductId;
        }

        #region Fields
        private ILogger _logger;
		private DatabaseOptions _databaseOptions;
		#endregion
	}
}
