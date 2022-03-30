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
using NetworkIntelligence.Models;
using NILocation  = NetworkIntelligence.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseLocation;
using NITelco	  = NetworkIntelligence.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseData.NetworkIntelligenceResponseTelco;
using NIBroadband = NetworkIntelligence.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseData.NetworkIntelligenceResponseBroadband;
#endregion

namespace ServiceAvailabilityAPI.Repositories
{
    public class NetworkIntelligenceRepository
	{
		public NetworkIntelligenceRepository(ILogger<NetworkIntelligenceRepository> logger, IOptions<DatabaseOptions> databaseOptions)
		{
			_logger = logger;  _databaseOptions = databaseOptions.Value;
		}

		public async Task<bool> SaveApiQueryResponse(NetworkIntelligenceResponseDto dto)
		{
			bool isSuccessful = false;
			try
            {
				using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.ServiceAvailabilitySqlServerConnectionString))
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
			catch (Exception ex) { isSuccessful = false;  _logger.LogError("SaveApiQueryResponse ["+ (dto != null? dto.QuoteRequestLocationId.ToString(): "n/a") +"]", ex); }

			return isSuccessful;
		}

		#region Helpers
		protected SqlParameter AppendParameters(SqlCommand sqlCommand, NetworkIntelligenceResponseDto dto)
		{
			DataTable dataTable = new DataTable(); DataTable dts = new DataTable();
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

			var row = dataTable.NewRow(); dataTable.Rows.Add(row);

			NILocation  location  = dto.Body.Location;
			NITelco	    telco	  = dto.Body.Data.Telco;
			var broadband = dto.Body.Data.Broadband.Result.Where(b => b.ProviderName == telco.Lec).FirstOrDefault();

			row["ProductId"]	   = dto.QuoteRequestLocationProductId;
			row["QuoteLocationID"] = dto.QuoteRequestLocationId;
			row["ResponseStatus"]  = dto.Status;
			row["Address"]		   = location.Street;
			row["City"]			   = location.City;
			row["State"]		   = location.State;
			row["ZipCode"]		   = location.Postal;
			row["Latitude"]		   = location.Latitude;
			row["Longitude"]	   = location.Longitude;
			row["NiProductType"]   = telco.Type;
			row["Provider"]		   = telco.Lec;
			row["BuildingClli"]	   = telco.BuildingClli;
			row["SWCClli"]		   = telco.SwcClli;
			row["LataName"]		   = telco.Lata;
			row["Ocn"]			   = telco.Ocn;
			row["OcnName"]		   = telco.OcnName;
			row["NPA"]			   = telco.Npa;
			row["NXX"]			   = telco.Nxx;
			row["AccessMedia"]	   = broadband.AccessMedia;
			row["Tech"]			   = broadband.Tech;
			row["MaxDownload"]	   = broadband.MaxAdDown;
			row["MaxUpload"]	   = broadband;

			// Granite, sigh...
			row["GraniteProductFamily"]		 =  
			row["GraniteProductType"]		 = 
			row["GraniteProductDescription"] = 
			row["GraniteProductGroup"]		 = 
			row["GraniteProductDetail1"]	 = 
			row["GraniteProductDetail2"]	 = 
			row["GraniteProductDetail3"]	 = 
			row["GraniteAccessType"]		 = 
			row["GraniteVendor"]			 = 
			row["GraniteSpeed"]				 = 
			row["GraniteSpeedUnit"]			 = null;

			sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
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
}
