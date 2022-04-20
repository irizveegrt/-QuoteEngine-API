#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Dapper;
using Domain.Configuration;
using Domain.SARepositories.Extensions;
using ServiceAvailabilityAPI.Models;
#endregion

namespace ServiceAvailabilityAPI.Repositories
{
    public class QuoteRepository
    {
		public QuoteRepository(ILogger<QuoteRepository> logger, IOptions<DatabaseOptions> databaseOptions)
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

        public async Task<IEnumerable<QuoteRequestLocationProduct>> GetLocationProductsByLocationId(int quoteRequestLocationId)
        {
            var dtos = new List<QuoteRequestLocationProduct>();
            try
            {
                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
                {
                    await sqlConnection.OpenAsync();

                    using (SqlCommand sqlCommand = new SqlCommand("[Quote].[GetLocationProductsByLocation]", sqlConnection) { CommandType = CommandType.StoredProcedure })
                    {
                        SqlParameter errInfoOut = AppendParameters(sqlCommand, quoteRequestLocationId);

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(new QuoteRequestLocationProduct
                                {
                                    QuoteRequestId                = sqlDataReader.GetInt32("QuoteRequestId"),
                                    QuoteRequestLocationId        = sqlDataReader.GetInt32("QuoteRequestLocationId"),
                                    ExternalQuoteId               = sqlDataReader.GetStringEx("ExternalQuoteId"),
                                    ParentMacnum                  = sqlDataReader.GetStringEx("ParentMacnum"),
                                    QuoteRequestStatusId          = sqlDataReader.GetInt32("QuoteRequestStatusId"),
                                    QuoteRequestStatus            = sqlDataReader.GetStringEx("QuoteRequestStatus"),
                                    QuoteCustomerName             = sqlDataReader.GetStringEx("QuoteCustomerName"),
                                    QuoteContactName              = sqlDataReader.GetStringEx("QuoteContactName"),
                                    QuoteContactNumber            = sqlDataReader.GetStringEx("QuoteContactNumber"),
                                    QuoteContactEmail             = sqlDataReader.GetStringEx("QuoteContactEmail"),
                                    LocationName                  = sqlDataReader.GetStringEx("LocationName"),
                                    LocationAddress               = sqlDataReader.GetStringEx("LocationAddress"),
                                    City                          = sqlDataReader.GetStringEx("City"),
                                    State                         = sqlDataReader.GetStringEx("State"),
                                    ZipCode                       = sqlDataReader.GetStringEx("ZipCode"),
                                    BuildingApt                   = sqlDataReader.GetStringEx("BuildingApt"),
                                    FloorSuite                    = sqlDataReader.GetStringEx("FloorSuite"),
                                    PhoneNumber                   = sqlDataReader.GetStringEx("PhoneNumber"),
                                    StandardizedAddress1          = sqlDataReader.GetStringEx("StandardizedAddress1"),
                                    StandardizedAddress2          = sqlDataReader.GetStringEx("StandardizedAddress2"),
                                    StandardizedCity              = sqlDataReader.GetStringEx("StandardizedCity"),
                                    StandardizedState             = sqlDataReader.GetStringEx("StandardizedState"),
                                    StandardizedZipCode           = sqlDataReader.GetStringEx("StandardizedZipCode"),
                                    QuoteRequestLocationProductId = sqlDataReader.GetInt32("QuoteRequestLocationProductId"),
                                    QuoteLocationProductStatusId  = sqlDataReader.GetInt32("QuoteLocationProductStatusId"),
                                    QuoteLocationProductStatus    = sqlDataReader.GetStringEx("QuoteLocationProductStatus"),
                                    ProductFamily                 = sqlDataReader.GetStringEx("ProductFamily"),
                                    ProductType                   = sqlDataReader.GetStringEx("ProductType"),
                                    AccessType2                   = sqlDataReader.GetStringEx("AccessType2"),
                                    DownloadCircuitSpeedinMbps    = sqlDataReader.GetDecimal("DownloadCircuitSpeedinMbps"),
                                    CircuitSpeedUnit              = sqlDataReader.GetStringEx("CircuitSpeedUnit"),
                                    UploadCircuitSpeedinMbps      = sqlDataReader.GetDecimal("UploadCircuitSpeedinMbps"),
                                    DisplaySpeed                  = sqlDataReader.GetStringEx("DisplaySpeed"),
                                    IpType                        = sqlDataReader.GetStringEx("IpType"),
                                    IpQuantity                    = sqlDataReader.GetInt32("IpQuantity"),
                                    Term                          = sqlDataReader.GetStringEx("Term")
                                });
                            }
                        }

                        if (dtos == null || dtos.Count < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            } 
            catch (Exception ex) { _logger.LogError("GetLocationProductsByLocationId ["+ quoteRequestLocationId +"]", ex); }

            return dtos;
        }

        public async Task<IEnumerable<ProviderMappingDto>> GetProviderMapping()
        {
            var dtos = new List<ProviderMappingDto>();
            try
            {
                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
                {
                    await sqlConnection.OpenAsync();

                    using (SqlCommand sqlCommand = new SqlCommand("[Serviceability].[GetConnectBaseMapping]", sqlConnection) { CommandType = CommandType.StoredProcedure })
                    {
                        SqlParameter errInfoOut = AppendParameters(sqlCommand);

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(new ProviderMappingDto 
                                {
                                    ProviderName        = sqlDataReader.GetStringEx("ProviderName"),
                                    ProductName         = sqlDataReader.GetStringEx("ProductName"),
                                    ProductTech         = sqlDataReader.GetStringEx("ProductTech"),
                                    GraniteProvider     = sqlDataReader.GetStringEx("GraniteProvider"),
                                    GraniteProductGroup = sqlDataReader.GetStringEx("GraniteProductGroup"),
                                    GraniteAccessType   = sqlDataReader.GetStringEx("GraniteAccessType")
                                });
                            }
                        }

                        if (dtos == null || dtos.Count < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }  catch (Exception ex) { _logger.LogError("GetProviderMapping", ex); }

            return dtos;
        }

        public async Task UpdateQuoteDetailStatus(int quoteid, string status)
        {
            if (quoteid <= 0 || string.IsNullOrEmpty(status))
            {
                _logger.LogError($"Error in UpdateQuoteDetailStatus, invalid QuoteRequestLocationProductID  or status.");
                return;
            }


            var p = new DynamicParameters();
            p.Add("@QuoteRequestLocationProductID", value: quoteid);
            p.Add("@QuoteRequestStatus", value: status);
            p.Add("@AppCorrelationID", value: "");
            p.Add("@MachineName", value: "");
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



        #region Helpers
        protected SqlParameter AppendParameters(SqlCommand sqlCommand, int quoteRequestLocationId = int.MinValue)
        {
            sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
            if (quoteRequestLocationId > 0)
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
