using Core;
using Dapper;
using Domain.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SqlServer.Server;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;

namespace Domain.Repositories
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

		public async Task<int> SaveServiceAvailabilityRequest(ServiceAvailabilityRequest newServiceAvailability)
		{
			if (newServiceAvailability == null || string.IsNullOrEmpty(newServiceAvailability.CustomerName))
			{
				_logger.LogError($"Error in SaveServiceAvailabilityRequest, no customer name present on ServiceAvailability submitted.");
				return 0;
			}

			var p = new DynamicParameters();
			p.Add("@ServiceAvailabilityRequestId", value: null, dbType: DbType.Int32, direction: ParameterDirection.InputOutput);
			
			p.Add("@Locations", value: GetLocationTableParameter(newServiceAvailability).AsTableValuedParameter("[dbo].[ServiceAvailabilityLocations]"));
			p.Add("@Products", value: GetProductTableParameter(newServiceAvailability).AsTableValuedParameter("[dbo].[ServiceAvailabilityLocationProducts]"));

			p.Add("@ParentMacnum", value: null, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@SalesRepName", value: null, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@SolutionEngineerName", value: null, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@Notes", value: null, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@IsSpecialPricing", value: false, dbType: DbType.Boolean, direction: ParameterDirection.Input);

			p.Add("@OpportunityName", value: newServiceAvailability.OpportunityName, dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@ServiceAvailabilityCustomerName", value: newServiceAvailability.CustomerName, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.ServiceAvailabilitySqlServerConnectionString);
			await cnn.QueryAsync("Quoting.ServiceAvailability.SaveServiceAvailabilityRequest", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

			
			if (p.Get<dynamic>("@ServiceAvailabilityRequestId") == null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
			}


			return (p.Get<dynamic>("@ServiceAvailabilityRequestId") == null) ? 0 : p.Get<int>("@ServiceAvailabilityRequestId");

		}


		private List<SqlDataRecord> GetLocationTableParameter(ServiceAvailabilityRequest req)
		{

			var dataTable = new List<SqlDataRecord>();
			SqlMetaData[] metaData =
			{
				new SqlMetaData("ServiceAvailabilityLocationID", SqlDbType.Int),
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
			foreach (var location in req.Locations)
			{
				var record = new SqlDataRecord(metaData);
					record.SetValue(2, location.Name);
					record.SetValue(3, location.Address);
				record.SetValue(4, location.City);
				record.SetValue(5, location.State);
				record.SetValue(6, location.Zip);
				record.SetValue(9, location.Phone);
				record.SetValue(13, location.Notes);
			

				dataTable.Add(record);
			}

			return dataTable;
		}

		private List<SqlDataRecord> GetProductTableParameter(ServiceAvailabilityRequest req)
		{

			var dataTable = new List<SqlDataRecord>();
			SqlMetaData[] metaData =
			{
				new SqlMetaData("ServiceAvailabilityLocationProductID", SqlDbType.Int),
				new SqlMetaData("ServiceAvailabilityLocationID", SqlDbType.Int),
				new SqlMetaData("ProductFamily", SqlDbType.VarChar, 50),
				new SqlMetaData("ProductType", SqlDbType.VarChar, 50),
				new SqlMetaData("AccessType",SqlDbType.VarChar, 50),
				new SqlMetaData("CircuitSpeed", SqlDbType.Decimal,8,2),
				new SqlMetaData("CircuitSpeedUnit", SqlDbType.VarChar, 25),
				new SqlMetaData("IpQuantity", SqlDbType.Int),
				new SqlMetaData("IpType", SqlDbType.VarChar, 20),
				new SqlMetaData("Term",SqlDbType.VarChar, 10),
			};
			foreach (var location in req.Locations)
			{
				foreach (var product in location.Products) {
					var record = new SqlDataRecord(metaData);
					record.SetValue(3, product.ProductType);
					record.SetValue(2, product.LengthOfTerm);
					record.SetValue(5, product.Speed);
					record.SetValue(9, product.Term);
					record.SetValue(4, product.AccessType);
					dataTable.Add(record);
				}
			}

			return dataTable;
		}
	}
}
