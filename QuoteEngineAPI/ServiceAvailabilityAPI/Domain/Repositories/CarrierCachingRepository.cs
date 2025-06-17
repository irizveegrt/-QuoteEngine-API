using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Domain.Configuration;
using Domain.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using static DomainQE.Models.Shared;
using ISpan = Elastic.Apm.Api.ISpan;
using ITransaction = Elastic.Apm.Api.ITransaction;

namespace Domain.Repositories
{
    public class CarrierCachingRepository
    {
        /// <summary>
        /// An instance of ILogger used for logging.
        /// </summary>
        private ILogger _logger;

        /// <summary>
        /// The ServerConfiguration instance used for accessing the server configuration.
        /// </summary>
        private readonly ServerConfiguration _config;

        private ConnectionMultiplexer redis;

        /// <summary>
        /// An instance of DatabaseOptions used for database connection settings.
        /// </summary>
        private DatabaseOptions _databaseOptions;

        /// <summary>
        /// Repository in charge of loading and setting the Carrier API Responses
        /// </summary>
        /// <param name="config">For the App Settings etc</param>
        /// <param name="logger"></param>
        /// <param name="databaseOptions"></param>
        public CarrierCachingRepository(
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<BroadbandRepositoryExtCaching> logger,
            IOptions<DatabaseOptions> databaseOptions
        )
        {
            _config = config.CurrentValue;
            _logger = logger;
            _databaseOptions = databaseOptions.Value;
        }

        /// <summary>
        /// Loads the Carrier API Responses from the Database then sets the Redis cache based on this.
        /// </summary>
        /// <returns>A bool indicating if the Redis cache was set.</returns>
        public async Task<bool> LoadAndCheck()
        {
            bool result = false;
            ITransaction transaction = APM.getTransaction("CarrierCacheLoad", "Cache");

            try
            {
                redis = ConnectionMultiplexer.Connect(_config.RedisConfig.Url);

                if (redis.IsConnected)
                {
                    _logger.LogInformation(
                        $"{LoggingUtils.GetCallerName()}: Redis Connection Succeeded to: {_config.RedisConfig.Url}"
                    );
                    var dbLoad = await RetrieveDatabaseCache();

                    if (dbLoad != null && dbLoad.Count > 0)
                    {
                        _logger.LogInformation("DB load complete");

                        RedisLoad(dbLoad);
                        result = true;
                    }

                    redis.Close();
                }
                else
                {
                    throw new Exception($"Connection Failed to: {_config.RedisConfig.Url}");
                }
            }
            catch (Exception ex)
            {
                APM.transactionCaptureException(transaction, ex);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()}: Error when bootstrapping Carrier Cache | Error: {ex.Message}"
                );
            }
            finally
            {
                APM.endTransaction(transaction);
            }

