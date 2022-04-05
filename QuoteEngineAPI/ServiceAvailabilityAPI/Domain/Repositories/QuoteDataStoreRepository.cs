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
    public class QuoteDataStoreRepository
    {
		public QuoteDataStoreRepository(ILogger<QuoteDataStoreRepository> logger, IOptions<DatabaseOptions> databaseOptions)
		{
			_logger = logger;  _databaseOptions = databaseOptions.Value;
		}

        public async Task<int> InsertMessage(int partnerRequestId, string responseJson)
        {
            int messageId = 0;

            try
            {
                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingDataStoreConnectionString)) 
                using (SqlCommand sqlCommand = new SqlCommand("[dbo].[InsertMessage]", sqlConnection) { CommandType = CommandType.StoredProcedure })
                {
                    SqlParameter sqlParameterMessageId;

                    SqlParameter errInfoOut = AppendParameters(sqlCommand, partnerRequestId, responseJson, out sqlParameterMessageId);

                    await sqlConnection.OpenAsync(); await sqlCommand.ExecuteNonQueryAsync();

                    messageId = sqlParameterMessageId.Value != DBNull.Value && sqlParameterMessageId.Value != null && !string.IsNullOrEmpty(sqlParameterMessageId.Value.ToString()) ? (int)sqlParameterMessageId.Value : -1;

                    if (messageId < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                        throw new Exception(errInfoOut.Value.ToString());
                }
            } 
            catch (Exception ex) { _logger.LogError("InsertMessage ["+ partnerRequestId +"]", ex); }

            return messageId;
        }

        #region Helpers
        protected SqlParameter AppendParameters(SqlCommand sqlCommand, int partnerRequestId, string responseJson, out SqlParameter messageId)
        {
            sqlCommand.Parameters.Add(new SqlParameter("PartnerRequestID", partnerRequestId));
            sqlCommand.Parameters.Add(new SqlParameter("MsgTypeId", 1));
            sqlCommand.Parameters.Add(new SqlParameter("MessageJSON", responseJson));
            sqlCommand.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
            sqlCommand.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
            SqlParameter errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
            sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });
            messageId = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "MessageId", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

            return errInfoOut;
        }                
        #endregion

        #region Fields
        private ILogger _logger;
		private DatabaseOptions _databaseOptions;
		#endregion
	}
}
