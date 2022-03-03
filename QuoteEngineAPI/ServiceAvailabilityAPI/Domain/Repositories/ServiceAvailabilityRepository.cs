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

		public async Task<int> SaveServiceAvailabilityRequest(ServiceAvailabilityRequest newServiceAvailability, string stringconfig="")
		{
			if (newServiceAvailability == null)
			{
				_logger.LogError($"Error in SaveServiceAvailabilityRequest, no request type present on ServiceAvailability submitted.");
				return 0;
			}

			var p = new DynamicParameters();

			p.Add("@RequestTypeID", value: newServiceAvailability.RequestTypeID, dbType: DbType.Int32, direction: ParameterDirection.Input); 
			
			p.Add("@QuoteRequestLocationProductIDs", GetIDsTableParameter(newServiceAvailability).AsTableValuedParameter("[dbo].[IDs]")); 

			p.Add("@RFQNumber", value: null, dbType: DbType.String, direction: ParameterDirection.Input);
			
			p.Add("@configString", value: stringconfig, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@PartnerRequestID", value: null, dbType: DbType.Int32, direction: ParameterDirection.Output);
	
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.ServiceAvailabilitySqlServerConnectionString);
			await cnn.QueryAsync("Serviceability.SavePartnerRequest", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

			
			if (p.Get<dynamic>("@PartnerRequestID") == null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
			}


			return (p.Get<dynamic>("@PartnerRequestID") == null) ? 0 : p.Get<int>("@PartnerRequestID");

		}

		public async Task<int> SaveRFQEasyQuoteResponse(int partnerRequestID, long rfqTrackNum, int rfqId, string rfqNote,long callRemaining)
		{
			if ( partnerRequestID==0 || rfqId == 0)
			{
				_logger.LogError($"Error in SaveServiceAvailabilityRequest, no request type present on ServiceAvailability submitted.");
				return 0;
			}

			var p = new DynamicParameters();

			p.Add("@PartnerRequestID", value: partnerRequestID, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@PartnerStatus", value: "Completed", dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@RFQTrackingNumber", value: rfqTrackNum, dbType: DbType.Int64, direction: ParameterDirection.Input);
			p.Add("@RFQID", value: rfqId, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@RFQNotes", value: rfqNote, dbType: DbType.String, direction: ParameterDirection.Input); 

			p.Add("@CallRemaining", value: callRemaining, dbType: DbType.Int64, direction: ParameterDirection.Input);

			p.Add("@PartnerResponseID", value: null, dbType: DbType.Int32, direction: ParameterDirection.Output);

			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.ServiceAvailabilitySqlServerConnectionString);
			await cnn.QueryAsync("Serviceability.SavePostRFQResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@PartnerResponseID") == null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
			}


			return (p.Get<dynamic>("@PartnerResponseID") == null) ? 0 : p.Get<int>("@PartnerResponseID");

		}

		public async Task<int> SaveAllQuoteDetailsPlusResponse(int partnerRequestID, long rfqTrackNum, int rfqId, string rfqNote, long callRemaining)
		{
			if (partnerRequestID == 0 || rfqId == 0)
			{
				_logger.LogError($"Error in SaveServiceAvailabilityRequest, no request type present on ServiceAvailability submitted.");
				return 0;
			}

			var p = new DynamicParameters();

			p.Add("@PartnerRequestID", value: partnerRequestID, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@PartnerStatus", value: "Completed", dbType: DbType.String, direction: ParameterDirection.Input);
			p.Add("@RFQTrackingNumber", value: rfqTrackNum, dbType: DbType.Int64, direction: ParameterDirection.Input);
			p.Add("@RFQID", value: rfqId, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@RFQNotes", value: rfqNote, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@CallRemaining", value: callRemaining, dbType: DbType.Int64, direction: ParameterDirection.Input);

			p.Add("@PartnerResponseID", value: null, dbType: DbType.Int32, direction: ParameterDirection.Output);

			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.ServiceAvailabilitySqlServerConnectionString);
			await cnn.QueryAsync("Serviceability.SavePostRFQResponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);


			if (p.Get<dynamic>("@PartnerResponseID") == null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
			}


			return (p.Get<dynamic>("@PartnerResponseID") == null) ? 0 : p.Get<int>("@PartnerResponseID");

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

		private List<SqlDataRecord> GetDIADetailResponseParameter(ServiceAvailabilityRequest req)
		{

			var dataTable = new List<SqlDataRecord>();
			SqlMetaData[] metaData =
			{
				new SqlMetaData("RowID", SqlDbType.Int),
				new SqlMetaData("BuildingName", SqlDbType.VarChar),
				new SqlMetaData("CustomerKey", SqlDbType.VarChar),
				new SqlMetaData("Street", SqlDbType.VarChar),
				new SqlMetaData("Country", SqlDbType.VarChar),
				new SqlMetaData("City", SqlDbType.VarChar),
				new SqlMetaData("Postal", SqlDbType.VarChar),
				new SqlMetaData("PrimaryNumber", SqlDbType.VarChar),
				new SqlMetaData("StreetName", SqlDbType.VarChar),
				new SqlMetaData("StreetPrefix", SqlDbType.VarChar),
				new SqlMetaData("Plus4Code", SqlDbType.VarChar),
				new SqlMetaData("BuildingCategory", SqlDbType.VarChar),
				new SqlMetaData("NetworkBuildStatus", SqlDbType.VarChar),
				new SqlMetaData("AccessMediums", SqlDbType.VarChar),
				new SqlMetaData("Elevation", SqlDbType.VarChar),

				new SqlMetaData("UniqueKey", SqlDbType.VarChar),

			};

			var record = new SqlDataRecord(metaData);
			record.SetValue(0, req.QuoteRequestLocationProductID);
			dataTable.Add(record);


			return dataTable;
		}
		
	}
}
