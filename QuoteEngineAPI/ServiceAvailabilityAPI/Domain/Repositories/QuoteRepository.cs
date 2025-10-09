#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Domain.Configuration;
using Domain.Model;
using Domain.SARepositories.Extensions;
using DomainQE.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SqlServer.Server;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Models;
using static ServiceAvailabilityAPI.Models.MobilityGatewayResponse;
#endregion

namespace ServiceAvailabilityAPI.Repositories
{
    /// <summary>
    /// Represents a repository for managing quote-related data.
    /// </summary>
    public class QuoteRepository
    {
        #region Fields
        /// <summary>
        /// The logger used to log any issues or information related to the QuoteRepository.
        /// </summary>
        private ILogger _logger;

        /// <summary>
        /// The options for the database connection, including connection strings and other related settings.
        /// </summary>
        private DatabaseOptions _databaseOptions;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="QuoteRepository"/> class.
        /// </summary>
        /// <param name="logger">The logger to be used for logging.</param>
        /// <param name="databaseOptions">The options for the database connection.</param>
        public QuoteRepository(
            ILogger<QuoteRepository> logger,
            IOptions<DatabaseOptions> databaseOptions
        )
        {
            _logger = logger;
            _databaseOptions = databaseOptions.Value;
        }

        /// <summary>
        /// Asynchronously retrieves the Quote Request ID associated with the given Quote Request Location ID.
        /// </summary>
        /// <param name="quoteRequestLocationId">The Quote Request Location ID for which the Quote Request ID is to be retrieved.</param>
        /// <returns>A Task containing the Quote Request ID as an integer. If no Quote Request ID is found or an error occurs, returns 0.</returns>
        /// <remarks>
        /// This method connects to the database using the QuotingConnectionString and executes the stored procedure [Quote].[GetLocationProductsByLocation].
        /// It appends the necessary parameters to the SqlCommand and reads the QuoteRequestID from the SqlDataReader.
        /// If the QuoteRequestID is not found or an error occurs, appropriate error messages are logged using the _logger.
        /// </remarks>
        public async Task<int> GetQuoteRequeatIdFromLocationId(int quoteRequestLocationId)
        {
            int quoteRequestId = 0;

            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                using (
                    SqlCommand sqlCommand = new SqlCommand(
                        "[Quote].[GetLocationProductsByLocation]",
                        sqlConnection
                    )
                    {
                        CommandType = CommandType.StoredProcedure,
                    }
                )
                {
                    SqlParameter errInfoOut = AppendParameters(sqlCommand, quoteRequestLocationId);

                    await sqlConnection.OpenAsync();
                    using (SqlDataReader reader = await sqlCommand.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                            quoteRequestId = reader.GetInt32("QuoteRequestID");
                    }

                    if (
                        quoteRequestId < 1
                        && errInfoOut.Value != DBNull.Value
                        && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                    )
                        throw new Exception(errInfoOut.Value.ToString());
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (4782d211-2a5a-40a7-86ff-99d84c11d21c) [{quoteRequestLocationId}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1c928c6d-ba91-4326-a610-de7caeab5ad6) [{quoteRequestLocationId}], Exception: {ex.Message}"
                );
            }

            return quoteRequestId;
        }

