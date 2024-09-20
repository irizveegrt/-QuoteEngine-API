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
using Elastic.Apm.Api;
using Dapper;

namespace Domain.Repositories
{
    /// <summary>
    /// This class is part of the Quoting Engine API and is responsible for caching and retrieving broadband provider mapping data.
    /// </summary>
    public class BroadbandRepositoryExtCaching
    {
        #region Fields

        /// <summary>
        /// An instance of ILogger used for logging.
        /// </summary>
        private ILogger _logger;

        /// <summary>
        /// An instance of DatabaseOptions used for database connection settings.
        /// </summary>
        private DatabaseOptions _databaseOptions;

        /// <summary>
        /// A SemaphoreSlim object used to limit the number of threads that can access a resource or pool of resources concurrently.
        /// </summary>
        private static SemaphoreSlim _cacheSemaphore = new SemaphoreSlim(1, 1);

        /// <summary>
        /// An instance of IMemoryCache used for caching data.
        /// </summary>
        private readonly IMemoryCache _memoryCache;

        #endregion

        /// <summary>
        /// Initializes a new instance of the BroadbandRepositoryExtCaching class.
        /// </summary>
        /// <param name="logger">An instance of ILogger used for logging.</param>
        /// <param name="databaseOptions">An instance of IOptions of type DatabaseOptions used for database connection settings.</param>
        /// <param name="memoryCache">An instance of IMemoryCache used for caching data.</param>
        public BroadbandRepositoryExtCaching(ILogger<BroadbandRepositoryExtCaching> logger, IOptions<DatabaseOptions> databaseOptions, IMemoryCache memoryCache)
        {
            _logger = logger;
            _databaseOptions = databaseOptions.Value;
            _memoryCache = memoryCache;
        }

        /// <summary>
        /// Asynchronously retrieves a collection of ProviderMappingDto objects from the cache or, if not present in the cache, from the stored procedure.
        /// </summary>
        ///<param name="refreshCache">Bool value representing to refresh cache whenever Connect Base Mapping record is updated.</param>
        /// <remarks>
        /// This method first attempts to retrieve the ProviderMappingDto collection from the memory cache using the key "ProviderMapping".
        /// If the collection is not found in the cache, it retrieves the data from the stored procedure by calling GetProviderMappingsFromStoredProc() method.
        /// The retrieved data is then cached with a sliding expiration of 2 hours.
        /// </remarks>
        /// <returns>
        /// A Task that represents the asynchronous operation, containing an IEnumerable of ProviderMappingDto objects.
        /// </returns>
        public async Task<IEnumerable<ProviderMappingDto>> GetProviderMapping(bool refreshCache = false)
        {
            //var curSpan = Elastic.Apm.Agent.Tracer.CurrentSpan;
            ISpan childSpan = APM.getChildSpan("NetworkIntelligence-ConnectBase-Cache", "custom");

            /*if (curSpan != null)
            {
                childSpan = curSpan.StartSpan("NetworkIntelligence-ConnectBase-Cache", "custom");
            }*/

            IEnumerable<ProviderMappingDto> dtos;

            _logger.LogInformation($"{LoggingUtils.GetCallerName()}: Attempting to retrieve the cache");

            if (!_memoryCache.TryGetValue("ProviderMapping", out dtos) || refreshCache)
            {
                try
                {
                    await _cacheSemaphore.WaitAsync();
                    dtos = await GetProviderMappingsFromStoredProc();

                    // Set the cache options
                    var cacheOptions = new MemoryCacheEntryOptions()
                            .SetSlidingExpiration(TimeSpan.FromHours(2));

                    // Cache the data
                    _memoryCache.Set("ProviderMapping", dtos, cacheOptions);
                }
                catch (Exception ex)
                {
                    /*if (childSpan != null)
                    {
                        childSpan.CaptureException(ex);
                    }*/
                    APM.spanCaptureException(childSpan, ex);

                    throw;
                }
                finally
                {
                    /*if (childSpan != null)
                    {
                        childSpan.End();
                    }*/
                    APM.endSpan(childSpan);

                    _cacheSemaphore.Release();
                }                
            }            

            _logger.LogInformation($"{LoggingUtils.GetCallerName()}: Collected {dtos.Count()} Items from the cache");
            return dtos;
        }
        
