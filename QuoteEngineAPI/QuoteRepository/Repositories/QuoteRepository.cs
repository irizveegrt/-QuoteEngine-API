using Dapper;
using DomainQE.Configuration;
using DomainQE.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SqlServer.Server;
using QE.Business.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace DomainQE.Repositories
{
    public class QuoteRepository
    {
		private DatabaseOptions _databaseOptions;
		private ILogger _logger;

		public QuoteRepository(IOptions<DatabaseOptions> databaseOptions, ILoggerFactory loggerFactory)
		{
			_databaseOptions = databaseOptions.Value;
			_logger = loggerFactory.CreateLogger<QuoteRepository>();
		}
		public async Task UpdateQuoteStatus(int quoteid, string status)
		{
			if (quoteid <= 0 || string.IsNullOrEmpty(status) )
			{
				_logger.LogError($"Error in UpdateQuoteStatus, invalid quote id or status.");
				return;
			}

			
			var p = new DynamicParameters();
			p.Add("@QuoteRequestId", value: quoteid, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@QuoteRequestStatus", value: status, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
			await cnn.ExecuteAsync("Quoting.Quote.UpdateQuoteRequestStatus", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@ReturnCode") != null)
			{
				int errorCode = p.Get<int>("@ReturnCode");
				string errorInfo = p.Get<string>("@ErrInfo");
				if (errorCode != 0)
				{
					_logger.LogError($"Error in Update Quote Status calling QuoteDB: {errorInfo } Return Code: {errorCode}");
				}
			}
			return;
		}
        public async Task<QuoteRequest> GetQuoteRequest(string quoteId)
		{
            using (var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString))
            {
                var query = string.Format(@"SELECT top 1 qr.[QuoteRequestID]
      ,qr.[QuoteRequestStatusID]
	  ,qr.[QuoteRequestSourceId]
      ,qr.[QuoteCustomerName]
      ,qr.[Notes]
      ,qr.[CreatedBy]
      ,qr.[CreatedDate]
      ,qr.[UpdatedDate]
      ,qr.[QuoteContactName]
      ,qr.[QuoteContactNumber]
      ,qr.[QuoteContactEmail]
      ,qr.[ExternalQuoteID]
      ,qr.[ExternalQuoteStatus]
	  ,qr.[Environment]
  FROM [Quoting].[Quote].[QuoteRequest] qr
  where qr.QuoteRequestID = @QuoteRequestID");

                var parameters = new { QuoteRequestID = quoteId };
                var quote = await cnn.QueryAsync<QuoteRequest>(query, parameters);

				return quote.FirstOrDefault();
            }
        }


        public async Task<List<QuoteRequestUI>> GetQuoteDetails()
		{
			using (var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString))
			{
				//var parameters = new { RecordId = recordID };
				var query = string.Format(@"SELECT qr.[QuoteRequestID]
      ,qr.[QuoteRequestStatusID]
	  ,rqs.QuoteRequestStatus
	  ,rqs2.QuoteRequestStatus as QuoteDetailStatus
      ,qr.[QuoteRequestSourceId]
      ,qr.[QuoteCustomerName]
      ,qr.[Notes]
      ,qr.[CreatedBy]
      ,qr.[CreatedDate]
      ,qr.[UpdatedDate]
      ,qr.[QuoteContactName]
      ,qr.[QuoteContactNumber]
      ,qr.[QuoteContactEmail]
      ,qr.[ExternalQuoteID]
      ,qr.[ExternalQuoteStatus]
	  ,qrl.[QuoteRequestLocationID]
      ,qrl.[LocationName]
      ,qrl.[LocationAddress]
      ,qrl.[City]
      ,qrl.[State]
      ,qrl.[ZipCode]
      ,qrl.[PhoneNumber]
      ,qrl.[Notes]
      ,qrl.[CreatedBy]
      ,qrl.[CreatedDate]
      ,qrl.[UpdatedDate]
	  [QuoteRequestLocationProductId]
      ,[QuoteLocationProductStatusId]
      ,[ProductFamily]
      ,[ProductType]
      ,[AccessType]
      ,[DownloadCircuitSpeedinMbps]
      ,[CircuitSpeedUnit]
      ,[IpQuantity]
      ,[IpType]
      ,[Term]
      ,qrlp.[CreatedBy]
      ,qrlp.[CreatedDate]
      ,qrlp.[UpdatedDate]
      ,[ExternalQuoteLocationProductID]
      ,[RouterRequested]
      ,[RouterPartNumber]
      ,[RouterModel]
      ,[UploadCircuitSpeedinMbps]
      ,[DisplaySpeed]
      ,[AccessType2]
  FROM [Quoting].[Quote].[QuoteRequest] qr
  join [Quoting].[Quote].[QuoteRequestLocation] qrl
  on qr.QuoteRequestID = qrl.QuoteRequestID
  join [Quoting].[Quote].[QuoteRequestLocationProduct] qrlp
  on qrl.QuoteRequestLocationID = qrlp.QuoteRequestLocationID
  join [Quoting].[Quote].[QuoteRequestStatus] rqs on qr.QuoteRequestStatusID = rqs.QuoteRequestStatusID
   join [Quoting].[Quote].[QuoteRequestStatus] rqs2 on qrlp.QuoteLocationProductStatusId  = rqs2.QuoteRequestStatusID
  where qr.CreatedDate >= DATEADD(day,-2, GETDATE())
  order by qr.QuoteRequestID desc");

				var quotes = await cnn.QueryAsync<QuoteRequestUIMap>(query); //, parameters);

				var quotesList = new List<QuoteRequestUI>();
				var exists = false;
				//map it back to heirarchy
				foreach (var quote in quotes)
				{
					//check if exists
					var qrui = quotesList.Find(f => f.quoteRequestID == quote.quoteRequestID.ToString());
					
					if (qrui == null)
					{
						qrui = new QuoteRequestUI()
						{
							quoteRequestID = quote.quoteRequestID.ToString(),
							ContactName = quote.QuoteContactName,
							CustomerName = quote.QuoteCustomerName,
							Email = quote.QuoteContactEmail,
							ExternalQuoteId = quote.ExternalQuoteId,
							phone = quote.QuoteContactNumber,
							QuoteRequestSourceId = quote.QuoteRequestSourceId,
							QuoteRequestStatus = quote.QuoteRequestStatus,
							CreatedBy = quote.CreatedBy,
							UpdatedDate = quote.UpdatedDate,
							CreatedDate = quote.CreatedDate
						};
						exists = false;
					}else
                    {
						exists = true;
                    }
					//add locations
					//check if exists
					var qrlui = qrui.Locations.Find(f => f.QuoteLocationID == quote.QuoteRequestLocationID);
					if (qrlui == null)
					{
						qrlui = new LocationUI()
						{
							QuoteRequestDetailStatus = quote.QuoteDetailStatus,
							Address = quote.LocationAddress,
							City = quote.City,
							QuoteLocationID = quote.QuoteRequestLocationID,
							Name = quote.LocationName,
							Notes = quote.Notes,
							State = quote.State,
							Status = quote.LocationStatus,
							Phone = quote.PhoneNumber,
							Zip = quote.ZipCode,
							CreatedBy = quote.LocationCreatedBy,
							UpdatedDate = quote.LocationUpdatedDate,
							CreatedDate = quote.LocationCreatedDate
						};
						qrui.Locations.Add(qrlui);
					}
					//add products
					//check if exists
					var qrlpui = qrlui.Products.Find(f => f.graniteQuoteLocationProductID == quote.graniteQuoteLocationProductID);
					if (qrlpui == null)
					{
						qrlpui = new ProductUI()
						{
							Status = quote.ProductStatus,
							graniteQuoteLocationProductID = quote.graniteQuoteLocationProductID,
							ProductFamily = quote.ProductFamily,
							ProductType = quote.ProductType,
							AccessType = quote.AccessType,
							AccessType2 = quote.AccessType2,
							IpBlock = quote.IpQuantity,
							IpType = quote.IpType,
							Term = quote.Term,
							RouterInfo = new RouterUI
							{
								RouterModelNumber = quote.RouterModel,
								RouterPartNumber = quote.RouterPartNum
							},
							CreatedBy = quote.ProductLocationCreatedBy,
							UpdatedDate = quote.ProductLocationUpdatedDate,
							CreatedDate = quote.ProductLocationCreatedDate
						};
						qrlui.Products.Add(qrlpui);
					}
					if(!exists) quotesList.Add(qrui);
					// end of loop on each record.
				}
			return quotesList.ToList();

			}
		}


		public async Task<List<QuoteRequestUI>> GetQuoteDetails(string quoteId)
		{
			using (var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString))
			{
				//var parameters = new { RecordId = recordID };
				var query = string.Format(@"SELECT qr.[QuoteRequestID]
      ,qr.[QuoteRequestStatusID]
	  ,rqs.QuoteRequestStatus
	  ,rqs2.QuoteRequestStatus as QuoteDetailStatus
      ,qr.[QuoteRequestSourceId]
      ,qr.[QuoteCustomerName]
      ,qr.[Notes]
      ,qr.[CreatedBy]
      ,qr.[CreatedDate]
      ,qr.[UpdatedDate]
      ,qr.[QuoteContactName]
      ,qr.[QuoteContactNumber]
      ,qr.[QuoteContactEmail]
      ,qr.[ExternalQuoteID]
      ,qr.[ExternalQuoteStatus]
	  ,qrl.[QuoteRequestLocationID]
      ,qrl.[LocationName]
      ,qrl.[LocationAddress]
      ,qrl.[City]
      ,qrl.[State]
      ,qrl.[ZipCode]
      ,qrl.[PhoneNumber]
      ,qrl.[Notes]
      ,qrl.[CreatedBy]
      ,qrl.[CreatedDate]
      ,qrl.[UpdatedDate]
	  ,[QuoteRequestLocationProductId]
      ,[QuoteLocationProductStatusId]
      ,[ProductFamily]
      ,[ProductType]
      ,[AccessType]
      ,[DownloadCircuitSpeedinMbps]
      ,[CircuitSpeedUnit]
      ,[IpQuantity]
      ,[IpType]
      ,[Term]
      ,qrlp.[CreatedBy]
      ,qrlp.[CreatedDate]
      ,qrlp.[UpdatedDate]
      ,[ExternalQuoteLocationProductID]
      ,[RouterRequested]
      ,[RouterPartNumber]
      ,[RouterModel]
      ,[UploadCircuitSpeedinMbps]
      ,[DisplaySpeed]
      ,[AccessType2]
  FROM [Quoting].[Quote].[QuoteRequest] qr
  join [Quoting].[Quote].[QuoteRequestLocation] qrl
  on qr.QuoteRequestID = qrl.QuoteRequestID
  join [Quoting].[Quote].[QuoteRequestLocationProduct] qrlp
  on qrl.QuoteRequestLocationID = qrlp.QuoteRequestLocationID
  join [Quoting].[Quote].[QuoteRequestStatus] rqs on qr.QuoteRequestStatusID = rqs.QuoteRequestStatusID
   join [Quoting].[Quote].[QuoteRequestStatus] rqs2 on qrlp.QuoteLocationProductStatusId  = rqs2.QuoteRequestStatusID
  where qr.CreatedDate >= DATEADD(day,-2, GETDATE())
  order by qr.QuoteRequestID desc");

				var quotes = await cnn.QueryAsync<QuoteRequestUIMap>(query); //, parameters);

				var quotesList = new List<QuoteRequestUI>();
				var exists = false;
				//map it back to heirarchy
				foreach (var quote in quotes)
				{
					//check if exists
					var qrui = quotesList.Find(f => f.quoteRequestID == quote.quoteRequestID.ToString());

					if (qrui == null)
					{
						qrui = new QuoteRequestUI()
						{
							quoteRequestID = quote.quoteRequestID.ToString(),
							ContactName = quote.QuoteContactName,
							CustomerName = quote.QuoteCustomerName,
							Email = quote.QuoteContactEmail,
							ExternalQuoteId = quote.ExternalQuoteId,
							phone = quote.QuoteContactNumber,
							QuoteRequestSourceId = quote.QuoteRequestSourceId,
							QuoteRequestStatus = quote.QuoteRequestStatus,
							CreatedBy = quote.CreatedBy,
							UpdatedDate = quote.UpdatedDate,
							CreatedDate = quote.CreatedDate
						};
						exists = false;
					}
					else
					{
						exists = true;
					}
					//add locations
					//check if exists
					var qrlui = qrui.Locations.Find(f => f.QuoteLocationID == quote.QuoteRequestLocationID);
					if (qrlui == null)
					{
						qrlui = new LocationUI()
						{
							QuoteRequestDetailStatus = quote.QuoteDetailStatus,
							Address = quote.LocationAddress,
							City = quote.City,
							QuoteLocationID = quote.QuoteRequestLocationID,
							Name = quote.LocationName,
							Notes = quote.Notes,
							State = quote.State,
							Status = quote.LocationStatus,
							Phone = quote.PhoneNumber,
							Zip = quote.ZipCode,
							CreatedBy = quote.LocationCreatedBy,
							UpdatedDate = quote.LocationUpdatedDate,
							CreatedDate = quote.LocationCreatedDate
						};
						qrui.Locations.Add(qrlui);
					}
					//add products
					//check if exists
					var qrlpui = qrlui.Products.Find(f => f.graniteQuoteLocationProductID == quote.graniteQuoteLocationProductID);
					if (qrlpui == null)
					{
						qrlpui = new ProductUI()
						{
							Status = quote.ProductStatus,
							graniteQuoteLocationProductID = quote.graniteQuoteLocationProductID,
							ProductFamily = quote.ProductFamily,
							ProductType = quote.ProductType,
							AccessType = quote.AccessType,
							AccessType2 = quote.AccessType2,
							IpBlock = quote.IpQuantity,
							IpType = quote.IpType,
							Term = quote.Term,
							RouterInfo = new RouterUI
							{
								RouterModelNumber = quote.RouterModel,
								RouterPartNumber = quote.RouterPartNum
							},
							CreatedBy = quote.ProductLocationCreatedBy,
							UpdatedDate = quote.ProductLocationUpdatedDate,
							CreatedDate = quote.ProductLocationCreatedDate
						};
						qrlui.Products.Add(qrlpui);
					}
					if (!exists) quotesList.Add(qrui);
					// end of loop on each record.
				}
				return quotesList.ToList();

			}
		}

		public async Task UpdateQuoteDetailStatus(int quoteid, string status)
		{
			if (quoteid <= 0 || string.IsNullOrEmpty(status))
			{
				_logger.LogError($"Error in UpdateQuoteStatus, invalid quote id or status.");
				return;
			}


			var p = new DynamicParameters();
			p.Add("@QuoteRequestLocationProductID", value: quoteid, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@QuoteRequestStatus", value: status, dbType: DbType.String, direction: ParameterDirection.Input);


			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
			await cnn.ExecuteAsync("Quoting.Quote.UpdateQuoteLocationProductStatus", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

			if (p.Get<dynamic>("@ReturnCode") != null)
			{
				int errorCode = p.Get<int>("@ReturnCode");
				string errorInfo = p.Get<string>("@ErrInfo");
				if (errorCode != 0)
				{
					_logger.LogError($"Error in Update Quote Detail Status calling QuoteDB: {errorInfo } Return Code: {errorCode}");
				}
			}

			return;
		}


		public async Task<(int, List<LocationDB>, int)> SaveQuoteRequest(QuoteRequest newQuote)
		{

			var dataTableLocation = new List<SqlDataRecord>();
			var dataTableProduct = new List<SqlDataRecord>();
			GetLocationAndProductTableParameter(newQuote, out dataTableLocation, out dataTableProduct);

			var p = new DynamicParameters();
			p.Add("@QuoteRequestId", value: null, dbType: DbType.Int32, direction: ParameterDirection.InputOutput);

			p.Add("@Locations", value: dataTableLocation.AsTableValuedParameter("[dbo].[QuoteLocations]"));
			p.Add("@Products", value: dataTableProduct.AsTableValuedParameter("[dbo].[QuoteLocationProducts]"));

            p.Add("@QuoteBusinessUnit", value: newQuote.businessUnit, dbType: DbType.String, direction: ParameterDirection.Input);

            p.Add("@ParentMacnum", value: newQuote.ParentMacnum, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@GrandParentMacnum", value: newQuote.GrandParentMacnum, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@SalesRepName", value: null, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@SolutionEngineerName", value: null, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@Notes", value: null, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@IsSpecialPricing", value: false, dbType: DbType.Boolean, direction: ParameterDirection.Input);

			p.Add("@ExternalQuoteID", value: newQuote.quoteRequestID, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@ExternalQuoteStatus", value: newQuote.quoteRequestStatus, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@UserEmail", value: newQuote.UserEmail, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@OpportunityName", value: string.Empty, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@QuoteCustomerName", value: newQuote.CustomerName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@QuoteContactName", value: newQuote.ContactName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@QuoteContactNumber", value: newQuote.phone, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@QuoteContactEmail", value: newQuote.Email, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@ExternalQuoteRequestNumber", value: newQuote.ExternalQRNumber, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@Environment", value: newQuote.Environment?? null, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
			var LocationList = await cnn.QueryAsync<LocationDB>("Quoting.Quote.SaveQuoteRequest", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

			int errorCode = 0;
			if (p.Get<dynamic>("@ReturnCode") != null)
			{
				errorCode = p.Get<int>("@ReturnCode");
				string errorInfo = p.Get<string>("@ErrInfo");
				if (errorCode != 0 && errorCode != 7)
				{
					_logger.LogError($"Error in SaveQuoteRequest calling QuoteDB: {errorInfo } Return Code: {errorCode}");
				}
				else if (errorCode == 7)
				{
					_logger.LogError($"Duplicate SaveQuoteRequest calling QuoteDB: {errorInfo } Return Code: {errorCode}");
				}
			}

			return (
				(p.Get<dynamic>("@QuoteRequestId") == null) ? 0 : p.Get<int>("@QuoteRequestId"),
				(LocationList == null ? null : LocationList.ToList()),
				(errorCode)
				);
		}

		//public async Task<(int, List<QuoteProductLocation>)> GetQuoteProductLocationsByQuoteLocationId(string recordID)
		//      {
		//	using (var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString))
		//          {
		//		var parameters = new { RecordId = recordID };
		//		var query = string.Format(@"select * from [Quoting].[Quote].[QuoteRequestLocationProduct]
		//		where QuoteRequestLocationId IN(
		//		select QuoteRequestLocationID from[Quoting].[Quote].[QuoteRequestLocation] where
		//		QuoteRequestID in (
		//		select QuoteRequestId from[Quoting].[Quote].[QuoteRequestLocationProduct] qlp
		//		join[Quoting].[Quote].[QuoteRequestLocation] qrp on qrp.QuoteRequestLocationID = qlp.QuoteRequestLocationID
		//		where qlp.QuoteRequestLocationID = @RecordId
		//		))");

		//		var productList =  await cnn.QueryAsync<QuoteProductLocation>(query, parameters);

		//		return (
		//		(productList == null ? 0 : productList.Count(),
		//		productList == null ? null : productList.ToList()
		//		));
		//	}
		//}

		private void GetLocationAndProductTableParameter(QuoteRequest req,out List<SqlDataRecord> dataTableLocation, out List<SqlDataRecord> dataTableProduct)
		{

			dataTableLocation = new List<SqlDataRecord>();
			dataTableProduct = new List<SqlDataRecord>();

			decimal downloadSpeedInMBPS;
			decimal uploadSpeedInMBPS;

			int counter = 0;
			SqlMetaData[] metaDataLocation =
			{
				new SqlMetaData("QuoteLocationID", SqlDbType.Int),
				new SqlMetaData("GroupName", SqlDbType.VarChar, 100),
				new SqlMetaData("LocationName", SqlDbType.VarChar, 150),
				new SqlMetaData("LocationAddress",SqlDbType.VarChar, 100),
				new SqlMetaData("City", SqlDbType.VarChar, 30),
				new SqlMetaData("State", SqlDbType.VarChar, 2),
				new SqlMetaData("ZipCode", SqlDbType.VarChar, 9),
				new SqlMetaData("BuildingApt", SqlDbType.VarChar, 25),
				new SqlMetaData("FloorSuite",SqlDbType.VarChar, 25),
				new SqlMetaData("PhoneNumber", SqlDbType.VarChar, 15),
				new SqlMetaData("GLCode", SqlDbType.VarChar, 25),
				new SqlMetaData("StoreNumber", SqlDbType.VarChar, 25),
				new SqlMetaData("MacNum", SqlDbType.VarChar, 8),
				new SqlMetaData("Notes",SqlDbType.VarChar, 255),
			};
			SqlMetaData[] metaDataProduct =
			{
				new SqlMetaData("QuoteLocationProductID", SqlDbType.Int),
				new SqlMetaData("QuoteLocationID", SqlDbType.Int),
				new SqlMetaData("graniteQuoteLocationProductID", SqlDbType.VarChar,86),
				new SqlMetaData("ProductFamily", SqlDbType.VarChar, 50),
				new SqlMetaData("ProductType", SqlDbType.VarChar, 50),
				new SqlMetaData("AccessType",SqlDbType.VarChar, 50),
				new SqlMetaData("AccessType2",SqlDbType.VarChar, 50),
				
				new SqlMetaData("DownloadCircuitSpeedInMbps", SqlDbType.Decimal,14,6),
				new SqlMetaData("UploadloadCircuitSpeedInMbps", SqlDbType.Decimal,14,6),
				new SqlMetaData("SpeedInDisplay", SqlDbType.VarChar, 25),

				new SqlMetaData("IpQuantity", SqlDbType.Int),
				new SqlMetaData("IpType", SqlDbType.VarChar, 20),
				new SqlMetaData("Term",SqlDbType.VarChar, 10),
				new SqlMetaData("IsRouterRequested",SqlDbType.Int),
				new SqlMetaData("RouterPartNumber",SqlDbType.VarChar, -1),
				new SqlMetaData("RouterModelNumber",SqlDbType.VarChar, 100),
				new SqlMetaData("ProductServiceLevelTier",SqlDbType.VarChar, 100),
				new SqlMetaData("ProductDesc",SqlDbType.VarChar, -1),
				new SqlMetaData("productVendor",SqlDbType.VarChar, 100),
				new SqlMetaData("productBillingType",SqlDbType.VarChar, 150),
				new SqlMetaData("ProductCodeDesc",SqlDbType.VarChar, 150),
				new SqlMetaData("IsSurcharge",SqlDbType.Bit),
				new SqlMetaData("ProductDetail1",SqlDbType.VarChar, 150),

                new SqlMetaData("SimCarrierName",SqlDbType.VarChar, 255),
                new SqlMetaData("ConversionType",SqlDbType.VarChar, 255),
                new SqlMetaData("MobilityPlan",SqlDbType.VarChar, 255),
                new SqlMetaData("MobilityDevice",SqlDbType.VarChar, 255),
                new SqlMetaData("SecondarySIM",SqlDbType.VarChar, 255),
                new SqlMetaData("secondarySIMCarrierName",SqlDbType.VarChar, 255),
                new SqlMetaData("OptionalServices",SqlDbType.VarChar, 500),
            };

			foreach (var location in req.quoteLocationProducts)
			{
                //Validate Location
                try
                {
                    if (location.quoteTelephone != null)
                    {

                        location.quoteTelephone = location.quoteTelephone == "0" ? null : location.quoteTelephone.Replace("-", "");
                        var npanxx = location.quoteTelephone?.Substring(0, 6);
                    }
                }
                catch (Exception ex)
                {
                    throw new ValidationException("Invalid Telephone number (npanxx length):" + location.quoteTelephone.ToString());
                }

                var record = new SqlDataRecord(metaDataLocation);

				record.SetValue(0, ++counter); //QuoteLocationID

				record.SetValue(2, location.quoteLocationName);
				record.SetValue(3, location.quoteAddress1);
				record.SetValue(4, location.quoteCity);
				record.SetValue(5, location.quoteState);
				record.SetValue(6, location.quoteZipCode);
				record.SetValue(7, location.quoteAddress2); //apt/bldg,floor(fl),suite(ste),unit,rm, dept
				record.SetValue(9, location.quoteTelephone);
				record.SetValue(10, location.quoteGLCode);
				record.SetValue(11, location.quoteLocationStoreNumber);
				//record.SetValue(13, location.Notes);
				dataTableLocation.Add(record);

				foreach (var product in location.graniteQuoteLocationProducts)
				{
					var recordP = new SqlDataRecord(metaDataProduct);
					var productSpeed = product.minSpeed;

					downloadSpeedInMBPS = 0;
					uploadSpeedInMBPS = 0;
					if (product.minSpeed != null)
					{
						try
						{


							var productSpeedNoSpace = product.minSpeed.ToUpper().Replace(" ", string.Empty).Trim();
							if (productSpeed.Contains('/')) //e.g 3M/512K
							{
								var noSpaceSpeedArray = productSpeedNoSpace.Split('/');

								var speedAndUnit = GetSpeedAndUnit(noSpaceSpeedArray[0]);
								downloadSpeedInMBPS = ConvertToMBPS(speedAndUnit.Item1, speedAndUnit.Item2);

								speedAndUnit = GetSpeedAndUnit(noSpaceSpeedArray[1]);
								uploadSpeedInMBPS = ConvertToMBPS(speedAndUnit.Item1, speedAndUnit.Item2);

							}
							else //Single speed e.g 1000MBPS 0r 1000M
							{
								var speedAndUnit = GetSpeedAndUnit(productSpeedNoSpace);
								if (speedAndUnit.Item2.Equals("GBPS") || speedAndUnit.Item2.Equals("G"))
									downloadSpeedInMBPS = uploadSpeedInMBPS = downloadSpeedInMBPS = ConvertToMBPS(speedAndUnit.Item1, speedAndUnit.Item2);
								else if (speedAndUnit.Item2.Equals("MBPS") || speedAndUnit.Item2.Equals("M")) // default as MBPS
									downloadSpeedInMBPS = uploadSpeedInMBPS = downloadSpeedInMBPS = ConvertToMBPS(speedAndUnit.Item1, speedAndUnit.Item2);
							}
						}
						catch (Exception)
						{
							throw new ValidationException("Invalid Speed format ");
						}
					}

                    // For VOC, speed is not Required but making zero here to prevent errors in from here where DownloadSpeed/UploadSpeed is checked.
                    if (product.productType.Equals("VOC", StringComparison.InvariantCultureIgnoreCase))
					{
						downloadSpeedInMBPS = uploadSpeedInMBPS = 0; 
						product.minSpeed = string.Empty;
					}
                    
					//Included Voip in ProductFamily
                        if (!String.IsNullOrEmpty(product.productType))
                    {
						List<string> VoipProductType = new List<string>() { "ePots", "Business SIP", "HPBX" };
						if (VoipProductType.Contains(product.productType,StringComparer.InvariantCultureIgnoreCase))
                        {
							product.productFamily = "VOIP";
                        }
                    }

					recordP.SetValue(1, counter); //QuoteLocationID
					recordP.SetValue(2, product.graniteQuoteLocationProductID);
					recordP.SetValue(3, product.productFamily);
					recordP.SetValue(4, product.productType);
					recordP.SetValue(5, product.accessType);
					recordP.SetValue(6, product.accessType2);


					recordP.SetValue(7, product.minSpeed == null ? null : downloadSpeedInMBPS);
					recordP.SetValue(8, product.minSpeed == null ? null : uploadSpeedInMBPS);
					recordP.SetValue(9, product.minSpeed == null ? null : product.minSpeed.ToUpper().Replace(" ", string.Empty).Trim());

					//else.g / 24 - 256 IP Addresses
					var _ipBlock = product.ipBlock == null ? null : product.ipBlock.Substring(product.ipBlock.IndexOf('-') + 1).Replace(" IP Addresses", "").Trim();

					recordP.SetValue(10, product.ipBlock == null ? null : Convert.ToInt32(_ipBlock));

					recordP.SetValue(11, product.ipType); //e.g static or dynamic

                    if (product.term == null)
                    {
                        if (product.productType.ToUpper() == "BROADBAND")
                            throw new ValidationException("Invalid Term as null. Please check one of the ProductType- Broadband ");
                        else
                            recordP.SetValue(12, null);
                    }
                    else if (product.term.ToLower().Contains("mtm"))
                        recordP.SetValue(12, product.term.ToUpper());
                    else
                    {
                        var _term = product.term.ToLower().Replace("years", "").Replace("year", "").Replace("yr", "");
                        var _term1 = GetSpeedAndUnit(product.term.Trim());
                        recordP.SetValue(12, _term);
                    }

                    if (product.RouterInfo != null && (!string.IsNullOrEmpty(product.RouterInfo.RouterPartNumber)))
					{
						//recordP.SetValue(13, product.IsRouterRequested == true ? 1 : 0);
						recordP.SetValue(13, 1);
						recordP.SetValue(14, product.RouterInfo.RouterPartNumber);
						recordP.SetValue(15, product.RouterInfo.RouterModelNumber);
					}
					else
						recordP.SetValue(13, 0);

					recordP.SetValue(16, product.serviceLevelTier);
					recordP.SetValue(17, product.productDesc);

					recordP.SetValue(18, product.productVendor);
					recordP.SetValue(19, product.productBillingType);
					recordP.SetValue(20, product.ProductCodeDesc);

					recordP.SetValue(21, product.isSurcharge);

					recordP.SetValue(22, product.ProductDetail); //ProductDetail1

					//MobilityData Info
					if (product.MobilityProduct != null)
					{
                        recordP.SetValue(24, product.MobilityProduct.ConversionType);

                        recordP.SetValue(26, product.MobilityProduct.MobilityDevice);


                        recordP.SetValue(23, product.MobilityProduct.SimCarrierName);
                        recordP.SetValue(25, product.MobilityProduct.MobilityPlan);

                        recordP.SetValue(27, product.MobilityProduct.MobilityPlan2);
                        recordP.SetValue(28, product.MobilityProduct.SecondarySIMCarrierName);


                        if (product.MobilityProduct.MobilityOptionServices != null)
						{
							var options = product.MobilityProduct.MobilityOptionServices;
							string strOptionalServices = string.Empty;
							List<string> optionsAndID = new();
							foreach ( var option in options)
							{
								optionsAndID.Add( string.Format("{0}||{1}",option.serviceDesc.ToString(),option.quoteOptionId?.ToString()) );
							}

                            strOptionalServices = string.Join(",", optionsAndID);

							recordP.SetValue(29, strOptionalServices);
						}
						
					}

                    dataTableProduct.Add(recordP);

				}
			}


		}

		Tuple<decimal, string> GetSpeedAndUnit(string valueNoSpace)
		{
			decimal num = 0;
			string unit = "";
			Regex reg = new Regex(@"([\d|\.]*)(\w*)");
			MatchCollection matches = reg.Matches(valueNoSpace);
			foreach (Match match in matches)
			{
				if (match.Success)
				{
					GroupCollection groups = match.Groups;
					num = decimal.Parse(groups[1].Value);
					unit = groups[2].Value.ToString();
					break;
				}
			}
			return Tuple.Create(num, unit);
			
		}

		decimal ConvertToMBPS(decimal speedValue, string unit)
        {
			if (new string[] { "GBPS", "G" }.Any(s => unit.ToUpper().Contains(s)))
			{
				return (speedValue * 1024); //1000);
			}
			else if (new string[] { "KBPS", "K" }.Any(s => unit.ToUpper().Contains(s)))
			{
				return (speedValue / 1024); //1000
			}
			else //if (new string[] { "MBPS", "M" }.Any(s => unit.Item2.Contains(s)))
			{
				return speedValue;
			}
		}

		#region GetQuote
		public async Task<IEnumerable<QuoteServicableDB>> GetQuoteService(Int32 quoteId)
		{

			List<QuoteServicableDB> _listQuoteProducts = new List<QuoteServicableDB>();
			var p = new DynamicParameters();

			p.Add("@QuoteRequestID", value: quoteId, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
			var results= await cnn.QueryAsync<dynamic>("Quoting.Quote.GetLocationProducts", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

            if (results != null)
            {
				foreach( var item in results)
                {
					var i = item.QuoteRequestID;

					QuoteServicableDB _msRequest = new QuoteServicableDB()
					{
						QuoteRequestID = item.QuoteRequestID,
						QuoteRequestStatus= item.QuoteRequestStatus,
						customerInfo = new customerInfo_DB() {
							company = item.QuoteCustomerName,
							contact = item.QuoteContactName,
							email = item.QuoteContactEmail,
							phone = item.QuoteContactNumber
						},
						QuoteBusinessUnit = item.QuoteBusinessUnit,

						location = new Models.Location_DB()
						{
							QuoteRequestLocationID = Convert.ToInt32(item.QuoteRequestLocationID),
							location_name = item.LocationName,
							npanxx = item.PhoneNumber != null ? item.PhoneNumber.ToString() : "",
							street = string.Concat(item.LocationAddress, item.BuildingApt, item.FloorSuite),
							city = item.City,
							state = item.State,
							zip = item.ZipCode
						},
						product = new Models.Product_DB()
						{
							QuoteRequestLocationProductId=item.QuoteRequestLocationProductId,
							QuoteLocationProductStatus = item.QuoteLocationProductStatus,
							ProductFamily = item.ProductFamily,
							ProductType= item.ProductType,
							AccessType= item.AccessType,
							//CircuitSpeed = item.CircuitSpeed.ToString(),
							Term= item.Term,
							IpQuantity = item.IpQuantity!=null?item.ToString(): "",
							IpType=item.IpType!=null? item.IpType.ToString():""
						}
						
						
					};


					//var sp = item.CircuitSpeed.ToString();// due to Decimal datatype

                    _listQuoteProducts.Add(_msRequest);
				}

				return _listQuoteProducts;
            }

			return null;

		}

		public async Task<IEnumerable<QuoteServicableDB>> GetQuoteServiceByLocation(Int32 quoteLocationId)
		{

			List<QuoteServicableDB> _listQuoteProducts = new List<QuoteServicableDB>();
			var p = new DynamicParameters();

			p.Add("@QuoteRequestLocationID", value: quoteLocationId, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
			var results = await cnn.QueryAsync<dynamic>("Quoting.Quote.GetLocationProductsByLocation", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

			if (results != null)
			{
				foreach (var item in results)
				{
					var i = item.QuoteRequestID;

					QuoteServicableDB _msRequest = new QuoteServicableDB()
					{
						QuoteRequestID = item.QuoteRequestID,
						QuoteRequestStatus = item.QuoteRequestStatus,
						customerInfo = new customerInfo_DB()
						{
							company = item.QuoteCustomerName,
							contact = item.QuoteContactName,
							email = item.QuoteContactEmail,
							phone = item.QuoteContactNumber
						},
						QuoteBusinessUnit = item.QuoteBusinessUnit,
						location = new Models.Location_DB()
						{
							QuoteRequestLocationID = Convert.ToInt32(item.QuoteRequestLocationID),
							location_name = item.LocationName,
							npanxx = item.PhoneNumber?.ToString(),
							street = item.StandardizedAddress1, //string.Concat(item.LocationAddress, item.BuildingApt, item.FloorSuite),
							city = item.StandardizedCity, //City,
							state = item.StandardizedState, //State,
							zip = item.StandardizedZipCode //item.ZipCode
						},
						product = new Models.Product_DB()
						{
							QuoteRequestLocationProductId = item.QuoteRequestLocationProductId,
							QuoteLocationProductStatus = item.QuoteLocationProductStatus,
							ProductFamily = item.ProductFamily,
							ProductType = item.ProductType,
							AccessType = item.AccessType,
							DownloadCircuitSpeedinMbps = item.DownloadCircuitSpeedinMbps?.ToString(),
							UploadCircuitSpeedinMbps = item.UploadCircuitSpeedinMbps?.ToString(),
							DisplaySpeed = item.DisplaySpeed,
							Term = item.Term,
							IpQuantity = item.IpQuantity != null ? item?.ToString() : "",
							IpType = item.IpType != null ? item.IpType?.ToString() : "",

                            ProductDesc = item.ProductDesc,
                            ProductBillingType = item.ProductBillingType,
                            ProductVendor = item.ProductVendor,
							ProductCodeDesc = item.ProductCodeDesc,
							ServiceLevelTier = item.ProductServiceLevelTier,
							
							ProductDetail = item.ProductDetail1,
							RouterRequested = item.RouterRequested.ToString(),
							RouterPartNumber = item.RouterPartNumber,
							RouterModel = item.RouterModel,

                            //MobilityInfo
                            SimCarrierName = item.SimCarrierName,
                            ConversionType = item.ConversionType,
                            MobilityPlan = item.MobilityPlan,
                            MobilityDevice = item.MobilityDevice,
                            SecondarySIM = item.SecondarySIM,
                            SecondarySIMCarrierName = item.SecondarySimCarrierName,
                            OptionalServices = item.OptionalServices,
                        }

						
					};

			
					_listQuoteProducts.Add(_msRequest);
				}

				return _listQuoteProducts;
			}

			return null;

		}


		public async Task<IEnumerable<QuoteServicableDB>> GetQuoteServiceByProductLocation(Int32 quoteLocationProductId)
		{

			List<QuoteServicableDB> _listQuoteProducts = new List<QuoteServicableDB>();
			var p = new DynamicParameters();

			p.Add("@QuoteRequestLocationProductID", value: quoteLocationProductId, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
			var results = await cnn.QueryAsync<dynamic>("Quoting.Quote.GetQuoteByLocationProductId", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

			if (results != null)
			{
				foreach (var item in results)
				{
					var i = item.QuoteRequestID;

					QuoteServicableDB _msRequest = new QuoteServicableDB()
					{
						QuoteRequestID = item.QuoteRequestID,
						QuoteRequestStatus = item.QuoteRequestStatus,
						customerInfo = new customerInfo_DB()
						{
							company = item.QuoteCustomerName,
							contact = item.QuoteContactName,
							email = item.QuoteContactEmail,
							phone = item.QuoteContactNumber
						},

						location = new Models.Location_DB()
						{
							QuoteRequestLocationID = Convert.ToInt32(item.QuoteRequestLocationID),
							location_name = item.LocationName,
							npanxx = item.PhoneNumber?.ToString(),
							street = string.Concat(item.LocationAddress, item.BuildingApt, item.FloorSuite),
							city = item.City,
							state = item.State,
							zip = item.ZipCode
						},
						product = new Models.Product_DB()
						{
							QuoteRequestLocationProductId = item.QuoteRequestLocationProductId,
							QuoteLocationProductStatus = item.QuoteLocationProductStatus,
							ProductFamily = item.ProductFamily,
							ProductType = item.ProductType,
							AccessType = item.AccessType,
							DownloadCircuitSpeedinMbps = item.DownloadCircuitSpeedinMbps?.ToString(),
							UploadCircuitSpeedinMbps = item.UploadCircuitSpeedinMbps?.ToString(),
							DisplaySpeed = item.DisplaySpeed,
							Term = item.Term,
							IpQuantity = item.IpQuantity != null ? item?.ToString() : "",
							IpType = item.IpType != null ? item.IpType?.ToString() : "",

							ProductDesc = item.ProductDesc,
							ProductBillingType = item.ProductBillingType,
							ProductVendor = item.ProductVendor,
							ProductCodeDesc = item.ProductCodeDesc,

							ProductDetail = item.ProductDetail1,
							RouterRequested = item.RouterRequested.ToString(),
							RouterPartNumber = item.RouterPartNumber,
							RouterModel = item.RouterModel,
						}


					};


					_listQuoteProducts.Add(_msRequest);
				}

				return _listQuoteProducts;
			}

			return null;

		}

		public async Task<IEnumerable<dynamic>> GetQuoteOutput(Int32 quoteId)
		{
			try {
				var p = new DynamicParameters();

				p.Add("@QuoteRequestID", value: quoteId, dbType: DbType.Int32, direction: ParameterDirection.Input);
				p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
				p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
				p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

				using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
				var results = await cnn.QueryAsync<dynamic>("Quote.GetA3QuoteOutput", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);
				return results;
			}
			catch (Exception ex) {
				_logger.LogError("GetQuoteOutput threw exception QuoteID: " + quoteId, ex); 
			}

			return null;
		}

		public async Task<string> GetQuoteRequestId(Int32 quoteId)
        {
			using (var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString))
			{
				var p = new DynamicParameters();
				p.Add("@QuoteRequestID", value: quoteId, dbType: DbType.Int32, direction: ParameterDirection.Input);

				var query = string.Format(@" SELECT [QuoteRequestID]
					FROM [Quoting].[Quote].[QuoteRequest]
					Where QuoteRequestID =  @QuoteRequestID
				");
				var QuoteId = await cnn.QueryAsync<int>(query, param: p, commandType: CommandType.Text, commandTimeout: 600);
				var QuoteIds = QuoteId.Count() > 0 ? QuoteId.ToList().ToArray() : null;
				return QuoteIds != null ? QuoteIds[0].ToString() : "";
			}
		}
		#endregion
	}
}
