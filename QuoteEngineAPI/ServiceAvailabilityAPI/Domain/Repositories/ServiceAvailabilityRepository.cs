using Dapper;
using Domain.Configuration;
using Domain.Model;
using Domain.SAModel;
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

namespace Domain.SARepositories
{
    public class ServiceAvailabilityRepository
    {
		private DatabaseOptions _databaseOptions;
		private ILogger _logger;

		public ServiceAvailabilityRepository(IOptions<DatabaseOptions> databaseOptions, ILoggerFactory loggerFactory)
		{
			_databaseOptions = databaseOptions.Value;
			_logger = loggerFactory.CreateLogger<ServiceAvailabilityRepository>();
		}

		public async Task<int> SaveServiceAvailabilityRequest(ServiceAvailabilityRequest newServiceAvailability, string stringconfig="", string rfqNumber="")
		{
			if (newServiceAvailability == null)
			{
				_logger.LogError($"Error in SaveServiceAvailabilityRequest, no request type present on ServiceAvailability submitted.");
				return 0;
			}

			var p = new DynamicParameters();

			p.Add("@RequestTypeID", value: newServiceAvailability.RequestTypeID, dbType: DbType.Int32, direction: ParameterDirection.Input); 
			
			p.Add("@QuoteRequestLocationProductIDs", GetIDsTableParameter(newServiceAvailability).AsTableValuedParameter("[dbo].[IDs]")); 

			p.Add("@RFQNumber", value: rfqNumber, dbType: DbType.String, direction: ParameterDirection.Input);
			
			p.Add("@configString", value: stringconfig, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@PartnerRequestID", value: null, dbType: DbType.Int32, direction: ParameterDirection.Output);
	
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SavePartnerRequest", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

			
			if (p.Get<dynamic>("@PartnerRequestID") == null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
			}


			return (p.Get<dynamic>("@PartnerRequestID") == null) ? 0 : p.Get<int>("@PartnerRequestID");

		}
		private List<SqlDataRecord> GetIDsTableParameter(ServiceAvailabilityRequest req)
		{

			var dataTable = new List<SqlDataRecord>();
			SqlMetaData[] metaData =
			{
				new SqlMetaData("ID", SqlDbType.Int)
			};

			var record = new SqlDataRecord(metaData);
			record.SetValue(0, req.QuoteRequestLocationProductID);
			dataTable.Add(record);


			return dataTable;
		}
		public async Task<int> SaveRFQEasyQuoteResponse(int partnerRequestID, long? rfqTrackNum, int? rfqId, string rfqNote,long? callRemaining, string errorMsg="")
		{
			if ( partnerRequestID==0 )
			{
				_logger.LogError($"Error in SaveRFQEasyQuoteResponse, no request type present on ServiceAvailability submitted.");
				return 0;
			}

			var p = new DynamicParameters();

			p.Add("@PartnerRequestID", value: partnerRequestID, dbType: DbType.Int32, direction: ParameterDirection.Input);
			
			if (!string.IsNullOrEmpty(errorMsg))
			{
				p.Add("@PartnerStatus", value: "Error", dbType: DbType.String, direction: ParameterDirection.Input);
				p.Add("@PartnerMessage", value: errorMsg, dbType: DbType.String, direction: ParameterDirection.Input);
			}
			else
            {
				p.Add("@PartnerStatus", value: "Completed", dbType: DbType.String, direction: ParameterDirection.Input);
			}
			p.Add("@RFQTrackingNumber", value: rfqTrackNum.ToString(), dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@RFQID", value: rfqId, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@RFQNotes", value: rfqNote, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@CallRemaining", value: callRemaining, dbType: DbType.Int64, direction: ParameterDirection.Input);

			p.Add("@PartnerResponseID", value: null, dbType: DbType.Int32, direction: ParameterDirection.Output);

			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SavePostRFQResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@PartnerResponseID") == null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
			}


			return (p.Get<dynamic>("@PartnerResponseID") == null) ? 0 : p.Get<int>("@PartnerResponseID");

		}
		public async Task<int> SaveAllQuoteDetailsPlusResponse(int partnerRequestID,int quoteLocationProductID,string rfqNumber, MSResponse quoteDetail, string errorMsg ="" )
		{
			if (partnerRequestID == 0 )
			{
				_logger.LogError($"Error in SaveAllQuoteDetailsPlusResponse, no request type present on ServiceAvailability submitted.");
				return 0;
			}

			var p = new DynamicParameters();

			p.Add("@PartnerRequestID", value: partnerRequestID, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@RFQNumber", value: rfqNumber, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@RFQNotes", value: "", dbType: DbType.String, direction: ParameterDirection.Input);
			
			if (string.IsNullOrEmpty(errorMsg))
			{	
				p.Add("@RFQStatus", value: "Completed", dbType: DbType.String, direction: ParameterDirection.Input);
				p.Add("@LocationProductData", GetDIADetailResponseParameter( quoteLocationProductID, quoteDetail, rfqNumber).AsTableValuedParameter("[Serviceability].[AllQuoteDetail]"));
			}
			else
            {
				p.Add("@RFQStatus", value: errorMsg== "No quotes returned."?"Completed":"Error", dbType: DbType.String, direction: ParameterDirection.Input);
				p.Add("@PartnerMessage", value: errorMsg, dbType: DbType.String, direction: ParameterDirection.Input);
			}
			p.Add("@ResponseID", value: null, dbType: DbType.Int32, direction: ParameterDirection.Output);
			
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			await cnn.QueryAsync("Serviceability.SaveAllQuoteDetailsResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ResponseID") == null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
			}


			return (p.Get<dynamic>("@ResponseID") == null) ? 0 : p.Get<int>("@ResponseID");

		}