        /// <summary>
        /// This function retrieves a list of ProviderMappingDto objects from the database by executing a stored procedure.
        /// It establishes a connection to the database, executes the stored procedure, and reads the results into a list of ProviderMappingDto objects.
        /// If there are no results or an error occurs during the process, an exception is thrown and logged.
        /// </summary>
        /// <returns>A list of ProviderMappingDto objects containing the mapping information between providers and products.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the process.</exception>
        /// <exception cref="Exception">Thrown when an error occurs during the process.</exception>
        public async Task<IEnumerable<ProviderMappingDto>> GetProviderMappingsFromStoredProc()
        {
            var dtos = new List<ProviderMappingDto>();
            try
            {
                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
                {
                    await sqlConnection.OpenAsync();
                    var parameters = new DynamicParameters();
                    SqlParameter errInfoOut = AppendParameters(parameters);

                    dtos = (List<ProviderMappingDto>)await sqlConnection.QueryAsync<ProviderMappingDto>(
                        "[Serviceability].[GetConnectBaseMapping]",
                        parameters,
                        commandType: CommandType.StoredProcedure
                    );

                    if (dtos == null || dtos.Count < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                        throw new Exception(errInfoOut.Value.ToString());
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

        /// <summary>
        /// Appends a set of parameters to the given SqlCommand object, with optional quoteRequestLocationId parameter.
        /// </summary>
        /// <param name="sqlCommand">The SqlCommand object to which the parameters will be added.</param>
        /// <param name="quoteRequestLocationId">Optional parameter, default value is int.MinValue. If the value is greater than 0, a new SqlParameter with the name "QuoteRequestLocationID" will be added to the sqlCommand.</param>
        /// <returns>Returns a SqlParameter object with the name "ErrInfo", which is an output parameter of SqlDbType.VarChar and has a size of -1.</returns>
        /// <remarks>
        /// The following parameters are added to the sqlCommand object:
        /// - SessionID: Default value is 0.
        /// - QuoteRequestLocationID: Only added if quoteRequestLocationId is greater than 0.
        /// - MachineName: Default value is DBNull.Value, SqlDbType is SqlDbType.VarChar.
        /// - AppCorrelationID: Default value is DBNull.Value, SqlDbType is SqlDbType.VarChar.
        /// - ApplicationName: Value is _databaseOptions.ApplicationName, SqlDbType is SqlDbType.VarChar, Size is 100.
        /// - ErrInfo: SqlDbType is SqlDbType.VarChar, Direction is ParameterDirection.Output, Size is -1.
        /// - ReturnCode: SqlDbType is SqlDbType.Int, Direction is ParameterDirection.Output.
        /// </remarks>
        protected SqlParameter AppendParameters(DynamicParameters parameters, int quoteRequestLocationId = int.MinValue)
        {
            parameters.Add("SessionID", 0);
            if (quoteRequestLocationId > 0)
                parameters.Add("QuoteRequestLocationID", quoteRequestLocationId);
            parameters.Add("MachineName", dbType: DbType.String, value: DBNull.Value);
            parameters.Add("AppCorrelationID", dbType: DbType.String, value: DBNull.Value);
            parameters.Add("ApplicationName", _databaseOptions.ApplicationName, dbType: DbType.String, size: 100);

            var errInfoOut = new SqlParameter
            {
                ParameterName = "ErrInfo",
                SqlDbType = SqlDbType.VarChar,
                Direction = ParameterDirection.Output,
                Size = -1
            };
            parameters.Add("ErrInfo", dbType: DbType.String, direction: ParameterDirection.Output, size: -1);

            parameters.Add("ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            return errInfoOut;
        }
        /*protected SqlParameter AppendParameters(DynamicParameters parameters, int quoteRequestLocationId = int.MinValue)
        {
            parameters.Add(new SqlParameter("SessionID", 0));
            if (quoteRequestLocationId > 0)
                sqlCommand.Parameters.Add(new SqlParameter("QuoteRequestLocationID", quoteRequestLocationId));
            sqlCommand.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
            sqlCommand.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
            sqlCommand.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 100 });
            SqlParameter errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
            sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

            return errInfoOut;
        }*/
    }
}