            return result;
        }

        /// <summary>
        /// Retrieves all Carrier API Responses from the SQL Database
        /// </summary>
        /// <returns>List of Cache Carrier API Response records</returns>
        public async Task<List<CarrierDatabaseCacheRecord>> RetrieveDatabaseCache()
        {
            var p = new DynamicParameters();
            ISpan span = APM.getSpan("RedisDatabase", "mssql");
            var result = new List<CarrierDatabaseCacheRecord>();

            try
            {
                p.Add(
                    "@AppCorrelationID",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@MachineName",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ErrInfo",
                    dbType: DbType.String,
                    size: 4000,
                    direction: ParameterDirection.Output
                );
                p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
                var results = await cnn.QueryAsync<CarrierDatabaseCacheRecord>(
                    "Quoting.Cache.GetAllResponses",
                    param: p,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 600
                );
                ISpan childSpan = APM.getChildSpan("ReadingDatabase", "custom");

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    int errorCode = p.Get<int>("@ReturnCode");
                    string errorInfo = p.Get<string>("@ErrInfo");
                    if (errorCode != 0)
                    {
                        _logger.LogError(
                            $"{LoggingUtils.GetCallerName()} (7a2e00c4-a960-45db-9737-6b224dcf8b7e): Error when getting Carrier Response from Database | Calling Cache.GetAllResponses: {errorInfo} Return Code: {errorCode}"
                        );
                    }
                    APM.endSpan(childSpan);
                    return null;
                }
                else
                {
                    // Remove older than 100 days
                    result = results
                        .Where(x =>
                        {
                            var difference = DateTime.Now - x.CreateDate;

                            if ((int)difference.TotalDays < 100)
                            {
                                return true;
                            }
                            else
                            {
                                return false;
                            }
                        })
                        .ToList();
                    APM.endSpan(childSpan);
                }
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);

                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (7a2e00c4-a960-45db-9737-6b224dcf8b7e): Error when getting Carrier Response from Database | Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return result;
        }

        /// <summary>
        /// Sets the Redis cache from the SQL Database
        /// </summary>
        /// <param name="dbCache">List of API Responses and corresponding Addresses</param>
        public void RedisLoad(List<CarrierDatabaseCacheRecord> dbCache)
        {
            ISpan span = APM.getSpan("RedisCaching", "Redis");
            try
            {
                // Seperate each Carrier into it's own List
                List<List<CarrierDatabaseCacheRecord>> apiResponses =
                    new List<List<CarrierDatabaseCacheRecord>>();
                var distinctCarriers = dbCache.Select(x => x.API).Distinct().ToList();

                foreach (var carrier in distinctCarriers)
                {
                    apiResponses.Add(
                        dbCache
                            .Where(x =>
                                StringHelper.CompareString(
                                    x.API,
                                    carrier,
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                            .ToList()
                    );
                }

                RedisModel redisModel = new RedisModel();

                foreach (var carrierResponses in apiResponses)
                {
                    var firstRecord = carrierResponses.FirstOrDefault();

                    if (firstRecord != null)
                    {
                        switch (firstRecord.API)
                        {
                            case string API
                                when StringHelper.CompareString(
                                    API,
                                    RedisEnums.Databases.ATT.ToString(),
                                    StringHelper.ComparisonType.Equals
                                ):
                                redisModel.currentDatabase = RedisEnums.Databases.ATT;
                                break;
                            case string API
                                when StringHelper.CompareString(
                                    API,
                                    RedisEnums.Databases.BRIGHTSPEED.ToString(),
                                    StringHelper.ComparisonType.Equals
                                ):
                                redisModel.currentDatabase = RedisEnums.Databases.BRIGHTSPEED;
                                break;
                            case string API
                                when StringHelper.CompareString(
                                    API,
                                    RedisEnums.Databases.COMCAST.ToString(),
                                    StringHelper.ComparisonType.Equals
                                ):
                                redisModel.currentDatabase = RedisEnums.Databases.COMCAST;
                                break;
                            case string API
                                when StringHelper.CompareString(
                                    API,
                                    RedisEnums.Databases.FRONTIER.ToString(),
                                    StringHelper.ComparisonType.Equals
                                ):
                                redisModel.currentDatabase = RedisEnums.Databases.FRONTIER;
                                break;
                            case string API
                                when StringHelper.CompareString(
                                    API,
                                    RedisEnums.Databases.LUMEN.ToString(),
                                    StringHelper.ComparisonType.Equals
                                ):
                                redisModel.currentDatabase = RedisEnums.Databases.LUMEN;
                                break;
                            case string API
                                when StringHelper.CompareString(
                                    API,
                                    RedisEnums.Databases.SPECTRUM.ToString(),
                                    StringHelper.ComparisonType.Equals
                                ):
                                redisModel.currentDatabase = RedisEnums.Databases.SPECTRUM;
                                break;
                            case string API
                                when StringHelper.CompareString(
                                    API,
                                    RedisEnums.Databases.VERIZON.ToString(),
                                    StringHelper.ComparisonType.Equals
                                ):
                                redisModel.currentDatabase = RedisEnums.Databases.VERIZON;
                                break;
                            case string API
                                when StringHelper.CompareString(
                                    API,
                                    RedisEnums.Databases.VERIZONV2.ToString(),
                                    StringHelper.ComparisonType.Equals
                                ):
                                redisModel.currentDatabase = RedisEnums.Databases.VERIZONV2;
                                break;
                            case string API
                                when StringHelper.CompareString(
                                    API,
                                    RedisEnums.Databases.WINDSTREAM.ToString(),
                                    StringHelper.ComparisonType.Equals
                                ):
                                redisModel.currentDatabase = RedisEnums.Databases.WINDSTREAM;
                                break;
                            default:
                                redisModel.currentDatabase = RedisEnums.Databases.NoCarrier;
                                break;
                        }

                        if (redisModel.currentDatabase != RedisEnums.Databases.NoCarrier)
                        {
                            var currentDatabase = redis.GetDatabase(
                                ((int)redisModel.currentDatabase)
                            );
                            foreach (var record in carrierResponses)
                            {
                                var expireTimeSpan =
                                    record.CreateDate.AddDays(100) - record.CreateDate;
                                currentDatabase.StringSet(
                                    redisModel.GetAddressHaskKey(record),
                                    record.ApiResponse,
                                    expireTimeSpan
                                );
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (dd613044-f772-499a-81ee-fad6606f2183) Error: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }
        }
    }
}
