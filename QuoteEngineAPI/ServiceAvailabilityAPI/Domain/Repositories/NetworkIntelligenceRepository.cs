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
using NILocation  = ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseLocation;
using NITelco	  = ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseData.NetworkIntelligenceResponseTelco;
using NIBroadband = ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseData.NetworkIntelligenceResponseBroadband;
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
			try
            {
				var locationProducts = await _quoteRepository.GetLocationProductsByLocationId(dto.QuoteRequestLocationId);
				var providerMapping  = await _quoteRepository.GetProviderMapping();

				using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
				{


					using (SqlCommand sqlCommand = new SqlCommand("[Serviceability].[SaveNetworkIntelligenceResponse]", sqlConnection) { CommandType = CommandType.StoredProcedure })
					{
						SqlParameter errInfoOut = AppendParameters(sqlCommand, dto);

						await sqlConnection.OpenAsync();
						await sqlCommand.ExecuteNonQueryAsync();

						if (errInfoOut.Value != DBNull.Value && !string.IsNullOrEmpty(errInfoOut.Value.ToString()))
							throw new Exception(errInfoOut.Value.ToString());

						isSuccessful = true;
					}
				}
			} 
			catch (Exception ex) { isSuccessful = false;  _logger.LogError("SaveApiQueryResponse ["+ (dto != null? dto.QuoteRequestLocationId.ToString(): "n/a") +"]", ex); }

			return isSuccessful;
		}

		#region Helpers
		protected SqlParameter AppendParameters(SqlCommand sqlCommand, NetworkIntelligenceResponseDto dto)
		{
			NILocation location  = dto.Body.Location;
			NITelco	   telco	 = dto.Body.Data.Telco;
			var		   broadband = dto.Body.Data.Broadband.Result.Where(b => b.ProviderName == telco.Lec).FirstOrDefault();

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

			row["RequestID"]	   = dto.QuoteRequestId;
			row["QuoteLocationID"] = dto.QuoteRequestLocationId;
			row["ResponseStatus"]  = dto.Status;
			row["Address"]		   = location.Street;
			row["City"]			   = location.City;
			row["State"]		   = location.State;
			row["ZipCode"]		   = location.Postal;
			row["Latitude"]		   = location.Latitude;
			row["Longitude"]	   = location.Longitude;
			row["NiProductType"]   = dto.IsSuccessful? telco.Type: null;
			row["Provider"]		   = dto.IsSuccessful? telco.Lec: null;
			row["BuildingClli"]	   = dto.IsSuccessful? telco.BuildingClli: null;
			row["SWCClli"]		   = dto.IsSuccessful? telco.SwcClli: null;
			row["LataName"]		   = dto.IsSuccessful? telco.Lata: null;
			row["Ocn"]			   = dto.IsSuccessful? telco.Ocn: null;
			row["OcnName"]		   = dto.IsSuccessful? telco.OcnName: null;
			row["NPA"]			   = dto.IsSuccessful? telco.Npa: null;
			row["NXX"]			   = dto.IsSuccessful? telco.Nxx: null;
			row["AccessMedia"]	   = dto.IsSuccessful? broadband.AccessMedia: null;
			row["Tech"]			   = dto.IsSuccessful? broadband.Tech: null;
			row["MaxDownload"]	   = dto.IsSuccessful? broadband.MaxAdDown: 0;
			row["MaxUpload"]	   = dto.IsSuccessful? broadband.MaxAdDown: 0;

			// Granite, @#$%^& sigh...
			row["GraniteProductFamily"]		 = "Broadband";
			row["GraniteProductType"]		 = "SERVICE";
			row["GraniteProductDescription"] = "INTERNET ACCESS";
			row["GraniteProductGroup"]		 = "COAX";
			row["GraniteProductDetail1"]	 = "Monthly Service";
			row["GraniteProductDetail2"]	 = 
			row["GraniteProductDetail3"]	 = 
			row["GraniteAccessType"]		 = 
			row["GraniteVendor"]			 = 
			row["GraniteSpeed"]				 = 
			row["GraniteSpeedUnit"]			 = null;

			sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
			sqlCommand.Parameters.Add(new SqlParameter("ResponseDetails", dataTable));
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
