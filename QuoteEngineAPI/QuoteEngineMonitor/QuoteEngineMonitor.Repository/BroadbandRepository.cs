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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuoteEngineMonitor.Model;

#endregion

namespace QuoteEngineMonitor.Repository
{
    /// <summary>
    /// The BroadbandRepository class is responsible for managing the broadband data in the Quoting Engine. It interacts with the database and other repositories to provide the necessary data for the Quoting Engine.
    /// </summary>
    public class BroadbandRepository
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BroadbandRepository"/> class.
        /// </summary>
        /// <param name="logger">The logger used for logging any issues or information.</param>
        /// <param name="databaseOptions">The options for the database connection.</param>
        public BroadbandRepository(
            ILogger<BroadbandRepository> logger,
            IOptions<ConfigOptions> databaseOptions
        )
        {
            _logger = logger;
            _databaseOptions = databaseOptions.Value;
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
                    value: _databaseOptions.ApplicationName,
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
                        _databaseOptions.QuotingConnectionString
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
                    value: _databaseOptions.ApplicationName,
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
                        _databaseOptions.QuotingConnectionString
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
                    value: _databaseOptions.ApplicationName,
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
                        _databaseOptions.QuotingConnectionString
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
                p.Add("@ApplicationName", value: _databaseOptions.ApplicationName);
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
                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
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
                p.Add("@ApplicationName", value: _databaseOptions.ApplicationName);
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
                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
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
                p.Add("@ApplicationName", value: _databaseOptions.ApplicationName);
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

        public async Task<bool> UpdateDatabeCache(List<CarrierDatabaseCacheRecord> updates)
        {
            bool result = false;
            var redisModel = new RedisModel();

            var attRecords = GetDatabaseCacheUpdateTable();
            var brightspeedRecords = GetDatabaseCacheUpdateTable();
            var comcastRecords = GetDatabaseCacheUpdateTable();
            var frontierRecords = GetDatabaseCacheUpdateTable();
            var lumenRecords = GetDatabaseCacheUpdateTable();
            var spectrumRecords = GetDatabaseCacheUpdateTable();
            var verizonRecords = GetDatabaseCacheUpdateTable();
            var windstreamRecords = GetDatabaseCacheUpdateTable();

            foreach (var entry in updates)
            {
                if (Shared.StringHelper.CompareString(entry.API, "ATT", Shared.StringHelper.ComparisonType.Contains))
                {
                    var attRow = attRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref attRow);
                    attRecords.Rows.Add(attRow);
                }
                else if (Shared.StringHelper.CompareString(entry.API, "BRIGHTSPEED", Shared.StringHelper.ComparisonType.Contains))
                {
                    var dbRow = brightspeedRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    brightspeedRecords.Rows.Add(dbRow);
                }
                else if (Shared.StringHelper.CompareString(entry.API, "COMCAST", Shared.StringHelper.ComparisonType.Contains))
                {
                    var dbRow = comcastRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    comcastRecords.Rows.Add(dbRow);
                }
                else if (Shared.StringHelper.CompareString(entry.API, "FRONTIER", Shared.StringHelper.ComparisonType.Contains))
                {
                    var dbRow = frontierRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    frontierRecords.Rows.Add(dbRow);
                }
                else if (Shared.StringHelper.CompareString(entry.API, "LUMEN", Shared.StringHelper.ComparisonType.Contains))
                {
                    var dbRow = lumenRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    lumenRecords.Rows.Add(dbRow);
                }
                else if (Shared.StringHelper.CompareString(entry.API, "SPECTRUM", Shared.StringHelper.ComparisonType.Contains))
                {
                    var dbRow = spectrumRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    spectrumRecords.Rows.Add(dbRow);
                }
                else if (Shared.StringHelper.CompareString(entry.API, "VERIZON", Shared.StringHelper.ComparisonType.Contains))
                {
                    var dbRow = verizonRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    verizonRecords.Rows.Add(dbRow);
                }
                else if (Shared.StringHelper.CompareString(entry.API, "WINDSTREAM", Shared.StringHelper.ComparisonType.Contains))
                {
                    var dbRow = windstreamRecords.NewRow();
                    CacheUpdateToDBRecord(entry, ref dbRow);
                    windstreamRecords.Rows.Add(dbRow);
                }

                var addressString = redisModel.GetAddressHaskKey(entry);
            }

            if (
                attRecords.Rows.Count > 0
                || brightspeedRecords.Rows.Count > 0
                || comcastRecords.Rows.Count > 0
                || frontierRecords.Rows.Count > 0
                || lumenRecords.Rows.Count > 0
                || spectrumRecords.Rows.Count > 0
                || verizonRecords.Rows.Count > 0
                || windstreamRecords.Rows.Count > 0
            )
            {                
                try
                {
                    using (
                        SqlConnection sqlConnection = new SqlConnection(
                            _databaseOptions.QuotingConnectionString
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
                            sqlCommand.Parameters.Add(new SqlParameter("ATTRecords", attRecords));
                            sqlCommand.Parameters.Add(
                                new SqlParameter("BrightspeedRecords", brightspeedRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("ComcastRecords", comcastRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("FrontierRecords", frontierRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("LumenRecords", lumenRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("SpectrumRecords", spectrumRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("VerizonRecords", verizonRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter("WindstreamRecords", windstreamRecords)
                            );
                            sqlCommand.Parameters.Add(
                                new SqlParameter(
                                    "ApplicationName",
                                    _databaseOptions.ApplicationName
                                )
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
                                throw new Exception(errInfoOut.Value.ToString());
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

        #region Fields
        private ILogger _logger;
        private readonly ConfigOptions _databaseOptions;
        #endregion
    }
}
