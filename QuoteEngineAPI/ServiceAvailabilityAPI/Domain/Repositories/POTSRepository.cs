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

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Repositories
{
	public class POTSRepository
	{
		private DatabaseOptions _databaseOptions;
		private ILogger _logger;

		public POTSRepository(IOptions<DatabaseOptions> databaseOptions, ILoggerFactory loggerFactory)
		{
			_databaseOptions = databaseOptions.Value;
			_logger = loggerFactory.CreateLogger<POTSRepository>();
		}

		public async Task<NPANXXResponse> GetNPANXXInfo(ServiceAvailabilityPOTSResponseEvent newPOTSServiceAvailability)
		{
			NPANXXResponse NPANXX = new NPANXXResponse();
			if (newPOTSServiceAvailability == null)
			{
				_logger.LogError($"Error in NPANXXData, no request type present on ServiceAvailability submitted.");
				return NPANXX;
			}
			try
			{
				var p = new DynamicParameters();


				DataTable dtNPANXXTableType = GetNPANXXDataTable(newPOTSServiceAvailability);

				p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
				p.Add("@POTsType", value: dtNPANXXTableType.AsTableValuedParameter("[SelfServiceQuoting].[A3POTsType]"));
				p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
				p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);


				using var cnn = new SqlConnection(_databaseOptions.CornerstoneServerConnectionString);
				var results = await cnn.QueryAsync<dynamic>("[SelfServiceQuoting].[GetStateIlecByTN]", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

				//await cnn.QueryAsync("[SelfServiceQuoting].[GetStateIlecByTN]", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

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
                _logger.LogError($"{LoggingUtils.GetCallerName()} (420000b7-efeb-4e4c-98fc-8fd542b0a5b3) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                return NPANXX;
            }
            catch (Exception ex)
			{
                _logger.LogError($"{LoggingUtils.GetCallerName()} (33bafd66-5b1c-496b-9299-f6fef3c9312d) Exception: {ex.Message}");
                return NPANXX;
            }
		}

		public async Task<NPANXXResponse> GetStateIlecByTN(ServiceAvailabilityPOTSResponseEvent newPOTSServiceAvailability)
		{
			NPANXXResponse NPANXX = new NPANXXResponse();
			if (newPOTSServiceAvailability == null)
			{
				_logger.LogError($"Error in GetStateIlecByTN, no request type present on ServiceAvailability submitted.");
				return NPANXX;
			}
			try
			{
				var p = new DynamicParameters();


				DataTable dtNPANXXTableType = GetNPANXXDataTable(newPOTSServiceAvailability);

				p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
				p.Add("@POTsType", value: dtNPANXXTableType.AsTableValuedParameter("[SelfServiceQuoting].[A3POTsType]"));
				p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
				p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);


				using var cnn = new SqlConnection(_databaseOptions.CornerstoneServerConnectionString);
				var results = await cnn.QueryAsync<dynamic>("[SelfServiceQuoting].[GetStateIlecByTN]", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

				//await cnn.QueryAsync("[SelfServiceQuoting].[GetStateIlecByTN]", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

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
                _logger.LogError($"{LoggingUtils.GetCallerName()} (c54523ab-c158-47bc-bf6d-cbdb96852eb3) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                return NPANXX;
            }
            catch (Exception ex)
			{
				_logger.LogError($"{LoggingUtils.GetCallerName()} (a6667ee6-1534-43a8-a4e0-749254d9b471) Exception: {ex.Message}");
				return NPANXX;
			}
		}

		public async Task<bool> SaveCmsApiResponse(int quoteRequestId, CmsApiResponseWrapper dto)
		{
			bool isSuccessful = true;
			try
			{
				using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
				{
					await sqlConnection.OpenAsync();
					using (SqlCommand sqlCommand = new SqlCommand("[InternalService].[SaveCMSResponse]", sqlConnection) { CommandType = CommandType.StoredProcedure })
					{
						SqlParameter errInfoOut = AppendParameters(sqlCommand, quoteRequestId, dto);

						await sqlCommand.ExecuteNonQueryAsync();

						if (errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
							throw new Exception(errInfoOut.Value.ToString());
					}
				}
			}
            catch (NullReferenceException ex)
            {
                isSuccessful = false;
                _logger.LogError($"{LoggingUtils.GetCallerName()} (8294ab6c-2104-4837-9bc0-d8b01aa5b231) [{quoteRequestId} ( {dto.Status} )], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex) 
			{
				isSuccessful = false;
                _logger.LogError($"{LoggingUtils.GetCallerName()} (bbfd0842-7acb-468d-82dd-4226a55c99cf) [{quoteRequestId} ( {dto.Status} )], Exception: {ex.Message}");
			}

			return isSuccessful;
		}

		protected SqlParameter AppendParameters(SqlCommand sqlCommand, int quoteRequestId, CmsApiResponseWrapper Responsedto)
		{
			DataTable dataTable = new DataTable();
			dataTable.Columns.Add("HasError", typeof(bool));
			dataTable.Columns.Add("RowError", typeof(string));
			dataTable.Columns.Add("PIMResponseId", typeof(int));
			dataTable.Columns.Add("CostItemID", typeof(int));
			dataTable.Columns.Add("Currency", typeof(string));
			dataTable.Columns.Add("Cost", typeof(decimal));
			dataTable.Columns.Add("ProductLayer", typeof(string));
			dataTable.Columns.Add("ProductType", typeof(string));
			dataTable.Columns.Add("ProductAccessType", typeof(string));
			dataTable.Columns.Add("ProductElementType", typeof(string));
			dataTable.Columns.Add("VendorName", typeof(string));
			dataTable.Columns.Add("Term", typeof(string));
			dataTable.Columns.Add("DownloadSpeedInKbps", typeof(decimal));
			dataTable.Columns.Add("UploadSpeedInKbps", typeof(decimal));
			dataTable.Columns.Add("ElementQuantity", typeof(int));
			dataTable.Columns.Add("State", typeof(string));
			dataTable.Columns.Add("Country", typeof(string));
			dataTable.Columns.Add("IpType", typeof(string));
			dataTable.Columns.Add("ProductAccessSubType", typeof(string));
			dataTable.Columns.Add("ProductName", typeof(string));
			dataTable.Columns.Add("ProductPartNumber", typeof(string));
			dataTable.Columns.Add("MSRP", typeof(decimal));
			dataTable.Columns.Add("DensityZone", typeof(string));
			dataTable.Columns.Add("OCN", typeof(string));
			dataTable.Columns.Add("Tier", typeof(string));
			dataTable.Columns.Add("City", typeof(string));
			dataTable.Columns.Add("OrderType", typeof(string));
			dataTable.Columns.Add("VolumeType", typeof(string));
			dataTable.Columns.Add("VolumeMin", typeof(int));
			dataTable.Columns.Add("VolumeMax", typeof(int));


			List<CmsApiResponse> dto = Responsedto.Data.ToList();

			foreach (var cmsApiResponse in dto)
			{
				var row = dataTable.NewRow(); dataTable.Rows.Add(row);
				row["HasError"] = cmsApiResponse.HasErrors;
				row["RowError"] = cmsApiResponse.HasErrors ? String.Join(",", cmsApiResponse.Errors.Select(x => x.ToString()).ToArray()) : null;
				row["PIMResponseId"] = cmsApiResponse.CallerQueryId;
				row["CostItemID"] = cmsApiResponse.CostItemId;
				row["Currency"] = cmsApiResponse.Currency;
				row["Cost"] = cmsApiResponse.Cost;
				row["ProductLayer"] = cmsApiResponse.ProductLayer;
				row["ProductType"] = cmsApiResponse.ProductType;
				row["ProductAccessType"] = cmsApiResponse.ProductAccessType;
				row["ProductElementType"] = cmsApiResponse.ProductElementType;
				row["VendorName"] = cmsApiResponse.VendorName;
				row["Term"] = cmsApiResponse.Term;
				row["DownloadSpeedInKbps"] = cmsApiResponse.DownloadSpeedInKb == null ? 0.00 : cmsApiResponse.DownloadSpeedInKb;
				row["UploadSpeedInKbps"] = cmsApiResponse.UploadSpeedInKb == null ? 0.00 : cmsApiResponse.UploadSpeedInKb;
				row["ElementQuantity"] = cmsApiResponse.ElementQuantity == null ? 0 : cmsApiResponse.ElementQuantity;
				row["State"] = cmsApiResponse.State;
				row["Country"] = cmsApiResponse.Country;
				row["IpType"] = cmsApiResponse.IpType;
				row["ProductAccessSubType"] = cmsApiResponse.ProductAccessSubType;
				row["ProductName"] = cmsApiResponse.ProductName?.ToString();
				row["ProductPartNumber"] = cmsApiResponse.ProductPartNumber?.ToString();
				row["MSRP"] = cmsApiResponse.Msrp == null ? DBNull.Value : cmsApiResponse.Msrp;
				row["DensityZone"] = cmsApiResponse.DensityZone;
				row["OCN"] = cmsApiResponse.OperatingCompanyNumber;
				row["Tier"] = cmsApiResponse.Tier;
				row["City"] = cmsApiResponse.City;
				row["OrderType"] = cmsApiResponse.OrderType;
				row["VolumeType"] = cmsApiResponse.VolumeType;
				row["VolumeMin"] = cmsApiResponse.VolumeMin;
				row["VolumeMax"] = cmsApiResponse.VolumeMax;
			}

			sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
			sqlCommand.Parameters.Add(new SqlParameter("RequestID", quoteRequestId));
			sqlCommand.Parameters.Add(new SqlParameter("ResponseStatus", Responsedto.Status));
			sqlCommand.Parameters.Add(new SqlParameter("ResponseError", Responsedto.Error));
			sqlCommand.Parameters.Add(new SqlParameter("CMSDetails", dataTable));
			sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ResponseID", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });
			sqlCommand.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
			sqlCommand.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
			sqlCommand.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 100 });
			SqlParameter errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
			sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

			return errInfoOut;
		}

		public async Task<int> SavePOTSInternalResponse(PotsResponse pots) {

			int isSuccess = 0;

			DataTable dtPotsTableType = GetPOTSDataTable(pots);

			var p = new DynamicParameters();

			p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", value: dtPotsTableType.AsTableValuedParameter("[Serviceability].[POTsResponse]"));
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			try
			{
				using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
				await cnn.QueryAsync("[Serviceability].[SavePOTsResponse]", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


				if (p.Get<dynamic>("@ReturnCode") != null)
				{
					int errorCode = p.Get<int>("@ReturnCode");
					string errorInfo = p.Get<string>("@ErrInfo");
					if (errorCode != 0)
					{
						_logger.LogError($"Error in SavePOTSResponse calling QuoteDB: {errorInfo} Return Code: {errorCode}");
						isSuccess = -1;
					}
				}
			}
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (95ac9b3a-6ce0-452b-9a0c-46c932532099) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                isSuccess = -1;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (70fc4508-cebe-44f4-83ef-513f199de5f6) Exception: {ex.Message}");
                isSuccess = -1;
			}

			return isSuccess;
		}



	
	#region Data Table for the NPANXX
	public DataTable GetNPANXXDataTable(ServiceAvailabilityPOTSResponseEvent Ids)
		{
			DataTable dtTable = new DataTable("SelfServiceQuoting.A3POTsType");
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


		public async Task<List<CmsProductDetailsDto>> GetCmsProductDetails(int quoteRequestLocationProductId)
		{
			var dtos = new List<CmsProductDetailsDto>();
			try
			{
				using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
				{
					await sqlConnection.OpenAsync();

					using (SqlCommand sqlCommand = new SqlCommand("[InternalService].[GetCMSDetailsByLocationProduct]", sqlConnection) { CommandType = CommandType.StoredProcedure })
					{
						sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
						sqlCommand.Parameters.Add(new SqlParameter("QuoteLocationProductID", quoteRequestLocationProductId));
						sqlCommand.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
						sqlCommand.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
						sqlCommand.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 100 });
						SqlParameter errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
						sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

						using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
						{
							while (await sqlDataReader.ReadAsync())
							{
								dtos.Add(new CmsProductDetailsDto
								{
									QuoteRequestLocationProductId = sqlDataReader.GetInt32("QuoteRequestLocationProductId"),
									QuoteRequestLocationId = sqlDataReader.GetInt32("QuoteRequestLocationId"),
									ResponseId = sqlDataReader.GetInt32("ResponseId"),
									PartnerResponseLocationProductId = sqlDataReader.GetInt32("PartnerResponseLocationProductId"),
									PIMResponseId = sqlDataReader.GetInt32("PIMResponseId"),
									PimProductPricingId = sqlDataReader.IsDBNull("PimProductPricingId") ? null : sqlDataReader.GetInt32("PimProductPricingId"),
									PimHasError = sqlDataReader.GetBoolean("HasError"),
									PimError = sqlDataReader.GetStringEx("RowError"),
									Currency = sqlDataReader.GetStringEx("Currency"),
									Price = sqlDataReader.GetDecimal("Price"),
									ProductFamily = sqlDataReader.GetStringEx("ProductFamily"),
									ProductType = sqlDataReader.GetStringEx("ProductType"),
									AccessType = sqlDataReader.GetStringEx("AccessType"),
									ProductGroup = sqlDataReader.GetStringEx("ProductGroup"),
									ProductDesc = sqlDataReader.GetStringEx("ProductDesc"),
									ProductDetail1 = sqlDataReader.GetStringEx("ProductDetail1"),
									ProductDetail2 = sqlDataReader.GetStringEx("ProductDetail2"),
									CMSProductElementType = sqlDataReader.GetStringEx("CMSProductElementType"),
									CMSProductLayer = sqlDataReader.GetStringEx("CMSProductLayer"),
									CMSProductType = sqlDataReader.GetStringEx("CMSProductType"),
									VendorName = sqlDataReader.GetStringEx("VendorName"),
									StateCode = sqlDataReader.GetStringEx("StateCode"),
									ProductCode = sqlDataReader.GetStringEx("ProductCode"),
									ProductAlias = sqlDataReader.GetStringEx("ProductAlias"),
									Country = sqlDataReader.GetStringEx("Country"),
									IpQuantity = sqlDataReader.IsDBNull("IpQuantity") ? 0 : sqlDataReader.GetInt32("IpQuantity"),
									DownloadSpeedInKbps = sqlDataReader.GetDecimal("DownloadSpeedInKbps"),
									UploadSpeedInKbps = sqlDataReader.GetDecimal("UploadSpeedInKbps"),
									ContractTerm = sqlDataReader.GetStringEx("ContractTerm"),
									ServiceLevelTier = sqlDataReader.GetStringEx("ServiceLevelTier"),
									CostLevelTier = sqlDataReader.GetStringEx("CostLevelTier"),
									VolumeTier = sqlDataReader.GetStringEx("VolumeTier"),
									Market = sqlDataReader.GetStringEx("Market"),
									DataPlan = sqlDataReader.GetStringEx("DataPlan"),
									RateGroup = sqlDataReader.GetStringEx("RateGroup"),
									UsageGroup = sqlDataReader.GetStringEx("UsageGroup"),
									Fixed = sqlDataReader.GetStringEx("Fixed"),
								});
							}

							if (dtos == null || dtos.Count < 1 && errInfoOut.Value != null && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
								throw new Exception(errInfoOut.Value.ToString());
						}
					}
				}
			}
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (92299192-dbe3-4688-be94-fb80d0a1072f) [{quoteRequestLocationProductId}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex) 
			{
                _logger.LogError($"{LoggingUtils.GetCallerName()} (c8fa0206-a62f-4135-891d-85f2343c2df3) [{quoteRequestLocationProductId}], Exception: {ex.Message}");
			}

			return dtos;
		}

	}
}
