#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Domain.Model;
using DomainQE.Models;
using Elastic.Apm.Api;
using Elastic.Apm.StackExchange.Redis;
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QuoteEngineMonitor.Model;
using ServiceAvailabilityAPI.Models;
using StackExchange.Redis;
using static DomainQE.Models.Shared;

#endregion

namespace QuoteEngineMonitor.Repository
{
    /// <summary>
    /// The BroadbandRepository class is responsible for managing the broadband data in the Quoting Engine. It interacts with the database and other repositories to provide the necessary data for the Quoting Engine.
    /// </summary>
    public class BroadbandRepository
    {
        #region Fields
        private ILogger _logger;
        private readonly ConfigOptions _configOptions;

        /// <summary>
        /// The configuration to connect to Redis
        /// </summary>
        private ConfigurationOptions redisConfig;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BroadbandRepository"/> class.
        /// </summary>
        /// <param name="logger">The logger used for logging any issues or information.</param>
        /// <param name="databaseOptions">The options for the database connection.</param>
        public BroadbandRepository(
            ILogger<BroadbandRepository> logger,
            IOptions<ConfigOptions> configOptions
        )
        {
            _logger = logger;
            _configOptions = configOptions.Value;
            redisConfig = new ConfigurationOptions
            {
                AbortOnConnectFail = false,
                ConnectRetry = 30,
                ConnectTimeout = 10000,
                SyncTimeout = 10000,
                EndPoints = { _configOptions.RedisConnection.Url },
                User = _configOptions.RedisConnection.User,
                Password = _configOptions.RedisConnection.Password,
                Ssl = true,
            };
        }

