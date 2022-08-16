using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data.SqlClient;
using StandardAddress.Model;
using System.Data;
using Dapper;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using StandardAddressDataAccess.Configuration;

namespace StandardAddressDataAccess
{
	public class StandardAddressRepository
	{
		private DatabaseOptions _databaseOptions;
		private ILogger _logger;
		
        public StandardAddressRepository(IOptions<DatabaseOptions> databaseOptions, ILoggerFactory loggerFactory)
		{
            _databaseOptions = databaseOptions.Value;
            _logger = loggerFactory.CreateLogger<StandardAddressRepository>();
        }

		public async Task<int> SaveRequest(List<Address> addresses)
		{
			var p = new DynamicParameters();

			try
			{
				DataTable dtTableType = GetAddressRequestDataTable(ref addresses);


				using var cnn = new SqlConnection(_databaseOptions.QuotingSqlServerConnectionString);

				p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
				p.Add("@QuoteRequestLocationIDs", value: dtTableType.AsTableValuedParameter("[dbo].[IDs]"));
				p.Add("@RequestID", dbType: DbType.Int32, direction: ParameterDirection.InputOutput);

				p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@AppCorrelationID", value: "SaveQuoteRequest", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@ApplicationName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);

				p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
				p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

				await cnn.ExecuteAsync("Addresses.SaveStandardizationRequest", param: p, commandType: CommandType.StoredProcedure);

				//if (!string.IsNullOrEmpty(p.Get<dynamic>("@ErrInfo").ToString()))
				//	throw new Exception(p.Get<dynamic>("@ErrInfo").ToString());

				if (p.Get<dynamic>("@ReturnCode") != null)
				{
					int errorCode = p.Get<int>("@ReturnCode");
					if (errorCode != 0)
					{
						_logger.LogError($"Error in Addresses.SaveStandardizationRequest, Return Code: {errorCode}");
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
		public DataTable GetAddressRequestDataTable(ref List<Address> addresses)
		{
			DataTable dtTable = new DataTable("dbo.IDs");
			dtTable.Columns.Add("ID", typeof(int));


			foreach (var item in addresses)
			{
				DataRow drow = dtTable.NewRow();

				drow["ID"] = item.RecordID;
				dtTable.Rows.Add(drow);
			}

			return dtTable;
		}

		public async Task<bool> SaveResponse(List<StandardAddressResponse> addresses, int RequestID)
		{
			var p = new DynamicParameters();
			DataTable dtTableType = GetAddressReponseDataTable(addresses);

			using var cnn = new SqlConnection(_databaseOptions.QuotingSqlServerConnectionString);
			
			p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@StandardizationRequestID",RequestID, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@AddressData", value: dtTableType.AsTableValuedParameter("[Addresses].[AddressResponse]"));
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "SaveQuoteRequest", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ApplicationName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);

			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			await cnn.ExecuteAsync("Addresses.SaveStandardizationResponse", param: p, commandType: CommandType.StoredProcedure);

			//if ( !string.IsNullOrEmpty(p.Get<dynamic>("@ErrInfo").ToString()))
			//	throw new Exception(p.Get<dynamic>("@ErrInfo").ToString());

			if (p.Get<dynamic>("@ReturnCode") != null)
			{
				int errorCode = p.Get<int>("@ReturnCode");
				if (errorCode != 0)
				{
					_logger.LogError($"Error in Addresses.SaveStandardizationResponse, Return Code: {errorCode}");
					return false;
				}
			}


			return true;
		}

		public DataTable GetAddressReponseDataTable(List<StandardAddressResponse> addresses)
		{
			DataTable dtTable = CreateAddressReponseDataTable("Addresses.AddressResponse");

			foreach(var item in addresses)
            {
				DataRow drow = dtTable.NewRow();

				drow["QuoteRequestLocationId"] = item.RecordID;
				drow["ExternalAddressKey"] = item.MelissaAddressKey;
				drow["Address1"] = item.AddressLine1;
				drow["Address2"] = item.AddressLine2;
				drow["City"] = item.City;
				drow["State"] = item.State;
				drow["ZipCode"] = item.PostalCode;
				drow["Notes"] = item.Results;


				if (item.Results.Split(',').Any(c => c.StartsWith("AS")) ||
					item.Results.Split(',').Any(c => c.StartsWith("AE02")) ||
					item.Results.Split(',').Any(c => c.StartsWith("AE10"))
					)
				{
					drow["IsValidAddress"] = 1; //valid
				}
				else
					drow["IsValidAddress"] = 0;

				dtTable.Rows.Add(drow);
			}

			return dtTable;
		}
		public DataTable CreateAddressReponseDataTable(string tableTypeName)
		{

			DataTable dt = new DataTable(tableTypeName);
			dt.Columns.Add("QuoteRequestLocationId", typeof(int));  //int
			dt.Columns.Add("ExternalAddressKey", typeof(string));
			dt.Columns.Add("Address1", typeof(string));
			dt.Columns.Add("Address2", typeof(string));
			dt.Columns.Add("City", typeof(string));
			dt.Columns.Add("State", typeof(string));
			dt.Columns.Add("ZipCode", typeof(string));
			dt.Columns.Add("IsValidAddress", typeof(string));  //bit
			dt.Columns.Add("Notes", typeof(string));
			
			return dt;
		}

	}
}