        /// <summary>
        /// Asynchronously retrieves a list of QuoteRequestLocationProduct objects for a given location ID.
        /// </summary>
        /// <param name="quoteRequestLocationId">The ID of the location for which to retrieve the QuoteRequestLocationProduct objects.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an IEnumerable of QuoteRequestLocationProduct objects.</returns>
        /// <remarks>
        /// This method connects to the database using a stored procedure named "[Quote].[GetLocationProductsByLocation]".
        /// It reads the data from the SqlDataReader and maps it to a list of QuoteRequestLocationProduct objects.
        /// If no data is found or an error occurs, an exception is logged and an empty list is returned.
        /// </remarks>
        public async Task<IEnumerable<QuoteRequestLocationProduct>> GetLocationProductsByLocationId(
            int quoteRequestLocationId
        )
        {
            var dtos = new List<QuoteRequestLocationProduct>();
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
                            "[Quote].[GetLocationProductsByLocation]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendParameters(
                            sqlCommand,
                            quoteRequestLocationId
                        );

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(
                                    new QuoteRequestLocationProduct
                                    {
                                        QuoteRequestId = sqlDataReader.GetInt32("QuoteRequestId"),
                                        QuoteRequestLocationId = sqlDataReader.GetInt32(
                                            "QuoteRequestLocationId"
                                        ),
                                        ExternalQuoteId = sqlDataReader.GetStringEx(
                                            "ExternalQuoteId"
                                        ),
                                        ParentMacnum = sqlDataReader.GetStringEx("ParentMacnum"),
                                        QuoteRequestStatusId = sqlDataReader.GetInt32(
                                            "QuoteRequestStatusId"
                                        ),
                                        QuoteRequestStatus = sqlDataReader.GetStringEx(
                                            "QuoteRequestStatus"
                                        ),
                                        QuoteCustomerName = sqlDataReader.GetStringEx(
                                            "QuoteCustomerName"
                                        ),
                                        QuoteContactName = sqlDataReader.GetStringEx(
                                            "QuoteContactName"
                                        ),
                                        QuoteContactNumber = sqlDataReader.GetStringEx(
                                            "QuoteContactNumber"
                                        ),
                                        QuoteContactEmail = sqlDataReader.GetStringEx(
                                            "QuoteContactEmail"
                                        ),
                                        LocationName = sqlDataReader.GetStringEx("LocationName"),
                                        LocationAddress = sqlDataReader.GetStringEx(
                                            "LocationAddress"
                                        ),
                                        City = sqlDataReader.GetStringEx("City"),
                                        State = sqlDataReader.GetStringEx("State"),
                                        ZipCode = sqlDataReader.GetStringEx("ZipCode"),
                                        BuildingApt = sqlDataReader.GetStringEx("BuildingApt"),
                                        FloorSuite = sqlDataReader.GetStringEx("FloorSuite"),
                                        PhoneNumber = sqlDataReader.GetStringEx("PhoneNumber"),
                                        StandardizedAddress1 = sqlDataReader.GetStringEx(
                                            "StandardizedAddress1"
                                        ),
                                        StandardizedAddress2 = sqlDataReader.GetStringEx(
                                            "StandardizedAddress2"
                                        ),
                                        StandardizedCity = sqlDataReader.GetStringEx(
                                            "StandardizedCity"
                                        ),
                                        StandardizedState = sqlDataReader.GetStringEx(
                                            "StandardizedState"
                                        ),
                                        StandardizedZipCode = sqlDataReader.GetStringEx(
                                            "StandardizedZipCode"
                                        ),
                                        QuoteRequestLocationProductId = sqlDataReader.GetInt32(
                                            "QuoteRequestLocationProductId"
                                        ),
                                        QuoteLocationProductStatusId = sqlDataReader.GetInt32(
                                            "QuoteLocationProductStatusId"
                                        ),
                                        QuoteLocationProductStatus = sqlDataReader.GetStringEx(
                                            "QuoteLocationProductStatus"
                                        ),
                                        ProductFamily = sqlDataReader.GetStringEx("ProductFamily"),
                                        ProductType = sqlDataReader.GetStringEx("ProductType"),
                                        AccessType2 = sqlDataReader.GetStringEx("AccessType2"),
                                        DownloadCircuitSpeedinMbps = sqlDataReader.GetDecimal(
                                            "DownloadCircuitSpeedinMbps"
                                        ),
                                        CircuitSpeedUnit = sqlDataReader.GetStringEx(
                                            "CircuitSpeedUnit"
                                        ),
                                        UploadCircuitSpeedinMbps = sqlDataReader.GetDecimal(
                                            "UploadCircuitSpeedinMbps"
                                        ),
                                        DisplaySpeed = sqlDataReader.GetStringEx("DisplaySpeed"),
                                        IpType = sqlDataReader.GetStringEx("IpType"),
                                        IpQuantity = sqlDataReader.IsDBNull("IpQuantity")
                                            ? 0
                                            : sqlDataReader.GetInt32("IpQuantity"),
                                        Term = sqlDataReader.GetStringEx("Term"),
                                    }
                                );
                            }
                        }

                        if (
                            dtos == null
                            || dtos.Count < 1
                                && errInfoOut.Value != DBNull.Value
                                && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1550ad5c-d9e7-435a-91f4-c854089211ea) [{quoteRequestLocationId}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (7d67ee21-a443-410d-b7b8-5b802b65b026) [{quoteRequestLocationId}], Exception: {ex.Message}"
                );
            }

            return dtos;
        }

        /// <summary>
        /// Asynchronously retrieves a QuoteServicableDB object containing quote service information based on the provided quote location product ID.
        /// </summary>
        /// <param name="quoteLocationProductId">An integer representing the quote location product ID.</param>
        /// <returns>
        /// A Task containing a QuoteServicableDB object with the quote service information for the specified quote location product ID.
        /// If no matching data is found, the Task will contain a null value.
        /// </returns>
        /// <remarks>
        /// This function connects to the database using the QuotingConnectionString and executes the "Quoting.Quote.GetQuoteByLocationProductId" stored procedure.
        /// The stored procedure takes several input parameters and two output parameters for error information and return code.
        /// The function then processes the results and constructs a QuoteServicableDB object with the relevant information.
        /// </remarks>
        public async Task<QuoteServicableDB> GetQuoteServiceByProductLocation(
            Int32 quoteLocationProductId
        )
        {
            var p = new DynamicParameters();

            p.Add(
                "@QuoteRequestLocationProductID",
                value: quoteLocationProductId,
                dbType: DbType.Int32,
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
            var results = await cnn.QueryAsync<dynamic>(
                "Quoting.Quote.GetQuoteByLocationProductId",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (results != null)
            {
                foreach (var item in results)
                {
                    var i = item.QuoteRequestID;

                    QuoteServicableDB _quoteProduct = new QuoteServicableDB()
                    {
                        QuoteRequestID = item.QuoteRequestID,
                        QuoteRequestStatus = item.QuoteRequestStatus,
                        QuoteBusinessUnit = item.QuoteBusinessUnit,
                        customerInfo = new customerInfo_DB()
                        {
                            company = item.QuoteCustomerName,
                            contact = item.QuoteContactName,
                            email = item.QuoteContactEmail,
                            phone = item.QuoteContactNumber,
                        },

                        location = new Location_DB()
                        {
                            QuoteRequestLocationID = Convert.ToInt32(item.QuoteRequestLocationID),
                            location_name = item.LocationName,
                            npanxx = item.PhoneNumber?.ToString(),
                            street = string.Concat(
                                item.LocationAddress,
                                item.BuildingApt,
                                item.FloorSuite
                            ),
                            city = item.City,
                            state = item.State,
                            zip = item.ZipCode,
                        },
                        product = new Product_DB()
                        {
                            QuoteRequestLocationProductId = item.QuoteRequestLocationProductId,
                            QuoteLocationProductStatus = item.QuoteLocationProductStatus,
                            ProductFamily = item.ProductFamily,
                            ProductType = item.ProductType,
                            AccessType = item.AccessType,
                            DownloadCircuitSpeedinMbps =
                                item.DownloadCircuitSpeedinMbps?.ToString(),
                            UploadCircuitSpeedinMbps = item.UploadCircuitSpeedinMbps?.ToString(),
                            DisplaySpeed = item.DisplaySpeed,
                            Term = item.Term,
                            IpQuantity = item.IpQuantity != null ? item?.ToString() : "",
                            IpType = item.IpType != null ? item.IpType?.ToString() : "",

                            ProductDesc = item.ProductDesc,
                            ProductBillingType = item.ProductBillingType,
                            ProductVendor = item.ProductVendor,
                            ProductCodeDesc = item.ProductCodeDesc,

                            ProductDetail = item.ProductDetail1,
                            RouterRequested = item.RouterRequested.ToString(),
                            RouterPartNumber = item.RouterPartNumber,
                            RouterModel = item.RouterModel,
                            GridLevelTier = item.GridLevelTier,
                            ProductClass = item.ProductClass,
                        },
                    };

                    return _quoteProduct;
                }
            }

            return null;
        }

        /// <summary>
        /// Asynchronously retrieves a standardized address for a given quote location product ID.
        /// This method calls a stored procedure in the database to fetch the standardized address details.
        /// </summary>
        /// <param name="quoteLocationProductId">The ID of the quote location product for which the standardized address is to be retrieved.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the <see cref="StandardizedAddress"/> object if found; otherwise, null.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure named "Quoting.Addresses.GetStandardizedAddress" in the database.
        /// The stored procedure is expected to return a standardized address based on the provided quote location product ID.
        /// </remarks>
        public async Task<StandardizedAddress> GetStandardizedAddress(int quoteLocationProductId)
        {
            var p = new DynamicParameters();

            p.Add(
                "@QuoteLocationProductID",
                value: quoteLocationProductId,
                dbType: DbType.Int32,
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
            var results = await cnn.QueryAsync<StandardizedAddress>(
                "Quoting.Addresses.GetStandardizedAddress",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );
            var result = results.FirstOrDefault();

            if (p.Get<dynamic>("@ReturnCode") != null)
            {
                int errorCode = p.Get<int>("@ReturnCode");
                string errorInfo = p.Get<string>("@ErrInfo");
                if (errorCode != 0)
                {
                    _logger.LogError(
                        $"Error in Getting Standardized Address for Quote Location Product ID: {quoteLocationProductId} | calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
                return null;
            }
            else
            {
                return result;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a standardized address for a given quote location ID.
        /// This method calls a stored procedure in the database to fetch the standardized address details.
        /// </summary>
        /// <param name="quoteLocationId">The ID of the quote location product for which the standardized address is to be retrieved.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains the <see cref="StandardizedAddress"/> object if found; otherwise, null.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure named "Quoting.Addresses.GetStandardizedAddressByLocation" in the database.
        /// The stored procedure is expected to return a standardized address based on the provided quote location ID.
        /// </remarks>
        public async Task<StandardizedAddress> GetStandardizedAddressByLocationID(int quoteLocationId)
        {
            var p = new DynamicParameters();

            p.Add(
                "@QuoteLocationID",
                value: quoteLocationId,
                dbType: DbType.Int32,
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
            var results = await cnn.QueryAsync<StandardizedAddress>(
                "Quoting.Addresses.GetStandardizedAddressByLocation",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );
            var result = results.FirstOrDefault();

            if (p.Get<dynamic>("@ReturnCode") != null)
            {
                int errorCode = p.Get<int>("@ReturnCode");
                string errorInfo = p.Get<string>("@ErrInfo");
                if (errorCode != 0)
                {
                    _logger.LogError(
                        $"Error in Getting Standardized Address for Quote Location Product ID: {quoteLocationId} | calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
                return null;
            }
            else
            {
                return result;
            }
        }

        /// <summary>
        /// Gets the Building Name from Partner Response Location Product Detail for the given address
        /// </summary>
        /// <param name="address">Street address</param>
        /// <param name="city">City</param>
        /// <param name="state">State</param>
        /// <param name="zip">Zip or Postal Code</param>
        /// <returns>String of building name or null if not found</returns>
        public async Task<string> GetBuildingName(
            string address,
            string city,
            string state,
            string zip
        )
        {
            var p = new DynamicParameters();

            p.Add(
                "@Address",
                value: address,
                DbType.String,
                size: 150,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@City",
                value: city,
                DbType.String,
                size: 50,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@State",
                value: state,
                DbType.String,
                size: 50,
                direction: ParameterDirection.Input
            );

            p.Add("@Zip", value: zip, DbType.String, size: 15, direction: ParameterDirection.Input);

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
            var results = await cnn.QueryAsync<string>(
                "Quoting.Serviceability.GetBuildingName",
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
                        $"Error in Getting Building Name for Address: {address}, {city}, {state} {zip} | calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
                return null;
            }
            else
            {
                var defaultResult = results.FirstOrDefault();
                var resultNonNumeric = results.Where(x => !x.Any(z => char.IsDigit(z))).FirstOrDefault();

                if (resultNonNumeric != null)
                {
                    return resultNonNumeric;
                }
                else
                {
                    return defaultResult;
                }                
            }
        }

        /// <summary>
        /// Asynchronously updates the status of a quote detail in the database using a stored procedure.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The unique identifier of the quote detail to be updated.</param>
        /// <param name="status">The new status to be set for the quote detail.</param>
        /// <param name="ebondedCarrierFailed">Flag to check if Call to EBonded Carrier Failed.</param>
        /// <param name="ebondedCarrierFailedVendorName">Ebonded Vendor Name for which Ebonded Carrier call failed.</param>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Validates the input parameters.
        /// 2. Creates a set of DynamicParameters to be passed to the stored procedure.
        /// 3. Opens a new SqlConnection using the QuotingConnectionString.
        /// 4. Executes the stored procedure "Quoting.Quote.UpdateQuoteLocationProductStatus" asynchronously.
        /// 5. Checks the return code and error information from the stored procedure execution.
        /// 6. Logs any errors encountered during the process.
        /// </remarks>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public async Task UpdateQuoteDetailStatus(
            int quoteRequestLocationProductId,
            string status,
            bool ebondedCarrierFailed = false,
            string ebondedCarrierFailedVendorName = null
        )
        {
            if (quoteRequestLocationProductId <= 0 || string.IsNullOrEmpty(status))
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (2b449831-3ac1-473d-8b9d-e9403ff8252a) Error: Invalid QuoteRequestLocationProductID or Status."
                );
                return;
            }

            var p = new DynamicParameters();
            p.Add("@QuoteRequestLocationProductID", value: quoteRequestLocationProductId);
            p.Add("@QuoteRequestStatus", value: status);
            p.Add("@EbondedCarrierFailed", value: ebondedCarrierFailed);
            p.Add("@EbondedCarrierFailedVendorName", value: ebondedCarrierFailedVendorName);
            p.Add("@AppCorrelationID", value: "");
            p.Add("@MachineName", value: "");
            p.Add(
                "@ErrInfo",
                dbType: DbType.String,
                size: 4000,
                direction: ParameterDirection.Output
            );
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
            await cnn.ExecuteAsync(
                "Quoting.Quote.UpdateQuoteLocationProductStatus",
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
                        $"Error in Update Quote Detail for staus: {status} calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
            }

            return;
        }

        /// <summary>
        /// Updates the status of a list of quote request location products in the database.
        /// </summary>
        /// <param name="quoteRequestLocationProductIDs">A list of IDs representing the quote request location products to be updated.</param>
        /// <param name="status">The new status to be applied to the quote request location products.</param>
        /// <remarks>
        /// This method updates the status of the specified quote request location products by calling a stored procedure in the database.
        /// It logs an error if the input parameters are invalid or if the stored procedure returns an error code.
        /// </remarks>
        public async Task UpdateQuoteDetailStatusList(
            List<int> quoteRequestLocationProductIDs,
            string status
        )
        {
            if (
                quoteRequestLocationProductIDs == null
                || quoteRequestLocationProductIDs.Count == 0
                || string.IsNullOrEmpty(status)
            )
            {
                _logger.LogError(
                    "Error in UpdateQuoteDetailStatusList, invalid quote id list or status."
                );
                return;
            }

            var p = new DynamicParameters();

            // Create a DataTable to pass as a table-valued parameter
            var dt = new DataTable();
            dt.Columns.Add("QuoteRequestLocationProductID", typeof(int));
            foreach (var id in quoteRequestLocationProductIDs)
            {
                dt.Rows.Add(id);
            }

            p.Add(
                "@QuoteRequestLocationProductIDList",
                dt.AsTableValuedParameter("dbo.QuoteRequestUpdateLocationProductIDs")
            );
            p.Add(
                "@QuoteRequestStatus",
                value: status,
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
            await cnn.ExecuteAsync(
                "Quote.UpdateQuoteLocationProductStatusList",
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
                        $"Error in Update Quote Detail Status List calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
            }

            return;
        }

        #region PIM Request-Response

        /// <summary>
        /// Generates a DataTable containing a single column "ID" with integer values, using the provided list of integer IDs.
        /// </summary>
        /// <param name="Ids">A reference to a list of integer IDs that will be used to populate the DataTable.</param>
        /// <returns>A DataTable with a single column "ID" containing the integer values from the provided list of IDs.</returns>
        public DataTable GetIDsDataTable(ref List<int> Ids)
        {
            DataTable dtTable = new DataTable("dbo.IDs");
            dtTable.Columns.Add("ID", typeof(int));

            foreach (var item in Ids)
            {
                DataRow drow = dtTable.NewRow();

                drow["ID"] = item;
                dtTable.Rows.Add(drow);
            }

            return dtTable;
        }

        /// <summary>
        /// Saves an internal service request to the database using a stored procedure.
        /// </summary>
        /// <param name="_Ids">A list of integer IDs to be saved.</param>
        /// <param name="sourceType">An integer representing the source type of the service request.</param>
        /// <returns>
        /// A Task&lt;int&gt; representing the asynchronous operation, where the result is the RequestID of the saved request.
        /// If an error occurs or the RequestID is not found, the result will be -1.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute the "InternalService.SaveRequest" stored procedure with the provided parameters.
        /// It also logs any errors that occur during the execution of the stored procedure.
        /// </remarks>
        public async Task<int> SaveInternalServiceRequestDB(List<int> _Ids, int sourceType)
        {
            var p = new DynamicParameters();

            try
            {
                DataTable dtTableType = GetIDsDataTable(ref _Ids);

                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);

                p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
                p.Add(
                    "@PartnerResponseLocationProductID",
                    value: dtTableType.AsTableValuedParameter("[dbo].[IDs]")
                );
                p.Add(
                    "@ServiceSourceID",
                    sourceType,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@RequestID",
                    dbType: DbType.Int32,
                    direction: ParameterDirection.InputOutput
                );

                p.Add(
                    "@MachineName",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@AppCorrelationID",
                    value: "SaveQuoteRequest",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ApplicationName",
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

                await cnn.ExecuteAsync(
                    "InternalService.SaveRequest",
                    param: p,
                    commandType: CommandType.StoredProcedure
                );

                //if (!string.IsNullOrEmpty(p.Get<dynamic>("@ErrInfo").ToString()))
                //	throw new Exception(p.Get<dynamic>("@ErrInfo").ToString());

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    var errInfo = p.Get<dynamic>("@ErrInfo");
                    var errCode = p.Get<dynamic>("@ReturnCode");

                    if (errInfo != null)
                    {
                        _logger.LogError(
                            $"Error in InternalService.SaveRequest, Return Code {errCode} Return Info: {errInfo}"
                        );
                        return -1;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (e922aa24-2224-4b14-afda-874e9d56bf98) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (20564725-477b-4bf9-9abf-6ea1595dac12) Exception: {ex.Message}"
                );
            }

            return ((p.Get<dynamic>("@RequestID") == null) ? -1 : p.Get<int>("@RequestID"));
        }

        /// <summary>
        /// Asynchronously saves the internal service response to the database using a stored procedure.
        /// </summary>
        /// <param name="requestID">The unique identifier of the request.</param>
        /// <param name="pimProducts">A list of SqlDataRecord objects representing PIM product details.</param>
        /// <param name="errorMsg">An optional error message. If provided, the response status will be set to "Error". Default value is an empty string.</param>
        /// <returns>
        /// A Task&lt;int&gt; representing the asynchronous operation. The result is the ResponseID if the operation is successful, -1 if there is an error in the stored procedure, or 0 if there is a null reference exception or any other exception.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute the "InternalService.SavePIMResponse" stored procedure with the provided parameters. It also logs any errors that occur during the execution.
        /// </remarks>
        public async Task<int> SaveInternalServiceResponseDB(
            int requestID,
            List<SqlDataRecord> pimProducts,
            string errorMsg = ""
        )
        {
            var p = new DynamicParameters();
            try
            {
                p.Add(
                    "@RequestID",
                    value: requestID,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );

                if (string.IsNullOrEmpty(errorMsg))
                {
                    p.Add(
                        "@ResponseStatus",
                        value: "Completed",
                        dbType: DbType.String,
                        direction: ParameterDirection.Input
                    );
                    p.Add(
                        "@PIMDetails",
                        pimProducts.AsTableValuedParameter("[InternalService].[PIMDetails]")
                    );
                }
                else
                {
                    p.Add(
                        "@ResponseStatus",
                        value: "Error",
                        dbType: DbType.String,
                        direction: ParameterDirection.Input
                    );
                    p.Add(
                        "@ResponseError",
                        value: errorMsg,
                        dbType: DbType.String,
                        direction: ParameterDirection.Input
                    );
                }
                p.Add(
                    "@ResponseID",
                    value: null,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Output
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
                    "InternalService.SavePIMResponse",
                    param: p,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 600
                );

                if (p.Get<dynamic>("@ResponseID") == null)
                {
                    var errInfo = p.Get<dynamic>("@ErrInfo");
                    var errCode = p.Get<dynamic>("@ReturnCode");

                    if (errInfo != null)
                    {
                        _logger.LogError(
                            $"Error in InternalService.SaveRequest, Return Code {errCode} Return Info: {errInfo}"
                        );
                        return -1;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (341c26d2-cd4d-4e31-a8cd-bc198b76dc53) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a45cc6aa-4336-4e64-bda2-c4edab322fe8) Exception: {ex.Message}"
                );
            }

            return (p.Get<dynamic>("@ResponseID") == null) ? 0 : p.Get<int>("@ResponseID");
        }

        /// <summary>
        /// Asynchronously saves a query request to the database using a stored procedure.
        /// </summary>
        /// <param name="requestTypeId">The ID of the request type.</param>
        /// <param name="quoteRequestLocationId">The ID of the quote request location.</param>
        /// <returns>
        /// An integer representing the ID of the saved query request. If the save is unsuccessful, returns -1.
        /// </returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the save operation.</exception>
        /// <exception cref="Exception">Thrown when an error occurs during the save operation, with the error message provided by the stored procedure.</exception>
        public async Task<int> SaveQueryRequest(int requestTypeId, int quoteRequestLocationId)
        {
            int requestId = -1;

            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[SavePartnerRequest]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendRequestParameters(
                            sqlCommand,
                            requestTypeId,
                            quoteRequestLocationId
                        );

                        await sqlConnection.OpenAsync();
                        await sqlCommand.ExecuteNonQueryAsync();
                        requestId = Convert.ToInt32(
                            sqlCommand.Parameters["PartnerRequestID"].Value.ToString()
                        );
                        //using (SqlDataReader reader = await sqlCommand.ExecuteReaderAsync())
                        //{
                        //	if (await reader.ReadAsync()) requestId = reader.GetInt32("PartnerRequestID");
                        //}

                        if (
                            requestId < 1
                            && errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1580c82d-641b-43fd-8e5e-8ce10c1c68d7) [{quoteRequestLocationId}], RequestTypeID: {requestTypeId}, Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (6009f444-fc82-4470-a7ff-52811fad497e) [{quoteRequestLocationId}], RequestTypeID: {requestTypeId}, Exception: {ex.Message}"
                );
            }

            return requestId;
        }

        /// <summary>
        /// Appends request parameters to the given SqlCommand object.
        /// </summary>
        /// <param name="sqlCommand">The SqlCommand object to which the parameters will be added.</param>
        /// <param name="requestTypeId">The integer value representing the request type ID.</param>
        /// <param name="quoteRequestLocationId">The integer value representing the quote request location ID.</param>
        /// <returns>Returns a SqlParameter object containing the error information output parameter.</returns>
        /// <remarks>
        /// This method adds various parameters to the SqlCommand object, including:
        /// - SessionID
        /// - RequestTypeID
        /// - QuoteRequestLocationProductIDs
        /// - RFQNumber
        /// - ConfigString
        /// - PartnerRequestID (output parameter)
        /// - MachineName
        /// - AppCorrelationID
        /// - ApplicationName
        /// - ErrInfo (output parameter)
        /// - ReturnCode (output parameter)
        /// </remarks>
        protected SqlParameter AppendRequestParameters(
            SqlCommand sqlCommand,
            int requestTypeId,
            int quoteRequestLocationId
        )
        {
            DataTable dataTable = new DataTable();
            DataTable dts = new DataTable();
            var row = dataTable.NewRow();
            dataTable.Rows.Add(row);

            dataTable.Columns.Add("ID", typeof(int));
            row["ID"] = quoteRequestLocationId;

            sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
            sqlCommand.Parameters.Add(
                new SqlParameter("RequestTypeID", value: requestTypeId)
                {
                    SqlDbType = SqlDbType.Int,
                }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("QuoteRequestLocationProductIDs", dataTable)
            );

            sqlCommand.Parameters.Add(
                new SqlParameter("RFQNumber", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("ConfigString", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );

            sqlCommand.Parameters.Add(
                new SqlParameter("PartnerRequestID", DBNull.Value)
                {
                    SqlDbType = SqlDbType.Int,
                    Direction = ParameterDirection.Output,
                }
            );

            sqlCommand.Parameters.Add(
                new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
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
            sqlCommand.Parameters.Add(
                new SqlParameter
                {
                    ParameterName = "ReturnCode",
                    SqlDbType = SqlDbType.Int,
                    Direction = ParameterDirection.Output,
                }
            );

            return errInfoOut;
        }

        /// <summary>
        /// Asynchronously retrieves a list of broadband vendors by location using the provided quote request location ID.
        /// </summary>
        /// <param name="quoteRequestLocationId">The ID of the quote request location to filter the broadband vendors by.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains an enumerable collection of VendorMappingDto objects.
        /// </returns>
        /// <remarks>
        /// This method connects to the database using a stored procedure, reads the data, and maps it to a list of VendorMappingDto objects.
        /// If no vendors are found or an error occurs, an exception is logged and an empty list is returned.
        /// </remarks>
        public async Task<IEnumerable<VendorMappingDto>> GetBroadbandVendorsByLocation(
            int quoteRequestLocationId,
            string product = "Broadband"
        )
        {
            var dtos = new List<VendorMappingDto>();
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
                            Shared.StringHelper.CompareString(product, "Broadband", Shared.StringHelper.ComparisonType.Equals) ?  "[Serviceability].[GetBroadbandResponseVendors]" : "[Serviceability].[GetEpikResponseVendors]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendParameters(
                            sqlCommand,
                            quoteRequestLocationId
                        );

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(
                                    new VendorMappingDto
                                    {
                                        QuoteRequestLocationProductId = sqlDataReader.GetInt32(
                                            "QuoteRequestLocationProductId"
                                        ),
                                        GraniteVendor = sqlDataReader.GetStringEx("GraniteVendor"),
                                        ProductType = sqlDataReader.GetStringEx("ProductType"),
                                        GraniteProductGroup = sqlDataReader.GetStringEx(
                                            "GraniteProductGroup"
                                        ),
                                    }
                                );
                            }
                        }

                        if (
                            dtos == null
                            || dtos.Count < 1
                                && errInfoOut.Value != DBNull.Value
                                && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                        {
                            throw new Exception(errInfoOut.Value.ToString());
                        }
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (40692c1e-ce43-47ba-aead-8febb37b6477) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (d2e0ba73-1a23-4188-824e-d5f14ad42fd5) Exception: {ex.Message}"
                );
            }

            return dtos;
        }

        #endregion

        #region Helpers
        /// <summary>
        /// Appends parameters to the provided SQL command. This method is used to standardize the addition of parameters to SQL commands within the Quoting Engine.
        /// </summary>
        /// <param name="sqlCommand">The SQL command to which the parameters will be added.</param>
        /// <param name="quoteRequestLocationId">The ID of the quote request location. This is optional and defaults to int.MinValue if not provided.</param>
        /// <returns>Returns a SqlParameter object that represents the output error information. This can be used to check for errors after executing the SQL command.</returns>
        /// <remarks>
        /// This method adds the following parameters to the SQL command: SessionID, QuoteRequestLocationID (if provided), MachineName, AppCorrelationID, ApplicationName, ErrInfo (output), and ReturnCode (output).
        /// The ErrInfo output parameter is returned by the method for error checking.
        /// </remarks>
        protected SqlParameter AppendParameters(
            SqlCommand sqlCommand,
            int quoteRequestLocationId = int.MinValue
        )
        {
            sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
            if (quoteRequestLocationId > 0)
                sqlCommand.Parameters.Add(
                    new SqlParameter("QuoteRequestLocationID", quoteRequestLocationId)
                );
            sqlCommand.Parameters.Add(
                new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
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
            sqlCommand.Parameters.Add(
                new SqlParameter
                {
                    ParameterName = "ReturnCode",
                    SqlDbType = SqlDbType.Int,
                    Direction = ParameterDirection.Output,
                }
            );

            return errInfoOut;
        }

        #endregion
    }
}