		private List<SqlDataRecord> GetDIADetailResponseParameter(int quoteLocationProductID, MSResponse quoteDetail, string rfqNumber)
		{
            var dataTable = new List<SqlDataRecord>();

			try
			{


                SqlMetaData[] metaData =
                {
                    new SqlMetaData("RowID", SqlDbType.Int),
					new SqlMetaData("QuoteLocationProductID", SqlDbType.Int),
					new SqlMetaData("RFQNumber", SqlDbType.VarChar,100),
					new SqlMetaData("ProviderId", SqlDbType.Int),
					new SqlMetaData("TermMonths", SqlDbType.Int),
					new SqlMetaData("ProviderName", SqlDbType.VarChar,100),
                    new SqlMetaData("QuoteLocationId", SqlDbType.Int),
                    new SqlMetaData("ExternalQuoteId", SqlDbType.VarChar,255),
                    
					new SqlMetaData("LocationName", SqlDbType.VarChar,255),
                    new SqlMetaData("Npanxx", SqlDbType.VarChar,10),
                    new SqlMetaData("address", SqlDbType.VarChar,150),
                    new SqlMetaData("City", SqlDbType.VarChar,50),
                    new SqlMetaData("State", SqlDbType.VarChar,50),
                    new SqlMetaData("Zip", SqlDbType.VarChar,15),
                    new SqlMetaData("ReadFlag", SqlDbType.VarChar,1),
                    new SqlMetaData("LocationServiceStatus", SqlDbType.VarChar,10),
                    new SqlMetaData("LocationBecameReadyOn", SqlDbType.VarChar,200),

                    new SqlMetaData("ProductSku", SqlDbType.VarChar,255),
                    new SqlMetaData("ProductName", SqlDbType.VarChar,255),
                    new SqlMetaData("ProductClass", SqlDbType.VarChar,50),
					new SqlMetaData("ProductSubClass", SqlDbType.VarChar,50),
					new SqlMetaData("ProductGroup", SqlDbType.VarChar,50),
                    new SqlMetaData("ProductSubGroup", SqlDbType.VarChar,25),
                    new SqlMetaData("ProductType", SqlDbType.VarChar,25),
                    new SqlMetaData("ProductSubType", SqlDbType.VarChar,30),
                    new SqlMetaData("Distance", SqlDbType.VarChar,30),
                    new SqlMetaData("PerLocComments", SqlDbType.VarChar,100),
                    new SqlMetaData("AmountType", SqlDbType.VarChar,10),
                    new SqlMetaData("Instance", SqlDbType.VarChar,100),
                    new SqlMetaData("Market", SqlDbType.VarChar,100),
                    new SqlMetaData("SubMarket", SqlDbType.VarChar,100),

                    new SqlMetaData("DistMin", SqlDbType.Decimal,8,2),
                    new SqlMetaData("DistMax", SqlDbType.Decimal,8,2),
                    new SqlMetaData("UnitMin", SqlDbType.Decimal,8,2),
                    new SqlMetaData("UnitMax", SqlDbType.Decimal,8,2),

					new SqlMetaData("Quantity", SqlDbType.Int),
                    new SqlMetaData("Amount", SqlDbType.Decimal,8,2),
                    new SqlMetaData("Cost", SqlDbType.Decimal,8,2),
                    new SqlMetaData("Markup", SqlDbType.Decimal,8,2),
                    new SqlMetaData("Discount", SqlDbType.Decimal,18,2),
                    new SqlMetaData("Total", SqlDbType.Decimal,8,2),
                    new SqlMetaData("PromotionGroup", SqlDbType.VarChar,100),
                    new SqlMetaData("PromotionName", SqlDbType.VarChar,100),
                    new SqlMetaData("PromotionCode", SqlDbType.VarChar,100),

					//To Granite Transformation
					new SqlMetaData("GraniteProductFamily", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteProductType", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteProductDescription", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteProductGroup", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteProductDetail1", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteProductDetail2", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteProductDetail3", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteAccessType", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteVendor", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteSpeed", SqlDbType.VarChar,100),
					new SqlMetaData("GraniteSpeedUnit", SqlDbType.VarChar,100),

				};

				int Count = 0;
                foreach (var qd in quoteDetail.quotes)
				{	
					foreach (var pd in qd.providers)
					{	
						foreach (var loc in pd.locations)
						{	
							foreach (Sku sku in loc.skus)
							{
								SqlDataRecord record = new SqlDataRecord(metaData);
								record.SetValue(record.GetOrdinal("RowID"), ++Count);
								record.SetValue(record.GetOrdinal("QuoteLocationProductID"), quoteLocationProductID);
								record.SetValue(record.GetOrdinal("RFQNumber"), rfqNumber);

								record.SetValue(record.GetOrdinal("TermMonths"), qd.term_months);

								record.SetValue(record.GetOrdinal("ProviderId"), pd.provider_id);
								record.SetValue(record.GetOrdinal("ProviderName"), pd.provider_name);

								Location_Info _location_Info = loc.location_info;

								record.SetValue(record.GetOrdinal("LocationName"), _location_Info.location_name);
								record.SetValue(record.GetOrdinal("Npanxx"), _location_Info.npanxx);
								record.SetValue(record.GetOrdinal("address"), _location_Info.address);
								record.SetValue(record.GetOrdinal("City"), _location_Info.city);
								record.SetValue(record.GetOrdinal("State"), _location_Info.state);
								record.SetValue(record.GetOrdinal("Zip"), _location_Info.zip);
								//record.SetValue(record.GetOrdinal("ReadFlag"), _location_Info.read);
								record.SetValue(record.GetOrdinal("LocationServiceStatus"), _location_Info.service_status);
								record.SetValue(record.GetOrdinal("LocationBecameReadyOn"), _location_Info.became_ready_on);// Convert.ToDateTime(_location_Info.became_ready_on));

								Quote_Location_Info _quote_location_info = loc.quote_location_info;
								record.SetValue(record.GetOrdinal("QuoteLocationId"), _quote_location_info.quote_location_id);
								record.SetValue(record.GetOrdinal("ExternalQuoteId"), _quote_location_info.external_quote_id);
								record.SetValue(record.GetOrdinal("ReadFlag"), _quote_location_info.show);

								record.SetValue(record.GetOrdinal("ProductSku"), sku.sku);
								record.SetValue(record.GetOrdinal("ProductName"), sku.name);
								record.SetValue(record.GetOrdinal("ProductClass"), sku._class);
								record.SetValue(record.GetOrdinal("ProductSubClass"), sku.subclass);
								record.SetValue(record.GetOrdinal("ProductGroup"), sku.group);
								record.SetValue(record.GetOrdinal("ProductSubGroup"), sku.subgroup);
								record.SetValue(record.GetOrdinal("ProductType"), sku.type);
								record.SetValue(record.GetOrdinal("ProductSubType"), sku.subtype);
								record.SetValue(record.GetOrdinal("Distance"), sku.distance);
								record.SetValue(record.GetOrdinal("PerLocComments"), sku.per_loc_comments);
								record.SetValue(record.GetOrdinal("AmountType"), sku.amount_type);
								record.SetValue(record.GetOrdinal("Instance"), sku.instance);
								record.SetValue(record.GetOrdinal("Market"), sku.market);
								record.SetValue(record.GetOrdinal("SubMarket"), sku.submarket);

								record.SetValue(record.GetOrdinal("DistMin"), Convert.ToDecimal(sku.dist_min));
								record.SetValue(record.GetOrdinal("DistMax"), Convert.ToDecimal(sku.dist_max));
								record.SetValue(record.GetOrdinal("UnitMin"), Convert.ToDecimal(sku.unit_min));
								record.SetValue(record.GetOrdinal("UnitMax"), Convert.ToDecimal(sku.unit_max));
								
								record.SetValue(record.GetOrdinal("Quantity"), Convert.ToInt32( sku.qty));
								record.SetValue(record.GetOrdinal("Amount"), Convert.ToDecimal(sku.amount));
								record.SetValue(record.GetOrdinal("Cost"), Convert.ToDecimal(sku.cost));
								record.SetValue(record.GetOrdinal("Markup"), Convert.ToDecimal(sku.markup));
								record.SetValue(record.GetOrdinal("Discount"), Convert.ToDecimal(sku.discount));
								record.SetValue(record.GetOrdinal("Total"), Convert.ToDecimal(sku.total));
								record.SetValue(record.GetOrdinal("PromotionGroup"), sku.promotion_group);
								record.SetValue(record.GetOrdinal("PromotionName"), sku.promotion_code);
								record.SetValue(record.GetOrdinal("PromotionCode"), sku.promotion_code);

								//To Granite Transformation
								var strTransform = sku.subgroup.Split(" "); //e.g: "subgroup": "100M FastE",
								var strAccess = strTransform[0];  //e.g  exceptional:  "subgroup": "Standard"
								var strSpeed = string.Empty;

								if (strTransform.Length == 2)
								{
									strAccess = strTransform[1].Equals("DS1", StringComparison.OrdinalIgnoreCase) ? "T1"
									   : strTransform[1].Equals("ANY", StringComparison.OrdinalIgnoreCase) ? "ANY"
									   : strTransform[1].Equals("EOC", StringComparison.OrdinalIgnoreCase) ? "EOC"
									   : strTransform[1].Equals("EoFW", StringComparison.OrdinalIgnoreCase) ? "FW"
									   : strTransform[1].Equals("FASTE", StringComparison.OrdinalIgnoreCase) ? "FE"
									   : strTransform[1].Equals("GIGE", StringComparison.OrdinalIgnoreCase) ? "GE"
									   : strTransform[1].Equals("FIBPLS", StringComparison.OrdinalIgnoreCase) ? strTransform[1] //TBD 
									   : strTransform[1];

									strSpeed = strTransform[0].Replace("M", "");
								}
								else
									continue;  //skip todo : confirm with Boyan

								/* Pim Category - Doing at GetPIMSearchRecord_DIA()
								record.SetValue(record.GetOrdinal("GraniteProductFamily"),"ACCESS" );
								record.SetValue(record.GetOrdinal("GraniteProductType"), "SERVICE");
								record.SetValue(record.GetOrdinal("GraniteProductDescription"), "DIA");
								record.SetValue(record.GetOrdinal("GraniteProductGroup"),"LAYER 3" );

								record.SetValue(record.GetOrdinal("GraniteProductDetail1"),(sku.amount_type=="MRC"? "MONTHLY SERVICE" : "STATIC"));
								record.SetValue(record.GetOrdinal("GraniteProductDetail2"),null);
								record.SetValue(record.GetOrdinal("GraniteProductDetail3"), null);
								*/

								record.SetValue(record.GetOrdinal("GraniteAccessType"), strAccess);
								record.SetValue(record.GetOrdinal("GraniteVendor"), DoMapVendor(pd.provider_name));
								record.SetValue(record.GetOrdinal("GraniteSpeed"), strSpeed);
								record.SetValue(record.GetOrdinal("GraniteSpeedUnit"),"MBPS" ); //e.g 100M

								dataTable.Add(record);
							}
						}
					}

				}
			}
			catch (Exception e)
			{
				_logger.LogError($"Error in SaveAllQuoteDetailsPlusResponse " + e.Message);
			}


			return dataTable;
		}

		public string DoMapVendor(string providerName)
        {
			switch (providerName)
			{
				case string s when s.StartsWith("AT&T"):
					return "AT&T";

				case string s when s.StartsWith("Comcast"):
					return "Comcast";

				case string s when s.StartsWith("Cox"):
					return "Cox";

				case "Consolidated Legacy":
				case "FairPoint":
					return "Consolidated Communications";

				case string s when s.StartsWith("Frontier"):
					return "Frontier";

				case string s when s.StartsWith("CenturyLink"):
				case string x when x.StartsWith("Level 3"):
					return "Lumen";

				case string s when s.StartsWith("Verizon"):
					return "Verizon";

				case string s when s.StartsWith("Windstream"):
					return "Windstream";

				case string s when s.StartsWith("WOW"):
					return "WOW";
				
				default:
					return providerName;
			} 
        }
		public async Task<(int, List<PimSearch>)> GetServiceabilityResponse_inline(int partnerResponseID)
		{
			using (var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString))
			{
				var parameters = new { RecordId = partnerResponseID };
				var query = string.Format(@"select 
					partnerResponseLocationProductID [CallerQueryId], GraniteProductFamily [ProductFamily],
					GraniteProductType [ProductType], 'LAYER 3' [ProductGroup],
					'FE' [AccessType], 'MONTHLY SERVICE' [ProductDetail1],null [ProductDetail2], 
					'AireSpring' [VendorName], null [StateCode], null [CostLevelTier], 
					concat(TermMonth/12,' YR' ) [ContractTerm],
					(GraniteSpeed*1024) [DownloadSpeedInKbps] ,(GraniteSpeed*1024) [UploadSpeedInKbps]
					from  [Serviceability].[PartnerResponseLocationProductDetail]
					where PartnerResponseId = @RecordId
				");
                  

				var productList = await cnn.QueryAsync<PimSearch>(query, parameters);

				return 
				(productList == null ? 0 : productList.Count(),
				 productList == null ? null : productList.ToList()
				);
			}
		}
		/// <summary>
		/// Get Serviceability Response for PIM process
		/// </summary>
		/// <param name="partnerResponseID"></param>
		/// <returns></returns>
		public async Task<(int, IEnumerable<dynamic> resultSet, List<GraniteDefaultRateAndCost> resultGraniteRateSet )> GetServiceabilityResponse(int partnerResponseID)
		{

			var p = new DynamicParameters();

			p.Add("@PartnerResponseID", value: partnerResponseID, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
			//var results = await cnn.QueryAsync<dynamic>("InternalService.GetPIMDetailsByReponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);
			var results = await cnn.QueryMultipleAsync("InternalService.GetPIMDetailsByReponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

			var result1 = results.Read<dynamic>();
			var result2 = results.Read<GraniteDefaultRateAndCost>();
			return
				results==null ? (0, null,null) : (2, result1, result2.ToList());
               
        }

		#region PIM request-Response
		public DataTable GetIDsDataTable(ref List<int> Ids)
		{
			DataTable dtTable = new DataTable("dbo.IDs");
			dtTable.Columns.Add("ID", typeof(int));


			foreach (var item in Ids)
			{
				DataRow drow = dtTable.NewRow();

				drow["ID"] = item;
				dtTable.Rows.Add(drow);
			}

			return dtTable;
		}

		public async Task<int> SaveInternalServiceRequestDB(List<int> _Ids, int sourceType)
		{
			var p = new DynamicParameters();

			try
			{
				DataTable dtTableType = GetIDsDataTable(ref _Ids);


				using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);

				p.Add("@SessionID", dbType: DbType.Int32, direction: ParameterDirection.Input);
				p.Add("@PartnerResponseLocationProductID", value: dtTableType.AsTableValuedParameter("[dbo].[IDs]"));
				p.Add("@ServiceSourceID", sourceType, dbType: DbType.Int32, direction: ParameterDirection.Input);
				p.Add("@RequestID", dbType: DbType.Int32, direction: ParameterDirection.InputOutput);

				p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@AppCorrelationID", value: "SaveQuoteRequest", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@ApplicationName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);

				p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
				p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

				await cnn.ExecuteAsync("InternalService.SaveRequest", param: p, commandType: CommandType.StoredProcedure);

				//if (!string.IsNullOrEmpty(p.Get<dynamic>("@ErrInfo").ToString()))
				//	throw new Exception(p.Get<dynamic>("@ErrInfo").ToString());

				if (p.Get<dynamic>("@ReturnCode") != null)
				{
					var errInfo = p.Get<dynamic>("@ErrInfo");
					var errCode = p.Get<dynamic>("@ReturnCode");

					if (errInfo != null)
					{
						_logger.LogError($"Error in InternalService.SaveRequest, Return Code {errCode} Return Info: {errInfo}");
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

		public async Task<int> SaveInternalServiceResponseDB(int requestID, List<PimProduct> pimProducts,GraniteDefaultRateAndCost graniteDefaultRateAndCost, string errorMsg = "")
		{
			var p = new DynamicParameters();
			try
			{

				p.Add("@RequestID", value: requestID, dbType: DbType.Int32, direction: ParameterDirection.Input);



				if (string.IsNullOrEmpty(errorMsg))
				{
					p.Add("@ResponseStatus", value: "Completed", dbType: DbType.String, direction: ParameterDirection.Input);
					p.Add("@PIMDetails", GetPIMDetailResponseParameter(pimProducts, graniteDefaultRateAndCost).AsTableValuedParameter("[InternalService].[PIMDetails]"));
				}
				else
				{
					p.Add("@ResponseStatus", value: "Error", dbType: DbType.String, direction: ParameterDirection.Input);
					p.Add("@ResponseError", value: errorMsg, dbType: DbType.String, direction: ParameterDirection.Input);
				}
				p.Add("@ResponseID", value: null, dbType: DbType.Int32, direction: ParameterDirection.Output);

				p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
				p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

				using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
				await cnn.QueryAsync("InternalService.SavePIMResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


				if (p.Get<dynamic>("@ResponseID") == null)
				{
					var errInfo = p.Get<dynamic>("@ErrInfo");
					var errCode = p.Get<dynamic>("@ReturnCode");

					if (errInfo != null)
					{
						_logger.LogError($"Error in InternalServuce.SaveRequest, Return Code {errCode} Return Info: {errInfo}");
						return -1;
					}
				}
				
			}
			catch (Exception ex)
			{
				_logger.LogError($"Error in Addresses.SaveStandardizationRequest, Exception: {ex.Message}");
			}

			return (p.Get<dynamic>("@ResponseID") == null) ? 0 : p.Get<int>("@ResponseID");

		}

		private List<SqlDataRecord> GetPIMDetailResponseParameter(List<PimProduct> pimProducts, GraniteDefaultRateAndCost graniteDefaultRateAndCost)
		{
			var dataTable = new List<SqlDataRecord>();

			try
			{
				SqlMetaData[] metaData =
				{
					new SqlMetaData("HasError", SqlDbType.Bit),
						new SqlMetaData("RowError",  SqlDbType.VarChar,50),
						new SqlMetaData("PartnerResponseLocationProductID",  SqlDbType.Int),
						new SqlMetaData("Currency",  SqlDbType.VarChar,25),
						new SqlMetaData("Price",  SqlDbType.Decimal,8,2),
						new SqlMetaData("PimProductPricingID",  SqlDbType.Int),
						new SqlMetaData("ProductFamily",  SqlDbType.VarChar,256),
						new SqlMetaData("ProductType",  SqlDbType.VarChar,256),
						new SqlMetaData("AccessType",  SqlDbType.VarChar,256),
						new SqlMetaData("ProductGroup",  SqlDbType.VarChar,256),
						new SqlMetaData("ProductDesc",  SqlDbType.VarChar,256),
						new SqlMetaData("ProductDetail1",  SqlDbType.VarChar,256),
						new SqlMetaData("ProductDetail2",  SqlDbType.VarChar,256),
						new SqlMetaData("ProductDetail3",  SqlDbType.VarChar,256),
						new SqlMetaData("VendorName",  SqlDbType.VarChar,50),
						new SqlMetaData("StateCode",  SqlDbType.VarChar,3),
						new SqlMetaData("ProductCode",  SqlDbType.VarChar,50),
						new SqlMetaData("ProductAlias",  SqlDbType.VarChar,150),
						new SqlMetaData("Country",  SqlDbType.VarChar,10),
						new SqlMetaData("IpQuantity",  SqlDbType.Int),
						new SqlMetaData("DownloadSpeedInKbps",  SqlDbType.Decimal,20,2),
						new SqlMetaData("UploadSpeedInKbps",  SqlDbType.Decimal,20,2),
						new SqlMetaData("ContractTerm",  SqlDbType.VarChar,50),
						new SqlMetaData("ServiceLevelTier",  SqlDbType.VarChar,50),
						new SqlMetaData("CostLevelTier",  SqlDbType.VarChar,100),
						new SqlMetaData("VolumeTier",  SqlDbType.VarChar,50),
						new SqlMetaData("Market",  SqlDbType.VarChar,50),
						new SqlMetaData("DataPlan",  SqlDbType.VarChar,50),
						new SqlMetaData("RateGroup",  SqlDbType.VarChar,50),
						new SqlMetaData("UsageGroup",  SqlDbType.VarChar,50),
						new SqlMetaData("Fixed",  SqlDbType.VarChar,50),
						new SqlMetaData("Frequency",  SqlDbType.VarChar,50),

						new SqlMetaData("MappedPrice",  SqlDbType.Decimal,8,2),
						new SqlMetaData("MappedCost",  SqlDbType.Decimal,8,2),
				};

				foreach (PimProduct pp in pimProducts)
				{
					SqlDataRecord record = new SqlDataRecord(metaData);
					
					record.SetValue(record.GetOrdinal("HasError"), pp.hasErrors);
					record.SetValue(record.GetOrdinal("RowError"), pp.errors.Length>0?pp.errors[0].ToString():"");

					record.SetValue(record.GetOrdinal("PartnerResponseLocationProductID"), Convert.ToInt32( pp.callerQueryId.Split('-')[0]) );
					record.SetValue(record.GetOrdinal("Currency"), pp.currency);

					record.SetValue(record.GetOrdinal("Price"),Convert.ToDecimal( pp.price));
					record.SetValue(record.GetOrdinal("PimProductPricingID"), pp.pricingId);
					record.SetValue(record.GetOrdinal("ProductFamily"), string.IsNullOrEmpty(pp.productFamily) ? null : pp.productFamily);
					record.SetValue(record.GetOrdinal("ProductType"), string.IsNullOrEmpty(pp.productType) ? null : pp.productType);
					record.SetValue(record.GetOrdinal("AccessType"), string.IsNullOrEmpty(pp.accessType) ? null : pp.accessType);
					record.SetValue(record.GetOrdinal("ProductGroup"), string.IsNullOrEmpty(pp.productGroup) ? null : pp.productGroup);
					record.SetValue(record.GetOrdinal("ProductDesc"), string.IsNullOrEmpty(pp.productDesc) ? null : pp.productDesc);
					record.SetValue(record.GetOrdinal("ProductDetail1"), string.IsNullOrEmpty(pp.productDetail1)? null :  pp.productDetail1.Equals("N/A") ? null :pp.productDetail1);
					record.SetValue(record.GetOrdinal("ProductDetail2"), string.IsNullOrEmpty(pp.productDetail2) ? null : pp.productDetail2.Equals("N/A") ? null : pp.productDetail2);
					record.SetValue(record.GetOrdinal("ProductDetail3"), string.IsNullOrEmpty(pp.productDetail3) ? null : pp.productDetail3.Equals("N/A") ? null : pp.productDetail3);
					record.SetValue(record.GetOrdinal("VendorName"), string.IsNullOrEmpty(pp.vendorName) ? null: pp.vendorName);
					record.SetValue(record.GetOrdinal("StateCode"), string.IsNullOrEmpty(pp.stateCode) ? null : pp.stateCode.Equals("N/A")?null:pp.stateCode);
					record.SetValue(record.GetOrdinal("ProductCode"), string.IsNullOrEmpty(pp.productCode) ? null : pp.productCode);
					record.SetValue(record.GetOrdinal("ProductAlias"), string.IsNullOrEmpty(pp.productAlias) ? null : pp.productAlias);
					record.SetValue(record.GetOrdinal("Country"), string.IsNullOrEmpty(pp.country) ? null : pp.country);
					record.SetValue(record.GetOrdinal("IpQuantity"),pp.ipQuantity==null? null : Convert.ToInt32(pp.ipQuantity));
					record.SetValue(record.GetOrdinal("DownloadSpeedInKbps"),Convert.ToDecimal( pp.downloadSpeedInKbps));
					record.SetValue(record.GetOrdinal("UploadSpeedInKbps"), Convert.ToDecimal( pp.uploadSpeedInKbps));
					record.SetValue(record.GetOrdinal("ContractTerm"), string.IsNullOrEmpty(pp.contractTerm) ? null : pp.contractTerm);
					record.SetValue(record.GetOrdinal("ServiceLevelTier"), string.IsNullOrEmpty(pp.serviceLevelTier) ? null : pp.serviceLevelTier);
					record.SetValue(record.GetOrdinal("CostLevelTier"), string.IsNullOrEmpty(pp.costLevelTier) ? null : pp.costLevelTier);
					record.SetValue(record.GetOrdinal("VolumeTier"), string.IsNullOrEmpty(pp.volumeTier) ? null : pp.volumeTier);
					record.SetValue(record.GetOrdinal("Market"), string.IsNullOrEmpty(pp.market) ? null : pp.market);
					record.SetValue(record.GetOrdinal("DataPlan"), string.IsNullOrEmpty(pp.dataPlan) ? null : pp.dataPlan);
					record.SetValue(record.GetOrdinal("RateGroup"), string.IsNullOrEmpty(pp.rateGroup) ? null : pp.rateGroup);
					record.SetValue(record.GetOrdinal("UsageGroup"), string.IsNullOrEmpty(pp.usageGroup) ? null : pp.usageGroup);
					record.SetValue(record.GetOrdinal("Fixed"), string.IsNullOrEmpty(pp.Fixed) ? null : pp.Fixed);
					record.SetValue(record.GetOrdinal("Frequency"), string.IsNullOrEmpty(pp.frequency) ? null : pp.frequency);

					if (!string.IsNullOrEmpty(pp.productDetail2) && !pp.productDetail2.Equals("N/A") 
						&& pp.productDetail2.ToString().Equals("IP BLOCK")
						&& graniteDefaultRateAndCost != null)
					{
						record.SetValue(record.GetOrdinal("MappedPrice"), Convert.ToDecimal(graniteDefaultRateAndCost.Rate));
						record.SetValue(record.GetOrdinal("MappedCost"), Convert.ToDecimal(graniteDefaultRateAndCost.Cost));
					}

					dataTable.Add(record);
				}
			}

			catch (Exception e)
			{
				_logger.LogError($"Error in GetPIMDetailResponseParameter " + e.Message);
			}

			
			return dataTable;
		}

		public (List<PimSearch>, GraniteDefaultRateAndCost) GetPIMSearchRecord_DIA1(IEnumerable<dynamic> _searchList,ref List<GraniteDefaultRateAndCost> graniteDefaultRateAndCost)
		{
			List<PimSearch> listPimSearch = new List<PimSearch>();
			int countMrc = 0;
			foreach (var item in _searchList)
			{
				//string _statecode = string.IsNullOrEmpty(item.State) ? string.Empty : item.State;
				//_statecode = item.GraniteProductDescription.ToString().Equals("DIA") ? null : _statecode;

				//Product descp= "DIA" : 
				if (item.AmountType == "NRC")  //NRC Installation
				{
					listPimSearch.Add(
						new PimSearch()
						{
							CallerQueryId = item.PartnerResponseLocationProductID.ToString(),
							ProductFamily = "ACCESS",
							ProductType = "SERVICE",
							ProductGroup = "LAYER 3",
							AccessType = item.GraniteAccessType,
							ProductDetail1 = "SERVICE ACTIVATION",
							ProductCodeDesc = "ACTIVATION",
							ContractTerm = string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
						});

				}
				else if (item.AmountType == "MRC")
				{
					//1.Circuit
					listPimSearch.Add(
						new PimSearch()
						{
							CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
							ProductFamily = "ACCESS",
							ProductType = "SERVICE",
							ProductGroup = "LAYER 3",
							AccessType = item.GraniteAccessType,
							ProductDetail1 = "MONTHLY SERVICE",
							VendorName = item.GraniteVendor,
							ContractTerm = string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
							DownloadSpeedInKbps = (Convert.ToInt32(item.GraniteSpeed) * 1024),
							UploadSpeedInKbps = (Convert.ToInt32(item.GraniteSpeed) * 1024)

						});

					//2. DIA IP Block
					if (item.A3IpQuantity > 1)
					{
						listPimSearch.Add(
							new PimSearch()
							{
								CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
								ProductFamily = "ACCESS",
								ProductType = "FEATURE",
								ProductGroup = "LAYER 3",
								//AccessType = null 
								ProductDetail1 = "STATIC",
								ProductDetail2 = "IP BLOCK",
								ProductAlias = "WAN",
								VendorName = item.GraniteVendor,
								ContractTerm = string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
								IpQuantity = item.A3IpQuantity,
								//productcodedesctiption= /24 - 256 IP Addresses
							});
					}

					//3. Router/Equipment
					if (Convert.ToBoolean(item.RouterRequested))
					{
						listPimSearch.Add(
								new PimSearch()
								{
									CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
									ProductFamily = "ACCESS",
									ProductType = "EQUIPMENT",
									ProductGroup = "RENTAL",
									//AccessType = item.GraniteAccessType,
									ProductDesc = "UCPE",
									ProductDetail1 = "DEVICE", //ACCESSORY
									ProductCode= item.RouterPartNumber,//e.g "GFLEX-1500-8C16R"//,



								});
					}
				}



			}

			var IpQty = listPimSearch.Where(s => s.IpQuantity > 0).FirstOrDefault<PimSearch>().IpQuantity;
			GraniteDefaultRateAndCost selGraniteCost= graniteDefaultRateAndCost.Where(r => r.IPBlock.Contains(string.Format(" - {0} IP Addresses", IpQty))).FirstOrDefault();

			return (listPimSearch, selGraniteCost);
		}

		#endregion


	}
}
