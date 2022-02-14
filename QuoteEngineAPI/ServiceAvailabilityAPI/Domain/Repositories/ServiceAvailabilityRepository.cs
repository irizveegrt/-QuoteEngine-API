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
			if (newServiceAvailability == null || newServiceAvailability.RequestTypeID <= 0 )
			{
				_logger.LogError($"Error in SaveServiceAvailabilityRequest, no request type present on ServiceAvailability submitted.");
				return 0;
			}

			var p = new DynamicParameters();

			p.Add("@RequestTypeID", value: newServiceAvailability.RequestTypeID, dbType: DbType.Int32, direction: ParameterDirection.Input);
			
			p.Add("@QuoteRequestLocationProductID", value: newServiceAvailability.QuoteRequestLocationProductID, dbType: DbType.Int32, direction: ParameterDirection.Input);
			p.Add("@RFQNumber", value: null, dbType: DbType.String, direction: ParameterDirection.Input);

			p.Add("@PartnerRequestID", value: null, dbType: DbType.Int32, direction: ParameterDirection.Output);
	
			p.Add("@AppCorrelationID", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@MachineName", value: "", DbType.String, size: 100, direction: ParameterDirection.Input);
			p.Add("@ErrInfo", dbType: DbType.String, size: 4000, direction: ParameterDirection.Output);
			p.Add("@ReturnCode", dbType: DbType.Int32, direction: ParameterDirection.Output);

			using var cnn = new SqlConnection(_databaseOptions.ServiceAvailabilitySqlServerConnectionString);
			await cnn.QueryAsync("Quoting.ServiceAvailability.SavePartnerRequest", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);

			
			if (p.Get<dynamic>("@ServiceAvailabilityRequestId") == null)
			{
				var errInfo = p.Get<dynamic>("@ErrInfo");
				var errCode = p.Get<dynamic>("@ReturnCode");
			}


			return (p.Get<dynamic>("@PartnerRequestID") == null) ? 0 : p.Get<int>("@PartnerRequestID");

		}
	}
}
