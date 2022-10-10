using Dapper;
using Domain.Configuration;
using Domain.Model;
using Domain.SAModel;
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
						NPANXX.Carrier = item.Carrier;
						NPANXX.CarrierId = item.carrier_id;
						NPANXX.QuotelocationProductId = item.QuoteLocationProductID;
						NPANXX.StateCode = item.StateCode;
						NPANXX.RateGroup = item.RATE_GROUP;
						NPANXX.UsageGroup = item.USAGE_GROUP;

					}
				}

				return NPANXX;
			}
			catch (Exception ex)
			{
				_logger.LogError("Error in Calling NPA/NXX {0}", ex.Message.ToString());
				return NPANXX;
			}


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
						_logger.LogError($"Error in SavePOTSResponse calling QuoteDB: {errorInfo } Return Code: {errorCode}");
						isSuccess = -1;
					}
				}
			}
			catch(Exception ex)
            {
				_logger.LogError($"Error in SavePOTSResponse calling QuoteDB:" + ex.ToString());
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

	}
}
