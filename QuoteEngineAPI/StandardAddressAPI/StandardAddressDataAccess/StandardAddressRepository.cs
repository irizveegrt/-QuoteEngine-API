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
using StandardAddressDataAccess;
using Elastic.Apm.Api;
using StandardAddressAPI.Models;
using Domain.Model;

namespace StandardAddressDataAccess
{
    /// <summary>
    /// The StandardAddressRepository class is responsible for interacting with the database to retrieve and manipulate standard address data from Melissa Data.
    /// </summary>
    public class StandardAddressRepository
    {
        /// <summary>
        /// Private instance of DatabaseOptions used to configure the database connection.
        /// </summary>
        private ServerConfiguration _databaseOptions;

        /// <summary>
        /// Private instance of ILogger used for logging.
        /// </summary>
        private ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the StandardAddressRepository class.
        /// </summary>
        /// <param name="databaseOptions">Provides the configurations for the database connection.</param>
        /// <param name="loggerFactory">Provides the logging mechanism for the repository.</param>
        public StandardAddressRepository(IOptions<ServerConfiguration> databaseOptions, ILoggerFactory loggerFactory)
        {
            _databaseOptions = databaseOptions.Value;
            _logger = loggerFactory.CreateLogger<StandardAddressRepository>();
        }

        /// <summary>
        /// This asynchronous method is used to save a list of addresses to a database using a stored procedure.
        /// </summary>
        /// <param name="addresses">A list of Address objects that are to be saved to the database.</param>
        /// <returns>
        /// An integer Task representing the RequestID if the operation is successful, -1 if the operation fails or if the ReturnCode from the stored procedure is not 0.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper's DynamicParameters to pass parameters to the stored procedure. It also uses a DataTable to pass a list of addresses to the stored procedure.
        /// The method logs an error message if the ReturnCode from the stored procedure is not 0 or if an exception is thrown.
        /// </remarks>
        /// <exception cref="Exception">Thrown when there is an error executing the stored procedure.</exception>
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

        /// <summary>
        /// This method is used to create a DataTable from a list of Address objects.
        /// </summary>
        /// <param name="addresses">A reference to a list of Address objects. The list is not modified by this method.</param>
        /// <returns>
        /// A DataTable object with a single column named "ID". Each row in the table corresponds to an Address object in the input list, 
        /// and the value in the "ID" column is the RecordID of the corresponding Address object.
        /// </returns>
        /// <remarks>
        /// The name of the DataTable is set to "dbo.IDs". This method does not check for null or invalid values in the RecordID property of the Address objects.
        /// </remarks>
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

        /// <summary>
        /// Asynchronously saves the response of standard addresses into the database.
        /// </summary>
        /// <param name="addresses">A list of standard address responses to be saved.</param>
        /// <param name="RequestID">The unique identifier of the request.</param>
		/// <param name="companyID">Company ID for Elastic Tracking</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a boolean value that indicates whether the save operation was successful.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure named "Addresses.SaveStandardizationResponse" in the database. It creates a new SQL connection using the connection string from the _databaseOptions object. 
        /// It also creates a DynamicParameters object to hold the parameters for the stored procedure. These parameters include the session ID, standardization request ID, address data, machine name, application correlation ID, application name, error information, and return code.
        /// The method then executes the stored procedure asynchronously. If the return code from the stored procedure is not zero, it logs an error message and returns false. Otherwise, it returns true.
        /// </remarks>
        public async Task<bool> SaveResponse(List<StandardAddressResponse> addresses, int RequestID, string companyID)
		{
			var p = new DynamicParameters();
			DataTable dtTableType = GetAddressReponseDataTable(addresses, companyID);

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
				var errorInfo = p.Get<dynamic>("@ErrInfo");
				if (errorCode != 0)
				{
					_logger.LogError($"Error in Addresses.SaveStandardizationResponse, Return Code: {errorCode} | {errorInfo}");
					return false;
				}
			}


			return true;
		}

        /// <summary>
        /// This method is used to convert a list of StandardAddressResponse objects into a DataTable.
        /// </summary>
        /// <param name="addresses">A list of StandardAddressResponse objects that need to be converted into a DataTable.</param>
		/// <param name="companyID">Company ID for Elastic Tracking</param>
        /// <returns>
        /// A DataTable that represents the list of StandardAddressResponse objects. Each row in the DataTable corresponds to a StandardAddressResponse object in the list.
        /// The columns in the DataTable are "QuoteRequestLocationId", "ExternalAddressKey", "Address1", "Address2", "City", "State", "ZipCode", "Notes", "ErrorMessage", and "IsValidAddress".
        /// The "IsValidAddress" column is set to 1 if the "Results" property of the StandardAddressResponse object starts with "AS", "AE02", or "AE10", otherwise it is set to 0.
        /// </returns>
        /// <remarks>
        /// The method first creates a new DataTable using the CreateAddressReponseDataTable method with "Addresses.AddressResponse" as the argument.
        /// Then, for each StandardAddressResponse object in the list, it creates a new DataRow, sets its columns to the properties of the StandardAddressResponse object, and adds it to the DataTable.
        /// The "ErrorMessage" column is set to the result of the GetResultCodeTranslated method with the "Results" property of the StandardAddressResponse object as the argument.
        /// </remarks>
        public DataTable GetAddressReponseDataTable(List<StandardAddressResponse> addresses, string companyID)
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
				drow["Country"] = item.CountryCode;
                drow["CountryName"] = item.CountryName;
                drow["Notes"] = item.Results;
				drow["ErrorMessage"] = GetResultCodeTranslated(item.Results);

