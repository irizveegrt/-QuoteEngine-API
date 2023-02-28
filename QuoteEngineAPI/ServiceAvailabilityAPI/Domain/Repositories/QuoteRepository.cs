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
using Microsoft.SqlServer.Server;
using QE.Business.Entities;
using Domain.Model;
using DomainQE.Models;
#endregion

namespace ServiceAvailabilityAPI.Repositories
{
    public class QuoteRepository
    {
        public QuoteRepository(ILogger<QuoteRepository> logger, IOptions<DatabaseOptions> databaseOptions)
        {
            _logger = logger; _databaseOptions = databaseOptions.Value;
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
            catch (Exception ex) { _logger.LogError("GetQuoteProductIdFromLocationId [" + quoteRequestLocationId + "]", ex); }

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
                                    QuoteRequestId = sqlDataReader.GetInt32("QuoteRequestId"),
                                    QuoteRequestLocationId = sqlDataReader.GetInt32("QuoteRequestLocationId"),
                                    ExternalQuoteId = sqlDataReader.GetStringEx("ExternalQuoteId"),
                                    ParentMacnum = sqlDataReader.GetStringEx("ParentMacnum"),
                                    QuoteRequestStatusId = sqlDataReader.GetInt32("QuoteRequestStatusId"),
                                    QuoteRequestStatus = sqlDataReader.GetStringEx("QuoteRequestStatus"),
                                    QuoteCustomerName = sqlDataReader.GetStringEx("QuoteCustomerName"),
                                    QuoteContactName = sqlDataReader.GetStringEx("QuoteContactName"),
                                    QuoteContactNumber = sqlDataReader.GetStringEx("QuoteContactNumber"),
                                    QuoteContactEmail = sqlDataReader.GetStringEx("QuoteContactEmail"),
                                    LocationName = sqlDataReader.GetStringEx("LocationName"),
                                    LocationAddress = sqlDataReader.GetStringEx("LocationAddress"),
                                    City = sqlDataReader.GetStringEx("City"),
                                    State = sqlDataReader.GetStringEx("State"),
                                    ZipCode = sqlDataReader.GetStringEx("ZipCode"),
                                    BuildingApt = sqlDataReader.GetStringEx("BuildingApt"),
                                    FloorSuite = sqlDataReader.GetStringEx("FloorSuite"),
                                    PhoneNumber = sqlDataReader.GetStringEx("PhoneNumber"),
                                    StandardizedAddress1 = sqlDataReader.GetStringEx("StandardizedAddress1"),
                                    StandardizedAddress2 = sqlDataReader.GetStringEx("StandardizedAddress2"),
                                    StandardizedCity = sqlDataReader.GetStringEx("StandardizedCity"),
                                    StandardizedState = sqlDataReader.GetStringEx("StandardizedState"),
                                    StandardizedZipCode = sqlDataReader.GetStringEx("StandardizedZipCode"),
                                    QuoteRequestLocationProductId = sqlDataReader.GetInt32("QuoteRequestLocationProductId"),
                                    QuoteLocationProductStatusId = sqlDataReader.GetInt32("QuoteLocationProductStatusId"),
                                    QuoteLocationProductStatus = sqlDataReader.GetStringEx("QuoteLocationProductStatus"),
                                    ProductFamily = sqlDataReader.GetStringEx("ProductFamily"),
                                    ProductType = sqlDataReader.GetStringEx("ProductType"),
                                    AccessType2 = sqlDataReader.GetStringEx("AccessType2"),
                                    DownloadCircuitSpeedinMbps = sqlDataReader.GetDecimal("DownloadCircuitSpeedinMbps"),
                                    CircuitSpeedUnit = sqlDataReader.GetStringEx("CircuitSpeedUnit"),
                                    UploadCircuitSpeedinMbps = sqlDataReader.GetDecimal("UploadCircuitSpeedinMbps"),
                                    DisplaySpeed = sqlDataReader.GetStringEx("DisplaySpeed"),
                                    IpType = sqlDataReader.GetStringEx("IpType"),
                                    IpQuantity = sqlDataReader.IsDBNull("IpQuantity") ? 0 : sqlDataReader.GetInt32("IpQuantity"),
                                    Term = sqlDataReader.GetStringEx("Term"),

                                });
                            }
                        }

                        if (dtos == null || dtos.Count < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (Exception ex) { _logger.LogError("GetLocationProductsByLocationId [" + quoteRequestLocationId + "]", ex); }

            return dtos;
        }

        public async Task<QuoteServicableDB> GetQuoteServiceByProductLocation(Int32 quoteLocationProductId)
        {


            var p = new DynamicParameters();

            p.Add("@QuoteRequestLocationProductID", value: quoteLocationProductId, dbType: DbType.Int32, direction: ParameterDirection.Input);
            p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
            p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
            p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
            var results = await cnn.QueryAsync<dynamic>("Quoting.Quote.GetQuoteByLocationProductId", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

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
                            phone = item.QuoteContactNumber
                        },

                        location = new Location_DB()
                        {
                            QuoteRequestLocationID = Convert.ToInt32(item.QuoteRequestLocationID),
                            location_name = item.LocationName,
                            npanxx = item.PhoneNumber?.ToString(),
                            street = string.Concat(item.LocationAddress, item.BuildingApt, item.FloorSuite),
                            city = item.City,
                            state = item.State,
                            zip = item.ZipCode
                        },
                        product = new Product_DB()
                        {
                            QuoteRequestLocationProductId = item.QuoteRequestLocationProductId,
                            QuoteLocationProductStatus = item.QuoteLocationProductStatus,
                            ProductFamily = item.ProductFamily,
                            ProductType = item.ProductType,
                            AccessType = item.AccessType,
                            DownloadCircuitSpeedinMbps = item.DownloadCircuitSpeedinMbps?.ToString(),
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
                        }


                    };


                    return _quoteProduct;
                }


            }

            return null;

        }
       
        public async Task<IEnumerable<ProviderMappingDto>> GetProviderMapping()
        {

           //if( GraniteProvider.GetProviderMappingStatic ==null)
           // {
           //     //get from db
           // }
           //else
           // {
           //     return GraniteProvider.GetProviderMappingStatic;
           // }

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
            catch (Exception ex) { _logger.LogError("GetProviderMapping", ex); }


           // GraniteProvider.GetProviderMappingStatic = dtos;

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
                    _logger.LogError($"Error in Update Quote Detail for staus: {status} calling QuoteDB: {errorInfo} Return Code: {errorCode}");
                }
            }

            return;
        }

        #region PIM Request-Response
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

        public async Task<int> SaveInternalServiceRequestDB(List<int> _Ids, int sourceType)
        {
            var p = new DynamicParameters();

            try
            {
                DataTable dtTableType = GetIDsDataTable(ref _Ids);


                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);

                p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
                p.Add("@PartnerResponseLocationProductID", value: dtTableType.AsTableValuedParameter("[dbo].[IDs]"));
                p.Add("@ServiceSourceID", sourceType, dbType: DbType.Int32, direction: ParameterDirection.Input);
                p.Add("@RequestID", dbType: DbType.Int32, direction: ParameterDirection.InputOutput);

                p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
                p.Add("@AppCorrelationID", value: "SaveQuoteRequest", DbType.String, size: 100, direction: ParameterDirection.Input);
                p.Add("@ApplicationName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);

                p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
                p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                await cnn.ExecuteAsync("InternalService.SaveRequest", param: p, commandType: CommandType.StoredProcedure);

                //if (!string.IsNullOrEmpty(p.Get<dynamic>("@ErrInfo").ToString()))
                //	throw new Exception(p.Get<dynamic>("@ErrInfo").ToString());

                if (p.Get<dynamic>("@ReturnCode") != null)
                {
                    var errInfo = p.Get<dynamic>("@ErrInfo");
                    var errCode = p.Get<dynamic>("@ReturnCode");

                    if (errInfo != null)
                    {
                        _logger.LogError($"Error in InternalService.SaveRequest, Return Code {errCode} Return Info: {errInfo}");
                        return -1;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in Addresses.SaveStandardizationRequest, Exception: {ex.Message}");
            }

            return ((p.Get<dynamic>("@RequestID") == null) ?
                -1 :
                p.Get<int>("@RequestID"));

        }

        public async Task<int> SaveInternalServiceResponseDB(int requestID, List<SqlDataRecord> pimProducts, string errorMsg = "")
        {
            var p = new DynamicParameters();
            try
            {

                p.Add("@RequestID", value: requestID, dbType: DbType.Int32, direction: ParameterDirection.Input);



                if (string.IsNullOrEmpty(errorMsg))
                {
                    p.Add("@ResponseStatus", value: "Completed", dbType: DbType.String, direction: ParameterDirection.Input);
                    p.Add("@PIMDetails", pimProducts.AsTableValuedParameter("[InternalService].[PIMDetails]"));
                }
                else
                {
                    p.Add("@ResponseStatus", value: "Error", dbType: DbType.String, direction: ParameterDirection.Input);
                    p.Add("@ResponseError", value: errorMsg, dbType: DbType.String, direction: ParameterDirection.Input);
                }
                p.Add("@ResponseID", value: null, dbType: DbType.Int32, direction: ParameterDirection.Output);

                p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
                p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
                p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
                p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
                await cnn.QueryAsync("InternalService.SavePIMResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


                if (p.Get<dynamic>("@ResponseID") == null)
                {
                    var errInfo = p.Get<dynamic>("@ErrInfo");
                    var errCode = p.Get<dynamic>("@ReturnCode");

                    if (errInfo != null)
                    {
                        _logger.LogError($"Error in InternalServuce.SaveRequest, Return Code {errCode} Return Info: {errInfo}");
                        return -1;
                    }
                }

            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in Addresses.SaveStandardizationRequest, Exception: {ex.Message}");
            }

            return (p.Get<dynamic>("@ResponseID") == null) ? 0 : p.Get<int>("@ResponseID");

        }
        /*
        private List<SqlDataRecord> GetPIMDetailResponseParameter(List<PimProduct> pimProducts, GraniteDefaultRateAndCost graniteDefaultRateAndCost)
        {
            var dataTable = new List<SqlDataRecord>();

            try
            {
                SqlMetaData[] metaData =
                {
                    new SqlMetaData("HasError", SqlDbType.Bit),
                        new SqlMetaData("RowError",  SqlDbType.VarChar,50),
                        new SqlMetaData("PartnerResponseLocationProductID",  SqlDbType.Int),
                        new SqlMetaData("Currency",  SqlDbType.VarChar,25),
                        new SqlMetaData("Price",  SqlDbType.Decimal,8,2),
                        new SqlMetaData("PimProductPricingID",  SqlDbType.Int),
                        new SqlMetaData("ProductFamily",  SqlDbType.VarChar,256),
                        new SqlMetaData("ProductType",  SqlDbType.VarChar,256),
                        new SqlMetaData("AccessType",  SqlDbType.VarChar,256),
                        new SqlMetaData("ProductGroup",  SqlDbType.VarChar,256),
                        new SqlMetaData("ProductDesc",  SqlDbType.VarChar,256),
                        new SqlMetaData("ProductDetail1",  SqlDbType.VarChar,256),
                        new SqlMetaData("ProductDetail2",  SqlDbType.VarChar,256),
                        new SqlMetaData("ProductDetail3",  SqlDbType.VarChar,256),
                        new SqlMetaData("VendorName",  SqlDbType.VarChar,50),
                        new SqlMetaData("StateCode",  SqlDbType.VarChar,3),
                        new SqlMetaData("ProductCode",  SqlDbType.VarChar,50),
                        new SqlMetaData("ProductAlias",  SqlDbType.VarChar,150),
                        new SqlMetaData("Country",  SqlDbType.VarChar,10),
                        new SqlMetaData("IpQuantity",  SqlDbType.Int),
                        new SqlMetaData("DownloadSpeedInKbps",  SqlDbType.Decimal,20,2),
                        new SqlMetaData("UploadSpeedInKbps",  SqlDbType.Decimal,20,2),
                        new SqlMetaData("ContractTerm",  SqlDbType.VarChar,50),
                        new SqlMetaData("ServiceLevelTier",  SqlDbType.VarChar,50),
                        new SqlMetaData("CostLevelTier",  SqlDbType.VarChar,100),
                        new SqlMetaData("VolumeTier",  SqlDbType.VarChar,50),
                        new SqlMetaData("Market",  SqlDbType.VarChar,50),
                        new SqlMetaData("DataPlan",  SqlDbType.VarChar,50),
                        new SqlMetaData("RateGroup",  SqlDbType.VarChar,50),
                        new SqlMetaData("UsageGroup",  SqlDbType.VarChar,50),
                        new SqlMetaData("Fixed",  SqlDbType.VarChar,50),
                        new SqlMetaData("Frequency",  SqlDbType.VarChar,50),

                        new SqlMetaData("MappedPrice",  SqlDbType.Decimal,8,2),
                        new SqlMetaData("MappedCost",  SqlDbType.Decimal,8,2),
                };

                foreach (PimProduct pp in pimProducts)
                {
                    SqlDataRecord record = new SqlDataRecord(metaData);

                    record.SetValue(record.GetOrdinal("HasError"), pp.hasErrors);
                    record.SetValue(record.GetOrdinal("RowError"), pp.errors.Length > 0 ? pp.errors[0].ToString() : "");

                    record.SetValue(record.GetOrdinal("PartnerResponseLocationProductID"), Convert.ToInt32(pp.callerQueryId.Split('-')[0]));
                    record.SetValue(record.GetOrdinal("Currency"), pp.currency);

                    record.SetValue(record.GetOrdinal("Price"), Convert.ToDecimal(pp.price));
                    record.SetValue(record.GetOrdinal("PimProductPricingID"), pp.pricingId);
                    record.SetValue(record.GetOrdinal("ProductFamily"), string.IsNullOrEmpty(pp.productFamily) ? null : pp.productFamily);
                    record.SetValue(record.GetOrdinal("ProductType"), string.IsNullOrEmpty(pp.productType) ? null : pp.productType);
                    record.SetValue(record.GetOrdinal("AccessType"), string.IsNullOrEmpty(pp.accessType) ? null : pp.accessType);
                    record.SetValue(record.GetOrdinal("ProductGroup"), string.IsNullOrEmpty(pp.productGroup) ? null : pp.productGroup);
                    record.SetValue(record.GetOrdinal("ProductDesc"), string.IsNullOrEmpty(pp.productDesc) ? null : pp.productDesc);
                    record.SetValue(record.GetOrdinal("ProductDetail1"), string.IsNullOrEmpty(pp.productDetail1) ? null : pp.productDetail1.Equals("N/A") ? null : pp.productDetail1);
                    record.SetValue(record.GetOrdinal("ProductDetail2"), string.IsNullOrEmpty(pp.productDetail2) ? null : pp.productDetail2.Equals("N/A") ? null : pp.productDetail2);
                    record.SetValue(record.GetOrdinal("ProductDetail3"), string.IsNullOrEmpty(pp.productDetail3) ? null : pp.productDetail3.Equals("N/A") ? null : pp.productDetail3);
                    record.SetValue(record.GetOrdinal("VendorName"), string.IsNullOrEmpty(pp.vendorName) ? null : pp.vendorName);
                    record.SetValue(record.GetOrdinal("StateCode"), string.IsNullOrEmpty(pp.stateCode) ? null : pp.stateCode.Equals("N/A") ? null : pp.stateCode);
                    record.SetValue(record.GetOrdinal("ProductCode"), string.IsNullOrEmpty(pp.productCode) ? null : pp.productCode);
                    record.SetValue(record.GetOrdinal("ProductAlias"), string.IsNullOrEmpty(pp.productAlias) ? null : pp.productAlias);
                    record.SetValue(record.GetOrdinal("Country"), string.IsNullOrEmpty(pp.country) ? null : pp.country);
                    record.SetValue(record.GetOrdinal("IpQuantity"), pp.ipQuantity == null ? null : Convert.ToInt32(pp.ipQuantity));
                    record.SetValue(record.GetOrdinal("DownloadSpeedInKbps"), Convert.ToDecimal(pp.downloadSpeedInKbps));
                    record.SetValue(record.GetOrdinal("UploadSpeedInKbps"), Convert.ToDecimal(pp.uploadSpeedInKbps));
                    record.SetValue(record.GetOrdinal("ContractTerm"), string.IsNullOrEmpty(pp.contractTerm) ? null : pp.contractTerm);
                    record.SetValue(record.GetOrdinal("ServiceLevelTier"), string.IsNullOrEmpty(pp.serviceLevelTier) ? null : pp.serviceLevelTier);
                    record.SetValue(record.GetOrdinal("CostLevelTier"), string.IsNullOrEmpty(pp.costLevelTier) ? null : pp.costLevelTier);
                    record.SetValue(record.GetOrdinal("VolumeTier"), string.IsNullOrEmpty(pp.volumeTier) ? null : pp.volumeTier);
                    record.SetValue(record.GetOrdinal("Market"), string.IsNullOrEmpty(pp.market) ? null : pp.market);
                    record.SetValue(record.GetOrdinal("DataPlan"), string.IsNullOrEmpty(pp.dataPlan) ? null : pp.dataPlan);
                    record.SetValue(record.GetOrdinal("RateGroup"), string.IsNullOrEmpty(pp.rateGroup) ? null : pp.rateGroup);
                    record.SetValue(record.GetOrdinal("UsageGroup"), string.IsNullOrEmpty(pp.usageGroup) ? null : pp.usageGroup);
                    record.SetValue(record.GetOrdinal("Fixed"), string.IsNullOrEmpty(pp.Fixed) ? null : pp.Fixed);
                    record.SetValue(record.GetOrdinal("Frequency"), string.IsNullOrEmpty(pp.frequency) ? null : pp.frequency);

                    if (!string.IsNullOrEmpty(pp.productDetail2) && !pp.productDetail2.Equals("N/A")
                        && pp.productDetail2.ToString().Equals("IP BLOCK")
                        && graniteDefaultRateAndCost != null)
                    {
                        record.SetValue(record.GetOrdinal("MappedPrice"), Convert.ToDecimal(graniteDefaultRateAndCost.Rate));
                        record.SetValue(record.GetOrdinal("MappedCost"), Convert.ToDecimal(graniteDefaultRateAndCost.Cost));
                    }

                    dataTable.Add(record);
                }
            }

            catch (Exception e)
            {
                _logger.LogError($"Error in GetPIMDetailResponseParameter " + e.Message);
            }


            return dataTable;
        }
        */
        public async Task<int> SaveQueryRequest(int requestTypeId, int quoteRequestLocationId)
        {
            int requestId = -1;

            try
            {

                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
                {

                    using (SqlCommand sqlCommand = new SqlCommand("[Serviceability].[SavePartnerRequest]", sqlConnection) { CommandType = CommandType.StoredProcedure })
                    {
                        SqlParameter errInfoOut = AppendRequestParameters(sqlCommand, requestTypeId, quoteRequestLocationId);

                        await sqlConnection.OpenAsync();
                        await sqlCommand.ExecuteNonQueryAsync();
                        requestId = Convert.ToInt32(sqlCommand.Parameters["PartnerRequestID"].Value.ToString());
                        //using (SqlDataReader reader = await sqlCommand.ExecuteReaderAsync())
                        //{
                        //	if (await reader.ReadAsync()) requestId = reader.GetInt32("PartnerRequestID");
                        //}

                        if (requestId < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                            throw new Exception(errInfoOut.Value.ToString());
                    }

                }
            }
            catch (Exception ex) { requestId = -1; _logger.LogError("SaveQueryRequest [" + quoteRequestLocationId.ToString() + "], RequestTypeID :" + requestTypeId, ex); }


            return requestId;
        }

        protected SqlParameter AppendRequestParameters(SqlCommand sqlCommand, int requestTypeId, int quoteRequestLocationId)
        {
            DataTable dataTable = new DataTable(); DataTable dts = new DataTable();
            var row = dataTable.NewRow(); dataTable.Rows.Add(row);

            dataTable.Columns.Add("ID", typeof(int));
            row["ID"] = quoteRequestLocationId;

            sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
            sqlCommand.Parameters.Add(new SqlParameter("RequestTypeID", value: requestTypeId) { SqlDbType = SqlDbType.Int });
            sqlCommand.Parameters.Add(new SqlParameter("QuoteRequestLocationProductIDs", dataTable));

            sqlCommand.Parameters.Add(new SqlParameter("RFQNumber", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
            sqlCommand.Parameters.Add(new SqlParameter("ConfigString", DBNull.Value) { SqlDbType = SqlDbType.VarChar });

            sqlCommand.Parameters.Add(new SqlParameter("PartnerRequestID", DBNull.Value) { SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });


            sqlCommand.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
            sqlCommand.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
            sqlCommand.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 100 });
            SqlParameter errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
            sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

            return errInfoOut;
        }

        public async Task<IEnumerable<VendorMappingDto>> GetBroadbandVendorsByLocation(int quoteRequestLocationId)
        {
            var dtos = new List<VendorMappingDto>();
            try
            {
                using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
                {
                    await sqlConnection.OpenAsync();

                    using (SqlCommand sqlCommand = new SqlCommand("[Serviceability].[GetBroadbandResponseVendors]", sqlConnection) { CommandType = CommandType.StoredProcedure })
                    {
                        SqlParameter errInfoOut = AppendParameters(sqlCommand, quoteRequestLocationId);

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(new VendorMappingDto
                                {
                                    QuoteRequestLocationProductId = sqlDataReader.GetInt32("QuoteRequestLocationProductId"),
                                    GraniteVendor = sqlDataReader.GetStringEx("GraniteVendor")
                                });
                            }
                        }

                        if (dtos == null || dtos.Count < 1 && errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (Exception ex) { _logger.LogError("GetBroadbandVendorsByLocation", ex); }

            return dtos;
        }

        #endregion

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

    public static class GraniteProvider
    {

        public static List<ProviderMappingDto> GetProviderMappingStatic;
    }
}