        public async Task<IEnumerable<DIAMappingDetails>> FetchDIAGraniteNetworkMapping()
        {
            var dtos = new List<DIAMappingDetails>();
            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _configOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();
                    var parameters = new DynamicParameters();
                    SqlParameter errInfoOut = AppendParameters(parameters);
                    parameters.Add(
                        "@FetchAllRecords",
                        value: 1,
                        DbType.Boolean,
                        size: 100,
                        direction: ParameterDirection.Input
                    );

                    dtos =
                        (List<DIAMappingDetails>)
                            await sqlConnection.QueryAsync<DIAMappingDetails>(
                                "[InternalService].[GetMappedVendorToGraniteNetworkDetail]",
                                parameters,
                                commandType: CommandType.StoredProcedure
                            );

                    if (
                        dtos == null
                        || dtos.Count < 1
                            && errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                    )
                        throw new Exception(errInfoOut.Value.ToString());
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8f3c4a57-9a0d-4b8f-9b78-2c2f8e6c1e91) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (3d97bf2a-1d6c-4b2f-94a0-0d3f58b93f0e) Exception: {ex.Message}"
                );
            }

            return dtos;
        }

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

                using var cnn = new SqlConnection(_configOptions.QuotingConnectionString);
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
                            $"{LoggingUtils.GetCallerName()} (c2878817-8362-43d9-b261-6fd43599faa7): Error when getting Carrier Response from Database | Calling Cache.GetAllResponses: {errorInfo} Return Code: {errorCode}"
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
                    $"{LoggingUtils.GetCallerName()} (b584ba4b-da43-4750-aa4a-6460f252ee52): Error when getting Carrier Response from Database | Exception: {ex.Message}"
                );
            }
            finally
            {
                APM.endSpan(span);
            }

            return result;
        }

        public async Task<List<CarrierDatabaseCacheRecord>> RetrieveNIAndBSCache(string RedisCacheSource)
        {
            var connectingSpan = APM.getChildSpan("RedisConnecting", "Redis");
            var dbIndex = StringHelper.CompareString(RedisCacheSource, "NetworkIntelligence", StringHelper.ComparisonType.Equals) ? 10 : 11;

            using var redis = await ConnectionMultiplexer.ConnectAsync(redisConfig);
            redis.UseElasticApm();

            var niCache = redis.GetDatabase(dbIndex);
            var server = redis.GetServer(redis.GetEndPoints().First());

            // Fetch all keys
            var allKeys = server.Keys(database: dbIndex).ToArray();

            // Fetch all values
            var redisValues = await niCache.StringGetAsync(allKeys);

            var serializerSettings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };

            var tasks = allKeys.Select((key, index) => Task.Run(async () =>
            {
                var zipCode = string.Empty;
                var country = string.Empty;
                if (redisValues[index].HasValue)
                {
                    if (StringHelper.CompareString(RedisCacheSource, "NetworkIntelligence", StringHelper.ComparisonType.Equals))
                    {
                        var dto = JsonConvert.DeserializeObject<NetworkIntelligenceResponseDto>(redisValues[index], serializerSettings);
                        zipCode = dto?.Body?.Location?.Postal ?? string.Empty;
                        country = StringHelper.CompareString(dto?.Body?.Location?.Country , "USA",StringHelper.ComparisonType.Equals) ||
                                  StringHelper.CompareString(dto?.Body?.Location?.Country, "United States", StringHelper.ComparisonType.Equals) ||
                                  StringHelper.CompareString(dto?.Body?.Location?.Country, "US of America", StringHelper.ComparisonType.Equals) ? "US" : country ?? string.Empty;
                    }
                    else
                    {
                        var dto = JsonConvert.DeserializeObject<BuildingSilverApiResponseBody>(redisValues[index], serializerSettings);
                        zipCode = dto?.results[0].postal ?? string.Empty;
                        country = StringHelper.CompareString(dto?.results[0].country, "USA", StringHelper.ComparisonType.Equals) ||
                                  StringHelper.CompareString(dto?.results[0].country, "United States", StringHelper.ComparisonType.Equals) ||
                                  StringHelper.CompareString(dto?.results[0].country, "US of America", StringHelper.ComparisonType.Equals) ? "US" : country ?? string.Empty;
                    }
                }

                TimeSpan? expiry = await niCache.KeyTimeToLiveAsync(key);

                var addressParts = key.ToString().Split(',');
                return new CarrierDatabaseCacheRecord
                {
                    Address1 = addressParts.ElementAtOrDefault(0) ?? string.Empty,
                    City = addressParts.ElementAtOrDefault(1) ?? string.Empty,
                    State = addressParts.ElementAtOrDefault(2) ?? string.Empty,
                    ZipCode = zipCode,
                    Country = country,
                    CountryName = StringHelper.CompareString(country, "US",StringHelper.ComparisonType.Equals) ? "United States of America" : country,
                    API = StringHelper.CompareString(RedisCacheSource, "NetworkIntelligence", StringHelper.ComparisonType.Equals) ?  "NetworkIntelligence" : "BuildingSilver",
                    CreateDate = expiry.Value != null ? DateTime.Now.Add(expiry.Value.Negate()) : DateTime.Now

                };
            }));

            var result = (await Task.WhenAll(tasks)).ToList();

            result = result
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

            return result;

        }

        /// <summary>
        /// This function retrieves a list of Connect Base Mapping records from the database by executing a stored procedure.
        /// If there are no results or an error occurs during the process, an exception is thrown and logged.
        /// </summary>
        /// <returns>A list of ConnectBaseMappingUI objects containing the mapping information.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the process.</exception>
        /// <exception cref="Exception">Thrown when an error occurs during the process.</exception>
        public async Task<IEnumerable<ConnectBaseMappingUI>> GetProviderMappingsFromStoredProc()
        {
            var dtos = new List<ConnectBaseMappingUI>();
            try
            {
                var sql = "[Serviceability].[GetConnectBaseMapping]";
                var param = new DynamicParameters();

                param.Add(
                    "FetchAllRecords",
                    value: 1,
                    dbType: DbType.Boolean,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "SessionID",
                    value: 0,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "MachineName",
                    value: DBNull.Value,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "ApplicationName",
                    value: _configOptions.ApplicationName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "@ErrInfo",
                    dbType: DbType.String,
                    size: 4000,
                    direction: ParameterDirection.Output
                );
                param.Add(
                    "@ReturnCode",
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Output
                );

                IEnumerable<ConnectBaseMappingUI> result;

                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _configOptions.QuotingConnectionString
                    )
                )
                {
                    result = await sqlConnection.QueryAsync<ConnectBaseMappingUI>(
                        sql,
                        param,
                        commandType: CommandType.StoredProcedure
                    );
                }

                dtos = result.ToList();

                string errInfo = param.Get<string>("ErrInfo");
                string returnCode = param.Get<string>("ReturnCode");

                if (dtos == null || dtos.Count < 1 || !string.IsNullOrEmpty(errInfo))
                    throw new Exception(errInfo.ToString());
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"Error in fetching Connect Base Mapping Details."
                        + $"{LoggingUtils.GetCallerName()} (b2ae495b-063d-4217-8e1f-75ca86597019) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"Error in fetching Connect Base Mapping Details."
                        + $"{LoggingUtils.GetCallerName()} (99772413-a880-421a-a570-da1a289d6510) Exception Info: {ex.Message}"
                );
            }

            return dtos;
        }

        public async Task<IEnumerable<ConnectBaseProducts>> GetConnectBaseProducts()
        {
            var dtos = new List<ConnectBaseProducts>();
            try
            {
                var sql = "[Serviceability].[GetConnectBaseProducts]";
                var param = new DynamicParameters();

                param.Add(
                    "FetchAllRecords",
                    value: 1,
                    dbType: DbType.Boolean,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "SessionID",
                    value: 0,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "MachineName",
                    value: DBNull.Value,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "ApplicationName",
                    value: _configOptions.ApplicationName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "@ErrInfo",
                    dbType: DbType.String,
                    size: 4000,
                    direction: ParameterDirection.Output
                );
                param.Add(
                    "@ReturnCode",
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Output
                );

                IEnumerable<ConnectBaseProducts> result;

                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _configOptions.QuotingConnectionString
                    )
                )
                {
                    result = await sqlConnection.QueryAsync<ConnectBaseProducts>(
                        sql,
                        param,
                        commandType: CommandType.StoredProcedure
                    );
                }

                dtos = result.ToList();

                string errInfo = param.Get<string>("ErrInfo");
                string returnCode = param.Get<string>("ReturnCode");

                if (dtos == null || dtos.Count < 1 || !string.IsNullOrEmpty(errInfo))
                    throw new Exception(errInfo.ToString());
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"Error in fetching Connect Base Product Details."
                        + $"{LoggingUtils.GetCallerName()} (7f7f8ca1-af3a-4a48-b9d8-5ef62e348e98) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"Error in fetching Connect Base Product Details."
                        + $"{LoggingUtils.GetCallerName()} (29b092dc-499d-4059-95be-8226310dad6b) Exception Info: {ex.Message}"
                );
            }

            return dtos;
        }

        public async Task<IEnumerable<ConnectBaseVendors>> GetConnectBaseVendors()
        {
            var dtos = new List<ConnectBaseVendors>();
            try
            {
                var sql = "[Serviceability].[GetConnectBaseVendors]";
                var param = new DynamicParameters();

                param.Add(
                    "FetchAllRecords",
                    value: 1,
                    dbType: DbType.Boolean,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "SessionID",
                    value: 0,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "MachineName",
                    value: DBNull.Value,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "ApplicationName",
                    value: _configOptions.ApplicationName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                param.Add(
                    "@ErrInfo",
                    dbType: DbType.String,
                    size: 4000,
                    direction: ParameterDirection.Output
                );
                param.Add(
                    "@ReturnCode",
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Output
                );

                IEnumerable<ConnectBaseVendors> result;

                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _configOptions.QuotingConnectionString
                    )
                )
                {
                    result = await sqlConnection.QueryAsync<ConnectBaseVendors>(
                        sql,
                        param,
                        commandType: CommandType.StoredProcedure
                    );
                }

                dtos = result.ToList();

                string errInfo = param.Get<string>("ErrInfo");
                string returnCode = param.Get<string>("ReturnCode");

                if (dtos == null || dtos.Count < 1 || !string.IsNullOrEmpty(errInfo))
                    throw new Exception(errInfo.ToString());
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"Error in fetching Connect Base Vendor Details."
                        + $"{LoggingUtils.GetCallerName()} (3eff21ac-dbc2-434d-9f2b-5a078e982821) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"Error in fetching Connect Base Vendor Details."
                        + $"{LoggingUtils.GetCallerName()} (d39b9009-4d6e-4609-ac16-2899b8e9bc06) Exception Info: {ex.Message}"
                );
            }

            return dtos;
        }

        public async Task<SaveDetails> UpdateDIANetwork(
            DIAMappingDetails savedDetails,
            EmployeeDto QuotingEngineUser
        )
        {
            var response = new SaveDetails();

            try
            {
                var p = new DynamicParameters();
                p.Add(
                    "@Id",
                    value: savedDetails.id,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ProviderName",
                    value: savedDetails.ProviderName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@StandardizedName",
                    value: savedDetails.StandardizedName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@NetworkStatus",
                    value: savedDetails.NetworkStatus,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ProductType",
                    value: savedDetails.ProductType,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@IsActive",
                    value: savedDetails.IsActive,
                    dbType: DbType.Boolean,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@UpdatedBy",
                    value: QuotingEngineUser.Id,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                p.Add("@ApplicationName", value: _configOptions.ApplicationName);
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

                using var cnn = new SqlConnection(_configOptions.QuotingConnectionString);
                await cnn.ExecuteAsync(
                    "[InternalService].[UpdateDIAMappingDetails]",
                    param: p,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 600
                );

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    int errorCode = p.Get<int>("@ReturnCode");
                    string errorInfo = p.Get<string>("@ErrInfo");
                    if (errorCode != 0)
                    {
                        _logger.LogError(
                            $"Error in Updating DIA Network Mapping Details - for Provider: {savedDetails.ProviderName}."
                                + $"Error Info:  "
                                + $"  {errorInfo} Return Code: {errorCode}"
                        );

                        response.IsSuccessful = false;
                        response.ErrorMessage =
                            errorCode >= 100 ? errorInfo : "Save failed. Please try again.";
                    }
                }
                else
                {
                    response.IsSuccessful = true;
                    response.ErrorMessage = "";
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Mapping Details - for Provider: {savedDetails.ProviderName}."
                        + $"{LoggingUtils.GetCallerName()} (b2b47207-b012-4fbf-b62e-baf680d4b3b7) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Mapping Details - for for Provider: {savedDetails.ProviderName}."
                        + $"{LoggingUtils.GetCallerName()} (2c323ac8-2ccb-41e3-91d7-5acc807a5e2f) Exception Info: {ex.Message}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }

            return response;
        }

        /// <summary>
        /// This function updates Connect Base Mapping Provider Mapping details in database by executing a stored procedure.
        /// If error occurs during the process, an exception is thrown and logged.
        /// </summary>
        /// <returns>Returns bool value based on the result.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the process.</exception>
        /// <exception cref="Exception">Thrown when an error occurs during the process.</exception>
        public async Task<SaveDetails> UpdateProviderMappings(
            ConnectBaseMappingEdit savedDetails,
            EmployeeDto QuotingEngineUser
        )
        {
            var response = new SaveDetails();

            try
            {
                var p = new DynamicParameters();
                p.Add(
                    "@ConnectBaseProductMappingID",
                    value: savedDetails.ProviderMappingID,
                    dbType: DbType.Int64,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ProviderName",
                    value: savedDetails.ProviderName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ProductName",
                    value: savedDetails.ProductName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@GraniteProvider",
                    value: savedDetails.GraniteProvider,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@GraniteProductGroup",
                    value: savedDetails.GraniteProductGroup,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@GraniteAccessType",
                    value: savedDetails.GraniteAccessType,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@InactiveDate",
                    value: savedDetails.InactiveDate,
                    dbType: DbType.DateTime,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@UpdatedBy",
                    value: QuotingEngineUser.Id,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@Notes",
                    value: savedDetails.Notes,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@EditMapping",
                    value: savedDetails.EditMapping,
                    dbType: (DbType?)SqlDbType.Bit,
                    direction: ParameterDirection.Input
                );
                p.Add("@ApplicationName", value: _configOptions.ApplicationName);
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

                // To be updated before checkin
                using var cnn = new SqlConnection(_configOptions.QuotingConnectionString);
                await cnn.ExecuteAsync(
                    "[Serviceability].[UpdateConnectBaseMapping]",
                    param: p,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 600
                );

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    int errorCode = p.Get<int>("@ReturnCode");
                    string errorInfo = p.Get<string>("@ErrInfo");
                    if (errorCode != 0)
                    {
                        _logger.LogError(
                            $"Error in Updating Connect Base Mapping Details - for ProviderMappingID: {savedDetails.ProviderMappingID}."
                                + $"Error Info:  "
                                + $"  {errorInfo} Return Code: {errorCode}"
                        );

                        response.IsSuccessful = false;
                        response.ErrorMessage =
                            errorCode >= 100 ? errorInfo : "Save failed. Please try again.";
                    }
                }
                else
                {
                    response.IsSuccessful = true;
                    response.ErrorMessage = "";
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Mapping Details - for ProviderMappingID: {savedDetails.ProviderMappingID}."
                        + $"{LoggingUtils.GetCallerName()} (8b6a2fa2-1616-4648-bbed-3e894cef2a65) SQL Exception Info: {ex.Message}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Mapping Details - for ProviderMappingID: {savedDetails.ProviderMappingID}."
                        + $"{LoggingUtils.GetCallerName()} (b2b47207-b012-4fbf-b62e-baf680d4b3b7) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Mapping Details - for ProviderMappingID: {savedDetails.ProviderMappingID}."
                        + $"{LoggingUtils.GetCallerName()} (2c323ac8-2ccb-41e3-91d7-5acc807a5e2f) Exception Info: {ex.Message}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }

            return response;
        }

        public async Task<SaveDetails> UpdateVendorDatabase(
            ConnectBaseVendorUpdate savedDetails,
            EmployeeDto QuotingEngineUser
        )
        {
            var response = new SaveDetails();

            try
            {
                var p = new DynamicParameters();
                p.Add(
                    "@ProviderMappingID",
                    value: savedDetails.ProviderMappingID,
                    dbType: DbType.Int64,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ProviderName",
                    value: savedDetails.ProviderName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@GraniteProvider",
                    value: savedDetails.GraniteProvider,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@InactiveDate",
                    value: savedDetails.InactiveDate,
                    dbType: DbType.DateTime,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@UpdatedBy",
                    value: QuotingEngineUser.Id,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@Notes",
                    value: savedDetails.Notes,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@EditVendor",
                    value: savedDetails.EditVendor,
                    dbType: (DbType?)SqlDbType.Bit,
                    direction: ParameterDirection.Input
                );
                p.Add("@ApplicationName", value: _configOptions.ApplicationName);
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

                // To be updated before checkin
                using var cnn = new SqlConnection(_configOptions.QuotingConnectionString);
                await cnn.ExecuteAsync(
                    "[Serviceability].[UpdateConnectBaseVendor]",
                    param: p,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 600
                );

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    int errorCode = p.Get<int>("@ReturnCode");
                    string errorInfo = p.Get<string>("@ErrInfo");
                    if (errorCode != 0)
                    {
                        _logger.LogError(
                            $"Error in Updating Connect Base Vendor Details - for ProviderMappingID: {savedDetails.ProviderMappingID}."
                                + $"Error Info:  "
                                + $"  {errorInfo} Return Code: {errorCode}"
                        );

                        response.IsSuccessful = false;
                        response.ErrorMessage =
                            errorCode >= 100 ? errorInfo : "Save failed. Please try again.";
                    }
                }
                else
                {
                    response.IsSuccessful = true;
                    response.ErrorMessage = "";
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Vendor Details - for ProviderMappingID: {savedDetails.ProviderMappingID}."
                        + $"{LoggingUtils.GetCallerName()} (051fa3f1-8c9b-49c9-93ff-7b244df78c62) SQL Exception Info: {ex.Message}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Vendor Details - for ProviderMappingID: {savedDetails.ProviderMappingID}."
                        + $"{LoggingUtils.GetCallerName()} (6aac39e4-dc62-437a-b689-d35271919a0c) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Vendor Details - for ProviderMappingID: {savedDetails.ProviderMappingID}."
                        + $"{LoggingUtils.GetCallerName()} (8f69b086-4df4-4d5d-a99d-70d0eca2b90e) Exception Info: {ex.Message}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }

            return response;
        }

        public async Task<SaveDetails> UpdateProductDatabase(
            ConnectBaseProductUpdate savedDetails,
            EmployeeDto QuotingEngineUser
        )
        {
            var response = new SaveDetails();

            try
            {
                var p = new DynamicParameters();
                p.Add(
                    "@ProductCombinationID",
                    value: savedDetails.ProductCombinationID,
                    dbType: DbType.Int64,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ConnectBaseProductName",
                    value: savedDetails.ConnectBaseProductName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@GraniteProductGroup",
                    value: savedDetails.GraniteProductGroup,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@GraniteAccessType",
                    value: savedDetails.GraniteAccessType,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@InactiveDate",
                    value: savedDetails.InactiveDate,
                    dbType: DbType.DateTime,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@UpdatedBy",
                    value: QuotingEngineUser.Id,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@Notes",
                    value: savedDetails.Notes,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@EditProduct",
                    value: savedDetails.EditProduct,
                    dbType: (DbType?)SqlDbType.Bit,
                    direction: ParameterDirection.Input
                );
                p.Add("@ApplicationName", value: _configOptions.ApplicationName);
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

                using var cnn = new SqlConnection(_configOptions.QuotingConnectionString);
                await cnn.ExecuteAsync(
                    "[Serviceability].[UpdateConnectBaseProduct]",
                    param: p,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 600
                );

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    int errorCode = p.Get<int>("@ReturnCode");
                    string errorInfo = p.Get<string>("@ErrInfo");
                    if (errorCode != 0)
                    {
                        _logger.LogError(
                            $"Error in Updating Connect Base Product Details - for ProductCombinatID: {savedDetails.ProductCombinationID}."
                                + $"Error Info:  "
                                + $"  {errorInfo} Return Code: {errorCode}"
                        );

                        response.IsSuccessful = false;
                        response.ErrorMessage =
                            errorCode >= 100 ? errorInfo : "Save failed. Please try again.";
                    }
                }
                else
                {
                    response.IsSuccessful = true;
                    response.ErrorMessage = "";
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Product Details - for ProductCombinatID: {savedDetails.ProductCombinationID}."
                        + $"{LoggingUtils.GetCallerName()} (051fa3f1-8c9b-49c9-93ff-7b244df78c62) SQL Exception Info: {ex.Message}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Product Details - for ProductCombinatID: {savedDetails.ProductCombinationID}."
                        + $"{LoggingUtils.GetCallerName()} (6aac39e4-dc62-437a-b689-d35271919a0c) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"Error in Updating Connect Base Product Details - for ProductCombinatID: {savedDetails.ProductCombinationID}."
                        + $"{LoggingUtils.GetCallerName()} (8f69b086-4df4-4d5d-a99d-70d0eca2b90e) Exception Info: {ex.Message}"
                );
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }

            return response;
        }
        public async Task<List<ConnectBaseMappingImport>> BulkUpdateProviderMappings(List<ConnectBaseMappingImport> excelRecords, EmployeeDto QuotingEngineUser)
        {
            try
            {
                var dbConnectBaseMappingList = (List<ConnectBaseMappingUI>)await GetProviderMappingsFromStoredProc();

                foreach (var excelRecord in excelRecords)
                {
                    var dbMappingRecord = dbConnectBaseMappingList.FirstOrDefault(dbRecord => dbRecord.ProviderMappingID == excelRecord.ProviderMappingID);
                    var mappingToSave = new ConnectBaseMappingEdit();

                    if (HasEmptyRequiredFields(excelRecord, out string errorMsg))
                    {
                        excelRecord.Result = errorMsg;
                        excelRecord.IsSuccessful = false;
                        continue;
                    }

                    if (dbMappingRecord == null)
                    {
                        mappingToSave.EditMapping = false;
                    }
                    else
                    {
                        if (IsAnythingUpdated(excelRecord, dbMappingRecord))
                        {
                            mappingToSave.EditMapping = true;
                        }
                        else
                        {
                            excelRecord.Result = "-";
                            excelRecord.IsSuccessful = true;
                            continue;
                        }
                    }

                    mappingToSave.ProviderMappingID = mappingToSave.EditMapping ? excelRecord.ProviderMappingID : 0;
                    mappingToSave.ProviderName = excelRecord.ProviderName;
                    mappingToSave.GraniteProvider = excelRecord.GraniteProvider;
                    mappingToSave.ProductName = excelRecord.ProductName;
                    mappingToSave.GraniteProductGroup = excelRecord.GraniteProductGroup;
                    mappingToSave.GraniteAccessType = excelRecord.GraniteAccessType;
                    mappingToSave.InactiveDate = DateTime.TryParse(excelRecord.MappingInactiveDate, out var dt) ? dt : null;

                    mappingToSave.UpdatedBy = QuotingEngineUser.Id;
                    mappingToSave.Notes = excelRecord.Notes;

                    var result = await UpdateProviderMappings(mappingToSave, QuotingEngineUser);
                    excelRecord.IsSuccessful = result.IsSuccessful;
                    excelRecord.Result = (string.IsNullOrEmpty(result.ErrorMessage) ? (mappingToSave.EditMapping ? "Mapping Updated successfully." : "Mapping Added successfully.") : ("Error - " + result.ErrorMessage));

                }

                return excelRecords;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error occured while importing excel : " +
                    $"{LoggingUtils.GetCallerName()} (4e2a9c3f-8b7d-4f1e-a2c3-9f6d7e1b0a4f) Exception Info: {ex.Message}");
                return excelRecords;
            }

            finally
            {

            }

        }

        public static bool HasEmptyRequiredFields(ConnectBaseMappingImport excelRecord, out string errorMessage)
        {
            var errorMessages = new List<string>();

            try
            {
                var missingFields = new List<string>();

                if (StringHelper.CompareString(excelRecord.ProviderName ?? "", "", StringHelper.ComparisonType.Equals))
                    missingFields.Add("ProviderName");

                if (StringHelper.CompareString(excelRecord.GraniteProvider ?? "", "", StringHelper.ComparisonType.Equals))
                    missingFields.Add("GraniteProvider");

                if (StringHelper.CompareString(excelRecord.ProductName ?? "", "", StringHelper.ComparisonType.Equals))
                    missingFields.Add("ProductName");

                if (StringHelper.CompareString(excelRecord.GraniteProductGroup ?? "", "", StringHelper.ComparisonType.Equals))
                    missingFields.Add("GraniteProductGroup");

                if (StringHelper.CompareString(excelRecord.GraniteAccessType ?? "", "", StringHelper.ComparisonType.Equals))
                    missingFields.Add("GraniteAccessType");

                if (missingFields.Any())
                    errorMessages.Add($"Error - {string.Join(", ", missingFields)} cannot be empty.");

                DateTime parsedDate;

                if (excelRecord.MappingInactiveDate != null)
                {
                    if (!DateTime.TryParse(excelRecord.MappingInactiveDate?.ToString(), out parsedDate))
                        errorMessages.Add("Invalid MappingInActiveDate - please correct it.");
                }

                errorMessage = string.Join(" ", errorMessages);
                return errorMessages.Any();
            }

            catch (Exception ex)
            {
                errorMessage = "Error occured during Import processing.";
                return errorMessage.Any();
            }

        }


        public static bool IsAnythingUpdated(ConnectBaseMappingImport excelRecord, ConnectBaseMappingUI dbMappingRecord)
        {
            DateTime parsedDate;
            DateTime.TryParse(excelRecord.MappingInactiveDate?.ToString(), out parsedDate);

            bool IsDateEqual(string dateStr, DateTime? referenceDate)
            {
                // Both are null or empty — considered equal
                if (string.IsNullOrWhiteSpace(dateStr) && !referenceDate.HasValue)
                    return true;

                // One is null/empty, the other is not — not equal
                if (string.IsNullOrWhiteSpace(dateStr) || !referenceDate.HasValue)
                    return false;

                // Try parsing the string date
                if (DateTime.TryParse(dateStr, out var parsedDate))
                {
                    // Compare only the date part
                    return parsedDate.Date == referenceDate.Value.Date;
                }

                // If parsing fails, treat as not equal
                return false;
            }

            return !(
                StringHelper.CompareString(dbMappingRecord?.ProviderName ?? "", excelRecord.ProviderName ?? "", StringHelper.ComparisonType.Equals) &&
                StringHelper.CompareString(dbMappingRecord?.GraniteProvider ?? "", excelRecord.GraniteProvider ?? "", StringHelper.ComparisonType.Equals) &&
                StringHelper.CompareString(dbMappingRecord?.ProductName ?? "", excelRecord.ProductName ?? "", StringHelper.ComparisonType.Equals) &&
                StringHelper.CompareString(dbMappingRecord?.GraniteProductGroup ?? "", excelRecord.GraniteProductGroup ?? "", StringHelper.ComparisonType.Equals) &&
                StringHelper.CompareString(dbMappingRecord?.GraniteAccessType ?? "", excelRecord.GraniteAccessType ?? "", StringHelper.ComparisonType.Equals) &&
                StringHelper.CompareString(dbMappingRecord?.Notes ?? "", excelRecord.Notes ?? "", StringHelper.ComparisonType.Equals) &&
                IsDateEqual(excelRecord?.MappingInactiveDate, dbMappingRecord?.MappingInactiveDate));
        }

        public async Task<bool> ClearDatabaseCache()
        {
            bool result = false;

            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _configOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();

                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Cache].[ClearAll]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _configOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );

                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        SqlParameter returnCode = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        await sqlCommand.ExecuteNonQueryAsync();

                        if (
                            errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                        {
                            throw new Exception(errInfoOut.Value.ToString());
                        }
                        else
                        {
                            redisConfig.AllowAdmin = true;
                            ConnectionMultiplexer redisConn = ConnectionMultiplexer.Connect(
                                redisConfig
                            );

                            var redisEndpoints = redisConn.GetEndPoints();

                            foreach (var redisEndpoint in redisEndpoints)
                            {
                                var redisSever = redisConn.GetServer(redisEndpoint);
                                if (redisSever != null)
                                {
                                    redisSever.FlushAllDatabases();
                                }
                            }
                            redisConfig.AllowAdmin = false;
                            result = true;
                            redisConn.Close();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                result = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a5feda6c-b6b9-4813-a03c-a83c0588ef77) Exception: ${ex.Message}"
                );
            }

            return result;
        }

        public async Task<bool> UpdateDatabeCache(List<CarrierDatabaseCacheRecord> updates)
        {
            bool result = false;
            var redisModel = new RedisModel();

            var dbAttRecords = GetDatabaseCacheUpdateTable();
            List<RedisKey> redisAttUpdates = new List<RedisKey>();

            var dbBrightspeedRecords = GetDatabaseCacheUpdateTable();
            List<RedisKey> redisBrightspeedUpdates = new List<RedisKey>();

            var dbComcastRecords = GetDatabaseCacheUpdateTable();
            List<RedisKey> redisComcastUpdates = new List<RedisKey>();

            var dbFrontierRecords = GetDatabaseCacheUpdateTable();
            List<RedisKey> redisFrontierUpdates = new List<RedisKey>();

            var dbLumenRecords = GetDatabaseCacheUpdateTable();
            List<RedisKey> redisLumenUpdates = new List<RedisKey>();

            var dbSpectrumRecords = GetDatabaseCacheUpdateTable();
            List<RedisKey> redisSpectrumUpdates = new List<RedisKey>();

            var dbVerizonRecords = GetDatabaseCacheUpdateTable();
            List<RedisKey> redisVerizonUpdates = new List<RedisKey>();

            var dbWindstreamRecords = GetDatabaseCacheUpdateTable();
            List<RedisKey> redisWindstreamUpdates = new List<RedisKey>();

            List<RedisKey> redisBuildingSilverUpdates = new List<RedisKey>();

            List<RedisKey> redisNetworkIntelligenceUpdates = new List<RedisKey>();

            foreach (var entry in updates)
            {
                if (
                    Shared.StringHelper.CompareString(
                        entry.API,
                        "ATT",
                        Shared.StringHelper.ComparisonType.Contains
                    )
                )
                {
                    var attRow = dbAttRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref attRow);
                    dbAttRecords.Rows.Add(attRow);
                    redisAttUpdates.Add(new RedisKey(redisModel.GetAddressHaskKey(entry)));
                }
                else if (
                    Shared.StringHelper.CompareString(
                        entry.API,
                        "BRIGHTSPEED",
                        Shared.StringHelper.ComparisonType.Contains
                    )
                )
                {
                    var dbRow = dbBrightspeedRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    dbBrightspeedRecords.Rows.Add(dbRow);
                    redisBrightspeedUpdates.Add(new RedisKey(redisModel.GetAddressHaskKey(entry)));
                }
                else if (
                    Shared.StringHelper.CompareString(
                        entry.API,
                        "COMCAST",
                        Shared.StringHelper.ComparisonType.Contains
                    )
                )
                {
                    var dbRow = dbComcastRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    dbComcastRecords.Rows.Add(dbRow);
                    redisComcastUpdates.Add(new RedisKey(redisModel.GetAddressHaskKey(entry)));
                }
                else if (
                    Shared.StringHelper.CompareString(
                        entry.API,
                        "FRONTIER",
                        Shared.StringHelper.ComparisonType.Contains
                    )
                )
                {
                    var dbRow = dbFrontierRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    dbFrontierRecords.Rows.Add(dbRow);
                    redisFrontierUpdates.Add(new RedisKey(redisModel.GetAddressHaskKey(entry)));
                }
                else if (
                    Shared.StringHelper.CompareString(
                        entry.API,
                        "LUMEN",
                        Shared.StringHelper.ComparisonType.Contains
                    )
                )
                {
                    var dbRow = dbLumenRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    dbLumenRecords.Rows.Add(dbRow);
                    redisLumenUpdates.Add(new RedisKey(redisModel.GetAddressHaskKey(entry)));
                }
                else if (
                    Shared.StringHelper.CompareString(
                        entry.API,
                        "SPECTRUM",
                        Shared.StringHelper.ComparisonType.Contains
                    )
                )
                {
                    var dbRow = dbSpectrumRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    dbSpectrumRecords.Rows.Add(dbRow);
                    redisSpectrumUpdates.Add(new RedisKey(redisModel.GetAddressHaskKey(entry)));
                }
                else if (
                    Shared.StringHelper.CompareString(
                        entry.API,
                        "VERIZON",
                        Shared.StringHelper.ComparisonType.Contains
                    )
                )
                {
                    var dbRow = dbVerizonRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    dbVerizonRecords.Rows.Add(dbRow);
                    redisVerizonUpdates.Add(new RedisKey(redisModel.GetAddressHaskKey(entry)));
                }
                else if (
                    Shared.StringHelper.CompareString(
                        entry.API,
                        "WINDSTREAM",
                        Shared.StringHelper.ComparisonType.Contains
                    )
                )
                {
                    var dbRow = dbWindstreamRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    dbWindstreamRecords.Rows.Add(dbRow);
                    redisWindstreamUpdates.Add(new RedisKey(redisModel.GetAddressHaskKey(entry)));
                }
                else if (
                   Shared.StringHelper.CompareString(
                       entry.API,
                       "BUILDINGSILVER",
                       Shared.StringHelper.ComparisonType.Contains
                   )
               )
                {
                   NetworkIntelligenceApiV6Location niLocation = new NetworkIntelligenceApiV6Location
                    {
                        Street = entry.Address1,
                        Street2 = entry.Address2,
                        City = entry.City,
                        State = entry.State,
                        Country = entry.Country.Replace("United States", "US").Replace("US of America", "US").Replace("United States of America", "US")
                    };
                    redisBuildingSilverUpdates.Add(new RedisKey(BuildAddressKey(niLocation)));
                }
                else if (
                   Shared.StringHelper.CompareString(
                       entry.API,
                       "NETWORKINTELLIGENCE",
                       Shared.StringHelper.ComparisonType.Contains
                   )
               )
                {
                    NetworkIntelligenceApiV6Location niLocation = new NetworkIntelligenceApiV6Location
                    {
                        Street = entry.Address1,
                        Street2 = entry.Address2,
                        City = entry.City,
                        State = entry.State,
                        Country = entry.Country.Replace("United States", "US").Replace("US of America", "US").Replace("United States of America", "US")
                    };
                    redisNetworkIntelligenceUpdates.Add(new RedisKey(BuildAddressKey(niLocation)));
                }
            }

            static string BuildAddressKey(NetworkIntelligenceApiV6Location niLocation) {
               string result = string.Empty;

                if (niLocation != null)
                {
                    result = niLocation.Street + (string.IsNullOrEmpty(niLocation.Street2) ? ""  : " " + niLocation.Street2)
                                               + "," + niLocation.City 
                                               + "," + niLocation.State 
                                               + "," + niLocation.Country;                    
                }

                return result;
            }

            ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(
                                    redisConfig
                                );

            try
            {
                if (redisBuildingSilverUpdates.Count > 0 || redisNetworkIntelligenceUpdates.Count > 0)
                {
                    if (redisBuildingSilverUpdates.Count > 0)
                    {
                        var apiCache = redis.GetDatabase(
                            (int)RedisEnums.Databases.BUILDINGSILVER
                        );
                        apiCache.KeyDelete(redisBuildingSilverUpdates.ToArray());
                    }

                    if (redisNetworkIntelligenceUpdates.Count > 0)
                    {
                        var apiCache = redis.GetDatabase(
                            (int)RedisEnums.Databases.NETWORKINTELLIGENCE
                        );
                        apiCache.KeyDelete(redisNetworkIntelligenceUpdates.ToArray());
                    }

                    result = true;
                }
            }
            catch (Exception ex)
            {
                result = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a5feda6c-b6b9-4813-a03c-a83c0588ef77) Exception: ${ex.Message}"
                );
            }

            if (
                dbAttRecords.Rows.Count > 0
                || dbBrightspeedRecords.Rows.Count > 0
                || dbComcastRecords.Rows.Count > 0
                || dbFrontierRecords.Rows.Count > 0
                || dbLumenRecords.Rows.Count > 0
                || dbSpectrumRecords.Rows.Count > 0
                || dbVerizonRecords.Rows.Count > 0
                || dbWindstreamRecords.Rows.Count > 0  
            )
            {
                try
                {
                    using (
                        SqlConnection sqlConnection = new SqlConnection(
                            _configOptions.QuotingConnectionString
                        )
                    )
                    {
                        await sqlConnection.OpenAsync();

                        using (
                            SqlCommand sqlCommand = new SqlCommand(
                                "[Cache].[ClearSelectedAddresses]",
                                sqlConnection
                            )
                            {
                                CommandType = CommandType.StoredProcedure,
                            }
                        )
                        {
                            sqlCommand.Parameters.Add(new SqlParameter("ATTRecords", dbAttRecords));
                            sqlCommand.Parameters.Add(
                                new SqlParameter("BrightspeedRecords", dbBrightspeedRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("ComcastRecords", dbComcastRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("FrontierRecords", dbFrontierRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("LumenRecords", dbLumenRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("SpectrumRecords", dbSpectrumRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("VerizonRecords", dbVerizonRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("WindstreamRecords", dbWindstreamRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("ApplicationName", _configOptions.ApplicationName)
                                {
                                    SqlDbType = SqlDbType.VarChar,
                                    Size = 100,
                                }
                            );

                            SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                                new SqlParameter
                                {
                                    ParameterName = "ErrInfo",
                                    SqlDbType = SqlDbType.VarChar,
                                    Direction = ParameterDirection.Output,
                                    Size = -1,
                                }
                            );
                            SqlParameter returnCode = sqlCommand.Parameters.Add(
                                new SqlParameter
                                {
                                    ParameterName = "ReturnCode",
                                    SqlDbType = SqlDbType.Int,
                                    Direction = ParameterDirection.Output,
                                }
                            );

                            await sqlCommand.ExecuteNonQueryAsync();

                            if (
                                errInfoOut.Value != DBNull.Value
                                && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                            )
                            {
                                throw new Exception(errInfoOut.Value.ToString());
                            }
                            else
                            {
                                // Redis removal?
                                if (redisAttUpdates.Count > 0)
                                {
                                    var apiCache = redis.GetDatabase(
                                        (int)RedisEnums.Databases.ATTV2
                                    );
                                    apiCache.KeyDelete(redisAttUpdates.ToArray());
                                }

                                if (redisBrightspeedUpdates.Count > 0)
                                {
                                    var apiCache = redis.GetDatabase(
                                        (int)RedisEnums.Databases.BRIGHTSPEED
                                    );
                                    apiCache.KeyDelete(redisBrightspeedUpdates.ToArray());
                                }

                                if (redisComcastUpdates.Count > 0)
                                {
                                    var apiCache = redis.GetDatabase(
                                        (int)RedisEnums.Databases.COMCAST
                                    );
                                    apiCache.KeyDelete(redisComcastUpdates.ToArray());
                                }

                                if (redisFrontierUpdates.Count > 0)
                                {
                                    var apiCache = redis.GetDatabase(
                                        (int)RedisEnums.Databases.FRONTIER
                                    );
                                    apiCache.KeyDelete(redisFrontierUpdates.ToArray());
                                }

                                if (redisLumenUpdates.Count > 0)
                                {
                                    var apiCache = redis.GetDatabase(
                                        (int)RedisEnums.Databases.LUMEN
                                    );
                                    apiCache.KeyDelete(redisLumenUpdates.ToArray());
                                }

                                if (redisSpectrumUpdates.Count > 0)
                                {
                                    var apiCache = redis.GetDatabase(
                                        (int)RedisEnums.Databases.SPECTRUM
                                    );
                                    apiCache.KeyDelete(redisSpectrumUpdates.ToArray());
                                }

                                if (redisVerizonUpdates.Count > 0)
                                {
                                    var apiCache = redis.GetDatabase(
                                        (int)RedisEnums.Databases.VERIZONV2
                                    );
                                    apiCache.KeyDelete(redisVerizonUpdates.ToArray());
                                }

                                if (redisWindstreamUpdates.Count > 0)
                                {
                                    var apiCache = redis.GetDatabase(
                                        (int)RedisEnums.Databases.WINDSTREAM
                                    );
                                    apiCache.KeyDelete(redisWindstreamUpdates.ToArray());
                                }                         

                                result = true;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    result = false;
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (a5feda6c-b6b9-4813-a03c-a83c0588ef77) Exception: ${ex.Message}"
                    );
                }
            }

            return result;
        }

        protected void CacheUpdateToDBRecord(CarrierDatabaseCacheRecord update, ref DataRow dataRow)
        {
            dataRow["Address1"] = update.Address1;
            dataRow["Address2"] = update.Address2;
            dataRow["AddressExtras"] = update.AddressExtras;
            dataRow["City"] = update.City;
            dataRow["CreateDate"] = update.CreateDate;
            dataRow["Country"] = update.Country;
            dataRow["CountryName"] = update.CountryName;
            dataRow["HouseNumber"] = update.HouseNumber;
            dataRow["PostDirection"] = update.PostDirection;
            dataRow["PreDirection"] = update.PreDirection;
            dataRow["State"] = update.State;
            dataRow["StreetName"] = update.StreetName;
            dataRow["StreetSuffix"] = update.StreetSuffix;
            dataRow["SuiteName"] = update.SuiteName;
            dataRow["SuiteNumber"] = update.SuiteNumber;
            dataRow["ZipCode"] = update.ZipCode;
        }

        protected DataTable GetDatabaseCacheUpdateTable()
        {
            DataTable dataTable = new DataTable();

            dataTable.Columns.Add("Address1", typeof(string));
            dataTable.Columns.Add("Address2", typeof(string));
            dataTable.Columns.Add("AddressExtras", typeof(string));
            dataTable.Columns.Add("City", typeof(string));
            dataTable.Columns.Add("CreateDate", typeof(string));
            dataTable.Columns.Add("Country", typeof(string));
            dataTable.Columns.Add("CountryName", typeof(string));
            dataTable.Columns.Add("HouseNumber", typeof(string));
            dataTable.Columns.Add("PostDirection", typeof(string));
            dataTable.Columns.Add("PreDirection", typeof(string));
            dataTable.Columns.Add("State", typeof(string));
            dataTable.Columns.Add("StreetName", typeof(string));
            dataTable.Columns.Add("StreetSuffix", typeof(string));
            dataTable.Columns.Add("SuiteName", typeof(string));
            dataTable.Columns.Add("SuiteNumber", typeof(string));
            dataTable.Columns.Add("ZipCode", typeof(string));

            return dataTable;
        }

        protected SqlParameter AppendParameters(
            DynamicParameters parameters,
            int quoteRequestLocationId = int.MinValue
        )
        {
            parameters.Add("SessionID", 0);
            if (quoteRequestLocationId > 0)
                parameters.Add("QuoteRequestLocationID", quoteRequestLocationId);
            parameters.Add("MachineName", dbType: DbType.String, value: DBNull.Value);
            parameters.Add("AppCorrelationID", dbType: DbType.String, value: DBNull.Value);
            parameters.Add(
                "ApplicationName",
                _configOptions.ApplicationName,
                dbType: DbType.String,
                size: 100
            );

            var errInfoOut = new SqlParameter
            {
                ParameterName = "ErrInfo",
                SqlDbType = SqlDbType.VarChar,
                Direction = ParameterDirection.Output,
                Size = -1,
            };
            parameters.Add(
                "ErrInfo",
                dbType: DbType.String,
                direction: ParameterDirection.Output,
                size: -1
            );

            parameters.Add(
                "ReturnCode",
                dbType: DbType.Int32,
                direction: ParameterDirection.Output
            );

            return errInfoOut;
        }
    }
}
