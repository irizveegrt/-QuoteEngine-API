using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Dapper;
using DomainQE.Configuration;
using DomainQE.Models;
using DomainQE.Models.SpecialPricing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SqlServer.Server;
using QE.Business.Entities;

namespace DomainQE.Repositories
{
    /// <summary>
    /// Represents the QuoteRepository class which is responsible for managing the quotes in the database.
    /// </summary>
    /// <remarks>
    /// The QuoteRepository class provides methods for adding, updating, deleting and retrieving quotes from the database.
    /// It uses the DatabaseOptions to configure the connection to the database and ILogger for logging.
    /// </remarks>
    public class QuoteRepository
    {
        /// <summary>
        /// Gets or sets the DatabaseOptions for the QuoteRepository.
        /// </summary>
        /// <value>
        /// The DatabaseOptions that contains the configurations for the database.
        /// </value>
        private DatabaseOptions _databaseOptions;

        /// <summary>
        /// Gets or sets the ILogger for the QuoteRepository.
        /// </summary>
        /// <value>
        /// The ILogger that is used for logging any information, warnings, or errors that occur during the execution of the program.
        /// </value>
        private ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="QuoteRepository"/> class.
        /// </summary>
        /// <param name="databaseOptions">Provides the configurations for the database.</param>
        /// <param name="loggerFactory">The factory that creates instances of <see cref="ILogger"/> class.</param>
        /// <remarks>
        /// This constructor is used to initialize the database options and logger for the QuoteRepository class.
        /// The database options are used to configure the connection to the database.
        /// The logger is used to log any information, warnings, or errors that occur during the execution of the program.
        /// </remarks>
        public QuoteRepository(
            IOptions<DatabaseOptions> databaseOptions,
            ILoggerFactory loggerFactory
        )
        {
            _databaseOptions = databaseOptions.Value;
            _logger = loggerFactory.CreateLogger<QuoteRepository>();
        }

