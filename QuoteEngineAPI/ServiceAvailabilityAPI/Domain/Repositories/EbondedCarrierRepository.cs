using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Dapper;
using Domain.Configuration;
using Domain.Model;
using Elastic.Apm.StackExchange.Redis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ServiceAvailabilityAPI.Models;
using StackExchange.Redis;

namespace ServiceAvailabilityAPI.Repositories
{
    /// <summary>
    /// Represents a repository for saving eBonded carrier information to the QE DB.
    /// </summary>
    public class EbondedCarrierRepository
    {
        /// <summary>
        /// Private field to hold the database options.
        /// </summary>
        private DatabaseOptions _databaseOptions;

        /// <summary>
        /// The ServerConfiguration instance used for accessing the server configuration.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Private field to hold the logger instance.
        /// </summary>
        private ILogger _logger;

        /// <summary>
        /// The configuration to connect to Redis
        /// </summary>
        private ConfigurationOptions redisConfig;

        /// <summary>
        /// Initializes a new instance of the <see cref="EbondedCarrierRepository"/> class.
        /// </summary>
        /// <param name="databaseOptions">The options to be used by the database context.</param>
        /// <param name="loggerFactory">The factory that creates instances of <see cref="ILogger"/>.</param>
        public EbondedCarrierRepository(
            IOptions<DatabaseOptions> databaseOptions,
            IOptionsMonitor<ServerConfiguration> config,
            ILoggerFactory loggerFactory
        )
        {
            _databaseOptions = databaseOptions.Value;
            _config = config.CurrentValue;
            _logger = loggerFactory.CreateLogger<EbondedCarrierRepository>();

            redisConfig = new ConfigurationOptions
            {
                AbortOnConnectFail = false,
                ConnectRetry = 30,
                ConnectTimeout = 1500,
                SyncTimeout = 1500,
                EndPoints = { _config.RedisConfig.Url },
                User = _config.RedisConfig.User,
                Password = _config.RedisConfig.Password,
                Ssl = true,
            };
        }

        #region SaveResponses
        #region Comcast

        /// <summary>
        /// Asynchronously saves the Comcast prequalification response to the database using a stored procedure.
        /// </summary>
        /// <param name="comcastPrequalResponse">A DataTable containing the Comcast prequalification response data.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the save operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Checks if the comcastPrequalResponse parameter is null. If it is, logs an error and returns false.
        /// 2. Creates a new DynamicParameters object and adds the required parameters for the stored procedure.
        /// 3. Opens a new SqlConnection using the QuotingConnectionString from the _databaseOptions.
        /// 4. Executes the "Serviceability.SaveComcastPrequalResponse" stored procedure asynchronously with the specified parameters and a command timeout of 600 seconds.
        /// 5. Checks if the "@ErrInfo" output parameter has a value. If it does, logs an error and returns false.
        /// 6. If no errors occurred, returns true.
        /// </remarks>
        public async Task<bool> SaveComcastRepsonse(DataTable comcastPrequalResponse)
        {
            if (comcastPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ResponseDetails",
                comcastPrequalResponse.AsTableValuedParameter("[Serviceability].[ComcastPrequal]")
            );
            //p.Add("@PartnerResponseID", value: DBNull.Value, dbType: DbType.Int32, direction: ParameterDirection.Output);
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                "Serviceability.SaveComcastPrequalResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveComcastPrequalResponse"
                );
                return false;
            }

