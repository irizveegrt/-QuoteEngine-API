#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.SqlServer.Server;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuoteEngineMonitor.Model;
#endregion

namespace QuoteEngineMonitor.Repository
{
	public class QuoteRepository
	{ 
		public QuoteRepository(ILogger<QuoteRepository> logger, IOptions<DatabaseOptions> databaseOptions)
		{
			_logger = logger; _databaseOptions = databaseOptions.Value;
		}

		public async Task<List<QuoteRequestUI>> GetQuoteDetails( )
		{
			var dtos = new List<QuoteRequestUI>(); var exists = false;

			using (var sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
			{
				//var parameters = new { RecordId = recordID };
				var query = string.Format(@"SELECT qr.[QuoteRequestID]
											,qr.[QuoteRequestStatusID]
											,rqs.QuoteRequestStatus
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
										where qr.CreatedDate >= DATEADD(day,-7, GETDATE())
										order by qr.QuoteRequestID desc");
				await sqlConnection.OpenAsync();
				using (SqlCommand sqlCommand = new SqlCommand(query, sqlConnection) { CommandType = CommandType.Text })
				{


					using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
					{


					}
					var quotesList = new List<QuoteRequestUI>();

					////map it back to heirarchy
					//foreach (var quote in quotes)
					//{
					//	//check if exists
					//	var qrui = quotesList.Find(f => f.quoteRequestID == quote.quoteRequestID.ToString());

					//	if (qrui == null)
					//	{
					//		qrui = new QuoteRequestUI()
					//		{
					//			quoteRequestID = quote.quoteRequestID.ToString(),
					//			ContactName = quote.QuoteContactName,
					//			CustomerName = quote.QuoteCustomerName,
					//			Email = quote.QuoteContactEmail,
					//			ExternalQuoteId = quote.ExternalQuoteId,
					//			phone = quote.QuoteContactNumber,
					//			QuoteRequestSourceId = quote.QuoteRequestSourceId,
					//			QuoteRequestStatus = quote.QuoteRequestStatus,
					//			CreatedBy = quote.CreatedBy,
					//			UpdatedDate = quote.UpdatedDate,
					//			CreatedDate = quote.CreatedDate
					//		};
					//		exists = false;
					//	}
					//	else
					//	{
					//		exists = true;
					//	}
					//	//add locations
					//	//check if exists
					//	var qrlui = qrui.Locations.Find(f => f.QuoteLocationID == quote.QuoteRequestLocationID);
					//	if (qrlui == null)
					//	{
					//		qrlui = new LocationUI()
					//		{
					//			Address = quote.LocationAddress,
					//			City = quote.City,
					//			QuoteLocationID = quote.QuoteRequestLocationID,
					//			Name = quote.LocationName,
					//			Notes = quote.Notes,
					//			State = quote.State,
					//			Status = quote.LocationStatus,
					//			Phone = quote.PhoneNumber,
					//			Zip = quote.ZipCode,
					//			CreatedBy = quote.LocationCreatedBy,
					//			UpdatedDate = quote.LocationUpdatedDate,
					//			CreatedDate = quote.LocationCreatedDate
					//		};
					//		qrui.Locations.Add(qrlui);
					//	}
					//	//add products
					//	//check if exists
					//	var qrlpui = qrlui.Products.Find(f => f.graniteQuoteLocationProductID == quote.graniteQuoteLocationProductID);
					//	if (qrlpui == null)
					//	{
					//		qrlpui = new ProductUI()
					//		{
					//			Status = quote.ProductStatus,
					//			graniteQuoteLocationProductID = quote.graniteQuoteLocationProductID,
					//			ProductFamily = quote.ProductFamily,
					//			ProductType = quote.ProductType,
					//			AccessType = quote.AccessType,
					//			AccessType2 = quote.AccessType2,
					//			IpBlock = quote.IpQuantity,
					//			IpType = quote.IpType,
					//			Term = quote.Term,
					//			RouterInfo = new RouterUI
					//			{
					//				RouterModelNumber = quote.RouterModel,
					//				RouterPartNumber = quote.RouterPartNum
					//			},
					//			CreatedBy = quote.ProductLocationCreatedBy,
					//			UpdatedDate = quote.ProductLocationUpdatedDate,
					//			CreatedDate = quote.ProductLocationCreatedDate
					//		};
					//		qrlui.Products.Add(qrlpui);
					//	}
					//	if (!exists) quotesList.Add(qrui);
					//	// end of loop on each record.
					//}
					//return quotesList.ToList();
				}
			}

			return dtos;
		}

		#region Fields
		private ILogger _logger;
		private readonly DatabaseOptions _databaseOptions;
		#endregion
	}
}
