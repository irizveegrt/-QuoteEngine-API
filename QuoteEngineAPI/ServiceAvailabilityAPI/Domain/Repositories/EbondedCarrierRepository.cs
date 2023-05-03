using Dapper;
using Domain.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading.Tasks;
using System.Data;
using System.Data.SqlClient;
using ServiceAvailabilityAPI.Models;
using System.Collections.Generic;
using System.Collections.Specialized;
using Domain.Model;

namespace ServiceAvailabilityAPI.Repositories
{
	public class EbondedCarrierRepository
	{

		private DatabaseOptions _databaseOptions;
		private ILogger _logger;

		public EbondedCarrierRepository(IOptions<DatabaseOptions> databaseOptions, ILoggerFactory loggerFactory)
		{
			_databaseOptions = databaseOptions.Value;
			_logger = loggerFactory.CreateLogger<EbondedCarrierRepository>();
		}
		#region SaveResponses
		#region Comcast
		public async Task<bool> SaveComcastRepsonse(DataTable comcastPrequalResponse)

		{
			if (comcastPrequalResponse == null)
			{
				_logger.LogError($"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted.");
				return false;
			}
			var p = new DynamicParameters();

			p.Add("@SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", comcastPrequalResponse.AsTableValuedParameter("[Serviceability].[ComcastPrequal]"));
			//p.Add("@PartnerResponseID", value: DBNull.Value, dbType: DbType.Int32, direction: ParameterDirection.Output);
			p.Add("@MachineName", value: Environment.MachineName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SaveComcastPrequalResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ErrInfo") != null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError($"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveComcastPrequalResponse");
                return false;
			}

			return true;
		}


	
		#endregion
		#region Verizon
		public async Task<bool> SaveVerizonReponse(DataTable verizonPrequalResponse, DataTable AltAddress)
		{
			if (verizonPrequalResponse == null)
			{
				_logger.LogError($"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted.");
				return false;
			}
			var p = new DynamicParameters();

			p.Add("@SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", verizonPrequalResponse.AsTableValuedParameter("[Serviceability].[VerizonPrequal]"));
			p.Add("@AlternativeAddress", AltAddress.AsTableValuedParameter("[Serviceability].[AlternatePrequalAddress]"));
			p.Add("@MachineName", value: Environment.MachineName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SaveVerizonPrequalResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ErrInfo") != null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError($"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveVerizonPrequalResponse: {errCode} | {errInfo}");
                return false;
			}

			return true;
		}
		#endregion
		#region Att
		public async Task<bool> SaveAttRepsonse(DataTable attPrequalResponse, DataTable altAdress)
		{
			if (attPrequalResponse == null)
			{
				_logger.LogError($"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted.");
				return false;
			}
			var p = new DynamicParameters();

			p.Add("@SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", attPrequalResponse.AsTableValuedParameter("[Serviceability].[ATTPrequal] "));
			p.Add("@AlternativeAddress", altAdress.AsTableValuedParameter("[Serviceability].[AlternatePrequalAddress]"));
			p.Add("@MachineName", value: Environment.MachineName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SaveATTPrequalResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ErrInfo") != null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError($"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveATTPrequalResponse:  {errCode} | {errInfo}");
                return false;
			}

			return true;
		}
		#endregion
		#region Spectrum
		public async Task<bool> SaveSpetrumRepsonse(DataTable spectrumPrequalResponse)
		{
			if (spectrumPrequalResponse == null)
			{
				_logger.LogError($"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted.");
				return false;
			}
			var p = new DynamicParameters();

			p.Add("@SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", spectrumPrequalResponse.AsTableValuedParameter("[Serviceability].[SpectrumPrequal]"));
			p.Add("@MachineName", value: Environment.MachineName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SaveSpectrumPrequalResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ErrInfo") != null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError($"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveSpectrumPrequalResponse: {errCode} | {errInfo}");
                return false;
			}

			return true;
		}
		#endregion
		#region Lumen
		public async Task<bool> SaveLumenRepsonse(DataTable LumenPrequalResponse)
		{
			if (LumenPrequalResponse == null)
			{
				_logger.LogError($"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted.");
				return false;
			}
			var p = new DynamicParameters();

			p.Add("@SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", LumenPrequalResponse.AsTableValuedParameter("[Serviceability].[LumenPrequal]"));
			p.Add("@MachineName", value: Environment.MachineName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SaveLumenPrequalResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ErrInfo") != null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError($"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveLumenPrequalResponse:  {errCode} | {errInfo}");
                return false;
			}

			return true;
		}
		#endregion
		#region Frontier
		public async Task<bool> SaveFrontierResponse(DataTable frontierPrequalResponse)
		{
			if (frontierPrequalResponse == null)
			{
				_logger.LogError($"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted.");
				return false;
			}
			var p = new DynamicParameters();

			p.Add("@SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", frontierPrequalResponse.AsTableValuedParameter("[Serviceability].[FrontierPrequal]"));
			p.Add("@MachineName", value: Environment.MachineName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SaveFrontierPrequalResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ErrInfo") != null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError($"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveFrontierPrequalResponse:  {errCode} | {errInfo}");
                return false;
			}

			return true;
		}
		#endregion
		#region Ziply
		public async Task<bool> SaveZiplyResponse(DataTable ZiplyPrequalResponse)
		{
			if (ZiplyPrequalResponse == null)
			{
				_logger.LogError($"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted.");
				return false;
			}
			var p = new DynamicParameters();

			p.Add("@SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", ZiplyPrequalResponse.AsTableValuedParameter("[Serviceability].[ZiplyFiberPrequal]"));
			p.Add("@MachineName", value: Environment.MachineName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SaveZiplyFiberPrequalResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ErrInfo") != null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError($"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveZiplyFiberPrequalResponse:  {errCode} | {errInfo}");
				return false;
            }

			return true;
		}
		#endregion
		#region Windstream
		public async Task<bool> SaveWindstreamResponse(DataTable WindstreamPrequalResponse)
		{
			if (WindstreamPrequalResponse == null)
			{
				_logger.LogError($"Error in {LoggingUtils.GetCallerName()}, no request type present on ServiceAvailability submitted.");
				return false;
			}
			var p = new DynamicParameters();

			p.Add("@SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", WindstreamPrequalResponse.AsTableValuedParameter("[Serviceability].[WindstreamPrequal]"));
			p.Add("@MachineName", value: Environment.MachineName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SaveWindstreamPrequalResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ErrInfo") != null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
                _logger.LogError($"Error in {LoggingUtils.GetCallerName()} when calling Stored Procedure: Serviceability.SaveWindstreamPrequalResponse:  {errCode} | {errInfo}");
                return false;
			}

			return true;
		}
		#endregion
		#endregion
		#region Tables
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

