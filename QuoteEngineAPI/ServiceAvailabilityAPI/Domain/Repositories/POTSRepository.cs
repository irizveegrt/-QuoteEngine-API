using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Domain.Configuration;
using Domain.Model;
using Domain.SAModel;
using Domain.SARepositories.Extensions;
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SqlServer.Server;
using QE.Business.Entities;

namespace ServiceAvailabilityAPI.Repositories
{
    /// <summary>
    /// Represents a repository for managing POTS (Plain Old Telephone Service) related data.
    /// </summary>
    public class POTSRepository
    {
        /// <summary>
        /// Represents the options for the database used by the repository.
        /// </summary>
        private ServerConfiguration _databaseOptions;

        /// <summary>
        /// Represents the logger used by the repository for logging events.
        /// </summary>
        private ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="POTSRepository"/> class.
        /// </summary>
        /// <param name="databaseOptions">The options for the database used by the repository.</param>
        /// <param name="loggerFactory">The factory used to create the logger for the repository.</param>
        public POTSRepository(
            IOptions<ServerConfiguration> databaseOptions,
            ILoggerFactory loggerFactory
        )
        {
            _databaseOptions = databaseOptions.Value;
            _logger = loggerFactory.CreateLogger<POTSRepository>();
        }

        /// <summary>
        /// Asynchronously retrieves NPANXX information for a given POTS service availability event.
        /// </summary>
        /// <param name="newPOTSServiceAvailability">The ServiceAvailabilityPOTSResponseEvent object containing the POTS service availability information.</param>
        /// <param name="IsCanada">Default = false tells state is USA and true is for Canada</param>
        /// <returns>A Task that represents the asynchronous operation, with a NPANXXResponse object containing the NPANXX information.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Checks if the input parameter is null, logs an error if it is, and returns an empty NPANXXResponse object.
        /// 2. Creates a DataTable object containing the NPANXX data.
        /// 3. Sets up the required parameters for the stored procedure call.
        /// 4. Executes the stored procedure "[SelfServiceQuoting].[GetStateIlecByTN]" asynchronously.
        /// 5. Processes the results and populates the NPANXXResponse object.
        /// 6. Returns the populated NPANXXResponse object.
        ///
        /// If any exceptions are encountered during the process, they are logged and an empty NPANXXResponse object is returned.
        /// </remarks>
        public async Task<NPANXXResponse> GetNPANXXInfo(
            ServiceAvailabilityPOTSResponseEvent newPOTSServiceAvailability,
            bool IsCanada = false
        )
        {
            NPANXXResponse NPANXX = new NPANXXResponse();
            if (newPOTSServiceAvailability == null)
            {
                _logger.LogError(
                    $"Error in NPANXXData, no request type present on ServiceAvailability submitted."
                );
                return NPANXX;
            }
            try
            {
                var p = new DynamicParameters();

                DataTable dtNPANXXTableType = GetNPANXXDataTable(newPOTSServiceAvailability);

                p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
                p.Add(
                    "@POTsType",
                    value: dtNPANXXTableType.AsTableValuedParameter(
                        "[SelfServiceQuoting].[A3POTsType]"
                    )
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

                using var cnn = IsCanada
                    ? new SqlConnection(_databaseOptions.CanadaCornerstoneServerConnectionString)
                    : new SqlConnection(_databaseOptions.CornerstoneServerConnectionString);

                var results = IsCanada
                    ? await cnn.QueryAsync<dynamic>(
                        "[dbo].[GetStateIlecByTN]",
                        param: p,
                        commandType: CommandType.StoredProcedure,
                        commandTimeout: 600
                    )
                    : await cnn.QueryAsync<dynamic>(
                        "[SelfServiceQuoting].[GetStateIlecByTN]",
                        param: p,
                        commandType: CommandType.StoredProcedure,
                        commandTimeout: 600
                    );

                if (results != null)
                {
                    foreach (var item in results)
                    {
                        NPANXX.Carrier = item.Carrier ?? string.Empty;
                        NPANXX.CarrierId = item.carrier_id ?? 0;
                        NPANXX.QuotelocationProductId = item.QuoteLocationProductID ?? 0;
                        NPANXX.StateCode = item.StateCode ?? string.Empty;
                        NPANXX.RateGroup = item.RATE_GROUP ?? string.Empty;
                        NPANXX.UsageGroup = item.USAGE_GROUP ?? string.Empty;
                    }
                }

                return NPANXX;
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (420000b7-efeb-4e4c-98fc-8fd542b0a5b3) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                return NPANXX;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (33bafd66-5b1c-496b-9299-f6fef3c9312d) Exception: {ex.Message}"
                );
                return NPANXX;
            }
        }

