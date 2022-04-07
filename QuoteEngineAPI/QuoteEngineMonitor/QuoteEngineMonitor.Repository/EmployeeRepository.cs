#region Using
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuoteEngineMonitor.Model;
#endregion

namespace QuoteEngineMonitor.Repository
{
    public class EmployeeRepository
	{
		public EmployeeRepository(ILogger<EmployeeRepository> logger, IOptions<DatabaseOptions> databaseOptions)
		{
			_logger = logger;  _databaseOptions = databaseOptions.Value;
		}

		public async Task<EmployeeDto> GetEmployeeByDomainId(string grt0DomainLogin, int employeeID = 0)
		{
			using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.CornerstoneConnectionString))
			using (SqlCommand sqlCommand = new SqlCommand("[Employee].[GetEmployeebyDomainLogin]", sqlConnection) { CommandType = CommandType.StoredProcedure })
			{
				EmployeeDto employee = null;
				try
				{
					sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0) { SqlDbType = System.Data.SqlDbType.BigInt });
					sqlCommand.Parameters.Add(new SqlParameter("GRT0DomainLogin", grt0DomainLogin));
					sqlCommand.Parameters.Add(new SqlParameter("EmployeeID", employeeID));
					sqlCommand.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = System.Data.SqlDbType.VarChar, Size = 100 });
					sqlCommand.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = System.Data.SqlDbType.VarChar, Size = 100 });
					sqlCommand.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = System.Data.SqlDbType.VarChar, Size = 100 });
					var errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = System.Data.SqlDbType.VarChar, Direction = System.Data.ParameterDirection.Output, Size = -1 });
					var returnCodeOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = System.Data.SqlDbType.Int, Direction = System.Data.ParameterDirection.Output });
					
					await sqlConnection.OpenAsync();
					using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
					{
						if (await sqlDataReader.ReadAsync())
						{
							employee = new EmployeeDto
							{
								Id				= sqlDataReader.GetInt32("EMPLOYEE_ID"),
								Name			= sqlDataReader.GetString("NAME"),
								ReportsTo		= sqlDataReader.GetInt32("REPORTS_TO"),
								Title			= sqlDataReader.GetString("TITLE"),
						  //	InactiveDate	= sqlDataReader.GetDateTime("INACTIVE_DT"),
								Phone			= sqlDataReader.GetString("PHONE"),
								Email			= sqlDataReader.GetString("EMAIL"),
								LastLogin		= sqlDataReader.GetDateTime("LAST_LOGIN"),
								SystemId		= sqlDataReader.GetString("SYSTEM_ID"),
								GRT0DomainLogin = grt0DomainLogin
							};
						}
					}
				} 
				catch (Exception ex)
				{
					if (ex != null) _logger.LogError(ex, "GetEmployeeByDomainId("+ grt0DomainLogin +","+ employeeID +")");
				}

				return employee;
			}
		}

		public async Task<IEnumerable<EmployeeDto>> GetEmployeeByIDAsync(int? lookUpEmployeeID, int employeeID)
		{
			using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.CornerstoneConnectionString))
			using (SqlCommand cmd = new SqlCommand("[Employee].[GetEmployeebyEmployeeId]", sqlConnection) { CommandType = CommandType.StoredProcedure })
			{
				cmd.Parameters.Add(new SqlParameter("SessionID", 0) { SqlDbType = System.Data.SqlDbType.BigInt });
				cmd.Parameters.Add(new SqlParameter("LookUpEmployeeID", lookUpEmployeeID) { SqlDbType = System.Data.SqlDbType.Int });
				cmd.Parameters.Add(new SqlParameter("EmployeeID", employeeID) { SqlDbType = System.Data.SqlDbType.Int });
				cmd.Parameters.Add(new SqlParameter("MachineName", DBNull.Value) { SqlDbType = System.Data.SqlDbType.VarChar, Size = 100 });
				cmd.Parameters.Add(new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = System.Data.SqlDbType.VarChar, Size = 100 });
				cmd.Parameters.Add(new SqlParameter("ApplicationName", _databaseOptions.ApplicationName) { SqlDbType = System.Data.SqlDbType.VarChar, Size = 100 });
				var errInfoOut = cmd.Parameters.Add(new SqlParameter { ParameterName = "ErrInfo", SqlDbType = System.Data.SqlDbType.VarChar, Direction = System.Data.ParameterDirection.Output, Size = -1 });
				var returnCodeOut = cmd.Parameters.Add(new SqlParameter { ParameterName = "ReturnCode", SqlDbType = System.Data.SqlDbType.Int, Direction = System.Data.ParameterDirection.Output });

				var results = new List<EmployeeDto>();

				await sqlConnection.OpenAsync();
				using (SqlDataReader sqlDataReader = await cmd.ExecuteReaderAsync())
				{
					if (await sqlDataReader.ReadAsync())
					{
						results.Add(new EmployeeDto
						{
							Id				= sqlDataReader.GetInt32("EMPLOYEE_ID"),
							Name			= sqlDataReader.GetString("NAME"),
							ReportsTo		= sqlDataReader.GetInt32("REPORTS_TO"),
							Title			= sqlDataReader.GetString("TITLE"),
							InactiveDate	= sqlDataReader.GetDateTime("INACTIVE_DT"),
							Phone			= sqlDataReader.GetString("PHONE"),
							Email			= sqlDataReader.GetString("EMAIL"),
							LastLogin		= sqlDataReader.GetDateTime("LAST_LOGIN"),
							SystemId		= sqlDataReader.GetString("SYSTEM_ID"),
							GRT0DomainLogin = sqlDataReader.GetString("GRT0DomainLogin")
						});
					}
				}

				return results;
			}
		}

        #region Fields
        private ILogger _logger;
		private DatabaseOptions _databaseOptions;
		#endregion
	}
}
