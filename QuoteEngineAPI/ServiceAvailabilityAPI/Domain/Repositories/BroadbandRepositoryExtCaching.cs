using ServiceAvailabilityAPI.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Domain.Configuration;
using Domain.SARepositories.Extensions;
using System.Runtime.Caching;
using Microsoft.Extensions.Caching.Memory;
using Domain.Model;
using System.Threading;

namespace Domain.Repositories
{
    public class BroadbandRepositoryExtCaching
    {
        #region Fields
        private ILogger _logger;
        private DatabaseOptions _databaseOptions;
        private static SemaphoreSlim _cacheSemaphore = new SemaphoreSlim(1, 1);
        private readonly IMemoryCache _memoryCache;
        #endregion

        public BroadbandRepositoryExtCaching(ILogger<BroadbandRepositoryExtCaching> logger, IOptions<DatabaseOptions> databaseOptions, IMemoryCache memoryCache)
        {
            _logger = logger; _databaseOptions = databaseOptions.Value;
            _memoryCache = memoryCache;
        }

        public async Task<IEnumerable<ProviderMappingDto>> GetProviderMapping()
        {

            IEnumerable<ProviderMappingDto> dtos;

            _logger.LogInformation($"{LoggingUtils.GetCallerName()}: Attempting to retrieve the cache");

            await _cacheSemaphore.WaitAsync();

            try
            {
                if (!_memoryCache.TryGetValue("ProviderMapping", out dtos))
                {
                    dtos = await GetProviderMappingsFromStoredProc();

                    // Set the cache options
                    var cacheOptions = new MemoryCacheEntryOptions()
                           .SetSlidingExpiration(TimeSpan.FromMinutes(10));

                    // Cache the data
                    _memoryCache.Set("ProviderMapping", dtos, cacheOptions);
                }
            }
            finally
            {
                _cacheSemaphore.Release();
            }

            _logger.LogInformation($"{LoggingUtils.GetCallerName()}: Collected {dtos.Count()} Items from the cache");
            return dtos;
        }

        public async Task<IEnumerable<ProviderMappingDto>> GetProviderMappingsFromStoredProc()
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
                                    ProviderName = sqlDataReader.GetStringEx("ProviderName"),
                                    ProductName = sqlDataReader.GetStringEx("ProductName"),
                                    ProductTech = sqlDataReader.GetStringEx("ProductTech"),
                                    GraniteProvider = sqlDataReader.GetStringEx("GraniteProvider"),
                                    GraniteProductGroup = sqlDataReader.GetStringEx("GraniteProductGroup"),
                                    GraniteAccessType = sqlDataReader.GetStringEx("GraniteAccessType"),
                                    CustomProducts = sqlDataReader.GetStringEx("CustomProducts")
                                });
                            }
                        }

                        if (dtos == null || dtos.Count < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (65330f61-9f59-4ca3-aa25-1355c566f677) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex) 
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (77ab1c59-081f-4516-9eb6-1b136984b947) Exception: {ex.Message}");
            }

            return dtos;
        }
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
    }
}
