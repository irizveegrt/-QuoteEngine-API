#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Domain.Configuration;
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
                using (SqlCommand sqlCommand = new SqlCommand("[Quote].[GetLocationProductsByLocation]", sqlConnection) { CommandType = CommandType.StoredProcedure })
                {
                    SqlParameter errInfoOut = AppendParameters(sqlCommand, quoteRequestLocationId);

                    await sqlConnection.OpenAsync();
                    using (SqlDataReader reader = await sqlCommand.ExecuteReaderAsync())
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

        /*
         * Experimental, for testing purposes only. TODO: replace with SP.
         */



        #region Helpers
        protected SqlParameter AppendParameters(SqlCommand sqlCommand, int quoteRequestLocationId)
        {
            sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
            sqlCommand.Parameters.Add(new SqlParameter("QuoteRequestLocationID", quoteRequestLocationId));
            sqlCommand.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
            sqlCommand.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
            sqlCommand.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 100 });
            SqlParameter errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
            sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

            return errInfoOut;
        }                
        #endregion

        #region Fields
        private ILogger _logger;
		private DatabaseOptions _databaseOptions;
		#endregion
	}
}
