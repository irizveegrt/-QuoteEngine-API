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
using Dapper;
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

		public async Task<IEnumerable<QuoteRequestUI>> GetQuoteDetails(DateTime? startDate, DateTime? endDate)
		{
			// get product status
			var statusList = await GetAllQuoteStatusList("Location Product Record");
			if(statusList != null)
            {
				statusList = statusList.ToList();
            }
            
			using (var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString))
			{
				//var parameters = new { RecordId = recordID };
				var query = string.Format(@"SELECT qr.[QuoteRequestID], qr.UserEmail, qr.[QuoteRequestStatusID], rqs.QuoteRequestStatus
										  ,qr.[QuoteRequestSourceId], qr.[QuoteCustomerName], qr.[Notes], qr.[CreatedBy], qr.[CreatedDate], qr.[UpdatedDate]
										  ,qr.[QuoteContactName], qr.[QuoteContactNumber], qr.[QuoteContactEmail], qr.[ExternalQuoteID], qr.[ExternalQuoteStatus]
										  ,qrl.[QuoteRequestLocationID], qrl.[LocationName], qrl.[LocationAddress], qrl.[City], qrl.[State], qrl.[ZipCode]
									      ,qrl.[PhoneNumber], qrl.[Notes], qrl.[CreatedBy], qrl.[CreatedDate], qrl.[UpdatedDate]
										  [QuoteRequestLocationProductId]
										  ,[QuoteLocationProductStatusId] as 'ProductStatusId'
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
									  FROM [Quoting].[Quote].[QuoteRequest] QR
									  JOIN [Quoting].[Quote].[QuoteRequestLocation] QRL ON QR.QuoteRequestID = QRL.QuoteRequestID
									  JOIN [Quoting].[Quote].[QuoteRequestLocationProduct] QRLP ON QRL.QuoteRequestLocationID = QRLP.QuoteRequestLocationID
									  JOIN [Quoting].[Quote].[QuoteRequestStatus] RQS on QR.QuoteRequestStatusID = RQS.QuoteRequestStatusID
									  WHERE QR.CreatedDate >= {0} {1}
									  ORDER BY QR.QuoteRequestID DESC",
									  (startDate.HasValue ? "'" + startDate.Value.ToShortDateString() + "'" : "DATEADD(day, -2, GETDATE()))"),
									  (endDate.HasValue ? " AND QR.CreatedDate <='" + endDate.Value.AddDays(1).ToShortDateString() + "'" : string.Empty));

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
							UserEmail = quote.UserEmail?.ToString(),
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

					var qrlui = qrui.Locations.Find(f => f.QuoteLocationID == quote.QuoteRequestLocationID);
					if (qrlui == null)
					{
						qrlui = new LocationUI()
						{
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

					var qrlpui = qrlui.Products.Find(f => f.graniteQuoteLocationProductID == quote.graniteQuoteLocationProductID);
					if (qrlpui == null)
					{
						qrlpui = new ProductUI()
						{
							Status = statusList?.ToList()?.Find(s => s.Key == quote.ProductStatusId).Value ?? "",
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

		public async Task<IEnumerable<KeyValuePair<int, string>>> GetAllQuoteStatusList(string statusTypeFilter = "Quote Request")
		{
			var dtos = new List<KeyValuePair<int, string>>();

			using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
			using (SqlCommand cmd = new SqlCommand("[Quote].[GetAllQuoteStatusList]", sqlConnection) { CommandType = CommandType.StoredProcedure })
			{
				cmd.Parameters.Add(new SqlParameter("SessionID", 0));
				cmd.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar, Size = 250 });
				cmd.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar, Size = 250 });
				cmd.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 250 });
				var errInfoOut = cmd.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
				var returnCodeOut = cmd.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = SqlDbType.Int, Direction = ParameterDirection.Output });

				await sqlConnection.OpenAsync();
				using (SqlDataReader sqlDataReader = await cmd.ExecuteReaderAsync())
				{
					while (await sqlDataReader.ReadAsync())
					{
						var id		   = sqlDataReader.GetInt32("QuoteRequestStatusID");
						var statusType = sqlDataReader.GetString("QuoteRequestStatusType");
						var status     = sqlDataReader.GetString("QuoteRequestStatus");

						if (string.IsNullOrWhiteSpace(statusTypeFilter) || statusTypeFilter == statusType)
							dtos.Add(new KeyValuePair<int, string>(id, status));
					}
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
