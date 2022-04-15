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
using Dapper;
#endregion

namespace ServiceAvailabilityAPI.Repositories
{
    public class QuoteRepository
    {
		public QuoteRepository(ILogger<NetworkIntelligenceRepository> logger, IOptions<DatabaseOptions> databaseOptions)
		{
			_logger = logger;  _databaseOptions = databaseOptions.Value;
		}

        public async Task<int> GetQuoteRequeatIdFromLocationId(int quoteRequestLocationId)
        {
            int quoteRequestId = 0;

            try
            {
                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
                using (SqlCommand sqlCommand = new SqlCommand("[Quote].[GetLocationProductsByLocation]", sqlConnection) { CommandType = CommandType.StoredProcedure })
                {
                    SqlParameter errInfoOut = AppendParameters(sqlCommand, quoteRequestLocationId);

                    await sqlConnection.OpenAsync();
                    using (SqlDataReader reader = await sqlCommand.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync()) quoteRequestId = reader.GetInt32("QuoteRequestID");
                    }

                    if (quoteRequestId < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                        throw new Exception(errInfoOut.Value.ToString());
                }
            } 
            catch (Exception ex) { _logger.LogError("GetQuoteProductIdFromLocationId ["+ quoteRequestLocationId +"]", ex); }

            return quoteRequestId;
        }

        public async Task UpdateQuoteDetailStatus(int quoteid, string status)
        {
            if (quoteid <= 0 || string.IsNullOrEmpty(status))
            {
                _logger.LogError($"Error in UpdateQuoteDetailStatus, invalid QuoteRequestLocationProductID  or status.");
                return;
            }


            var p = new DynamicParameters();
            p.Add("@QuoteRequestLocationProductID", value: quoteid, dbType: DbType.Int32, direction: ParameterDirection.Input);
            p.Add("@QuoteRequestStatus", value: status, dbType: DbType.String, direction: ParameterDirection.Input);


            p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
            p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
            p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
            await cnn.ExecuteAsync("Quoting.Quote.UpdateQuoteLocationProductStatus", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

            if (p.Get<dynamic>("@ReturnCode") != null)
            {
                int errorCode = p.Get<int>("@ReturnCode");
                string errorInfo = p.Get<string>("@ErrInfo");
                if (errorCode != 0)
                {
                    _logger.LogError($"Error in Update Quote Detail Status calling QuoteDB: {errorInfo } Return Code: {errorCode}");
                }
            }

            return;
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