            return true;
        }

        #endregion
        #region Verizon

        /// <summary>
        /// Asynchronously saves the Verizon prequalification response and alternative address information to the database.
        /// </summary>
        /// <param name="verizonPrequalResponse">A DataTable containing the Verizon prequalification response data.</param>
        /// <param name="AltAddress">A DataTable containing the alternative address information.</param>
        /// <param name="v2Api">Optional flag to indiciate the newer Verizon V2 POQ API - Calls Serviceability.SaveVerizonV2PrequalResponse</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the save operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Checks if the verizonPrequalResponse parameter is null. If it is, logs an error and returns false.
        /// 2. Creates a new DynamicParameters object and adds the required parameters for the stored procedure.
        /// 3. Opens a new SqlConnection using the QuotingConnectionString.
        /// 4. Executes the "Serviceability.SaveVerizonPrequalResponse" stored procedure asynchronously with the provided parameters and a command timeout of 600 seconds.
        /// 5. Checks if the "@ErrInfo" output parameter has a value. If it does, logs an error with the error information and return code, and returns false.
        /// 6. If no errors are encountered, returns true.
        /// </remarks>
        public async Task<bool> SaveVerizonReponse(
            DataTable verizonPrequalResponse,
            DataTable AltAddress,
            bool v2Api = false
        )
        {
            if (verizonPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            string tableTypeName = "[Serviceability].[VerizonPrequal]";
            string sprocName = "Serviceability.SaveVerizonPrequalResponse";

            if (v2Api)
            {
                tableTypeName = "[Serviceability].[VerizonV2Prequal]";
                sprocName = "Serviceability.SaveVerizonV2PrequalResponse";
            }

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add("@ResponseDetails", verizonPrequalResponse.AsTableValuedParameter(tableTypeName));
            p.Add(
                "@AlternativeAddress",
                AltAddress.AsTableValuedParameter("[Serviceability].[AlternatePrequalAddress]")
            );
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                sprocName,
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: {errCode} | {errInfo}"
                );
                return false;
            }

            return true;
        }
        #endregion
        #region Att

        /// <summary>
        /// Asynchronously saves AT&amp;T prequalification response and alternative address information to the database.
        /// </summary>
        /// <param name="attPrequalResponse">A DataTable containing AT&amp;T prequalification response data.</param>
        /// <param name="altAdress">A DataTable containing alternative address data.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the save operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Validates the input parameters.
        /// 2. Creates a DynamicParameters object and populates it with the input data.
        /// 3. Opens a new SqlConnection using the QuotingConnectionString.
        /// 4. Executes the "Serviceability.SaveATTPrequalResponse" stored procedure with the provided parameters.
        /// 5. Checks for any errors returned by the stored procedure and logs them if present.
        /// 6. Returns true if the save operation was successful, otherwise returns false.
        /// </remarks>
        public async Task<bool> SaveAttRepsonse(
            DataTable attPrequalResponse,
            DataTable altAdress,
            bool isATTV2 = true
        )
        {
            if (attPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            string sprocName = "Serviceability.SaveATTV2PrequalResponse";
            string mainTableType = "[Serviceability].[ATTV2Prequal]";

            if (!isATTV2)
            {
                sprocName = "Serviceability.SaveATTPrequalResponse";
                mainTableType = "[Serviceability].[ATTPrequal]";
            }

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add("@ResponseDetails", attPrequalResponse.AsTableValuedParameter(mainTableType));
            p.Add(
                "@AlternativeAddress",
                altAdress.AsTableValuedParameter("[Serviceability].[AlternatePrequalAddress]")
            );
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                sprocName,
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: {sprocName}:  {errCode} | {errInfo}"
                );
                return false;
            }

            return true;
        }
        #endregion
        #region Spectrum

        /// <summary>
        /// Asynchronously saves the Spectrum Prequal Response to the database using a stored procedure.
        /// </summary>
        /// <param name="spectrumPrequalResponse">A DataTable containing the Spectrum Prequal Response data to be saved.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the save operation. Returns true if the save is successful, false otherwise.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Checks if the input DataTable is null, logs an error and returns false if it is.
        /// 2. Creates a DynamicParameters object and adds the required parameters for the stored procedure.
        /// 3. Opens a new SqlConnection using the QuotingConnectionString.
        /// 4. Executes the "Serviceability.SaveSpectrumPrequalResponse" stored procedure asynchronously with a command timeout of 600 seconds.
        /// 5. Checks the output parameters for any error information, logs the error and returns false if any error is found.
        /// 6. Returns true if the save operation is successful.
        /// </remarks>
        public async Task<bool> SaveSpetrumRepsonse(DataTable spectrumPrequalResponse)
        {
            if (spectrumPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ResponseDetails",
                spectrumPrequalResponse.AsTableValuedParameter("[Serviceability].[SpectrumPrequal]")
            );
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                "Serviceability.SaveSpectrumPrequalResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveSpectrumPrequalResponse: {errCode} | {errInfo}"
                );
                return false;
            }

            return true;
        }
        #endregion
        #region Lumen

        /// <summary>
        /// Asynchronously saves the Lumen prequalification response to the database using a stored procedure.
        /// </summary>
        /// <param name="LumenPrequalResponse">A DataTable containing the Lumen prequalification response data.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the save operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Checks if the LumenPrequalResponse parameter is null. If it is, logs an error and returns false.
        /// 2. Creates a DynamicParameters object and adds the required parameters for the stored procedure.
        /// 3. Opens a new SqlConnection using the QuotingConnectionString.
        /// 4. Executes the "Serviceability.SaveLumenPrequalResponse" stored procedure asynchronously with a command timeout of 600 seconds.
        /// 5. Checks if there are any errors returned from the stored procedure. If there are, logs the error and returns false.
        /// 6. If no errors are encountered, returns true.
        /// </remarks>
        public async Task<bool> SaveLumenRepsonse(DataTable LumenPrequalResponse)
        {
            if (LumenPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ResponseDetails",
                LumenPrequalResponse.AsTableValuedParameter("[Serviceability].[LumenPrequal]")
            );
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                "Serviceability.SaveLumenPrequalResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveLumenPrequalResponse:  {errCode} | {errInfo}"
                );
                return false;
            }

            return true;
        }
        #endregion

        #region Brightspeed

        /// <summary>
        /// Asynchronously saves the Lumen prequalification response to the database using a stored procedure.
        /// </summary>
        /// <param name="BrightspeedPrequalResponse">A DataTable containing the Lumen prequalification response data.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the save operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Checks if the BrightspeedPrequalResponse parameter is null. If it is, logs an error and returns false.
        /// 2. Creates a DynamicParameters object and adds the required parameters for the stored procedure.
        /// 3. Opens a new SqlConnection using the QuotingConnectionString.
        /// 4. Executes the "Serviceability.SaveBrightspeedPrequalResponse" stored procedure asynchronously with a command timeout of 600 seconds.
        /// 5. Checks if there are any errors returned from the stored procedure. If there are, logs the error and returns false.
        /// 6. If no errors are encountered, returns true.
        /// </remarks>
        public async Task<bool> SaveBrightspeedResponse(DataTable BrightspeedPrequalResponse)
        {
            if (BrightspeedPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ResponseDetails",
                BrightspeedPrequalResponse.AsTableValuedParameter("[Serviceability].[LumenPrequal]")
            );
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                "Serviceability.SaveBrightspeedPrequalResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveBrightspeedPrequalResponse:  {errCode} | {errInfo}"
                );
                return false;
            }

            return true;
        }
        #endregion


        #region Frontier

        /// <summary>
        /// Asynchronously saves the Frontier Prequal response to the database using a stored procedure.
        /// </summary>
        /// <param name="frontierPrequalResponse">A DataTable containing the Frontier Prequal response data.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the save operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Checks if the frontierPrequalResponse parameter is null, logs an error and returns false if it is.
        /// 2. Creates a DynamicParameters object and adds the required parameters for the stored procedure.
        /// 3. Opens a new SqlConnection using the QuotingConnectionString.
        /// 4. Executes the "Serviceability.SaveFrontierPrequalResponse" stored procedure asynchronously with a command timeout of 600 seconds.
        /// 5. Checks if there are any errors returned from the stored procedure, logs the error and returns false if there are.
        /// 6. Returns true if the save operation is successful.
        /// </remarks>
        public async Task<bool> SaveFrontierResponse(DataTable frontierPrequalResponse)
        {
            if (frontierPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ResponseDetails",
                frontierPrequalResponse.AsTableValuedParameter("[Serviceability].[FrontierPrequal]")
            );
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                "Serviceability.SaveFrontierPrequalResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveFrontierPrequalResponse:  {errCode} | {errInfo}"
                );
                return false;
            }

            return true;
        }
        #endregion

        #region Windstream

        /// <summary>
        /// Asynchronously saves the Windstream prequalification response to the database using a stored procedure.
        /// </summary>
        /// <param name="WindstreamPrequalResponse">A DataTable containing the Windstream prequalification response data.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the save operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Checks if the WindstreamPrequalResponse parameter is null, logs an error and returns false if it is.
        /// 2. Creates a DynamicParameters object and adds the required parameters for the stored procedure.
        /// 3. Opens a new SqlConnection using the QuotingConnectionString.
        /// 4. Executes the "Serviceability.SaveWindstreamPrequalResponse" stored procedure asynchronously with a command timeout of 600 seconds.
        /// 5. Checks if there are any errors returned from the stored procedure, logs the error and returns false if there are.
        /// 6. Returns true if the save operation is successful.
        /// </remarks>
        public async Task<bool> SaveWindstreamResponse(DataTable WindstreamPrequalResponse)
        {
            if (WindstreamPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ResponseDetails",
                WindstreamPrequalResponse.AsTableValuedParameter(
                    "[Serviceability].[WindstreamPrequal]"
                )
            );
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                "Serviceability.SaveWindstreamPrequalResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveWindstreamPrequalResponse:  {errCode} | {errInfo}"
                );
                return false;
            }

            return true;
        }

        /// <summary>
        /// Asynchronously saves the Telus prequalification response to the database.
        /// </summary>
        /// <param name="TelusPrequalResponse">A DataTable containing the Telus prequalification response data.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a boolean value that is true if the response was saved successfully; otherwise, false.
        /// </returns>
        /// <remarks>
        /// This method saves the Telus prequalification response to the database using a stored procedure.
        /// It logs an error if the input is null or if the stored procedure returns an error.
        /// The stored procedure used is "Serviceability.SaveTelusPrequalResponse".
        /// </remarks>
        public async Task<bool> SaveTelusResponse(DataTable TelusPrequalResponse)
        {
            if (TelusPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ResponseDetails",
                TelusPrequalResponse.AsTableValuedParameter("[Serviceability].[TelusPrequal]")
            );
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                "Serviceability.SaveTelusPrequalResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveTelusPrequalResponse:  {errCode} | {errInfo}"
                );
                return false;
            }

            return true;
        }

        /// <summary>
        /// Saves the Verizon FWA response to the SQL Database
        /// </summary>
        /// <param name="VerizonFWAPrequalResponse"></param>
        /// <returns>A bool representing if the save was successful or not</returns>
        public async Task<bool> SaveVerizonFWAResponse(DataTable VerizonFWAPrequalResponse)
        {
            if (VerizonFWAPrequalResponse == null)
            {
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted."
                );
                return false;
            }
            var p = new DynamicParameters();

            p.Add(
                "@SessionID",
                value: 0,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ResponseDetails",
                VerizonFWAPrequalResponse.AsTableValuedParameter(
                    "[Serviceability].[VerizonFWAPrequal]"
                )
            );
            p.Add(
                "@MachineName",
                value: Environment.MachineName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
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
            await cnn.QueryAsync(
                "Serviceability.SaveVerizonFWAPrequalResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ErrInfo") != null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError(
                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveVerizonFWAPrequalResponse:  {errCode} | {errInfo}"
                );
                return false;
            }

            return true;
        }
        #endregion
        #endregion
        #region Tables

        /// <summary>
        /// Creates and initializes a new DataTable with the structure required for storing Telus response data.
        /// </summary>
        /// <returns>
        /// A <see cref="DataTable"/> with predefined columns that correspond to the Telus response and additional product information.
        /// </returns>
        /// <remarks>
        /// This method constructs a new DataTable and defines its schema by adding columns that are necessary to store
        /// the Telus API response data and additional product information. The columns include identifiers, error messages,
        /// address components, product names, types, statuses, and various other product details.
        ///
        /// The DataTable created by this method is typically used to aggregate data before it is persisted to a database
        /// or used for further processing.
        /// </remarks>
        public DataTable TelusTable()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("StreetPrefix", typeof(string));
            dt.Columns.Add("StreetNumber", typeof(string));
            dt.Columns.Add("StreetName", typeof(string));
            dt.Columns.Add("StreetType", typeof(string));
            dt.Columns.Add("StreetSuffix", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));

            dt.Columns.Add("ProductName", typeof(string));
            dt.Columns.Add("ProductType", typeof(string));
            dt.Columns.Add("PrequalStatus", typeof(string));
            dt.Columns.Add("DropStatus", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteProductDetail1", typeof(string));
            dt.Columns.Add("GraniteProductDetail2", typeof(string));
            dt.Columns.Add("GraniteProductDetail3", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));

            return dt;
        }

        /// <summary>
        /// Returns the Data table for the Verizon FWA Database Save
        /// </summary>
        /// <returns></returns>
        public DataTable VerizonFWATable()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("StreetPrefix", typeof(string));
            dt.Columns.Add("StreetNumber", typeof(string));
            dt.Columns.Add("StreetName", typeof(string));
            dt.Columns.Add("StreetType", typeof(string));
            dt.Columns.Add("StreetSuffix", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));

            dt.Columns.Add("ProductName", typeof(string));
            dt.Columns.Add("ProductType", typeof(string));
            dt.Columns.Add("PrequalStatus", typeof(string));
            dt.Columns.Add("DropStatus", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteProductDetail1", typeof(string));
            dt.Columns.Add("GraniteProductDetail2", typeof(string));
            dt.Columns.Add("GraniteProductDetail3", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("GraniteSpeed", typeof(string));
            dt.Columns.Add("GraniteSpeedUnit", typeof(string));

            return dt;
        }

        /// <summary>
        /// Creates and returns a DataTable with predefined columns for storing Comcast serviceability data.
        /// </summary>
        /// <returns>
        /// A DataTable with the following columns:
        /// - RequestID (int)
        /// - QuoteLocationProductID (int)
        /// - ErrorMessage (string)
        /// - ServiceabilityId (int)
        /// - Address1 (string)
        /// - Address2 (string)
        /// - City (string)
        /// - PrequalResults (string)
        /// - PrequalMappedStatus (string)
        /// - State (string)
        /// - ZipCode (string)
        /// - GraniteProductFamily (string)
        /// - GraniteProductType (string)
        /// - GraniteProductDescription (string)
        /// - GraniteProductGroup (string)
        /// - GraniteProductDetail1 (string)
        /// - GraniteProductDetail2 (string)
        /// - GraniteProductDetail3 (string)
        /// - GraniteAccessType (string)
        /// - GraniteVendor (string)
        /// - GraniteSpeed (string)
        /// - GraniteSpeedUnit (string)
        /// </returns>
        public DataTable ComcastTable()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("ServiceabilityId", typeof(int));
            dt.Columns.Add("Address1", typeof(string));
            dt.Columns.Add("Address2", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("PrequalResults", typeof(string));
            dt.Columns.Add("PrequalMappedStatus", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));
            dt.Columns.Add("ProductName", typeof(string));
            dt.Columns.Add("ProductType", typeof(string));
            dt.Columns.Add("LocationServiceStatus", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteProductDetail1", typeof(string));
            dt.Columns.Add("GraniteProductDetail2", typeof(string));
            dt.Columns.Add("GraniteProductDetail3", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("GraniteSpeed", typeof(string));
            dt.Columns.Add("GraniteSpeedUnit", typeof(string));      
            
            return dt;
        }

        /// <summary>
        /// Creates a DataTable with predefined columns for storing Verizon response data.
        /// </summary>
        /// <returns>
        /// A DataTable with the following columns:
        /// - RequestID (int)
        /// - QuoteLocationProductID (int)
        /// - ErrorMessage (string)
        /// - Address (string)
        /// - houseNumber (string)
        /// - houseNumberSuffix (string)
        /// - streetPrefix (string)
        /// - streetName (string)
        /// - streetSuffix (string)
        /// - Thoroughfare (string)
        /// - unitType (string)
        /// - unitValue (string)
        /// - elevationType (string)
        /// - elevationValue (string)
        /// - structureType (string)
        /// - structureValue (string)
        /// - rangeStartNumber (string)
        /// - rangeEndNumber (string)
        /// - rangeSideType (string)
        /// - City (string)
        /// - State (string)
        /// - ZipCode (string)
        /// - MessageID (string)
        /// - InteractionDate (string)
        /// - CompanyCode (string)
        /// - ExactMatchAddressIndicator (bool)
        /// - RangeAddressIndicator (bool)
        /// - ExistingFIOSCustomerIndicator (bool)
        /// - FttiCapableIndicator (bool)
        /// - DslCapableIndicator (bool)
        /// - AddressBuildIndicator (bool)
        /// - EstimatedBuildPlanInfo (string)
        /// - broadbandQualifiedProduct (string)
        /// - maximumDownloadSpeed (string)
        /// - maximumUploadSpeed (string)
        /// - GraniteProductFamily (string)
        /// - GraniteProductType (string)
        /// - GraniteProductDescription (string)
        /// - GraniteProductGroup (string)
        /// - GraniteProductDetail1 (string)
        /// - GraniteProductDetail2 (string)
        /// - GraniteProductDetail3 (string)
        /// - GraniteAccessType (string)
        /// - GraniteVendor (string)
        /// - GraniteSpeed (string)
        /// - GraniteSpeedUnit (string)
        /// </returns>
        public DataTable VerizonReponse()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("houseNumber", typeof(string));
            dt.Columns.Add("houseNumberSuffix", typeof(string));
            dt.Columns.Add("streetPrefix", typeof(string));
            dt.Columns.Add("streetName", typeof(string));
            dt.Columns.Add("streetSuffix", typeof(string));
            dt.Columns.Add("Thoroughfare", typeof(string));
            dt.Columns.Add("unitType", typeof(string));
            dt.Columns.Add("unitValue", typeof(string));
            dt.Columns.Add("elevationType", typeof(string));
            dt.Columns.Add("elevationValue", typeof(string));
            dt.Columns.Add("structureType", typeof(string));
            dt.Columns.Add("structureValue", typeof(string));
            dt.Columns.Add("rangeStartNumber", typeof(string));
            dt.Columns.Add("rangeEndNumber", typeof(string));
            dt.Columns.Add("rangeSideType", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));
            dt.Columns.Add("MessageID", typeof(string));
            dt.Columns.Add("InteractionDate", typeof(string));
            dt.Columns.Add("CompanyCode", typeof(string));
            dt.Columns.Add("ExactMatchAddressIndicator", typeof(bool));
            dt.Columns.Add("RangeAddressIndicator", typeof(bool));
            dt.Columns.Add("ExistingFIOSCustomerIndicator", typeof(bool));
            dt.Columns.Add("FttiCapableIndicator", typeof(bool));
            dt.Columns.Add("DslCapableIndicator", typeof(bool));
            dt.Columns.Add("AddressBuildIndicator", typeof(bool));
            dt.Columns.Add("EstimatedBuildPlanInfo", typeof(string));
            dt.Columns.Add("broadbandQualifiedProduct", typeof(string));
            dt.Columns.Add("maximumDownloadSpeed", typeof(string));
            dt.Columns.Add("maximumUploadSpeed", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteProductDetail1", typeof(string));
            dt.Columns.Add("GraniteProductDetail2", typeof(string));
            dt.Columns.Add("GraniteProductDetail3", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("GraniteSpeed", typeof(string));
            dt.Columns.Add("GraniteSpeedUnit", typeof(string));

            return dt;
        }

        /// <summary>
        /// Creates the DataTable for the [Serviceability].[VerizonV2Prequal] User Defined Table Type
        /// </summary>
        /// <returns>DataTable for: [Serviceability].[VerizonV2Prequal]</returns>
        public DataTable VerizonV2Reponse()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("houseNumber", typeof(string));
            dt.Columns.Add("houseNumberSuffix", typeof(string));
            dt.Columns.Add("streetPrefix", typeof(string));
            dt.Columns.Add("streetName", typeof(string));
            dt.Columns.Add("streetSuffix", typeof(string));
            dt.Columns.Add("Thoroughfare", typeof(string));
            dt.Columns.Add("unitType", typeof(string));
            dt.Columns.Add("unitValue", typeof(string));
            dt.Columns.Add("elevationType", typeof(string));
            dt.Columns.Add("elevationValue", typeof(string));
            dt.Columns.Add("structureType", typeof(string));
            dt.Columns.Add("structureValue", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));
            dt.Columns.Add("MessageID", typeof(string));
            dt.Columns.Add("InteractionDate", typeof(string));
            dt.Columns.Add("CompanyCode", typeof(string));
            dt.Columns.Add("ExistingFIOSCustomerIndicator", typeof(bool));
            dt.Columns.Add("FttiCapableIndicator", typeof(bool));
            dt.Columns.Add("broadbandQualifiedProduct", typeof(string));
            dt.Columns.Add("maximumDownloadSpeed", typeof(string));
            dt.Columns.Add("maximumUploadSpeed", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("PrequalStatus", typeof(bool));
            dt.Columns.Add("Notes", typeof(string));

            return dt;
        }

        /// <summary>
        /// Creates a DataTable with predefined columns for storing address and service related information.
        /// </summary>
        /// <returns>
        /// A DataTable with the following columns:
        /// - RequestID (int)
        /// - QuoteLocationProductID (int)
        /// - ErrorMessage (string)
        /// - AddressMatchStatus (string)
        /// - Address (string)
        /// - houseNumberLow (string)
        /// - houseNumberHigh (string)
        /// - streetName (string)
        /// - StreetThoroughfare (string)
        /// - unitValue (string)
        /// - levelValue (string)
        /// - structureValue (string)
        /// - rangeType (string)
        /// - rangeStartNumber (string)
        /// - rangeEndNumber (string)
        /// - oddEvenType (string)
        /// - City (string)
        /// - State (string)
        /// - ZipCode (string)
        /// - qualTimestamp (string)
        /// - addressValid (string)
        /// - siteQualified (string)
        /// - siteInvalidityReason (string)
        /// - globalLocationId (string)
        /// - taxGeoCode (string)
        /// - ServiceType (string)
        /// - TransportType (string)
        /// - DownloadSpeed (string)
        /// - UploadSpeed (string)
        /// - AbfQualificationStatus (string)
        /// - AbfIntervalType (string)
        /// - AbfIntervalTypeDescription (string)
        /// - AbfInterval (string)
        /// - siteName (string)
        /// - insideWireRecommendedCode (string)
        /// - GraniteProductFamily (string)
        /// - GraniteProductType (string)
        /// - GraniteProductDescription (string)
        /// - GraniteProductGroup (string)
        /// - GraniteProductDetail1 (string)
        /// - GraniteProductDetail2 (string)
        /// - GraniteProductDetail3 (string)
        /// - GraniteAccessType (string)
        /// - GraniteVendor (string)
        /// - GraniteSpeed (string)
        /// - GraniteSpeedUnit (string)
        /// - GraniteProductAlias (string)
        /// - LocationServiceStatus (string)
        /// </returns>
        public DataTable AttReponse()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("AddressMatchStatus", typeof(string));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("houseNumberLow", typeof(string));
            dt.Columns.Add("houseNumberHigh", typeof(string));
            dt.Columns.Add("streetName", typeof(string));
            dt.Columns.Add("StreetThoroughfare", typeof(string));
            dt.Columns.Add("unitValue", typeof(string));
            dt.Columns.Add("levelValue", typeof(string));
            dt.Columns.Add("structureValue", typeof(string));
            dt.Columns.Add("rangeType", typeof(string));
            dt.Columns.Add("rangeStartNumber", typeof(string));
            dt.Columns.Add("rangeEndNumber", typeof(string));
            dt.Columns.Add("oddEvenType", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));
            dt.Columns.Add("qualTimestamp", typeof(string));
            dt.Columns.Add("addressValid", typeof(string));
            dt.Columns.Add("siteQualified", typeof(string));
            dt.Columns.Add("siteInvalidityReason", typeof(string));
            dt.Columns.Add("globalLocationId", typeof(string));
            dt.Columns.Add("taxGeoCode", typeof(string));
            dt.Columns.Add("ServiceType", typeof(string));
            dt.Columns.Add("TransportType", typeof(string));
            dt.Columns.Add("DownloadSpeed", typeof(string));
            dt.Columns.Add("UploadSpeed", typeof(string));
            dt.Columns.Add("AbfQualificationStatus", typeof(string));
            dt.Columns.Add("AbfIntervalType", typeof(string));
            dt.Columns.Add("AbfIntervalTypeDescription", typeof(string));
            dt.Columns.Add("AbfInterval", typeof(string));
            dt.Columns.Add("siteName", typeof(string));
            dt.Columns.Add("insideWireRecommendedCode", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteProductDetail1", typeof(string));
            dt.Columns.Add("GraniteProductDetail2", typeof(string));
            dt.Columns.Add("GraniteProductDetail3", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("GraniteSpeed", typeof(string));
            dt.Columns.Add("GraniteSpeedUnit", typeof(string));
            dt.Columns.Add("GraniteProductAlias", typeof(string));
            dt.Columns.Add("LocationServiceStatus", typeof(string));

            return dt;
        }

        public DataTable ATTV2Reponse()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("AddressMatchStatus", typeof(string));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("houseNumber", typeof(string));
            dt.Columns.Add("houseNumberLast", typeof(string));
            dt.Columns.Add("streetName", typeof(string));
            dt.Columns.Add("StreetThoroughfare", typeof(string));
            dt.Columns.Add("unitType", typeof(string));
            dt.Columns.Add("unitValue", typeof(string));
            dt.Columns.Add("levelType", typeof(string));
            dt.Columns.Add("levelValue", typeof(string));
            dt.Columns.Add("structureType", typeof(string));
            dt.Columns.Add("structureValue", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));
            dt.Columns.Add("qualTimestamp", typeof(string));
            dt.Columns.Add("PrequalStatus", typeof(bool));
            dt.Columns.Add("PrequalResults", typeof(string));
            dt.Columns.Add("DownloadSpeed", typeof(string));
            dt.Columns.Add("UploadSpeed", typeof(string));
            dt.Columns.Add("siteName", typeof(string));
            dt.Columns.Add("ServiceType", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("GraniteProductAlias", typeof(string));
            dt.Columns.Add("LocationServiceStatus", typeof(string));

            return dt;
        }

        /// <summary>
        /// Creates a new DataTable with predefined columns for storing spectrum response data.
        /// </summary>
        /// <returns>
        /// A DataTable with the following columns:
        /// - RequestID (int)
        /// - QuoteLocationProductID (int)
        /// - ResponseCode (int)
        /// - ResponseMessage (string)
        /// - AddressStatusCode (string)
        /// - AddressStatusMessage (string)
        /// - Address1 (string)
        /// - Address2 (string)
        /// - City (string)
        /// - State (string)
        /// - ZipCode (string)
        /// - FiberStatus (string)
        /// - CoaxServiceabilityColor (string)
        /// - PrequalResults (string)
        /// - PrequalMappedStatus (string)
        /// - GraniteProductFamily (string)
        /// - GraniteProductType (string)
        /// - GraniteProductDescription (string)
        /// - GraniteProductGroup (string)
        /// - GraniteProductDetail1 (string)
        /// - GraniteProductDetail2 (string)
        /// - GraniteProductDetail3 (string)
        /// - GraniteAccessType (string)
        /// - GraniteVendor (string)
        /// - GraniteSpeed (string)
        /// - GraniteSpeedUnit (string)
        /// </returns>
        public DataTable SpectrumResponse()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ResponseCode", typeof(int));
            dt.Columns.Add("ResponseMessage", typeof(string));
            dt.Columns.Add("AddressStatusCode", typeof(string));
            dt.Columns.Add("AddressStatusMessage", typeof(string));
            dt.Columns.Add("Address1", typeof(string));
            dt.Columns.Add("Address2", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));
            dt.Columns.Add("FiberStatus", typeof(string));
            dt.Columns.Add("CoaxServiceabilityColor", typeof(string));
            dt.Columns.Add("PrequalResults", typeof(string));
            dt.Columns.Add("PrequalMappedStatus", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteProductDetail1", typeof(string));
            dt.Columns.Add("GraniteProductDetail2", typeof(string));
            dt.Columns.Add("GraniteProductDetail3", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("GraniteSpeed", typeof(string));
            dt.Columns.Add("GraniteSpeedUnit", typeof(string));
            dt.Columns.Add("LocationServiceStatus", typeof(string));
            dt.Columns.Add("Latitude", typeof(decimal));
            dt.Columns.Add("Longitude", typeof(decimal));

            return dt;
        }

        /// <summary>
        /// Creates a new DataTable with predefined columns for storing Lumen response data.
        /// </summary>
        /// <returns>
        /// A DataTable with the following columns:
        /// - RequestID (int)
        /// - QuoteLocationProductID (int)
        /// - ErrorMessage (string)
        /// - Address (string)
        /// - streetPrefix (string)
        /// - StreetNumber (string)
        /// - streetName (string)
        /// - streeType (string)
        /// - streetSuffix (string)
        /// - City (string)
        /// - State (string)
        /// - ZipCode (string)
        /// - MessageID (string)
        /// - InteractionDate (string)
        /// - CompanyCode (string)
        /// - TXNUM (string)
        /// - TXTYP (string)
        /// - ExactMatchAddressIndicator (bool)
        /// - QualifiedProduct (string)
        /// - QualMessage (string)
        /// - maximumDownloadSpeed (string)
        /// - maximumUploadSpeed (string)
        /// - PrequalStatus (string)
        /// - GraniteProductFamily (string)
        /// - GraniteProductType (string)
        /// - GraniteProductDescription (string)
        /// - GraniteProductGroup (string)
        /// - GraniteProductDetail1 (string)
        /// - GraniteProductDetail2 (string)
        /// - GraniteProductDetail3 (string)
        /// - GraniteAccessType (string)
        /// - GraniteVendor (string)
        /// - GraniteSpeed (string)
        /// - GraniteSpeedUnit (string)
        /// </returns>
        public DataTable LumenResponse()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("streetPrefix", typeof(string));
            dt.Columns.Add("StreetNumber", typeof(string));
            dt.Columns.Add("streetName", typeof(string));
            dt.Columns.Add("streeType", typeof(string));
            dt.Columns.Add("streetSuffix", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));
            dt.Columns.Add("MessageID", typeof(string));
            dt.Columns.Add("InteractionDate", typeof(string));
            dt.Columns.Add("CompanyCode", typeof(string));
            dt.Columns.Add("TXNUM", typeof(string));
            dt.Columns.Add("TXTYP", typeof(string));
            dt.Columns.Add("ExactMatchAddressIndicator", typeof(bool));
            dt.Columns.Add("QualifiedProduct", typeof(string));
            dt.Columns.Add("QualMessage", typeof(string));
            dt.Columns.Add("maximumDownloadSpeed", typeof(string));
            dt.Columns.Add("maximumUploadSpeed", typeof(string));
            dt.Columns.Add("PrequalStatus", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteProductDetail1", typeof(string));
            dt.Columns.Add("GraniteProductDetail2", typeof(string));
            dt.Columns.Add("GraniteProductDetail3", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("GraniteSpeed", typeof(string));
            dt.Columns.Add("GraniteSpeedUnit", typeof(string));

            return dt;
        }

        /// <summary>
        /// Creates a new DataTable with predefined columns for storing Frontier response data.
        /// </summary>
        /// <returns>
        /// A DataTable with the following columns:
        /// - RequestID (int)
        /// - QuoteLocationProductID (int)
        /// - ErrorMessage (string)
        /// - Address (string)
        /// - streetPrefix (string)
        /// - StreetNumber (string)
        /// - streetName (string)
        /// - streeType (string)
        /// - streetSuffix (string)
        /// - City (string)
        /// - State (string)
        /// - ZipCode (string)
        /// - MessageID (string)
        /// - InteractionDate (string)
        /// - CompanyCode (string)
        /// - TXNUM (string)
        /// - TXTYP (string)
        /// - TXACT (string)
        /// - lst (string)
        /// - LoopStat (string)
        /// - rtind (string)
        /// - lsa (string)
        /// - maximumDownloadSpeed (string)
        /// - maximumUploadSpeed (string)
        /// - PrequalStatus (string)
        /// - GraniteProductFamily (string)
        /// - GraniteProductType (string)
        /// - GraniteProductDescription (string)
        /// - GraniteProductGroup (string)
        /// - GraniteProductDetail1 (string)
        /// - GraniteProductDetail2 (string)
        /// - GraniteProductDetail3 (string)
        /// - GraniteAccessType (string)
        /// - GraniteVendor (string)
        /// - GraniteSpeed (string)
        /// - GraniteSpeedUnit (string)
        /// </returns>
        public DataTable FrontierResponse()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("streetPrefix", typeof(string));
            dt.Columns.Add("StreetNumber", typeof(string));
            dt.Columns.Add("streetName", typeof(string));
            dt.Columns.Add("streeType", typeof(string));
            dt.Columns.Add("streetSuffix", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));
            dt.Columns.Add("LocationServiceStatus", typeof(string));
            dt.Columns.Add("MessageID", typeof(string));
            dt.Columns.Add("InteractionDate", typeof(string));
            dt.Columns.Add("CompanyCode", typeof(string));
            dt.Columns.Add("TXNUM", typeof(string));
            dt.Columns.Add("TXTYP", typeof(string));
            dt.Columns.Add("TXACT", typeof(string));
            dt.Columns.Add("lst", typeof(string));
            dt.Columns.Add("LoopStat", typeof(string));
            dt.Columns.Add("rtind", typeof(string));
            dt.Columns.Add("lsa", typeof(string));
            dt.Columns.Add("maximumDownloadSpeed", typeof(string));
            dt.Columns.Add("maximumUploadSpeed", typeof(string));
            dt.Columns.Add("PrequalStatus", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteProductDetail1", typeof(string));
            dt.Columns.Add("GraniteProductDetail2", typeof(string));
            dt.Columns.Add("GraniteProductDetail3", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("GraniteSpeed", typeof(string));
            dt.Columns.Add("GraniteSpeedUnit", typeof(string));
            
            return dt;
        }

        /// <summary>
        /// Creates a DataTable with predefined columns to store Windstream response data.
        /// </summary>
        /// <returns>
        /// A DataTable with the following columns:
        /// - RequestID (int)
        /// - QuoteLocationProductID (int)
        /// - ResponseStatus (string)
        /// - Message (string)
        /// - IsQulaified (string)
        /// - maximumDownloadSpeed (string)
        /// - maximumUploadSpeed (string)
        /// - Chipset (string)
        /// - Address (string)
        /// - streetPrefix (string)
        /// - StreetNumber (string)
        /// - streetName (string)
        /// - streeType (string)
        /// - streetSuffix (string)
        /// - City (string)
        /// - State (string)
        /// - ZipCode (string)
        /// - PriceDescription (string)
        /// - PriceTier (string)
        /// - MRC (decimal)
        /// - NRC (decimal)
        /// - PrequalStatus (string)
        /// - GraniteProductFamily (string)
        /// - GraniteProductType (string)
        /// - GraniteProductDescription (string)
        /// - GraniteProductGroup (string)
        /// - GraniteProductDetail1 (string)
        /// - GraniteProductDetail2 (string)
        /// - GraniteProductDetail3 (string)
        /// - GraniteAccessType (string)
        /// - GraniteVendor (string)
        /// - GraniteSpeed (string)
        /// - GraniteSpeedUnit (string)
        /// </returns>
        public DataTable WindstreamResponse()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("ResponseStatus", typeof(string));
            dt.Columns.Add("Message", typeof(string));
            dt.Columns.Add("IsQulaified", typeof(string));
            dt.Columns.Add("maximumDownloadSpeed", typeof(string));
            dt.Columns.Add("maximumUploadSpeed", typeof(string));
            dt.Columns.Add("Chipset", typeof(string));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("streetPrefix", typeof(string));
            dt.Columns.Add("StreetNumber", typeof(string));
            dt.Columns.Add("streetName", typeof(string));
            dt.Columns.Add("streeType", typeof(string));
            dt.Columns.Add("streetSuffix", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));
            dt.Columns.Add("PriceDescription", typeof(string));
            dt.Columns.Add("PriceTier", typeof(string));
            dt.Columns.Add("MRC", typeof(decimal));
            dt.Columns.Add("NRC", typeof(decimal));
            dt.Columns.Add("PrequalStatus", typeof(string));
            dt.Columns.Add("GraniteProductFamily", typeof(string));
            dt.Columns.Add("GraniteProductType", typeof(string));
            dt.Columns.Add("GraniteProductDescription", typeof(string));
            dt.Columns.Add("GraniteProductGroup", typeof(string));
            dt.Columns.Add("GraniteProductDetail1", typeof(string));
            dt.Columns.Add("GraniteProductDetail2", typeof(string));
            dt.Columns.Add("GraniteProductDetail3", typeof(string));
            dt.Columns.Add("GraniteAccessType", typeof(string));
            dt.Columns.Add("GraniteVendor", typeof(string));
            dt.Columns.Add("GraniteSpeed", typeof(string));
            dt.Columns.Add("GraniteSpeedUnit", typeof(string));

            return dt;
        }

        #region Shared Tables

        /// <summary>
        /// Creates a new DataTable with predefined columns for storing alternate address information.
        /// </summary>
        /// <returns>
        /// A DataTable with the following columns:
        /// - RequestID (int): The unique identifier for the request.
        /// - QuoteLocationProductID (int): The unique identifier for the quote location product.
        /// - Address (string): The full address.
        /// - houseNumber (string): The house number.
        /// - houseNumberSuffix (string): The house number suffix.
        /// - streetPrefix (string): The street prefix.
        /// - streetName (string): The street name.
        /// - streetSuffix (string): The street suffix.
        /// - Thoroughfare (string): The thoroughfare.
        /// - unitType (string): The unit type.
        /// - unitValue (string): The unit value.
        /// - elevationType (string): The elevation type.
        /// - elevationValue (string): The elevation value.
        /// - structureType (string): The structure type.
        /// - structureValue (string): The structure value.
        /// - rangeStartNumber (string): The range start number.
        /// - rangeEndNumber (string): The range end number.
        /// - rangeSideType (string): The range side type.
        /// - City (string): The city.
        /// - State (string): The state.
        /// - ZipCode (string): The zip code.
        /// </returns>
        public DataTable AlternateAddress()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("RequestID", typeof(int));
            dt.Columns.Add("QuoteLocationProductID", typeof(int));
            dt.Columns.Add("Address", typeof(string));
            dt.Columns.Add("houseNumber", typeof(string));
            dt.Columns.Add("houseNumberSuffix", typeof(string));
            dt.Columns.Add("streetPrefix", typeof(string));
            dt.Columns.Add("streetName", typeof(string));
            dt.Columns.Add("streetSuffix", typeof(string));
            dt.Columns.Add("Thoroughfare", typeof(string));
            dt.Columns.Add("unitType", typeof(string));
            dt.Columns.Add("unitValue", typeof(string));
            dt.Columns.Add("elevationType", typeof(string));
            dt.Columns.Add("elevationValue", typeof(string));
            dt.Columns.Add("structureType", typeof(string));
            dt.Columns.Add("structureValue", typeof(string));
            dt.Columns.Add("rangeStartNumber", typeof(string));
            dt.Columns.Add("rangeEndNumber", typeof(string));
            dt.Columns.Add("rangeSideType", typeof(string));
            dt.Columns.Add("City", typeof(string));
            dt.Columns.Add("State", typeof(string));
            dt.Columns.Add("ZipCode", typeof(string));

            return dt;
        }
        #endregion
        #endregion
        #region Helpers

        /// <summary>
        /// Retrieves a list of common street types from the database using a stored procedure.
        /// </summary>
        /// <returns>
        /// A List of strings containing the common street type abbreviations.
        /// </returns>
        /// <remarks>
        /// This function establishes a connection to the database using the CornerstoneConnectionString.
        /// It then executes the stored procedure "Broadband.Get_BB_PostalServiceStreetType" and reads the results.
        /// If the SqlDataReader has rows, it iterates through the rows and adds the "StreetCommonAbbreviation" value to the list.
        /// If any exceptions occur during the process, they are logged using the _logger instance.
        /// </remarks>
        public List<string> GetCommonStreetTypeList()
        {
            SqlConnection sqlConn = new SqlConnection(_databaseOptions.CornerstoneConnectionString);
            SqlCommand cmdSQL = new SqlCommand("Broadband.Get_BB_PostalServiceStreetType", sqlConn);
            List<string> stList = new List<string>();

            try
            {
                cmdSQL.CommandType = CommandType.StoredProcedure;
                cmdSQL.CommandTimeout = 300;
                sqlConn.Open();
                SqlDataReader reader = cmdSQL.ExecuteReader();
                //Load the returned records into the return value
                if ((reader != null) && reader.HasRows)
                {
                    while (reader.Read())
                    {
                        string streetType = string.Empty;
                        streetType = !string.IsNullOrEmpty(
                            reader["StreetCommonAbbreviation"].ToString()
                        )
                            ? reader["StreetCommonAbbreviation"].ToString()
                            : "";
                        stList.Add(streetType);
                    }
                }
                reader.Close();
                GC.Collect();
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8f2d5fc2-536e-407f-bf70-7708cae0b89d) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (3b700cbb-1896-44c7-8ee3-5b7b69084842) Exception: {ex.Message}"
                );
            }

            return stList;
        }

        /// <summary>
        /// This method calls a stored procedure in the database to save api response.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote location product for which the API Request/Response is to be saved.</param>
        /// <param name="apiRequest">API request is passed for saving to the DB.</param>
        /// <param name="apiResponse">API response is passed for saving to the DB.</param>
        /// <param name="vendorName">Vendor Name for which response needs to be saved.</param>
        /// <param name="standardizedAddress">The Standardized Address for the Location</param>
        /// <returns>
        /// Returns APIResponse or null
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure named "[Cache].[SaveApiResponseToCache]" in the database.
        /// The stored saves API request and response for the passed vendor.
        /// </remarks>
        public void SaveApiResponseToCache(
            int quoteRequestLocationProductId,
            string apiRequest,
            string apiResponse,
            string vendorName,
            StandardizedAddress standardizedAddress
        )
        {
            try
            {
                if (_config.RedisConfig.Enabled)
                {
                    _logger.LogInformation(
                    $"{LoggingUtils.GetCallerName()}: Connecting to Redis for {quoteRequestLocationProductId}"
                );
                    var redis = ConnectionMultiplexer.Connect(redisConfig);
                    RedisModel redisModel = new RedisModel();
                    redis.UseElasticApm();

                    if (redis.IsConnected)
                    {
                        _logger.LogInformation(
                            $"{LoggingUtils.GetCallerName()}: Connected to Redis for Vendor: {vendorName} | QLP ID: {quoteRequestLocationProductId}"
                        );
                        redisModel.setCurrentDatabase(vendorName);

                        if (redisModel.currentDatabase != RedisEnums.Databases.NoCarrier)
                        {
                            var currentDatabase = redis.GetDatabase(((int)redisModel.currentDatabase));
                            DateTime currentDateTime = DateTime.Now;
                            var expireTimeSpan = currentDateTime.AddDays(100) - currentDateTime;
                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()}: Redis Setting Cache value for: {vendorName} | QLP ID: {quoteRequestLocationProductId}"
                            );
                            currentDatabase.StringSet(
                                redisModel.GetAddressHaskKey(standardizedAddress),
                                apiResponse,
                                expireTimeSpan
                            );
                        }
                        else
                        {
                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()}: Redis Could not find Database: {vendorName} | QLP ID: {quoteRequestLocationProductId}"
                            );
                        }
                        redis.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()}: Error interacting with Redis: {ex.Message}"
                );
            }

            Task.Run(async () =>
            {
                try
                {
                    var p = new DynamicParameters();
                    p.Add("@QuoteRequestLocationProductId", value: quoteRequestLocationProductId);
                    p.Add("@ApiRequest", value: apiRequest);
                    p.Add("@ApiResponse", value: apiResponse);
                    p.Add("@VendorName", value: vendorName);
                    p.Add("@AppCorrelationID", value: "");
                    p.Add("@MachineName", value: "");
                    p.Add(
                        "@ErrInfo",
                        dbType: DbType.String,
                        size: 4000,
                        direction: ParameterDirection.Output
                    );
                    p.Add(
                        "@ReturnCode",
                        dbType: DbType.Int32,
                        direction: ParameterDirection.Output
                    );

                    using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
                    await cnn.ExecuteAsync(
                        "Cache.SaveApiResponseToCache",
                        param: p,
                        commandType: CommandType.StoredProcedure,
                        commandTimeout: 6000
                    );

                    if (p.Get<dynamic>("@ReturnCode") != null)
                    {
                        int errorCode = p.Get<int>("@ReturnCode");
                        string errorInfo = p.Get<string>("@ErrInfo");
                        if (errorCode != 0)
                        {
                            if (errorCode != 0)
                            {
                                _logger.LogError(
                                    $"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: [Cache].[SaveApiResponseToCache] for Quote Location Product ID: {quoteRequestLocationProductId} | Vendor - {vendorName} | calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                                );
                            }
                        }
                    }
                    else
                    {
                        _logger.LogInformation(
                            $"{LoggingUtils.GetCallerName()} API Request/Response saved successfully to DB, recieved for Quote Location Product ID - {quoteRequestLocationProductId} | Vendor - {vendorName}."
                        );
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (377d374c-9c72-4d45-906c-9d7aa6f0f09f) Exception: {ex.Message}"
                    );
                }
            });
        }

        /// <summary>
        /// Asynchronously retrieves Cached Response for a given quote location product ID.
        /// This method calls a stored procedure in the database to fetch api response.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote location product Address for which the API Response is to be retrieved.</param>
        /// <param name="vendorName">Vendor Name for which response needs to be fetched.</param>
        /// <returns>
        /// Returns APIResponse or null
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure named "[Cache].[GetApiResponseFromCache]" in the database.
        /// The stored procedure is expected to return API response for the passed vendor.
        /// </remarks>
        public async Task<string> GetApiCachedResponseAsync(
            int quoteRequestLocationProductId,
            string vendorName
        )
        {
            try
            {
                string apiResponse = "";

                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    using (
                        SqlCommand cmd = new SqlCommand(
                            "Cache.GetApiResponseFromCache",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        cmd.Parameters.Add(
                            new SqlParameter(
                                "QuoteRequestLocationProductId",
                                quoteRequestLocationProductId
                            )
                            {
                                SqlDbType = SqlDbType.Int,
                            }
                        );
                        cmd.Parameters.Add(
                            new SqlParameter("VendorName", vendorName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        cmd.Parameters.Add(new SqlParameter("SessionID", 0));
                        cmd.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 250,
                            }
                        );
                        cmd.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 250,
                            }
                        );
                        cmd.Parameters.Add(
                            new SqlParameter("ApplicationName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        var errInfoOut = cmd.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        var returnCodeOut = cmd.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        await sqlConnection.OpenAsync();
                        using (SqlDataReader sqlDataReader = await cmd.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                apiResponse = sqlDataReader.GetString("ApiResponse");
                                break;
                            }
                        }
                    }
                }

                return string.IsNullOrEmpty(apiResponse) ? null : apiResponse;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1806c32e-5186-49b9-8be3-7748fc25897c) Exception: {ex.Message}"
                );
                return null;
            }
        }

        /// <summary>
        /// Loads a collection of street direction abbreviations.
        /// </summary>
        /// <returns>
        /// A StringCollection containing 25 street direction abbreviations in various formats (uppercase, lowercase, and mixed case).
        /// The abbreviations include: N, S, E, W, NE, NW, SE, SW, and None.
        /// </returns>
        public StringCollection LoadStreetDirectional()
        {
            StringCollection streetDirectionals = new StringCollection();
            streetDirectionals.AddRange(
                new string[25]
                {
                    "N",
                    "S",
                    "E",
                    "W",
                    "NE",
                    "NW",
                    "SE",
                    "SW",
                    "None",
                    "n",
                    "s",
                    "e",
                    "w",
                    "ne",
                    "nw",
                    "se",
                    "sw",
                    "nW",
                    "Nw",
                    "nE",
                    "Ne",
                    "Se",
                    "sE",
                    "sW",
                    "Sw",
                }
            );
            return streetDirectionals;
        }

        #region Dictionarys

        /// <summary>
        /// Generates a dictionary containing key-value pairs of thoroughfare names and their corresponding abbreviations.
        /// </summary>
        /// <returns>
        /// A Dictionary with string keys representing the full thoroughfare names and string values representing their respective abbreviations.
        /// </returns>
        /// <example>
        /// The dictionary will contain entries like:
        /// - Key: "ALLEY", Value: "ALY"
        /// - Key: "ANNEX", Value: "ANX"
        /// - Key: "APARTMENT", Value: "APT"
        /// </example>
        /// <remarks>
        /// This function is useful for applications that require a standardized set of abbreviations for thoroughfare names, such as address validation or geocoding.
        /// </remarks>
        public Dictionary<string, string> VerizonThoroughfare()
        {
            Dictionary<string, string> returnDictionary = new Dictionary<string, string>();
            returnDictionary.Add("ALLEY", "ALY");
            returnDictionary.Add("ANNEX", "ANX");
            returnDictionary.Add("APARTMENT", "APT");
            returnDictionary.Add("ARCADE", "ARC");
            returnDictionary.Add("AVENUE", "AV");
            returnDictionary.Add("BOARDWALK", "BDWK");
            returnDictionary.Add("BUILDING", "BLDG");
            returnDictionary.Add("BLUFF", "BLF");
            returnDictionary.Add("BLOCK", "BLK");
            returnDictionary.Add("BOULEVARD", "BLVD");
            returnDictionary.Add("BYPASS", "BYPSS");
            returnDictionary.Add("CIRCLE", "CIR");
            returnDictionary.Add("CUL-DE-SAC", "CLDSC");
            returnDictionary.Add("CONCOURSE", "CONC");
            returnDictionary.Add("CAMP", "CP");
            returnDictionary.Add("CRESCENT", "CRES");
            returnDictionary.Add("CREEK", "CRK");
            returnDictionary.Add("CROSSING", "CRS");
            returnDictionary.Add("COURSE", "CRSE");
            returnDictionary.Add("CAUSEWAY", "CSWY");
            returnDictionary.Add("COURT", "CT");
            returnDictionary.Add("COURTHOUSE", "CTHSE");
            returnDictionary.Add("CENTER", "CTR");
            returnDictionary.Add("COURTS", "CTS");
            returnDictionary.Add("CULDESAC", "CULDESAC");
            returnDictionary.Add("COVE", "CV");
            returnDictionary.Add("DEPOT", "DEP");
            returnDictionary.Add("DISTRICT", "DIST");
            returnDictionary.Add("DRIVE", "DR");
            returnDictionary.Add("DRIVEWAY", "DWY");
            returnDictionary.Add("ESPLANADE", "ESPLND");
            returnDictionary.Add("ESTATE", "EST");
            returnDictionary.Add("EXPRESSWAY", "EXPWY");
            returnDictionary.Add("EXTENSION", "EXT");
            returnDictionary.Add("FIELD", "FL");
            returnDictionary.Add("FIELDS", "FLDS");
            returnDictionary.Add("FLAT", "FLT");
            returnDictionary.Add("FLATS", "FLTS");
            returnDictionary.Add("FORD", "FRD");
            returnDictionary.Add("FORGE", "FRG");
            returnDictionary.Add("FORK", "FRK");
            returnDictionary.Add("FORKS", "FRKS");
            returnDictionary.Add("FOREST", "FRST");
            returnDictionary.Add("FREEWAY", "FRWY");
            returnDictionary.Add("FORT", "FT");
            returnDictionary.Add("GARDEN", "GDN");
            returnDictionary.Add("GARDENS", "GDNS");
            returnDictionary.Add("GLEN", "GLN");
            returnDictionary.Add("GREEN", "GRN");
            returnDictionary.Add("GROVE", "GRV");
            returnDictionary.Add("GATEWAY", "GTWY");
            returnDictionary.Add("HARBOR", "HBR");
            returnDictionary.Add("HILL", "HL");
            returnDictionary.Add("HILLS", "HLS");
            returnDictionary.Add("HOLLOW", "HOLW");
            returnDictionary.Add("HOUSE", "HSE");
            returnDictionary.Add("HEIGHTS", "HTS");
            returnDictionary.Add("HIGHWAY", "HWY");
            returnDictionary.Add("INLET", "INL");
            returnDictionary.Add("INTERSTATE", "INT");
            returnDictionary.Add("ISLAND", "ISL");
            returnDictionary.Add("JUNCTION", "JCTN");
            returnDictionary.Add("LODGE", "LDG");
            returnDictionary.Add("LAKE", "LK");
            returnDictionary.Add("LANE", "LN");
            returnDictionary.Add("LANDING", "LNDG");
            returnDictionary.Add("LOOP", "LOOP");
            returnDictionary.Add("MEADOW", "MD");
            returnDictionary.Add("MEADOWS", "MDWS");
            returnDictionary.Add("MARKET", "MKT");
            returnDictionary.Add("MANOR", "MNR");
            returnDictionary.Add("NECK", "NK");
            returnDictionary.Add("NEAR", "NR");
            returnDictionary.Add("PASS", "PASS");
            returnDictionary.Add("POND", "PD");
            returnDictionary.Add("PIER", "PIER");
            returnDictionary.Add("PARK", "PK");
            returnDictionary.Add("PIKE", "PKE");
            returnDictionary.Add("PARKWAY", "PKWY");
            returnDictionary.Add("PLACE", "PL");
            returnDictionary.Add("PLAZA", "PLZ");
            returnDictionary.Add("PRAIRIE", "PR");
            returnDictionary.Add("PROMENADE", "PROM");
            returnDictionary.Add("PORT", "PRT");
            returnDictionary.Add("POINT", "PT");
            returnDictionary.Add("ROAD", "RD");
            returnDictionary.Add("RIDGE", "RDG");
            returnDictionary.Add("ROADWAY", "RDWY");
            returnDictionary.Add("RANCH", "RNCH");
            returnDictionary.Add("RANCHES", "RNCHS");
            returnDictionary.Add("ROW", "ROW");
            returnDictionary.Add("RAPID", "RPD");
            returnDictionary.Add("RAPIDS", "RPDS");
            returnDictionary.Add("REST", "RST");
            returnDictionary.Add("ROUTE", "RT");
            returnDictionary.Add("RUN", "RUN");
            returnDictionary.Add("SHOAL", "SHL");
            returnDictionary.Add("SHOALS", "SHLS");
            returnDictionary.Add("SPRING", "SPG");
            returnDictionary.Add("SPRINGS", "SPGS");
            returnDictionary.Add("SQUARE", "SQ");
            returnDictionary.Add("STREET", "ST");
            returnDictionary.Add("STATION", "STA");
            returnDictionary.Add("STREAM", "STRM");
            returnDictionary.Add("TERMINAL", "TERM");
            returnDictionary.Add("TERRACE", "TERR");
            returnDictionary.Add("THRUWAY", "THRWY");
            returnDictionary.Add("TRAIL", "TR");
            returnDictionary.Add("TRAILER", "TRLR");
            returnDictionary.Add("TURNPIKE", "TRNPK");
            returnDictionary.Add("VIEW", "VW");
            returnDictionary.Add("WAY", "WAY");
            returnDictionary.Add("WHARF", "WHF");
            returnDictionary.Add("WAREHOUSE", "WHSE");
            returnDictionary.Add("WALK", "CRES");
            returnDictionary.Add("YARD", "YD");

            return returnDictionary;
        }

        /// <summary>
        /// Verizon valid structure values for sub location address values
        /// </summary>
        /// <returns>Dictionary key, value pair of valid structure values for Verizon</returns>
        public Dictionary<string, string> VerizonStructureValues()
        {
            Dictionary<string, string> returnDictionary = new Dictionary<string, string>();
            returnDictionary.Add("BUILDING", "BLDG");
            returnDictionary.Add("PIER", "PIER ");
            returnDictionary.Add("WING", "WNG");

            return returnDictionary;
        }

        /// <summary>
        /// Verizon valid elevation values for sub location address values
        /// </summary>
        /// <returns>Dictionary key, value pair of valid elevation values for Verizon</returns>
        public Dictionary<string, string> VerizonElevationValues()
        {
            Dictionary<string, string> returnDictionary = new Dictionary<string, string>();
            returnDictionary.Add("FLOOR", "FLR");
            returnDictionary.Add("FL", "FLR");

            return returnDictionary;
        }

        /// <summary>
        /// Verizon valid unit values for sub location address values
        /// </summary>
        /// <returns>Dictionary key, value pair of valid unit values for Verizon</returns>
        public Dictionary<string, string> VerizonUnitValues()
        {
            Dictionary<string, string> returnDictionary = new Dictionary<string, string>();
            returnDictionary.Add("APARTMENT", "APT");
            returnDictionary.Add("LOT", "LOT");
            returnDictionary.Add("ROOM", "RM");
            returnDictionary.Add("SLIP", "SLIP");
            returnDictionary.Add("SUITE", "SUIT");
            returnDictionary.Add("STE", "SUIT");
            returnDictionary.Add("UNIT", "UNIT");

            return returnDictionary;
        }
        #endregion
        #endregion
    }
}
