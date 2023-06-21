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
				drow["ErrorMessage"] = GetResultCodeTranslated(item.Results);

                drow["HouseNumber"] = item.AddressHouseNumber;
                drow["StreetName"] = item.AddressStreetName;
                drow["StreetSuffix"] = item.AddressStreetSuffix;
                drow["SuiteName"] = item.AddressSuiteName;
                drow["SuiteNumber"] = item.AddressSuiteNumber;
                drow["PreDirection"] = item.AddressPreDirection;
                drow["PostDirection"] = item.AddressPostDirection;
                drow["AddressExtras"] = item.AddressExtras;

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
			dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("HouseNumber", typeof(string));
            dt.Columns.Add("StreetName", typeof(string));
            dt.Columns.Add("StreetSuffix", typeof(string));
            dt.Columns.Add("SuiteName", typeof(string));
            dt.Columns.Add("SuiteNumber", typeof(string));
            dt.Columns.Add("PreDirection", typeof(string));
            dt.Columns.Add("PostDirection", typeof(string));
            dt.Columns.Add("AddressExtras", typeof(string));

            return dt;
		}

		public static Dictionary<string, string> GetResultCodeList()
		{
			var AddressCodeDesp = new Dictionary<string, string>(){};

			//AE
			AddressCodeDesp.Add("AE01", "Postal Code Error/General Error");
			AddressCodeDesp.Add("AE02", "Unknown Street");
			AddressCodeDesp.Add("AE03", "Component Mismatch Error");
			AddressCodeDesp.Add("AE04", "Non-Deliverable Address");
			AddressCodeDesp.Add("AE05", "Multiple Match");
			AddressCodeDesp.Add("AE06", "Early Warning System");
			AddressCodeDesp.Add("AE07", "Missing Minimum Address");
			AddressCodeDesp.Add("AE08", "Sub Premise Number Invalid");
			AddressCodeDesp.Add("AE09", "Sub Premise Number Missing");
			AddressCodeDesp.Add("AE10", "Premise Number Invalid");
			AddressCodeDesp.Add("AE11", "Premise Number Missing");
			AddressCodeDesp.Add("AE12", "Box Number Invalid");
			AddressCodeDesp.Add("AE13", "Box Number Missing");
			AddressCodeDesp.Add("AE14", "PMB Number Missing");
			AddressCodeDesp.Add("AE15", "Demo Mode");
			AddressCodeDesp.Add("AE16", "Expired Database");
			AddressCodeDesp.Add("AE17", "Sub Premise Not Required (Deprecated - See AS23)");
			AddressCodeDesp.Add("AE19", "Find Suggestion Timeout");
			AddressCodeDesp.Add("AE20", "Find Suggestion Disabled");
			AddressCodeDesp.Add("AE21", "MAK Not Found");


			//AC
			AddressCodeDesp.Add("AC01", "Postal Code Change");
			AddressCodeDesp.Add("AC02", "Administrative Area Change");
			AddressCodeDesp.Add("AC03", "Locality Change");
			AddressCodeDesp.Add("AC04", "Alternate to Base Change");
			AddressCodeDesp.Add("AC05", "Alias Name Change");
			AddressCodeDesp.Add("AC06", "Address1/Address2 Swap");
			AddressCodeDesp.Add("AC07", "Address1 & Company Swapped");
			AddressCodeDesp.Add("AC08", "Plus4 Change");
			AddressCodeDesp.Add("AC09", "Dependent Locality Change");
			AddressCodeDesp.Add("AC10", "Thoroughfare Name Change");
			AddressCodeDesp.Add("AC11", "Thoroughfare Type Change");
			AddressCodeDesp.Add("AC12", "Thoroughfare Directional Change");
			AddressCodeDesp.Add("AC13", "Sub Premise Type Change");
			AddressCodeDesp.Add("AC14", "Sub Premise Number Change");
			AddressCodeDesp.Add("AC15", "Double Dependent Locality Change");
			AddressCodeDesp.Add("AC16", "SubAdministrative Area Change");
			AddressCodeDesp.Add("AC17", "SubNational Area Change");
			AddressCodeDesp.Add("AC18", "PO Box Change");
			AddressCodeDesp.Add("AC19", "Premise Type Change");
			AddressCodeDesp.Add("AC20", "House Number Change");
			AddressCodeDesp.Add("AC22", "Organization Change");


			//AS
			AddressCodeDesp.Add("AS01", "Valid Address");
			AddressCodeDesp.Add("AS02", "Street Only Match");
			AddressCodeDesp.Add("AS03", "Non USPS Address Match");
			AddressCodeDesp.Add("AS09", "Foreign Address");
			AddressCodeDesp.Add("AS10", "CMRA Address");
			AddressCodeDesp.Add("AS11", "PBSA Address");
			AddressCodeDesp.Add("AS12", "Moved to New Address");
			AddressCodeDesp.Add("AS13", "Address Updated By LACS");
			AddressCodeDesp.Add("AS14", "Suite Appended");
			AddressCodeDesp.Add("AS15", "Apartment Appended");
			AddressCodeDesp.Add("AS16", "Vacant Address");
			AddressCodeDesp.Add("AS17", "No USPS Mail Delivery");
			AddressCodeDesp.Add("AS18", "DPV Locked Out");
			AddressCodeDesp.Add("AS20", "Deliverable only by USPS");
			AddressCodeDesp.Add("AS22", "No Alternate Address Suggestion Found");
			AddressCodeDesp.Add("AS23", "Extraneous Information");
			AddressCodeDesp.Add("AS24", "USPS Door Not Accessible");

			//SP
			AddressCodeDesp.Add("SP01", "No Action");

			return AddressCodeDesp;
		}
		public static string GetResultCodeTranslated(string resultCode)
		{

			var AddressCodeDesp = GetResultCodeList();

			string[] resultCodeList = resultCode.Split(',');
			List<string> resultRtnCodeList = new();  // resultCode.Split(',');
			if (resultCodeList.Length > 0)
			{
				foreach (string code in resultCodeList)
				{
					string value = "";

					if (AddressCodeDesp.TryGetValue(code, out value))
					{
						//var codeUpdate = resultRtnCodeList.Where(s => s == code).FirstOrDefault();
						var codeUpdate = string.Format("{0}- {1}", code, value);

						resultRtnCodeList.Add(codeUpdate);

					}
					else
					{
						//do nothing
					}
				}

				return  resultRtnCodeList.Aggregate((a, b) => a + ", " + b);
			}


			return string.Empty;
		}
	}
}