        /// <summary>
        /// Asynchronously retrieves the state ILEC (Incumbent Local Exchange Carrier) information for a given telephone number (TN) based on the provided ServiceAvailabilityPOTSResponseEvent object.
        /// </summary>
        /// <param name="newPOTSServiceAvailability">A ServiceAvailabilityPOTSResponseEvent object containing the details of the POTS (Plain Old Telephone Service) service availability.</param>
        /// <param name="IsCanada">Default = false tells state is USA and true is for Canada</param>
        /// <returns>A Task that represents the asynchronous operation, containing an NPANXXResponse object with the state ILEC information for the given TN.</returns>
        /// <remarks>
        /// This method executes the [SelfServiceQuoting].[GetStateIlecByTN] stored procedure in the database, passing the required parameters, and maps the results to an NPANXXResponse object.
        /// In case of any exceptions, the method logs the error and returns an empty NPANXXResponse object.
        /// </remarks>
        public async Task<NPANXXResponse> GetStateIlecByTN(
            ServiceAvailabilityPOTSResponseEvent newPOTSServiceAvailability,
            bool IsCanada = false
        )
        {
            NPANXXResponse NPANXX = new NPANXXResponse();
            if (newPOTSServiceAvailability == null)
            {
                _logger.LogError(
                    $"Error in GetStateIlecByTN, no request type present on ServiceAvailability submitted."
                );
                return NPANXX;
            }
            try
            {
                var p = new DynamicParameters();

                DataTable dtNPANXXTableType = GetNPANXXDataTable(newPOTSServiceAvailability);

                p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
                p.Add(
                    "@POTsType",
                    value: IsCanada
                        ? dtNPANXXTableType.AsTableValuedParameter("[dbo].[A3POTsType]")
                        : dtNPANXXTableType.AsTableValuedParameter(
                            "[SelfServiceQuoting].[A3POTsType]"
                        )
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

                using var cnn = IsCanada
                    ? new SqlConnection(_databaseOptions.CanadaCornerstoneServerConnectionString)
                    : new SqlConnection(_databaseOptions.CornerstoneServerConnectionString);

                var results = IsCanada
                    ? await cnn.QueryAsync<dynamic>(
                        "[dbo].[GetStateIlecByTN]",
                        param: p,
                        commandType: CommandType.StoredProcedure,
                        commandTimeout: 600
                    )
                    : await cnn.QueryAsync<dynamic>(
                        "[SelfServiceQuoting].[GetStateIlecByTN]",
                        param: p,
                        commandType: CommandType.StoredProcedure,
                        commandTimeout: 600
                    );

                if (results != null)
                {
                    foreach (var item in results)
                    {
                        NPANXX.Carrier = item.Carrier;
                        NPANXX.CarrierId = item.carrier_id;
                        NPANXX.QuotelocationProductId = item.QuoteLocationProductID;
                        NPANXX.StateCode = item.StateCode;
                        NPANXX.RateGroup = item.RATE_GROUP;
                        NPANXX.UsageGroup = item.USAGE_GROUP;
                        NPANXX.DensityZone = item.DensityZone;
                        NPANXX.OCN = item.OCN;
                    }
                }

                return NPANXX;
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (c54523ab-c158-47bc-bf6d-cbdb96852eb3) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                return NPANXX;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a6667ee6-1534-43a8-a4e0-749254d9b471) Exception: {ex.Message}"
                );
                return NPANXX;
            }
        }