			return dt;
		}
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
			dt.Columns.Add("MessageID", typeof(string));
			dt.Columns.Add("InteractionDate", typeof(DateTime));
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
		public DataTable ZiplyResponse()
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
			dt.Columns.Add("InteractionDate", typeof(DateTime));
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
						streetType = !string.IsNullOrEmpty(reader["StreetCommonAbbreviation"].ToString()) ? reader["StreetCommonAbbreviation"].ToString() : "";
						stList.Add(streetType);
					}
				}
				reader.Close();
				GC.Collect();
			}
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (8f2d5fc2-536e-407f-bf70-7708cae0b89d) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
			{
                _logger.LogError($"{LoggingUtils.GetCallerName()} (3b700cbb-1896-44c7-8ee3-5b7b69084842) Exception: {ex.Message}");
            }

			return stList;
		}

		public StringCollection LoadStreetDirectional()
		{
			StringCollection streetDirectionals = new StringCollection();
			streetDirectionals.AddRange(new string[25] { "N", "S", "E", "W", "NE", "NW", "SE", "SW", "None", "n", "s", "e", "w", "ne", "nw", "se", "sw", "nW", "Nw", "nE", "Ne", "Se", "sE", "sW", "Sw" });
			return streetDirectionals;
		}

		#region Dictionarys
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
		#endregion
		#endregion
	}
}
