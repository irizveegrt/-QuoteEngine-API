#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Domain.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuoteEngineMonitor.Model;
using static DomainQE.Models.Shared;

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
        public BroadbandRepository(ILogger<BroadbandRepository> logger, IOptions<DatabaseOptions> databaseOptions)
        {
            _logger = logger;
            _databaseOptions = databaseOptions.Value;            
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

                param.Add("FetchAllRecords", value: 1, dbType: DbType.Boolean , direction: ParameterDirection.Input);
                param.Add("SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
                param.Add("MachineName", value: DBNull.Value, dbType: DbType.String, direction: ParameterDirection.Input);
                param.Add("ApplicationName", value: _databaseOptions.ApplicationName, dbType: DbType.String, direction: ParameterDirection.Input);
                param.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
                param.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);
                
                IEnumerable<ConnectBaseMappingUI> result;

                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
                {
                    result = await sqlConnection.QueryAsync<ConnectBaseMappingUI>(sql, param, commandType: CommandType.StoredProcedure);
                }

                dtos = result.ToList();

                string errInfo = param.Get<string>("ErrInfo");
                string returnCode = param.Get<string>("ReturnCode");

                if (dtos == null || dtos.Count < 1 || !string.IsNullOrEmpty(errInfo))
                    throw new Exception(errInfo.ToString());

            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"Error in fetching Connect Base Mapping Details." +
                    $"{LoggingUtils.GetCallerName()} (b2ae495b-063d-4217-8e1f-75ca86597019) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in fetching Connect Base Mapping Details." +
                    $"{LoggingUtils.GetCallerName()} (99772413-a880-421a-a570-da1a289d6510) Exception Info: {ex.Message}");
               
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

                param.Add("FetchAllRecords", value: 1, dbType: DbType.Boolean, direction: ParameterDirection.Input);
                param.Add("SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
                param.Add("MachineName", value: DBNull.Value, dbType: DbType.String, direction: ParameterDirection.Input);
                param.Add("ApplicationName", value: _databaseOptions.ApplicationName, dbType: DbType.String, direction: ParameterDirection.Input);
                param.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
                param.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                IEnumerable<ConnectBaseProducts> result;

                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
                {
                    result = await sqlConnection.QueryAsync<ConnectBaseProducts>(sql, param, commandType: CommandType.StoredProcedure);
                }

                dtos = result.ToList();

                string errInfo = param.Get<string>("ErrInfo");
                string returnCode = param.Get<string>("ReturnCode");

                if (dtos == null || dtos.Count < 1 || !string.IsNullOrEmpty(errInfo))
                    throw new Exception(errInfo.ToString());

            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"Error in fetching Connect Base Product Details." +
                    $"{LoggingUtils.GetCallerName()} (7f7f8ca1-af3a-4a48-b9d8-5ef62e348e98) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in fetching Connect Base Product Details." +
                    $"{LoggingUtils.GetCallerName()} (29b092dc-499d-4059-95be-8226310dad6b) Exception Info: {ex.Message}");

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

                param.Add("FetchAllRecords", value: 1, dbType: DbType.Boolean, direction: ParameterDirection.Input);
                param.Add("SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
                param.Add("MachineName", value: DBNull.Value, dbType: DbType.String, direction: ParameterDirection.Input);
                param.Add("ApplicationName", value: _databaseOptions.ApplicationName, dbType: DbType.String, direction: ParameterDirection.Input);
                param.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
                param.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                IEnumerable<ConnectBaseVendors> result;

                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
                {
                    result = await sqlConnection.QueryAsync<ConnectBaseVendors>(sql, param, commandType: CommandType.StoredProcedure);
                }

                dtos = result.ToList();

                string errInfo = param.Get<string>("ErrInfo");
                string returnCode = param.Get<string>("ReturnCode");

                if (dtos == null || dtos.Count < 1 || !string.IsNullOrEmpty(errInfo))
                    throw new Exception(errInfo.ToString());

            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"Error in fetching Connect Base Vendor Details." +
                    $"{LoggingUtils.GetCallerName()} (3eff21ac-dbc2-434d-9f2b-5a078e982821) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in fetching Connect Base Vendor Details." +
                    $"{LoggingUtils.GetCallerName()} (d39b9009-4d6e-4609-ac16-2899b8e9bc06) Exception Info: {ex.Message}");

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
        public async Task<SaveDetails> UpdateProviderMappings(ConnectBaseMappingEdit savedDetails, EmployeeDto QuotingEngineUser)
        {
            var response = new SaveDetails();

            try
            {
                var p = new DynamicParameters();
                p.Add("@ConnectBaseProductMappingID", value: savedDetails.ProviderMappingID, dbType: DbType.Int64, direction: ParameterDirection.Input);               
                p.Add("@ProviderName", value: savedDetails.ProviderName, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@ProductName", value: savedDetails.ProductName, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@GraniteProvider", value: savedDetails.GraniteProvider, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@GraniteProductGroup", value: savedDetails.GraniteProductGroup, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@GraniteAccessType", value: savedDetails.GraniteAccessType, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@InactiveDate", value: savedDetails.InactiveDate, dbType: DbType.DateTime, direction: ParameterDirection.Input);
                p.Add("@UpdatedBy", value: QuotingEngineUser.Id, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@Notes", value: savedDetails.Notes, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@EditMapping", value: savedDetails.EditMapping, dbType: (DbType?)SqlDbType.Bit, direction: ParameterDirection.Input);
                p.Add("@ApplicationName", value: _databaseOptions.ApplicationName);
                p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
                p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
                p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                // To be updated before checkin
                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
                await cnn.ExecuteAsync("[Serviceability].[UpdateConnectBaseMapping]", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    int errorCode = p.Get<int>("@ReturnCode");
                    string errorInfo = p.Get<string>("@ErrInfo");
                    if (errorCode != 0)
                    {
                        _logger.LogError($"Error in Updating Connect Base Mapping Details - for ProviderMappingID: {savedDetails.ProviderMappingID}." +
                            $"Error Info:  " + $"  {errorInfo} Return Code: {errorCode}");

                        response.IsSuccessful = false;
                        response.ErrorMessage = errorCode >= 100 ? errorInfo : "Save failed. Please try again.";                        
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
                _logger.LogError($"Error in Updating Connect Base Mapping Details - for ProviderMappingID: {savedDetails.ProviderMappingID}." +
                                 $"{LoggingUtils.GetCallerName()} (8b6a2fa2-1616-4648-bbed-3e894cef2a65) SQL Exception Info: {ex.Message}");
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";                
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"Error in Updating Connect Base Mapping Details - for ProviderMappingID: {savedDetails.ProviderMappingID}." +
                    $"{LoggingUtils.GetCallerName()} (b2b47207-b012-4fbf-b62e-baf680d4b3b7) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";               
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in Updating Connect Base Mapping Details - for ProviderMappingID: {savedDetails.ProviderMappingID}." +
                    $"{LoggingUtils.GetCallerName()} (2c323ac8-2ccb-41e3-91d7-5acc807a5e2f) Exception Info: {ex.Message}");
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";                
            }
            
            return response;
        }

        public async Task<SaveDetails> UpdateVendorDatabase(ConnectBaseVendorUpdate savedDetails, EmployeeDto QuotingEngineUser)
        {
            var response = new SaveDetails();

            try
            {
                var p = new DynamicParameters();
                p.Add("@ProviderMappingID", value: savedDetails.ProviderMappingID, dbType: DbType.Int64, direction: ParameterDirection.Input);
                p.Add("@ProviderName", value: savedDetails.ProviderName, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@GraniteProvider", value: savedDetails.GraniteProvider, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@InactiveDate", value: savedDetails.InactiveDate, dbType: DbType.DateTime, direction: ParameterDirection.Input);
                p.Add("@UpdatedBy", value: QuotingEngineUser.Id, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@Notes", value: savedDetails.Notes, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@EditVendor", value: savedDetails.EditVendor, dbType: (DbType?)SqlDbType.Bit, direction: ParameterDirection.Input);
                p.Add("@ApplicationName", value: _databaseOptions.ApplicationName);
                p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
                p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
                p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                // To be updated before checkin
                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
                await cnn.ExecuteAsync("[Serviceability].[UpdateConnectBaseVendor]", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    int errorCode = p.Get<int>("@ReturnCode");
                    string errorInfo = p.Get<string>("@ErrInfo");
                    if (errorCode != 0)
                    {
                        _logger.LogError($"Error in Updating Connect Base Vendor Details - for ProviderMappingID: {savedDetails.ProviderMappingID}." +
                            $"Error Info:  " + $"  {errorInfo} Return Code: {errorCode}");

                        response.IsSuccessful = false;
                        response.ErrorMessage = errorCode >= 100 ? errorInfo : "Save failed. Please try again.";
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
                _logger.LogError($"Error in Updating Connect Base Vendor Details - for ProviderMappingID: {savedDetails.ProviderMappingID}." +
                                 $"{LoggingUtils.GetCallerName()} (051fa3f1-8c9b-49c9-93ff-7b244df78c62) SQL Exception Info: {ex.Message}");
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"Error in Updating Connect Base Vendor Details - for ProviderMappingID: {savedDetails.ProviderMappingID}." +
                    $"{LoggingUtils.GetCallerName()} (6aac39e4-dc62-437a-b689-d35271919a0c) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in Updating Connect Base Vendor Details - for ProviderMappingID: {savedDetails.ProviderMappingID}." +
                    $"{LoggingUtils.GetCallerName()} (8f69b086-4df4-4d5d-a99d-70d0eca2b90e) Exception Info: {ex.Message}");
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
           
            return response;
        }

        public async Task<SaveDetails> UpdateProductDatabase(ConnectBaseProductUpdate savedDetails, EmployeeDto QuotingEngineUser)
        {
            var response = new SaveDetails();

            try
            {
                var p = new DynamicParameters();
                p.Add("@ProductCombinationID", value: savedDetails.ProductCombinationID, dbType: DbType.Int64, direction: ParameterDirection.Input);
                p.Add("@ConnectBaseProductName", value: savedDetails.ConnectBaseProductName, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@GraniteProductGroup", value: savedDetails.GraniteProductGroup, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@GraniteAccessType", value: savedDetails.GraniteAccessType, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@InactiveDate", value: savedDetails.InactiveDate, dbType: DbType.DateTime, direction: ParameterDirection.Input);
                p.Add("@UpdatedBy", value: QuotingEngineUser.Id, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@Notes", value: savedDetails.Notes, dbType: DbType.String, direction: ParameterDirection.Input);
                p.Add("@EditProduct", value: savedDetails.EditProduct, dbType: (DbType?)SqlDbType.Bit, direction: ParameterDirection.Input);
                p.Add("@ApplicationName", value: _databaseOptions.ApplicationName);
                p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
                p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
                p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
                await cnn.ExecuteAsync("[Serviceability].[UpdateConnectBaseProduct]", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    int errorCode = p.Get<int>("@ReturnCode");
                    string errorInfo = p.Get<string>("@ErrInfo");
                    if (errorCode != 0)
                    {
                        _logger.LogError($"Error in Updating Connect Base Product Details - for ProductCombinatID: {savedDetails.ProductCombinationID}." +
                            $"Error Info:  " + $"  {errorInfo} Return Code: {errorCode}");

                        response.IsSuccessful = false;
                        response.ErrorMessage = errorCode >= 100 ? errorInfo : "Save failed. Please try again.";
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
                _logger.LogError($"Error in Updating Connect Base Product Details - for ProductCombinatID: {savedDetails.ProductCombinationID}." +
                                 $"{LoggingUtils.GetCallerName()} (051fa3f1-8c9b-49c9-93ff-7b244df78c62) SQL Exception Info: {ex.Message}");
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"Error in Updating Connect Base Product Details - for ProductCombinatID: {savedDetails.ProductCombinationID}." +
                    $"{LoggingUtils.GetCallerName()} (6aac39e4-dc62-437a-b689-d35271919a0c) Exception Info: Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                response.IsSuccessful = false;
                response.ErrorMessage = "Save failed. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in Updating Connect Base Product Details - for ProductCombinatID: {savedDetails.ProductCombinationID}." +
                    $"{LoggingUtils.GetCallerName()} (8f69b086-4df4-4d5d-a99d-70d0eca2b90e) Exception Info: {ex.Message}");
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

        #region Fields
        private ILogger _logger;
        private readonly DatabaseOptions _databaseOptions;
        #endregion
    }
}