        /// <summary>
        /// Asynchronously saves the POTS (Plain Old Telephone Service) internal response to the database using a stored procedure.
        /// </summary>
        /// <param name="pots">A PotsResponse object containing the response details to be saved.</param>
        /// <returns>An integer value representing the success status of the operation. 0 indicates success, -1 indicates failure.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Converts the PotsResponse object to a DataTable.
        /// 2. Sets up the required parameters for the stored procedure call.
        /// 3. Executes the stored procedure "[Serviceability].[SavePOTsResponse]" using Dapper.
        /// 4. Checks the return code and error information from the stored procedure.
        /// 5. Logs any errors encountered during the process.
        /// </remarks>
        public async Task<int> SavePOTSInternalResponse(PotsResponse pots)
        {
            int isSuccess = 0;

            DataTable dtPotsTableType = GetPOTSDataTable(pots);

            var p = new DynamicParameters();

            p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
            p.Add(
                "@ResponseDetails",
                value: dtPotsTableType.AsTableValuedParameter("[Serviceability].[POTsResponse]")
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

            try
            {
                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
                await cnn.QueryAsync(
                    "[Serviceability].[SavePOTsResponse]",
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
                            $"Error in SavePOTSResponse calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                        );
                        isSuccess = -1;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (95ac9b3a-6ce0-452b-9a0c-46c932532099) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                isSuccess = -1;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (70fc4508-cebe-44f4-83ef-513f199de5f6) Exception: {ex.Message}"
                );
                isSuccess = -1;
            }

            return isSuccess;
        }

        #region Data Table for the NPANXX

        /// <summary>
        /// Creates a DataTable with the specified structure and populates it with the data from the given ServiceAvailabilityPOTSResponseEvent object.
        /// </summary>
        /// <param name="Ids">A ServiceAvailabilityPOTSResponseEvent object containing the data to be added to the DataTable.</param>
        /// <returns>A DataTable with the specified structure and populated with the data from the given ServiceAvailabilityPOTSResponseEvent object.</returns>
        /// <remarks>
        /// The DataTable created has the following structure:
        /// - Column "QuoteLocationProductID" of type int
        /// - Column "TN" of type string
        /// The data from the ServiceAvailabilityPOTSResponseEvent object is added to the DataTable as a new row.
        /// </remarks>
        public DataTable GetNPANXXDataTable(ServiceAvailabilityPOTSResponseEvent Ids)
        {
            DataTable dtTable = new DataTable("A3POTsType");
            dtTable.Columns.Add("QuoteLocationProductID", typeof(int));
            dtTable.Columns.Add("TN", typeof(string));

            DataRow drow = dtTable.NewRow();

            drow["QuoteLocationProductID"] = Ids.QuoteRequestLocationProductId;
            drow["TN"] = Ids.QuoteRequestLocationPhoneNumber;
            dtTable.Rows.Add(drow);

            return dtTable;
        }
        #endregion

        #region Data Table for the SaveInternalPotsResponse

        /// <summary>
        /// Creates a DataTable with the specified columns and populates it with the data from the given PotsResponse object.
        /// </summary>
        /// <param name="pots">A PotsResponse object containing the data to be added to the DataTable.</param>
        /// <returns>A DataTable with the specified columns and populated with the data from the given PotsResponse object.</returns>
        /// <remarks>
        /// The DataTable created has the following columns:
        /// - QuoteLocationProductID (int)
        /// - ErrorMessage (string)
        /// - State (string)
        /// - Vendor (string)
        /// - USOC (string)
        /// - RateGroup (string)
        /// - UsageGroup (string)
        /// - GraniteProductFamily (string)
        /// - GraniteProductDescription (string)
        /// - GraniteProductGroup (string)
        /// - GraniteProductType (string)
        /// - GraniteVendor (string)
        /// </remarks>
        public DataTable GetPOTSDataTable(PotsResponse pots)
        {
            DataTable dtTable = new DataTable("Serviceability.POTsResponse");
            dtTable.Columns.Add("QuoteLocationProductID", typeof(int));
            dtTable.Columns.Add("ErrorMessage", typeof(string));
            dtTable.Columns.Add("State", typeof(string));
            dtTable.Columns.Add("Vendor", typeof(string));
            dtTable.Columns.Add("USOC", typeof(string));
            dtTable.Columns.Add("RateGroup", typeof(string));
            dtTable.Columns.Add("UsageGroup", typeof(string));
            dtTable.Columns.Add("GraniteProductFamily", typeof(string));
            dtTable.Columns.Add("GraniteProductDescription", typeof(string));
            dtTable.Columns.Add("GraniteProductGroup", typeof(string));
            dtTable.Columns.Add("GraniteProductType", typeof(string));
            dtTable.Columns.Add("GraniteVendor", typeof(string));

            DataRow drow = dtTable.NewRow();

            drow["QuoteLocationProductID"] = pots.QuoteRequestLocationProductID;
            drow["ErrorMessage"] = string.Empty;
            drow["State"] = pots.State;
            drow["Vendor"] = pots.Vendor;
            drow["USOC"] = pots.USOC;
            drow["RateGroup"] = pots.RateGroup;
            drow["UsageGroup"] = pots.UsageGroup;
            drow["GraniteProductFamily"] = pots.GraniteProductFamily;
            drow["GraniteProductDescription"] = pots.GraniteProductDescription;
            drow["GraniteProductGroup"] = pots.GraniteProductGroup;
            drow["GraniteProductType"] = pots.GraniteProductDescription;
            drow["GraniteVendor"] = pots.GraniteVendor;

            dtTable.Rows.Add(drow);

            return dtTable;
        }

        #endregion
    }
}
