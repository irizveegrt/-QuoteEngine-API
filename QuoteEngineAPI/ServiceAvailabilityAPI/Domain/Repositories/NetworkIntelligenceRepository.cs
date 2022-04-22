#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Domain.Configuration;
using ServiceAvailabilityAPI.Models;
using NILocation = ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseLocation;
using NITelco	 = ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseData.NetworkIntelligenceResponseTelco;
using NIBroadbandResult = ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseData.NetworkIntelligenceResponseBroadband.NetworkIntelligenceResponseBroadbandResult;
#endregion

namespace ServiceAvailabilityAPI.Repositories
{
    public class NetworkIntelligenceRepository
	{
		public NetworkIntelligenceRepository(ILogger<NetworkIntelligenceRepository> logger, IOptions<DatabaseOptions> databaseOptions, QuoteRepository quoteRepository)
		{
			_logger = logger;  _databaseOptions = databaseOptions.Value; _quoteRepository = quoteRepository;
		}

		public async Task<bool> SaveApiQueryResponse(NetworkIntelligenceResponseDto dto)
		{
			bool isSuccessful = false;

			if (dto == null || dto.RequestId < 1) throw new Exception("Null or Invalid Network Intelligence Response [" + (dto == null ? "n/a" : dto.QuoteRequestLocationId.ToString()) + "]");
			
			try
            {
				//var locationProducts = await _quoteRepository.GetLocationProductsByLocationId(dto.QuoteRequestLocationId);
				//var locationProduct = locationProducts.Where(l => !string.IsNullOrWhiteSpace(l.ProductType) && l.ProductType.ToLower() == "broadband").FirstOrDefault();

				//if (locationProduct == null) throw new Exception("No Broadband product found, Quote Request Location ID ["+ dto.QuoteRequestLocationId +"]");

				var providerMapping  = await _quoteRepository.GetProviderMapping();

				using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
				{
					await sqlConnection.OpenAsync();

					foreach (var broadbandResult in dto.Body.Data.Broadband.Result)
					{
						if (string.IsNullOrWhiteSpace(broadbandResult.ProviderName)) continue;

						var providerMap = providerMapping.Where(p => p.ProviderName.ToLower() == broadbandResult.ProviderName.ToLower() && p.ProductName.ToLower() == broadbandResult.AccessMedia.ToLower()).FirstOrDefault();

						if (providerMap == null)
						{
							_logger.LogWarning("No mapping found for Provider ["+ broadbandResult.ProviderName +"], Access Media ["+ broadbandResult.AccessMedia +"]");
							continue;
						}

						using (SqlCommand sqlCommand = new SqlCommand("[Serviceability].[SaveNetworkIntelligenceResponse]", sqlConnection) { CommandType = CommandType.StoredProcedure })
                        {
                            SqlParameter errInfoOut = AppendParameters(sqlCommand, null, dto, broadbandResult, providerMap);

                            await sqlCommand.ExecuteNonQueryAsync();

                            if (errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
                                throw new Exception(errInfoOut.Value.ToString());

                            isSuccessful = true;
                        }
                    }
				}
			} 
			catch (Exception ex) { isSuccessful = false; _logger.LogError("SaveApiQueryResponse ["+ (dto != null? dto.QuoteRequestLocationId.ToString(): "n/a") +"]", ex); }

			return isSuccessful;
		}

		public async Task<int> SaveQueryRequest(int requestTypeId, int quoteRequestLocationId)
        {
			int requestId = -1;

			try
			{
				
				using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
				{

					using (SqlCommand sqlCommand = new SqlCommand("[Serviceability].[SavePartnerRequest]", sqlConnection) { CommandType = CommandType.StoredProcedure })
					{
						SqlParameter errInfoOut = AppendRequestParameters(sqlCommand,requestTypeId, quoteRequestLocationId);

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
			catch (Exception ex) { requestId = -1; _logger.LogError("SaveQueryRequest [" + quoteRequestLocationId.ToString()+ "], RequestTypeID :"+ requestTypeId, ex); }


			return requestId;
		}
		public async Task<bool> SaveBuildingApiQueryResponse(BuildingSilverResponseDto dto)
		{
			bool isSuccessful = false;

			if (dto == null || dto.QuoteRequestId < 1) throw new Exception("Null or Invalid Building Api Response [" + (dto == null ? "n/a" : dto.QuoteRequestLocationId.ToString()) + "]");

			try
			{
				//var locationProducts = await _quoteRepository.GetLocationProductsByLocationId(dto.QuoteRequestLocationId);
				//var locationProduct = locationProducts.Where(l => !string.IsNullOrWhiteSpace(l.ProductType) && l.ProductType.ToLower() == "broadband").FirstOrDefault();

				//if (locationProduct == null) throw new Exception("No Broadband product found, Quote Request Location ID [" + dto.QuoteRequestLocationId + "]");

				var providerMapping = await _quoteRepository.GetProviderMapping();

				using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
				{
					await sqlConnection.OpenAsync();

					foreach (BuildingSilverApiResponseResult broadbandResult in dto.Body.results)
					{
						var providerMap = providerMapping.Where(p => p.ProviderName.ToLower() == broadbandResult.provider.ToLower() && p.ProductName.ToLower() == broadbandResult.accessMediums[0].ToLower()).FirstOrDefault();

						if (providerMap == null)
						{
							continue;
						}

						using (SqlCommand sqlCommand = new SqlCommand("[Serviceability].[SaveBuildingSilverResponse]", sqlConnection) { CommandType = CommandType.StoredProcedure })
						{
							SqlParameter errInfoOut = AppendParameters(sqlCommand, dto, broadbandResult, providerMap);

							await sqlCommand.ExecuteNonQueryAsync();

							if (errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
								throw new Exception(errInfoOut.Value.ToString());

							isSuccessful = true;
						}
					}
				}
			}
			catch (Exception ex) { isSuccessful = false; _logger.LogError("SaveBuildingApiQueryResponse [" + (dto != null ? dto.QuoteRequestLocationId.ToString() : "n/a") + "]", ex); }

			return isSuccessful;
		}

		#region Helpers
		protected SqlParameter AppendParameters(SqlCommand sqlCommand, QuoteRequestLocationProduct locationProduct, NetworkIntelligenceResponseDto niResponse, NIBroadbandResult niBroadbandResult, ProviderMappingDto providerMap)
		{
			NILocation location  = niResponse.Body.Location;
			NITelco	   telco	 = niResponse.Body.Data.Telco;

			DataTable dataTable  = new DataTable(); DataTable dts = new DataTable();
			var	      row	     = dataTable.NewRow(); dataTable.Rows.Add(row);

			dataTable.Columns.Add("RequestID", typeof(int));
			dataTable.Columns.Add("QuoteLocationID", typeof(int));
			dataTable.Columns.Add("ResponseStatus", typeof(string));
			dataTable.Columns.Add("Address", typeof(string));
			dataTable.Columns.Add("City", typeof(string));
			dataTable.Columns.Add("State", typeof(string));
			dataTable.Columns.Add("ZipCode", typeof(string));
			dataTable.Columns.Add("Latitude", typeof(decimal));
			dataTable.Columns.Add("Longitude", typeof(decimal));
			dataTable.Columns.Add("NiProductType", typeof(string));
			dataTable.Columns.Add("Provider", typeof(string));
			dataTable.Columns.Add("BuildingClli", typeof(string));
			dataTable.Columns.Add("SWCClli", typeof(string));
			dataTable.Columns.Add("LataName", typeof(string));
			dataTable.Columns.Add("Ocn", typeof(string));
			dataTable.Columns.Add("OcnName", typeof(string));
			dataTable.Columns.Add("NPA", typeof(string));
			dataTable.Columns.Add("NXX", typeof(string));
			dataTable.Columns.Add("AccessMedia", typeof(string));
			dataTable.Columns.Add("Tech", typeof(string));
			dataTable.Columns.Add("MaxDownload", typeof(decimal));
			dataTable.Columns.Add("MaxUpload", typeof(decimal));
			dataTable.Columns.Add("GraniteProductFamily", typeof(string));
			dataTable.Columns.Add("GraniteProductType", typeof(string));
			dataTable.Columns.Add("GraniteProductDescription", typeof(string));
			dataTable.Columns.Add("GraniteProductGroup", typeof(string));
			dataTable.Columns.Add("GraniteProductDetail1", typeof(string));
			dataTable.Columns.Add("GraniteProductDetail2", typeof(string));
			dataTable.Columns.Add("GraniteProductDetail3", typeof(string));
			dataTable.Columns.Add("GraniteAccessType", typeof(string));
			dataTable.Columns.Add("GraniteVendor", typeof(string));
			dataTable.Columns.Add("GraniteSpeed", typeof(string));
			dataTable.Columns.Add("GraniteSpeedUnit", typeof(string));

			row["RequestID"]	   = niResponse.RequestId;
			row["QuoteLocationID"] = niResponse.QuoteRequestLocationId;
			row["ResponseStatus"]  = niResponse.Status;
			row["Address"]		   = location.Street;
			row["City"]			   = location.City;
			row["State"]		   = location.State;
			row["ZipCode"]		   = location.Postal;
			row["Latitude"]		   = location.Latitude;
			row["Longitude"]	   = location.Longitude;
			row["NiProductType"]   = // niResponse.IsSuccessful? telco.Type: null;
			row["Provider"]		   = providerMap.GraniteProvider;
			row["BuildingClli"]	   = // niResponse.IsSuccessful? telco.BuildingClli: null;
			row["SWCClli"]		   = // niResponse.IsSuccessful? telco.SwcClli: null;
			row["LataName"]		   = // niResponse.IsSuccessful? telco.Lata: null;
			row["Ocn"]			   = // niResponse.IsSuccessful? telco.Ocn: null;
			row["OcnName"]		   = // niResponse.IsSuccessful? telco.OcnName: null;
			row["NPA"]			   = // niResponse.IsSuccessful? telco.Npa: null;
			row["NXX"]			   = null; // niResponse.IsSuccessful? telco.Nxx: null;
			row["AccessMedia"]	   = niResponse.IsSuccessful? niBroadbandResult.AccessMedia: null;
			row["Tech"]			   = niResponse.IsSuccessful? niBroadbandResult.Tech: null;
			row["MaxDownload"]	   = niResponse.IsSuccessful? niBroadbandResult.MaxAdDown: 0;
			row["MaxUpload"]	   = niResponse.IsSuccessful? niBroadbandResult.MaxAdDown: 0;

			// Granite, @#$%^& sigh...
			//row["GraniteProductFamily"]		 = locationProduct.ProductFamily;
			//row["GraniteProductType"]		 = "SERVICE";
			//row["GraniteProductDescription"] = "INTERNET ACCESS";
			//row["GraniteProductGroup"]		 = "COAX";
			//row["GraniteProductDetail1"]	 = locationProduct.IpType;
			//row["GraniteProductDetail2"]	 = "Monthly Service";
			//row["GraniteProductDetail3"]	 =  null;
			row["GraniteAccessType"]		 = providerMap.GraniteAccessType;
			row["GraniteVendor"]			 = providerMap.GraniteProvider;
			//row["GraniteSpeed"]				 = locationProduct.UploadCircuitSpeedinMbps;
			//row["GraniteSpeedUnit"]			 = string.IsNullOrWhiteSpace(locationProduct.CircuitSpeedUnit)? "MBPS": locationProduct.CircuitSpeedUnit;

			sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
			sqlCommand.Parameters.Add(new SqlParameter("ResponseDetails", dataTable));
			sqlCommand.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
			sqlCommand.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
			sqlCommand.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 100 });
			SqlParameter errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
			sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

			return errInfoOut;
		}

		protected SqlParameter AppendParameters(SqlCommand sqlCommand, BuildingSilverResponseDto bsResponse, BuildingSilverApiResponseResult bsResult, ProviderMappingDto providerMap)
		{
			DataTable dataTable = new DataTable(); DataTable dts = new DataTable();
			var row = dataTable.NewRow(); dataTable.Rows.Add(row);

			dataTable.Columns.Add("RequestID", typeof(int));
			dataTable.Columns.Add("QuoteLocationID", typeof(int));
			dataTable.Columns.Add("Address", typeof(string));
			dataTable.Columns.Add("City", typeof(string));
			dataTable.Columns.Add("State", typeof(string));
			dataTable.Columns.Add("ZipCode", typeof(string));
			dataTable.Columns.Add("MsaName", typeof(string));
			dataTable.Columns.Add("Latitude", typeof(decimal));
			dataTable.Columns.Add("Longitude", typeof(decimal));
			dataTable.Columns.Add("BuildingCategory", typeof(string));
			dataTable.Columns.Add("NetworkBuildStatus", typeof(string));
			dataTable.Columns.Add("BuildingConnectionStatus", typeof(string));
			dataTable.Columns.Add("ClliCode", typeof(string));
			dataTable.Columns.Add("LataName", typeof(string));
			dataTable.Columns.Add("AccessMedia", typeof(string));
			dataTable.Columns.Add("Provider", typeof(string));
			dataTable.Columns.Add("NPA", typeof(string));
			dataTable.Columns.Add("NXX", typeof(string));
			dataTable.Columns.Add("BuildingSilverUniqueKey", typeof(string));
			dataTable.Columns.Add("BuildingSilverLocationID", typeof(string));

			dataTable.Columns.Add("GraniteProductFamily", typeof(string));
			dataTable.Columns.Add("GraniteProductType", typeof(string));
			dataTable.Columns.Add("GraniteProductDescription", typeof(string));
			dataTable.Columns.Add("GraniteProductGroup", typeof(string));
			dataTable.Columns.Add("GraniteProductDetail1", typeof(string));
			dataTable.Columns.Add("GraniteProductDetail2", typeof(string));
			dataTable.Columns.Add("GraniteProductDetail3", typeof(string));
			dataTable.Columns.Add("GraniteAccessType", typeof(string));
			dataTable.Columns.Add("GraniteVendor", typeof(string));
			dataTable.Columns.Add("GraniteSpeed", typeof(string));
			dataTable.Columns.Add("GraniteSpeedUnit", typeof(string));

			row["RequestID"] = bsResponse.RequestId;
			row["QuoteLocationID"] = bsResponse.QuoteRequestLocationId;
			
			row["Address"] = bsResult.street;
			row["City"] = bsResult.city;
			row["State"] = bsResult.state.Substring(0,2);
			row["ZipCode"] = bsResult.postal;
			row["MsaName"] = bsResult.msaname;
			row["Latitude"] = bsResult.latitude;
			row["Longitude"] = bsResult.longitude;
			row["BuildingCategory"] = bsResult.buildingCategory.FirstOrDefault();
			row["NetworkBuildStatus"] = bsResult.networkBuildStatus;
			row["BuildingConnectionStatus"] = bsResult.buildingConnectionStatus;
			row["ClliCode"] = bsResult.cllicode;
			row["LataName"] = bsResult.lata;
			row["AccessMedia"] = bsResult.accessMediums.FirstOrDefault();
			row["Provider"] = bsResult.primaryNumber;
			row["NPA"] = bsResult.npa;
			row["NXX"] = bsResult.nxx;
			row["BuildingSilverUniqueKey"] = bsResult.uniqueKey;
			row["BuildingSilverLocationID"] = bsResult.globalLocationId;
			
			//sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
			sqlCommand.Parameters.Add(new SqlParameter("ResponseDetails", dataTable));
			sqlCommand.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
			sqlCommand.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar });
			sqlCommand.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 100 });
			SqlParameter errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
			sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

			return errInfoOut;
		}

		protected SqlParameter AppendRequestParameters(SqlCommand sqlCommand, int requestTypeId,int quoteRequestLocationId)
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

			sqlCommand.Parameters.Add(new SqlParameter("PartnerRequestID", DBNull.Value) { SqlDbType = SqlDbType.Int,Direction=ParameterDirection.Output });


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
		private QuoteRepository _quoteRepository;
		#endregion
	}
}