        /// <summary>
        /// Asynchronously updates the status of a quote in the database.
        /// </summary>
        /// <param name="quoteid">The ID of the quote to be updated. This should be a positive integer.</param>
        /// <param name="status">The new status to be set for the quote. This should be a non-empty string.</param>
        /// <returns>
        /// This method does not return a value. It is an asynchronous operation that updates the status of a quote in the database.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure in the database. It first checks if the provided quote ID and status are valid.
        /// If they are not, it logs an error and returns without making any changes. If they are valid, it creates a new DynamicParameters object and adds the quote ID and status to it.
        /// It also adds some additional parameters that are required by the stored procedure. It then opens a new SQL connection and executes the stored procedure.
        /// After the stored procedure has been executed, it checks if there were any errors. If there were, it logs the error information and returns.
        /// </remarks>
        public async Task UpdateQuoteStatus(int quoteid, string status)
        {
            if (quoteid <= 0 || string.IsNullOrEmpty(status))
            {
                _logger.LogError($"Error in UpdateQuoteStatus, invalid quote id or status.");
                return;
            }

            var p = new DynamicParameters();
            p.Add(
                "@QuoteRequestId",
                value: quoteid,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@QuoteRequestStatus",
                value: status,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@AppCorrelationID",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@MachineName",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ErrInfo",
                dbType: DbType.String,
                size: 4000,
                direction: ParameterDirection.Output
            );
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
            await cnn.ExecuteAsync(
                "Quoting.Quote.UpdateQuoteRequestStatus",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ReturnCode") != null)
            {
                int errorCode = p.Get<int>("@ReturnCode");
                string errorInfo = p.Get<string>("@ErrInfo");
                if (errorCode != 0)
                {
                    _logger.LogError(
                        $"Error in Update Quote Status calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
            }
            return;
        }

        /// <summary>
        /// This method is used to get the quote request details from the database based on the provided quoteId.
        /// </summary>
        /// <param name="quoteId">The unique identifier for the quote request. This is used to fetch the corresponding quote request details from the database.</param>
        /// <returns>
        /// Returns a task that represents the asynchronous operation. The task result contains the QuoteRequest object that holds the details of the quote request.
        /// If no matching quote request is found, it returns null.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute the SQL query and map the result to a QuoteRequest object.
        /// The SQL connection is automatically closed when the using block is exited.
        /// </remarks>
        public async Task<QuoteRequest> GetQuoteRequest(string quoteId)
        {
            using (var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString))
            {
                var query = string.Format(
                    @"SELECT top 1 qr.[QuoteRequestID]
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
where qr.QuoteRequestID = @QuoteRequestID"
                );

                var p = new DynamicParameters();
                p.Add(
                    "@QuoteRequestID",
                    value: quoteId,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                var quote = await cnn.QueryAsync<QuoteRequest>(query, param: p);

                return quote.FirstOrDefault();
            }
        }

        /// <summary>
        /// This asynchronous method retrieves quote details from the database and maps them into a hierarchical structure.
        /// </summary>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a list of QuoteRequestUI objects.
        /// </returns>
        /// <remarks>
        /// This method connects to the database using a connection string stored in _databaseOptions.QuoteSqlServerConnectionString.
        /// It then executes a SQL query to retrieve quote details, including quote request, location, and product information.
        /// The results are mapped into a list of QuoteRequestUI objects, each of which contains a list of LocationUI objects,
        /// and each LocationUI object contains a list of ProductUI objects. This creates a hierarchical structure of the data.
        /// If a quote, location, or product already exists in the list, it is not added again, preventing duplicates.
        /// </remarks>
        public async Task<List<QuoteRequestUI>> GetQuoteDetails()
        {
            using (var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString))
            {
                //var parameters = new { RecordId = recordID };
                var query = string.Format(
                    @"SELECT qr.[QuoteRequestID]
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
  order by qr.QuoteRequestID desc"
                );

                var quotes = await cnn.QueryAsync<QuoteRequestUIMap>(query); //, parameters);

                var quotesList = new List<QuoteRequestUI>();
                var exists = false;
                //map it back to heirarchy
                foreach (var quote in quotes)
                {
                    //check if exists
                    var qrui = quotesList.Find(f =>
                        f.quoteRequestID == quote.quoteRequestID.ToString()
                    );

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
                            CreatedDate = quote.CreatedDate,
                        };
                        exists = false;
                    }
                    else
                    {
                        exists = true;
                    }
                    //add locations
                    //check if exists
                    var qrlui = qrui.Locations.Find(f =>
                        f.QuoteLocationID == quote.QuoteRequestLocationID
                    );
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
                            CreatedDate = quote.LocationCreatedDate,
                        };
                        qrui.Locations.Add(qrlui);
                    }
                    //add products
                    //check if exists
                    var qrlpui = qrlui.Products.Find(f =>
                        f.graniteQuoteLocationProductID == quote.graniteQuoteLocationProductID
                    );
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
                                RouterPartNumber = quote.RouterPartNum,
                            },
                            CreatedBy = quote.ProductLocationCreatedBy,
                            UpdatedDate = quote.ProductLocationUpdatedDate,
                            CreatedDate = quote.ProductLocationCreatedDate,
                        };
                        qrlui.Products.Add(qrlpui);
                    }
                    if (!exists)
                        quotesList.Add(qrui);
                    // end of loop on each record.
                }
                return quotesList.ToList();
            }
        }

        /// <summary>
        /// This asynchronous method retrieves quote details from the database using the provided quote ID.
        /// </summary>
        /// <param name="quoteId">The ID of the quote for which details are to be retrieved.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a list of QuoteRequestUI objects, each representing a quote request with its associated details.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a SQL query that retrieves quote details from multiple related tables in the database. The results are then mapped to a list of QuoteRequestUI objects.
        /// Each QuoteRequestUI object includes details about the quote request, its associated locations, and the products related to each location.
        /// The method checks for existing quote requests, locations, and products in the list before adding new ones to avoid duplicates.
        /// </remarks>
        public async Task<List<QuoteRequestUI>> GetQuoteDetails(string quoteId)
        {
            using (var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString))
            {
                //var parameters = new { RecordId = recordID };
                var query = string.Format(
                    @"SELECT qr.[QuoteRequestID]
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
  order by qr.QuoteRequestID desc"
                );

                var quotes = await cnn.QueryAsync<QuoteRequestUIMap>(query); //, parameters);

                var quotesList = new List<QuoteRequestUI>();
                var exists = false;
                //map it back to heirarchy
                foreach (var quote in quotes)
                {
                    //check if exists
                    var qrui = quotesList.Find(f =>
                        f.quoteRequestID == quote.quoteRequestID.ToString()
                    );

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
                            CreatedDate = quote.CreatedDate,
                        };
                        exists = false;
                    }
                    else
                    {
                        exists = true;
                    }
                    //add locations
                    //check if exists
                    var qrlui = qrui.Locations.Find(f =>
                        f.QuoteLocationID == quote.QuoteRequestLocationID
                    );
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
                            CreatedDate = quote.LocationCreatedDate,
                        };
                        qrui.Locations.Add(qrlui);
                    }
                    //add products
                    //check if exists
                    var qrlpui = qrlui.Products.Find(f =>
                        f.graniteQuoteLocationProductID == quote.graniteQuoteLocationProductID
                    );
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
                                RouterPartNumber = quote.RouterPartNum,
                            },
                            CreatedBy = quote.ProductLocationCreatedBy,
                            UpdatedDate = quote.ProductLocationUpdatedDate,
                            CreatedDate = quote.ProductLocationCreatedDate,
                        };
                        qrlui.Products.Add(qrlpui);
                    }
                    if (!exists)
                        quotesList.Add(qrui);
                    // end of loop on each record.
                }
                return quotesList.ToList();
            }
        }

        /// <summary>
        /// Asynchronously updates the status of a specific quote detail in the database.
        /// </summary>
        /// <param name="quoteRequestLocationProductID">The ID of the quote detail to be updated. This should be a positive integer.</param>
        /// <param name="status">The new status to be set for the quote detail. This should be a non-empty string.</param>
        /// <returns>
        /// This method does not return a value. If the operation is successful, the status of the quote detail in the database is updated.
        /// </returns>
        /// <remarks>
        /// This method uses the Dapper library to execute a stored procedure in the SQL Server database. The stored procedure is named "Quoting.Quote.UpdateQuoteLocationProductStatus".
        /// The method also logs any errors that occur during the execution of the stored procedure, including invalid parameters and database errors.
        /// </remarks>
        /// <exception>
        /// This method does not explicitly throw any exceptions. However, exceptions may be thrown by the Dapper library or the SQL Server database if there are issues with the database connection or the execution of the stored procedure.
        /// </exception>
        public async Task UpdateQuoteDetailStatus(int quoteRequestLocationProductID, string status)
        {
            if (quoteRequestLocationProductID <= 0 || string.IsNullOrEmpty(status))
            {
                _logger.LogError($"Error in UpdateQuoteStatus, invalid quote id or status.");
                return;
            }

            var p = new DynamicParameters();
            p.Add(
                "@QuoteRequestLocationProductID",
                value: quoteRequestLocationProductID,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@QuoteRequestStatus",
                value: status,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@AppCorrelationID",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@MachineName",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ErrInfo",
                dbType: DbType.String,
                size: 4000,
                direction: ParameterDirection.Output
            );
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
            await cnn.ExecuteAsync(
                "Quoting.Quote.UpdateQuoteLocationProductStatus",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ReturnCode") != null)
            {
                int errorCode = p.Get<int>("@ReturnCode");
                string errorInfo = p.Get<string>("@ErrInfo");
                if (errorCode != 0)
                {
                    _logger.LogError(
                        $"Error in Update Quote Detail Status calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
            }

            return;
        }

        /// <summary>
        /// Updates the status of a list of quote request location products in the database.
        /// </summary>
        /// <param name="quoteRequestLocationProductIDs">A list of IDs representing the quote request location products to be updated.</param>
        /// <param name="status">The new status to be applied to the quote request location products.</param>
        /// <remarks>
        /// This method updates the status of the specified quote request location products by calling a stored procedure in the database.
        /// It logs an error if the input parameters are invalid or if the stored procedure returns an error code.
        /// </remarks>
        public async Task UpdateQuoteDetailStatusList(
            List<int> quoteRequestLocationProductIDs,
            string status
        )
        {
            if (
                quoteRequestLocationProductIDs == null
                || quoteRequestLocationProductIDs.Count == 0
                || string.IsNullOrEmpty(status)
            )
            {
                _logger.LogError(
                    "Error in UpdateQuoteDetailStatusList, invalid quote id list or status."
                );
                return;
            }

            var p = new DynamicParameters();

            // Create a DataTable to pass as a table-valued parameter
            var dt = new DataTable();
            dt.Columns.Add("QuoteRequestLocationProductID", typeof(int));
            foreach (var id in quoteRequestLocationProductIDs)
            {
                dt.Rows.Add(id);
            }

            p.Add(
                "@QuoteRequestLocationProductIDList",
                dt.AsTableValuedParameter("dbo.QuoteRequestUpdateLocationProductIDs")
            );
            p.Add(
                "@QuoteRequestStatus",
                value: status,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@AppCorrelationID",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@MachineName",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ErrInfo",
                dbType: DbType.String,
                size: 4000,
                direction: ParameterDirection.Output
            );
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
            await cnn.ExecuteAsync(
                "Quote.UpdateQuoteLocationProductStatusList",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ReturnCode") != null)
            {
                int errorCode = p.Get<int>("@ReturnCode");
                string errorInfo = p.Get<string>("@ErrInfo");
                if (errorCode != 0)
                {
                    _logger.LogError(
                        $"Error in Update Quote Detail Status List calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
            }

            return;
        }

        /// <summary>
        /// Asynchronously saves a quote request to the database.
        /// </summary>
        /// <param name="newQuote">The quote request to be saved.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a tuple with three elements:
        /// - The ID of the saved quote request.
        /// - A list of location data associated with the quote request.
        /// - An error code indicating the result of the operation (0 for success, other values indicate specific errors).
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure that saves the quote request to the database.
        /// It also logs any errors that occur during the operation.
        /// </remarks>
        public async Task<(int, List<LocationDB>, int)> SaveQuoteRequest(QuoteRequest newQuote)
        {
            var dataTableLocation = new List<SqlDataRecord>();
            var dataTableProduct = new List<SqlDataRecord>();

            if (!Shared.IsA3OrDev(newQuote.CompanyID) && newQuote.OneIntake == true)
            {
                newQuote.OneIntake = false;
            }

            GetLocationAndProductTableParameter(
                newQuote,
                out dataTableLocation,
                out dataTableProduct
            );

            var p = new DynamicParameters();
            p.Add(
                "@QuoteRequestId",
                value: null,
                dbType: DbType.Int32,
                direction: ParameterDirection.InputOutput
            );

            p.Add(
                "@Locations",
                value: dataTableLocation.AsTableValuedParameter("[dbo].[QuoteLocations]")
            );
            p.Add(
                "@Products",
                value: dataTableProduct.AsTableValuedParameter("[dbo].[QuoteLocationProducts]")
            );

            p.Add(
                "@QuoteBusinessUnit",
                value: string.IsNullOrEmpty(newQuote.businessUnit)
                    ? "Standard"
                    : newQuote.businessUnit,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@ParentMacnum",
                value: newQuote.ParentMacnum,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@GrandParentMacnum",
                value: newQuote.GrandParentMacnum,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@SalesRepName",
                value: null,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@SolutionEngineerName",
                value: null,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@Notes",
                value: null,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@IsSpecialPricing",
                value: false,
                dbType: DbType.Boolean,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@OneIntake",
                value: newQuote.OneIntake,
                dbType: DbType.Boolean,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@ExternalQuoteID",
                value: newQuote.quoteRequestID,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ExternalQuoteStatus",
                value: newQuote.quoteRequestStatus,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@UserEmail",
                value: newQuote.UserEmail,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@OpportunityName",
                value: string.Empty,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@QuoteCustomerName",
                value: newQuote.CustomerName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@QuoteContactName",
                value: newQuote.ContactName,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@QuoteContactNumber",
                value: newQuote.phone,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@QuoteContactEmail",
                value: newQuote.Email,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@CompanyID",
                value: newQuote.CompanyID,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@SalesforceCompanyID",
                value: newQuote.SalesforceCompanyID,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@ExternalQuoteRequestNumber",
                value: newQuote.ExternalQRNumber,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@Environment",
                value: newQuote.Environment ?? null,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@CurrencyType",
                value: newQuote.currencyType.ToString(),
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@AddressValidation",
                value: newQuote.AddressValidation == true,
                dbType: DbType.Boolean,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@AppCorrelationID",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@MachineName",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ErrInfo",
                dbType: DbType.String,
                size: 4000,
                direction: ParameterDirection.Output
            );
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
            var LocationList = await cnn.QueryAsync<LocationDB>(
                "Quoting.Quote.SaveQuoteRequest",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            int errorCode = 0;
            if (p.Get<dynamic>("@ReturnCode") != null)
            {
                errorCode = p.Get<int>("@ReturnCode");
                string errorInfo = p.Get<string>("@ErrInfo");
                if (errorCode != 0 && errorCode != 7)
                {
                    _logger.LogError(
                        $"Error in SaveQuoteRequest calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
                else if (errorCode == 7)
                {
                    _logger.LogError(
                        $"Duplicate SaveQuoteRequest calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
            }

            return (
                (p.Get<dynamic>("@QuoteRequestId") == null) ? 0 : p.Get<int>("@QuoteRequestId"),
                (LocationList == null ? null : LocationList.ToList()),
                (errorCode)
            );
        }

        public async Task<bool> ValidateUpdateQuoteRequest(QuoteUpdate updateQuote)
        {
            bool result = false;
            var dataTableLocation = new List<SqlDataRecord>();
            var dataTableProduct = new List<SqlDataRecord>();
            GetUpdateLocationAndProductTableParameter(
                updateQuote,
                out dataTableLocation,
                out dataTableProduct
            );

            var p = new DynamicParameters();
            p.Add(
                "@QuoteRequestID",
                value: int.Parse(updateQuote.quoteRequestID),
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@QuoteRequestLocationIDs",
                value: dataTableLocation.AsTableValuedParameter(
                    "[dbo].[QuoteRequestUpdateLocationIDs]"
                )
            );
            p.Add(
                "@QuoteRequestLocationProductIDs",
                value: dataTableProduct.AsTableValuedParameter(
                    "[dbo].[QuoteRequestUpdateLocationProductIDs]"
                )
            );

            p.Add(
                "@AppCorrelationID",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ErrInfo",
                dbType: DbType.String,
                size: 4000,
                direction: ParameterDirection.Output
            );
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
            var isValid = await cnn.QueryAsync<bool>(
                "Quoting.Quote.ValidateQuoteRequestUpdate",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            int errorCode = 0;
            if (p.Get<dynamic>("@ReturnCode") != null)
            {
                errorCode = p.Get<int>("@ReturnCode");
                string errorInfo = p.Get<string>("@ErrInfo");
                if (errorCode != 0 && errorCode != 7)
                {
                    _logger.LogError(
                        $"Error in ValidateQuoteRequestUpdate calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
                else if (errorCode == 7)
                {
                    _logger.LogError(
                        $"Duplicate ValidateQuoteRequestUpdate calling QuoteDB: {errorInfo} Return Code: {errorCode}"
                    );
                }
            }
            else
            {
                if (isValid.Count() > 0)
                {
                    result = isValid.FirstOrDefault();
                }
            }

            return result;
        }

        private void GetUpdateLocationAndProductTableParameter(
            QuoteUpdate upd,
            out List<SqlDataRecord> dataTableLocation,
            out List<SqlDataRecord> dataTableProduct
        )
        {
            dataTableLocation = new List<SqlDataRecord>();
            dataTableProduct = new List<SqlDataRecord>();

            SqlMetaData[] locationIDs =
            {
                new SqlMetaData("QuoteRequestLocationID", SqlDbType.Int),
            };
            SqlMetaData[] locationProductIDs =
            {
                new SqlMetaData("QuoteRequestLocationProductID", SqlDbType.Int),
            };

            foreach (var location in upd.quoteLocationProducts)
            {
                if (int.TryParse(location.quoteLocationID, out int locationID))
                {
                    var locationRecord = new SqlDataRecord(locationIDs);
                    locationRecord.SetValue(0, locationID);
                    dataTableLocation.Add(locationRecord);

                    foreach (var locationProduct in location.graniteQuoteLocationProducts)
                    {
                        if (
                            int.TryParse(
                                locationProduct.graniteQuoteLocationProductID,
                                out int productID
                            )
                        )
                        {
                            var productRecord = new SqlDataRecord(locationProductIDs);
                            productRecord.SetValue(0, productID);
                            dataTableProduct.Add(productRecord);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// This method is used to get the location and product table parameters from a quote request.
        /// </summary>
        /// <param name="req">The quote request object from which the location and product table parameters are to be extracted.</param>
        /// <param name="dataTableLocation">The output parameter that will hold the list of SQL data records for the location table.</param>
        /// <param name="dataTableProduct">The output parameter that will hold the list of SQL data records for the product table.</param>
        /// <remarks>
        /// This method first initializes the output parameters as new lists of SQL data records. It then defines the metadata for the location and product tables.
        /// It then iterates over each location in the quote request, validates the telephone number, and creates a new SQL data record for the location.
        /// It then iterates over each product in the location, validates the product speed, and creates a new SQL data record for the product.
        /// The method then adds the location and product records to their respective data tables.
        /// </remarks>
        /// <exception cref="ValidationException">Thrown when the telephone number or product speed is invalid.</exception>
        private void GetLocationAndProductTableParameter(
            QuoteRequest req,
            out List<SqlDataRecord> dataTableLocation,
            out List<SqlDataRecord> dataTableProduct
        )
        {
            dataTableLocation = new List<SqlDataRecord>();
            dataTableProduct = new List<SqlDataRecord>();

            decimal downloadSpeedInMBPS;
            decimal uploadSpeedInMBPS;

            int counter = 0;

            SqlMetaData[] metaDataLocation =
            {
                new SqlMetaData("QuoteLocationID", SqlDbType.Int), // 0
                new SqlMetaData("GroupName", SqlDbType.VarChar, 100), // 1
                new SqlMetaData("LocationName", SqlDbType.VarChar, 150), // 2
                new SqlMetaData("LocationAddress", SqlDbType.VarChar, 100), // 3
                new SqlMetaData("City", SqlDbType.VarChar, 30), // 4
                new SqlMetaData("State", SqlDbType.VarChar, 2), // 5
                new SqlMetaData("ZipCode", SqlDbType.VarChar, 9), // 6
                new SqlMetaData("BuildingApt", SqlDbType.VarChar, 25), // 7
                new SqlMetaData("FloorSuite", SqlDbType.VarChar, 25), // 8
                new SqlMetaData("PhoneNumber", SqlDbType.VarChar, 15), // 9
                new SqlMetaData("GLCode", SqlDbType.VarChar, 25), // 10
                new SqlMetaData("StoreNumber", SqlDbType.VarChar, 25), // 11
                new SqlMetaData("MacNum", SqlDbType.VarChar, 8), // 12
                new SqlMetaData("Notes", SqlDbType.VarChar, 255), // 13
                new SqlMetaData(
                    "GridConfirmed",
                    SqlDbType.Bit
                ) // 14
                ,
            };
            SqlMetaData[] metaDataProduct =
            {
                new SqlMetaData("QuoteLocationProductID", SqlDbType.Int), // 0
                new SqlMetaData("QuoteLocationID", SqlDbType.Int), // 1
                new SqlMetaData("graniteQuoteLocationProductID", SqlDbType.VarChar, 86), // 2
                new SqlMetaData("ProductFamily", SqlDbType.VarChar, 50), // 3
                new SqlMetaData("ProductType", SqlDbType.VarChar, 50), // 4
                new SqlMetaData("AccessType", SqlDbType.VarChar, 50), // 5
                new SqlMetaData("AccessType2", SqlDbType.VarChar, 50), // 6
                new SqlMetaData("DownloadCircuitSpeedInMbps", SqlDbType.Decimal, 14, 6), // 7
                new SqlMetaData("UploadloadCircuitSpeedInMbps", SqlDbType.Decimal, 14, 6), // 8
                new SqlMetaData("SpeedInDisplay", SqlDbType.VarChar, 25), // 9
                new SqlMetaData("IpQuantity", SqlDbType.Int), // 10
                new SqlMetaData("IpType", SqlDbType.VarChar, 20), // 11
                new SqlMetaData("Term", SqlDbType.VarChar, 10), // 12
                new SqlMetaData("IsRouterRequested", SqlDbType.Int), // 13
                new SqlMetaData("RouterPartNumber", SqlDbType.VarChar, -1), // 14
                new SqlMetaData("RouterModelNumber", SqlDbType.VarChar, 100), // 15
                new SqlMetaData("ProductServiceLevelTier", SqlDbType.VarChar, 100), // 16
                new SqlMetaData("ProductDesc", SqlDbType.VarChar, -1), // 17
                new SqlMetaData("productVendor", SqlDbType.VarChar, 100), // 18
                new SqlMetaData("productBillingType", SqlDbType.VarChar, 150), // 19
                new SqlMetaData("ProductCodeDesc", SqlDbType.VarChar, 150), // 20
                new SqlMetaData("IsSurcharge", SqlDbType.Bit), // 21
                new SqlMetaData("ProductDetail1", SqlDbType.VarChar, 150), // 22
                new SqlMetaData("MobilityDevice", SqlDbType.VarChar, 255), // 23
                new SqlMetaData("MobilityDeviceProductDesc", SqlDbType.VarChar, 255), // 24
                new SqlMetaData("MobilityDeviceGroupDesc", SqlDbType.VarChar, 255), // 25
                new SqlMetaData("MobilityPrimaryDataPlan", SqlDbType.VarChar, 255), // 26
                new SqlMetaData("MobilityPrimaryPlanType", SqlDbType.VarChar, 255), // 27
                new SqlMetaData("MobilityPrimaryDataPlanVendor", SqlDbType.VarChar, 255), // 28
                new SqlMetaData("MobilityPrimaryCompatibleServiceProviderName", SqlDbType.VarChar, 255), // 29
                new SqlMetaData("MobilityPrimaryDataPlanProductCodeDesc", SqlDbType.VarChar, 255), // 30
                new SqlMetaData("MobilityPrimaryDataPlanAlias", SqlDbType.VarChar, 255), // 31
                new SqlMetaData("MobilityPrimaryProductDesc", SqlDbType.VarChar, 255), // 32
                new SqlMetaData("SimCarrierName", SqlDbType.VarChar, 255), // 33
                new SqlMetaData("MobilityPlan", SqlDbType.VarChar, 255), // 34
                new SqlMetaData("MobilitySecondaryDataPlan", SqlDbType.VarChar, 255), // 35
                new SqlMetaData("MobilitySecondaryPlanType", SqlDbType.VarChar, 255), // 36
                new SqlMetaData("MobilitySecondaryDataPlanVendor", SqlDbType.VarChar, 255), // 37
                new SqlMetaData("MobilitySecondaryCompatibleServiceProviderName", SqlDbType.VarChar, 255), // 38
                new SqlMetaData("MobilitySecondaryDataPlanProductCodeDesc", SqlDbType.VarChar, 255), // 39
                new SqlMetaData("MobilitySecondaryDataPlanAlias", SqlDbType.VarChar, 255), // 40
                new SqlMetaData("MobilitySecondaryProductDesc", SqlDbType.VarChar, 255), // 41
                new SqlMetaData("SecondarySIMCarrierName", SqlDbType.VarChar, 255), // 42
                new SqlMetaData("MobilityPlan2", SqlDbType.VarChar, 255), // 43
                new SqlMetaData("ConversionType", SqlDbType.VarChar, 255), // 44
                new SqlMetaData("OptionalServices", SqlDbType.VarChar, 500), // 45
                new SqlMetaData("MobilityAccessories", SqlDbType.VarChar, 500), // 46
            };

            foreach (var location in req.quoteLocationProducts)
            {
                //Validate Location
                try
                {
                    if (location.quoteTelephone != null)
                    {
                        location.quoteTelephone =
                            location.quoteTelephone == "0"
                                ? null
                                : location.quoteTelephone.Replace("-", "");
                        var npanxx = location.quoteTelephone?.Substring(0, 6);
                    }
                }
                catch (Exception ex)
                {
                    throw new ValidationException(
                        "Invalid Telephone number (npanxx length):"
                            + location.quoteTelephone.ToString()
                    );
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
                record.SetValue(12, location.childMacnum);
                record.SetValue(14, location.GridConfirmed); //: default false and true
                dataTableLocation.Add(record);

                foreach (var product in location.graniteQuoteLocationProducts)
                {
                    var recordP = new SqlDataRecord(metaDataProduct);
                    var productSpeed = product.minSpeed;
                    bool isBBGrid = false;

                    downloadSpeedInMBPS = 0;
                    uploadSpeedInMBPS = 0;
                    if (product.minSpeed != null)
                    {
                        try
                        {
                            var productSpeedNoSpace = product
                                .minSpeed.ToUpper()
                                .Replace(" ", string.Empty)
                                .Trim();
                            if (productSpeed.Contains('/')) //e.g 3M/512K
                            {
                                var noSpaceSpeedArray = productSpeedNoSpace.Split('/');

                                if (noSpaceSpeedArray.Length > 1)
                                {
                                    if (
                                        noSpaceSpeedArray[0]
                                            .Contains(
                                                "BB-",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                    )
                                    {
                                        isBBGrid = true;
                                        noSpaceSpeedArray[0] = noSpaceSpeedArray[0]
                                            .Replace("BB-", "", StringComparison.InvariantCulture);
                                    }

                                    var downloadSpeedAndUnit = new GraniteSpeedAndUnit(
                                        noSpaceSpeedArray[0]
                                    );
                                    downloadSpeedInMBPS = downloadSpeedAndUnit.getSpeedInMbps();

                                    var uploadSpeedAndUnit = new GraniteSpeedAndUnit(
                                        noSpaceSpeedArray[1]
                                    );
                                    uploadSpeedInMBPS = uploadSpeedAndUnit.getSpeedInMbps();
                                }
                            }
                            else //Single speed e.g 1000MBPS 0r 1000M
                            {
                                var speedAndUnit = new GraniteSpeedAndUnit(productSpeedNoSpace);
                                downloadSpeedInMBPS = speedAndUnit.getSpeedInMbps();

                                if (req?.OneIntake == null || req?.OneIntake == false)
                                {
                                    uploadSpeedInMBPS = downloadSpeedInMBPS;
                                }
                            }
                        }
                        catch (Exception)
                        {
                            throw new ValidationException("Invalid Speed format ");
                        }
                    }

                    // For VOC, speed is not Required but making zero here to prevent errors in from here where DownloadSpeed/UploadSpeed is checked.
                    if (
                        product.productType.Equals(
                            "VOC",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    {
                        downloadSpeedInMBPS = uploadSpeedInMBPS = 0;
                        product.minSpeed = string.Empty;
                    }

                    //Included Voip in ProductFamily
                    if (!String.IsNullOrEmpty(product.productType))
                    {
                        List<string> VoipProductType = new List<string>()
                        {
                            "ePots",
                            "Business SIP",
                            "HPBX",
                        };
                        if (
                            VoipProductType.Contains(
                                product.productType,
                                StringComparer.InvariantCultureIgnoreCase
                            )
                        )
                        {
                            product.productFamily = "VOIP";
                        }
                    }

                    recordP.SetValue(1, counter); //QuoteLocationID
                    recordP.SetValue(2, product.graniteQuoteLocationProductID);
                    recordP.SetValue(3, product.productFamily);
                    recordP.SetValue(4, product.productType);
                    recordP.SetValue(5, !isBBGrid ? product.accessType : "BB");
                    recordP.SetValue(6, product.accessType2);

                    recordP.SetValue(7, product.minSpeed == null ? null : downloadSpeedInMBPS);
                    recordP.SetValue(8, product.minSpeed == null ? null : uploadSpeedInMBPS);
                    recordP.SetValue(
                        9,
                        product.minSpeed == null
                            ? null
                            : product.minSpeed.ToUpper().Replace(" ", string.Empty).Trim()
                    );

                    //IPQuantity [int] = IP BLOCKa
                    try
                    {
                        var InputIPBlock = product.ipBlock;
                        string _ipBlock = null;

                        dynamic _ipBlockSplit;

                        if (InputIPBlock != null)
                        {
                            if (InputIPBlock.Contains('-') || InputIPBlock.Contains("IP Address"))
                            {
                                _ipBlock =
                                    product.ipBlock == null
                                        ? null
                                        : product
                                            .ipBlock.Substring(product.ipBlock.IndexOf('-') + 1)
                                            .Replace(" IP Addresses", "")
                                            .Trim()
                                            .Replace("IP Address", "")
                                            .Trim();
                            }
                            else if (InputIPBlock.Contains("/")) //e.g: /30 : //Need Mapping to IP Quantity i.e 4 : eg it's Full text "/30 - 4 IP Addresses", In Products: DIA
                            {
                                _ipBlockSplit = InputIPBlock
                                    .Split(" ", StringSplitOptions.TrimEntries)
                                    .FirstOrDefault();

                                Dictionary<string, string> subNetCollection = new Dictionary<string, string>() {
                                    { "/31", "2" },
                                    { "/30", "4" },
                                    { "/29", "8" },
                                    { "/28", "16" },
                                    { "/27", "32" },
                                    { "/26", "64" },
                                    { "/25", "128" },
                                    { "/24", "256" },
                                };

                                _ipBlock = subNetCollection
                                    .FirstOrDefault(i => i.Key == _ipBlockSplit)
                                    .Value;
                            }
                            //else.g / 24 - 256 IP Addresses or 256 IP Addresses/Address or 256 or /24. /24 is subnet which if DIA need to map
                            //var _ipBlock = product.ipBlock == null ? null : product.ipBlock.Substring(product.ipBlock.IndexOf('-') + 1).Replace(" IP Addresses", "").Trim().Replace("IP Address", "").Trim();
                        }

                        recordP.SetValue(
                            10,
                            product.ipBlock == null ? null : Convert.ToInt32(_ipBlock)
                        );
                    }
                    catch (Exception)
                    {
                        throw new ValidationException("Invalid IP Block ");
                    }

                    recordP.SetValue(11, product.ipType); //e.g static or dynamic

                    if (product.term == null)
                    {
                        if (product.productType.ToUpper() == "BROADBAND")
                            throw new ValidationException(
                                "Invalid Term as null. Please check one of the ProductType- Broadband "
                            );
                        else
                            recordP.SetValue(12, null);
                    }
                    else if (product.term.ToLower().Contains("mtm"))
                        recordP.SetValue(12, product.term.ToUpper());
                    else
                    {
                        var _term = product
                            .term.ToLower()
                            .Replace("years", "")
                            .Replace("year", "")
                            .Replace("yr", "");
                        var _term1 = GetSpeedAndUnit(product.term.Trim());
                        recordP.SetValue(12, _term);
                    }

                    if (
                        product.RouterInfo != null
                        && (!string.IsNullOrEmpty(product.RouterInfo.RouterPartNumber))
                    )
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
                        recordP.SetValue(23, product.MobilityProduct.MobilityDevice);
                        recordP.SetValue(24, product.MobilityProduct.MobilityDeviceProductDesc);
                        recordP.SetValue(25, product.MobilityProduct.MobilityDeviceGroupDesc);
                        recordP.SetValue(26, product.MobilityProduct.MobilityPrimaryDataPlan);
                        recordP.SetValue(27, product.MobilityProduct.MobilityPrimaryPlanType);
                        recordP.SetValue(28, product.MobilityProduct.MobilityPrimaryDataPlanVendor);
                        recordP.SetValue(29, product.MobilityProduct.MobilityPrimaryCompatibleServiceProviderName);
                        recordP.SetValue(30, product.MobilityProduct.MobilityPrimaryDataPlanProductCodeDesc);
                        recordP.SetValue(31, product.MobilityProduct.MobilityPrimaryDataPlanAlias);
                        recordP.SetValue(32, product.MobilityProduct.MobilityPrimaryProductDesc);
                        recordP.SetValue(33, product.MobilityProduct.SimCarrierName);
                        recordP.SetValue(34, product.MobilityProduct.MobilityPlan);
                        recordP.SetValue(35, product.MobilityProduct.MobilitySecondaryDataPlan);
                        recordP.SetValue(36, product.MobilityProduct.MobilitySecondaryPlanType);
                        recordP.SetValue(37, product.MobilityProduct.MobilitySecondaryDataPlanVendor);
                        recordP.SetValue(38, product.MobilityProduct.MobilitySecondaryCompatibleServiceProviderName);
                        recordP.SetValue(39, product.MobilityProduct.MobilitySecondaryDataPlanProductCodeDesc);
                        recordP.SetValue(40, product.MobilityProduct.MobilitySecondaryDataPlanAlias);
                        recordP.SetValue(41, product.MobilityProduct.MobilitySecondaryProductDesc);
                        recordP.SetValue(42, product.MobilityProduct.SecondarySIMCarrierName);
                        recordP.SetValue(43, product.MobilityProduct.MobilityPlan2);
                        recordP.SetValue(44, product.MobilityProduct.ConversionType);

                        //Multiple MobilityOptionServices collection parsed to a Single String with delimiter | and , comma seperator
                        if (product.MobilityProduct.MobilityOptionServices != null)
                        {
                            var options = product.MobilityProduct.MobilityOptionServices;
                            string strOptionalServices = string.Empty;
                            List<string> optionsAndID = new();
                            foreach (var option in options)
                            {
                                optionsAndID.Add(
                                    string.Format(
                                        "{0}||{1}",
                                        option.serviceDesc.ToString(),
                                        option.quoteOptionId?.ToString()
                                    )
                                );
                            }

                            strOptionalServices = string.Join(",", optionsAndID);

                            recordP.SetValue(45, strOptionalServices);
                        }

                        if (product.MobilityProduct.MobilityAccessories != null)
                        {
                            recordP.SetValue(46, Shared.MobilityAccessoryParser.Serialize(product.MobilityProduct.MobilityAccessories));
                        }
                    }

                    dataTableProduct.Add(recordP);
                }
            }
        }

        protected DataTable GetSpecialPricingDataTable(List<CPSDatabaseRecord> records)
        {
            DataTable dt = new DataTable();

            dt.Columns.Add("QuoteRequestID", typeof(int));
            dt.Columns.Add("QuoteRequestLocationID", typeof(int));
            dt.Columns.Add("QuoteRequestLocationProductID", typeof(int));
            dt.Columns.Add("PimProductPricingID", typeof(int));
            dt.Columns.Add("UtilitiesID", typeof(int));
            dt.Columns.Add("SpecialPricingID", typeof(int));
            dt.Columns.Add("SpecialPricingSalesforceCompanyID", typeof(string));
            dt.Columns.Add("SpecialPricingParentMacnum", typeof(string));
            dt.Columns.Add("SpecialPricingChildMacnum", typeof(string));
            dt.Columns.Add("SpecialPricingTerm", typeof(string));
            dt.Columns.Add("SpecialPricingTermID", typeof(int));
            dt.Columns.Add("SpecialPricingTermWeight", typeof(int));
            dt.Columns.Add("SpecialPricingPrice", typeof(decimal));
            dt.Columns.Add("SpecialPricingEffectiveStartDate", typeof(string));
            dt.Columns.Add("SpecialPricingStatus", typeof(string));
            dt.Columns.Add("Surcharge", typeof(decimal));
            dt.Columns.Add("SurchargeDesc", typeof(string));

            foreach (var record in records)
            {
                DataRow dr = dt.NewRow();

                dr["QuoteRequestID"] = record.QuoteRequestID;
                dr["QuoteRequestLocationID"] = record.QuoteRequestLocationID;
                dr["QuoteRequestLocationProductID"] = record.QuoteRequestLocationProductID;
                dr["PimProductPricingID"] = record.PIMProductPricingID;
                dr["PimProductPricingID"] = record.PIMProductPricingID;
                dr["UtilitiesID"] = record.UtilitiesID;
                dr["SpecialPricingID"] = record.SPItemID != null ? record.SPItemID : DBNull.Value;
                dr["SpecialPricingSalesforceCompanyID"] = record.SalesforceCompanyID;
                dr["SpecialPricingParentMacnum"] = record.SPParentMacnum;
                dr["SpecialPricingChildMacnum"] = record.SPChildMacnum;
                dr["SpecialPricingTerm"] = record.SPTerm;
                dr["SpecialPricingTermID"] = record.SPTermID;
                dr["SpecialPricingTermWeight"] = record.SPTermWeight != null ? record.SPTermWeight : DBNull.Value;
                dr["SpecialPricingPrice"] = record.SPRate != null ? record.SPRate : DBNull.Value;
                dr["SpecialPricingEffectiveStartDate"] = record.SPEffectiveStartDate ?? "";
                dr["SpecialPricingStatus"] = record.SPStatus;

                if (record.Surcharge != null)
                {
                    dr["Surcharge"] = record.Surcharge;
                    dr["SurchargeDesc"] = record.SurchargeDesc;
                }                

                dt.Rows.Add(dr);
            }

            return dt;
        }

        public async Task<bool> SaveSpecialPricingDetails(List<CPSDatabaseRecord> records)
        {
            bool result = false;

            try
            {
                DynamicParameters dynamicParameters = new DynamicParameters();

                var specialPricingDetails = GetSpecialPricingDataTable(records);

                dynamicParameters.Add(
                    "@SpecialPricingDetails",
                    specialPricingDetails.AsTableValuedParameter("[CPS].[CPSDetails]")
                );

                dynamicParameters.Add(
                    "@MachineName",
                    value: Environment.MachineName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );

                dynamicParameters.Add(
                    "@AppCorrelationID",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );

                dynamicParameters.Add(
                    "@ErrInfo",
                    dbType: DbType.String,
                    size: 4000,
                    direction: ParameterDirection.Output
                );

                dynamicParameters.Add(
                    "@ReturnCode",
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Output
                );

                using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
                await cnn.QueryAsync(
                    "CPS.SaveSpecialPricingDetails",
                    param: dynamicParameters,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 600
                );

                if (dynamicParameters.Get<dynamic>("@ErrInfo") != null)
                {
                    var errInfo = dynamicParameters.Get<dynamic>("@ErrInfo");
                    var errCode = dynamicParameters.Get<dynamic>("@ReturnCode");

                    _logger.LogError(
                        $"SaveSpecialPricingDetails (292245ef-6154-4619-a437-c3bc876a4d85): Error when Saving Special Pricing Details; DB Error Code {errCode} | Error Info: {errInfo}"
                    );

                    result = false;
                }
                else
                {
                    result = true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"SaveSpecialPricingDetails (5e6fefc0-de30-4b54-964c-00f565b73721) Exception: {ex.Message}"
                );
                result = false;
            }

            return result;
        }

        public async Task<bool> SaveCPSApiRequestResponse(
            int quoteRequestID,
            string cpsRequest,
            string cpsResponse
        )
        {
            bool result = false;

            try
            {
                DynamicParameters dynamicParameters = new DynamicParameters();

                dynamicParameters.Add(
                    "@QuoteRequestID",
                    value: quoteRequestID,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );

                dynamicParameters.Add(
                    "@CpsRequest",
                    value: cpsRequest,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );

                dynamicParameters.Add(
                    "@CpsResponse",
                    value: cpsResponse,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );

                dynamicParameters.Add(
                    "@MachineName",
                    value: Environment.MachineName,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );

                dynamicParameters.Add(
                    "@AppCorrelationID",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );

                dynamicParameters.Add(
                    "@MachineName",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );

                dynamicParameters.Add(
                    "@ErrInfo",
                    dbType: DbType.String,
                    size: 4000,
                    direction: ParameterDirection.Output
                );

                dynamicParameters.Add(
                    "@ReturnCode",
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Output
                );

                using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
                await cnn.QueryAsync(
                    "CPS.SaveApiRequestResponse",
                    param: dynamicParameters,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 600
                );

                if (dynamicParameters.Get<dynamic>("@ErrInfo") != null)
                {
                    var errInfo = dynamicParameters.Get<dynamic>("@ErrInfo");
                    var errCode = dynamicParameters.Get<dynamic>("@ReturnCode");

                    _logger.LogError(
                        $"SaveCPSApiRequestResponse (49226474-03fd-4896-9146-5912e6e6ddab): Error when Saving CPS API Request & Response; DB Error Code {errCode} | Error Info: {errInfo}"
                    );

                    result = false;
                }
                else
                {
                    result = true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"SaveCPSApiRequestResponse (a493c221-6682-4616-a972-d16f1254f90a) Exception: {ex.Message}"
                );
                result = false;
            }

            return result;
        }

        /// <summary>
        /// This method is used to extract the speed and its unit from a given string.
        /// </summary>
        /// <param name="valueNoSpace">The string from which the speed and its unit are to be extracted. This string should not contain any spaces.</param>
        /// <returns>
        /// A Tuple containing two elements. The first element is a decimal representing the speed. The second element is a string representing the unit of the speed.
        /// </returns>
        /// <remarks>
        /// This method uses regular expressions to parse the input string. The regular expression used is @"([\d|\.]*)(\w*)", which matches any number of digits or periods followed by any number of word characters. The method assumes that the speed and its unit are the first two groups matched by this regular expression.
        /// </remarks>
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

        /// <summary>
        /// Converts the given speed value to Megabits per second (MBPS) from Gigabits per second (GBPS) or Kilobits per second (KBPS).
        /// </summary>
        /// <param name="speedValue">The speed value to be converted. This is a decimal number representing the speed in GBPS, KBPS, or MBPS.</param>
        /// <param name="unit">A string representing the unit of the speed value. It can be "GBPS", "G", "KBPS", "K", "MBPS", or "M". The function is case-insensitive to this parameter.</param>
        /// <returns>
        /// A decimal number representing the speed value converted to MBPS. If the unit is GBPS or G, the function multiplies the speed value by 1024. If the unit is KBPS or K, the function divides the speed value by 1024. If the unit is MBPS or M, or any other string not recognized by the function, the function returns the speed value as is.
        /// </returns>
        /// <remarks>
        /// The function uses the string.Contains method to check if the unit parameter contains the strings "GBPS", "G", "KBPS", "K", "MBPS", or "M". This means that the function can still recognize the unit even if it is part of a larger string. For example, the function can still recognize "GBPS" even if the unit parameter is "10GBPS".
        /// </remarks>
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

        /// <summary>
        /// Asynchronously retrieves a list of quote services from the database based on the provided quote ID.
        /// </summary>
        /// <param name="quoteId">The ID of the quote for which services are to be retrieved.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains an IEnumerable of QuoteServicableDB objects.
        /// Each QuoteServicableDB object represents a quote service retrieved from the database.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure named "Quoting.Quote.GetLocationProducts" in the database.
        /// The stored procedure takes several parameters, including the quote ID, and returns a list of quote services.
        /// Each quote service is then transformed into a QuoteServicableDB object and added to a list.
        /// The method returns this list of QuoteServicableDB objects.
        /// If no quote services are found for the provided quote ID, the method returns null.
        /// </remarks>
        public async Task<IEnumerable<QuoteServicableDB>> GetQuoteService(Int32 quoteId)
        {
            List<QuoteServicableDB> _listQuoteProducts = new List<QuoteServicableDB>();
            var p = new DynamicParameters();

            p.Add(
                "@QuoteRequestID",
                value: quoteId,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@AppCorrelationID",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@MachineName",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ErrInfo",
                dbType: DbType.String,
                size: 4000,
                direction: ParameterDirection.Output
            );
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
            var results = await cnn.QueryAsync<dynamic>(
                "Quoting.Quote.GetLocationProducts",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (results != null)
            {
                foreach (var item in results)
                {
                    var i = item.QuoteRequestID;

                    QuoteServicableDB _msRequest = new QuoteServicableDB()
                    {
                        QuoteRequestID = item.QuoteRequestID,
                        QuoteRequestStatus = item.QuoteRequestStatus,
                        CompanyID = item?.CompanyID,
                        customerInfo = new customerInfo_DB()
                        {
                            company = item.QuoteCustomerName,
                            contact = item.QuoteContactName,
                            email = item.QuoteContactEmail,
                            phone = item.QuoteContactNumber,
                        },
                        QuoteBusinessUnit = item.QuoteBusinessUnit,

                        location = new Models.Location_DB()
                        {
                            QuoteRequestLocationID = Convert.ToInt32(item.QuoteRequestLocationID),
                            location_name = item.LocationName,
                            npanxx = item.PhoneNumber != null ? item.PhoneNumber.ToString() : "",
                            street = string.Concat(
                                item.LocationAddress,
                                item.BuildingApt,
                                item.FloorSuite
                            ),
                            city = item.City,
                            state = item.State,
                            zip = item.ZipCode,
                        },
                        product = new Models.Product_DB()
                        {
                            QuoteRequestLocationProductId = item.QuoteRequestLocationProductId,
                            QuoteLocationProductStatus = item.QuoteLocationProductStatus,
                            ProductFamily = item.ProductFamily,
                            ProductType = item.ProductType,
                            AccessType = item.AccessType,
                            //CircuitSpeed = item.CircuitSpeed.ToString(),
                            Term = item.Term,
                            IpQuantity = item.IpQuantity != null ? item.ToString() : "",
                            IpType = item.IpType != null ? item.IpType.ToString() : "",
                        },
                    };

                    //var sp = item.CircuitSpeed.ToString();// due to Decimal datatype

                    _listQuoteProducts.Add(_msRequest);
                }

                return _listQuoteProducts;
            }

            return null;
        }

        /// <summary>
        /// This asynchronous method retrieves a list of quote services based on a specific location ID.
        /// It uses a stored procedure "Quoting.Quote.GetLocationProductsByLocation" to fetch the data from the database.
        /// </summary>
        /// <param name="quoteLocationId">The ID of the location for which the quote services are to be retrieved.</param>
        /// <returns>
        /// Returns an IEnumerable of QuoteServicableDB objects. Each object represents a quote service for the specified location.
        /// If no results are found, the method returns null.
        /// </returns>
        /// <remarks>
        /// The method uses Dapper's QueryAsync method to execute the stored procedure and map the results to dynamic objects.
        /// These dynamic objects are then used to create instances of QuoteServicableDB, which are added to a list.
        /// The method is asynchronous and should be awaited when called.
        /// </remarks>
        public async Task<IEnumerable<QuoteServicableDB>> GetQuoteServiceByLocation(
            Int32 quoteLocationId
        )
        {
            List<QuoteServicableDB> _listQuoteProducts = new List<QuoteServicableDB>();
            var p = new DynamicParameters();

            p.Add(
                "@QuoteRequestLocationID",
                value: quoteLocationId,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@AppCorrelationID",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@MachineName",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ErrInfo",
                dbType: DbType.String,
                size: 4000,
                direction: ParameterDirection.Output
            );
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
            var results = await cnn.QueryAsync<dynamic>(
                "Quoting.Quote.GetLocationProductsByLocation",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (results != null)
            {
                foreach (var item in results)
                {
                    var i = item.QuoteRequestID;

                    QuoteServicableDB _msRequest = new QuoteServicableDB()
                    {
                        QuoteRequestID = item.QuoteRequestID,
                        QuoteRequestStatus = item.QuoteRequestStatus,
                        CompanyID = item.CompanyID,
                        OneIntake = item.OneIntake,
                        QuoteBusinessUnit = item.QuoteBusinessUnit,
                        QuoteCurrencyType = item.CurrencyType,

                        customerInfo = new customerInfo_DB()
                        {
                            company = item.QuoteCustomerName,
                            contact = item.QuoteContactName,
                            email = item.QuoteContactEmail,
                            phone = item.QuoteContactNumber,
                        },

                        location = new Models.Location_DB()
                        {
                            QuoteRequestLocationID = Convert.ToInt32(item.QuoteRequestLocationID),
                            location_name = item.LocationName,
                            npanxx = item.PhoneNumber?.ToString(),
                            street = item.StandardizedAddress1,
                            street2 = item.StandardizedAddress2,
                            city = item.StandardizedCity, //City,
                            state = item.StandardizedState, //State,
                            zip = item.StandardizedZipCode, //item.ZipCode
                            country = item.StandardizedCountry,
                            countryName = item.StandardizedCountryName,
                            GridConfirmed = Convert.ToBoolean(item.GridConfirmed),
                        },
                        product = new Models.Product_DB()
                        {
                            QuoteRequestLocationProductId = item.QuoteRequestLocationProductId,
                            QuoteLocationProductStatus = item.QuoteLocationProductStatus,
                            ProductFamily = item.ProductFamily,
                            ProductType = item.ProductType,
                            AccessType = item.AccessType,
                            AccessType2 = item.AccessType2,
                            DownloadCircuitSpeedinMbps =
                                item.DownloadCircuitSpeedinMbps?.ToString(),
                            UploadCircuitSpeedinMbps = item.UploadCircuitSpeedinMbps?.ToString(),
                            DisplaySpeed = item.DisplaySpeed,
                            Term = item.Term,
                            IpQuantity = item.IpQuantity != null ? item.IpQuantity?.ToString() : "",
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
                            MobilityDevice = item.MobilityDevice,
                            MobilityDeviceProductDesc = item.MobilityDeviceProductDesc,
                            MobilityDeviceGroupDesc = item.MobilityDeviceGroupDesc,
                            MobilityPrimaryDataPlan = item.MobilityPrimaryDataPlan,
                            MobilityPrimaryPlanType = item.MobilityPrimaryPlanType,
                            MobilityPrimaryDataPlanVendor = item.MobilityPrimaryDataPlanVendor,
                            MobilityPrimaryCompatibleServiceProviderName = item.MobilityPrimaryCompatibleServiceProviderName,
                            MobilityPrimaryDataPlanProductCodeDesc = item.MobilityPrimaryDataPlanProductCodeDesc,
                            MobilityPrimaryDataPlanAlias = item.MobilityPrimaryDataPlanAlias,
                            MobilityPrimaryProductDesc = item.MobilityPrimaryProductDesc,
                            SimCarrierName = item.SimCarrierName,
                            MobilityPlan = item.MobilityPlan,
                            MobilitySecondaryDataPlan = item.MobilitySecondaryDataPlan,
                            MobilitySecondaryPlanType = item.MobilitySecondaryPlanType,
                            MobilitySecondaryDataPlanVendor = item.MobilitySecondaryDataPlanVendor,
                            MobilitySecondaryCompatibleServiceProviderName = item.MobilitySecondaryCompatibleServiceProviderName,
                            MobilitySecondaryDataPlanProductCodeDesc = item.MobilitySecondaryDataPlanProductCodeDesc,
                            MobilitySecondaryDataPlanAlias = item.MobilitySecondaryDataPlanAlias,
                            MobilitySecondaryProductDesc = item.MobilitySecondaryProductDesc,
                            SecondarySIMCarrierName = item.SecondarySimCarrierName,
                            MobilityPlan2 = item.SecondarySIM,
                            ConversionType = item.ConversionType,
                            OptionalServices = item.OptionalServices,
                            MobilityAccessories = item.MobilityAccessories,
                            GlobalZone = item.zone ?? "",
                        },
                    };

                    _listQuoteProducts.Add(_msRequest);
                }

                return _listQuoteProducts;
            }

            return null;
        }

        /// <summary>
        /// This asynchronous method is used to get a list of quote services by product location.
        /// </summary>
        /// <param name="quoteLocationProductId">An integer representing the product location ID for which the quote services are to be fetched.</param>
        /// <returns>
        /// This method returns a Task that represents the asynchronous operation. The Task's result is an IEnumerable of QuoteServicableDB objects.
        /// If no results are found, the method returns null.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure named "Quoting.Quote.GetQuoteByLocationProductId" in the SQL Server database.
        /// The stored procedure takes several parameters, including the quote location product ID, an application correlation ID, a machine name, and output parameters for error information and a return code.
        /// The method then iterates over the results, creating a new QuoteServicableDB object for each result and adding it to a list.
        /// </remarks>
        public async Task<IEnumerable<QuoteServicableDB>> GetQuoteServiceByProductLocation(
            Int32 quoteLocationProductId
        )
        {
            List<QuoteServicableDB> _listQuoteProducts = new List<QuoteServicableDB>();
            var p = new DynamicParameters();

            p.Add(
                "@QuoteRequestLocationProductID",
                value: quoteLocationProductId,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@AppCorrelationID",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@MachineName",
                value: "",
                DbType.String,
                size: 100,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@ErrInfo",
                dbType: DbType.String,
                size: 4000,
                direction: ParameterDirection.Output
            );
            p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
            var results = await cnn.QueryAsync<dynamic>(
                "Quoting.Quote.GetQuoteByLocationProductId",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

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
                            phone = item.QuoteContactNumber,
                        },

                        location = new Models.Location_DB()
                        {
                            QuoteRequestLocationID = Convert.ToInt32(item.QuoteRequestLocationID),
                            location_name = item.LocationName,
                            npanxx = item.PhoneNumber?.ToString(),
                            street = string.Concat(
                                item.LocationAddress,
                                item.BuildingApt,
                                item.FloorSuite
                            ),
                            city = item.City,
                            state = item.State,
                            zip = item.ZipCode,
                        },
                        product = new Models.Product_DB()
                        {
                            QuoteRequestLocationProductId = item.QuoteRequestLocationProductId,
                            QuoteLocationProductStatus = item.QuoteLocationProductStatus,
                            ProductFamily = item.ProductFamily,
                            ProductType = item.ProductType,
                            AccessType = item.AccessType,
                            DownloadCircuitSpeedinMbps =
                                item.DownloadCircuitSpeedinMbps?.ToString(),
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
                        },
                    };

                    _listQuoteProducts.Add(_msRequest);
                }

                return _listQuoteProducts;
            }

            return null;
        }

        /// <summary>
        /// Asynchronously retrieves the output of a quote from the database using a stored procedure.
        /// </summary>
        /// <param name="quoteId">The ID of the quote to retrieve the output for.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains an IEnumerable of dynamic objects representing the quote output.
        /// If an exception occurs during the execution of the method, the task result will be null.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper's QueryAsync method to execute the "Quote.GetA3QuoteOutput" stored procedure in the database.
        /// It uses a DynamicParameters object to pass parameters to the stored procedure. The parameters include the quote ID, an application correlation ID, a machine name, an error information string, and a return code.
        /// The method logs any exceptions that occur during its execution.
        /// </remarks>
        /// <exception>
        /// This method catches and logs all exceptions of type Exception. If an exception is caught, the method returns null.
        /// </exception>
        public async Task<IEnumerable<dynamic>> GetQuoteOutput(Int32 quoteId)
        {
            try
            {
                var p = new DynamicParameters();

                p.Add(
                    "@QuoteRequestID",
                    value: quoteId,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@AppCorrelationID",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@MachineName",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ErrInfo",
                    dbType: DbType.String,
                    size: 4000,
                    direction: ParameterDirection.Output
                );
                p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
                var results = await cnn.QueryAsync<dynamic>(
                    "Quote.GetA3QuoteOutput",
                    param: p,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 1200
                );
                return results;
            }
            catch (Exception ex)
            {
                _logger.LogError("GetQuoteOutput threw exception QuoteID: " + quoteId, ex);
            }
            return null;
        }

        /// <summary>
        /// Class to represent the status of a Quote
        /// </summary>
        public class QuoteStatusResult
        {
            /// <summary>
            /// The ID of the Requested Quote Status
            /// </summary>
            public int QuoteRequestID { get; set; }
            
            /// <summary>
            /// The Status of the Quote: <see cref="QuoteLevelStatus"/>
            /// </summary>
            public string QuoteRequestStatus { get; set; }

            /// <summary>
            /// String representing the Company ID of the Quote
            /// </summary>
            public string CompanyID { get; set; }
        }

        /// <summary>
        /// Gets the status for the specified Quote ID
        /// </summary>
        /// <param name="quoteId">Quote ID to get the Quote Status for</param>
        /// <returns><see cref="QuoteStatusResult"/> that represents the status for the Quote</returns>
        public async Task<List<QuoteStatusResult>> GetQuoteStatus(Int32 quoteId)
        {
            try
            {
                var p = new DynamicParameters();

                p.Add(
                    "@QuoteRequestID",
                    value: quoteId,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@AppCorrelationID",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@MachineName",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ErrInfo",
                    dbType: DbType.String,
                    size: 4000,
                    direction: ParameterDirection.Output
                );
                p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
                var results = await cnn.QueryAsync<QuoteStatusResult>(
                    "Quote.GetQuoteStatus",
                    param: p,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 1200
                );
                return results.ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError("GetQuoteStatus threw exception QuoteID: " + quoteId, ex);
            }

            return null;
        }

        /// <summary>
        /// Asynchronously retrieves the output of a quote update from the database using a stored procedure.
        /// </summary>
        /// <param name="quoteId">The ID of the quote to retrieve the output for.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains an IEnumerable of dynamic objects representing the quote output.
        /// If an exception occurs during the execution of the method, the task result will be null.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper's QueryAsync method to execute the "Quote.GetQuoteUdateOutput" stored procedure in the database.
        /// It uses a DynamicParameters object to pass parameters to the stored procedure. The parameters include the quote ID, an application correlation ID, a machine name, an error information string, and a return code.
        /// The method logs any exceptions that occur during its execution.
        /// </remarks>
        /// <exception>
        /// This method catches and logs all exceptions of type Exception. If an exception is caught, the method returns null.
        /// </exception>
        public async Task<IEnumerable<dynamic>> GetQuoteUpdateOutput(Int32 quoteId)
        {
            try
            {
                var p = new DynamicParameters();

                p.Add(
                    "@QuoteRequestID",
                    value: quoteId,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@AppCorrelationID",
                    value: "",
                    DbType.String,
                    size: 100,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ErrInfo",
                    dbType: DbType.String,
                    size: 4000,
                    direction: ParameterDirection.Output
                );
                p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

                using var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString);
                var results = await cnn.QueryAsync<dynamic>(
                    "Quote.GetQuoteUpdateOutput",
                    param: p,
                    commandType: CommandType.StoredProcedure,
                    commandTimeout: 1200
                );
                return results;
            }
            catch (Exception ex)
            {
                _logger.LogError("GetQuoteOutput threw exception QuoteID: " + quoteId, ex);
            }

            return null;
        }

        /// <summary>
        /// This asynchronous method is used to retrieve the Quote Request ID from the database using the provided quote ID.
        /// </summary>
        /// <param name="quoteId">An integer representing the ID of the quote for which the Quote Request ID is to be retrieved.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a string representing the Quote Request ID.
        /// If the Quote Request ID does not exist, an empty string is returned.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a SQL query that retrieves the Quote Request ID from the Quoting.Quote.QuoteRequest table in the database.
        /// The method uses a SqlConnection to connect to the database, and the connection string is retrieved from the _databaseOptions object.
        /// The method also uses a DynamicParameters object to add the quoteId parameter to the SQL query.
        /// The SQL query is executed asynchronously, and the method waits for the result using the await keyword.
        /// The result of the query is a collection of integers, which is converted to a list and then to an array.
        /// If the array is not null, the first element of the array is returned as a string. If the array is null, an empty string is returned.
        /// </remarks>
        public async Task<string> GetQuoteRequestId(Int32 quoteId)
        {
            using (var cnn = new SqlConnection(_databaseOptions.QuoteSqlServerConnectionString))
            {
                var p = new DynamicParameters();
                p.Add(
                    "@QuoteRequestID",
                    value: quoteId,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );

                var query = string.Format(
                    @" SELECT [QuoteRequestID]
					FROM [Quoting].[Quote].[QuoteRequest]
					Where QuoteRequestID =  @QuoteRequestID
				"
                );
                var QuoteId = await cnn.QueryAsync<int>(
                    query,
                    param: p,
                    commandType: CommandType.Text,
                    commandTimeout: 600
                );
                var QuoteIds = QuoteId.Count() > 0 ? QuoteId.ToList().ToArray() : null;
                return QuoteIds != null ? QuoteIds[0].ToString() : "";
            }
        }
        #endregion
    }
}