                drow["HouseNumber"] = item.AddressHouseNumber;
                drow["StreetName"] = item.AddressStreetName;
                drow["StreetSuffix"] = item.AddressStreetSuffix;
                drow["SuiteName"] = item.AddressSuiteName;
                drow["SuiteNumber"] = item.AddressSuiteNumber;
                drow["Suite"] = item.Suite;
                drow["PreDirection"] = item.AddressPreDirection;
                drow["PostDirection"] = item.AddressPostDirection;
                drow["AddressExtras"] = item.AddressExtras;

                if (item.Results.Split(',').Any(c => c.StartsWith("AS")) ||
					item.Results.Split(',').Any(c => c.StartsWith("AE02")) ||
					item.Results.Split(',').Any(c => c.StartsWith("AE10"))
					)
				{
					drow["IsValidAddress"] = 1; //valid
					ISpan span = APM.getSpan("AddressInfo", "Address");
                    span.SetLabel("Company", companyID);
                    span.SetLabel("Address1", item.AddressLine1);
                    span.SetLabel("Address2", item.AddressLine2);
                    span.SetLabel("City", item.City);
                    span.SetLabel("State", item.State);
                    span.SetLabel("ZipCode", item.PostalCode);
                    span.SetLabel("Country", item.CountryCode);
                    span.SetLabel("CountryName", item.CountryName);
                    span.SetLabel("Latitude", item.Latitude);
                    span.SetLabel("Longitude", item.Longitude);
                    span.SetLabel("Address", $"{item.AddressLine1}{(!string.IsNullOrEmpty(item.AddressLine2) ? $" {item.AddressLine2} " : " ")}, {item.City}, {item.State} {item.PostalCode}");
					APM.endSpan(span);
                }
				else
					drow["IsValidAddress"] = 0;

				dtTable.Rows.Add(drow);
			}

			return dtTable;
		}

        /// <summary>
        /// This function creates a new DataTable with a specified name and predefined columns. The DataTable represents an address response, with each column representing a different attribute of the address.
        /// </summary>
        /// <param name="tableTypeName">The name to be assigned to the new DataTable.</param>
        /// <returns>A DataTable with the specified name and predefined columns.</returns>
        /// <remarks>
        /// The created DataTable has the following columns:
        /// - QuoteRequestLocationId: An integer column.
        /// - ExternalAddressKey: A string column.
        /// - Address1: A string column.
        /// - Address2: A string column.
        /// - City: A string column.
        /// - State: A string column.
        /// - ZipCode: A string column.
        /// - IsValidAddress: A string column. This column is intended to store boolean values as strings, where 'true' indicates a valid address and 'false' indicates an invalid address.
        /// - Notes: A string column.
        /// - ErrorMessage: A string column.
        /// </remarks>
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
            dt.Columns.Add("Country", typeof(string));
            dt.Columns.Add("CountryName", typeof(string));
            dt.Columns.Add("IsValidAddress", typeof(string));  //bit
			dt.Columns.Add("Notes", typeof(string));
			dt.Columns.Add("ErrorMessage", typeof(string));
            dt.Columns.Add("HouseNumber", typeof(string));
            dt.Columns.Add("StreetName", typeof(string));
            dt.Columns.Add("StreetSuffix", typeof(string));
            dt.Columns.Add("Suite", typeof(string));
            dt.Columns.Add("SuiteName", typeof(string));
            dt.Columns.Add("SuiteNumber", typeof(string));
            dt.Columns.Add("PreDirection", typeof(string));
            dt.Columns.Add("PostDirection", typeof(string));
            dt.Columns.Add("AddressExtras", typeof(string));

            return dt;
		}

        /// <summary>
        /// This static method is used to generate a dictionary of result codes and their corresponding descriptions.
        /// </summary>
        /// <returns>
        /// It returns a Dictionary of string keys and string values. The keys are result codes and the values are their corresponding descriptions.
        /// </returns>
        /// <remarks>
        /// The method initializes an empty dictionary and then adds a series of key-value pairs to it. The keys are result codes and the values are their corresponding descriptions. The result codes are grouped into four categories: AE, AC, AS, and SP. Each category has its own set of result codes and descriptions.
		/// The codes are from Melissa Data and can be found here: https://wiki.melissadata.com/index.php?title=Result_Code_Details#Personator_Consumer
        /// </remarks>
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

        /// <summary>
        /// Translates a given result code into a human-readable format.
        /// </summary>
        /// <param name="resultCode">A string containing the result code(s) to be translated. Multiple codes should be comma-separated.</param>
        /// <returns>
        /// A string containing the translated result code(s). If multiple codes were provided, the translated codes are returned as a comma-separated list.
        /// If the resultCode is empty or none of the codes could be translated, an empty string is returned.
        /// </returns>
        /// <remarks>
        /// This method uses the GetResultCodeList method to obtain a dictionary of result codes and their corresponding descriptions.
        /// Each code in the resultCode parameter is looked up in this dictionary. If a match is found, the code and its description are formatted into a string and added to a list.
        /// If no match is found, the code is ignored.
        /// Finally, the list of formatted codes is concatenated into a single string and returned.
        /// </remarks>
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
