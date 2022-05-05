using Dapper;
using Domain.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading.Tasks;
using System.Data;
using System.Data.SqlClient;
using ServiceAvailabilityAPI.Models;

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

        #region Comcast
        public async Task<bool> SaveComcastRepsonse(DataTable comcastPrequalResponse, int RequestID, int QuoteLocationProductID)
        {
			if (comcastPrequalResponse == null)
			{
				_logger.LogError($"Error in SaveComcastPrequalResponse, no request type present on ServiceAvailability submitted.");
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
			}		

			return true;
        }
		

		public  DataTable ComcastTable()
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
		#endregion
		#region Verizon
		public async Task<bool> SaveVerizonRepsonse(DataTable verizonPrequalResponse, int RequestID, int QuoteLocationProductID)
		{
			if (verizonPrequalResponse == null)
			{
				_logger.LogError($"Error in SaveComcastPrequalResponse, no request type present on ServiceAvailability submitted.");
				return false;
			}
			var p = new DynamicParameters();

			p.Add("@SessionID", value: 0, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@ResponseDetails", verizonPrequalResponse.AsTableValuedParameter("[Serviceability].[SaveVerizonPrequalResponse]"));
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
			}

			return true;
		}
		#endregion
	}
}
