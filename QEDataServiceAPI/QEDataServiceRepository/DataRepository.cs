using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using QEDataServiceRepository.Models;
using System.Data;
using System.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace QEDataServiceRepository
{
    public class DataRepository
    {
        private ILogger _logger;
        private DomainConfig.DatabaseOptions _databaseOptions;

        public DataRepository (ILogger<DataRepository> logger, IOptions<DomainConfig.DatabaseOptions> databaseOptions)
        {
            _logger = logger; _databaseOptions = databaseOptions.Value;
        }
        public List<AltAddressModel> GetAltAddresses(string ExternalQuoteLocationProductID)
        {
            using (SqlConnection sqlConnection = new SqlConnection(_databaseOptions.QuotingConnectionString))
            using (SqlCommand sqlCommand = new SqlCommand("[Serviceability].[GetBroadbandAlternateAddress]", sqlConnection) { CommandType = CommandType.StoredProcedure })
            {
                List < AltAddressModel > AltAddressList = new List<AltAddressModel>();
                try
                {
                    sqlCommand.Parameters.Add(new SqlParameter("@SessionID", 0) { SqlDbType = SqlDbType.BigInt });
                    sqlCommand.Parameters.Add(new SqlParameter("@graniteQuoteRequestLocationProductID", ExternalQuoteLocationProductID));
                    sqlCommand.Parameters.Add(new SqlParameter("@Vendor", DBNull.Value));
                    sqlCommand.Parameters.Add(new SqlParameter("@MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar, Size = 100 });
                    sqlCommand.Parameters.Add(new SqlParameter("@ApplicationName", DBNull.Value) { SqlDbType = SqlDbType.VarChar, Size = 100 });
                    sqlCommand.Parameters.Add(new SqlParameter("@AppCorrelationID", _databaseOptions.ApplicationName) { SqlDbType = SqlDbType.VarChar, Size = 100 });
                    var errInfoOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "@ErrInfo", SqlDbType = SqlDbType.VarChar, Direction = ParameterDirection.Output, Size = -1 });
                    var returnCodeOut = sqlCommand.Parameters.Add(new SqlParameter { ParameterName = "@ReturnCode", SqlDbType = System.Data.SqlDbType.Int, Direction = ParameterDirection.Output });

                    sqlConnection.Open();
                    using (SqlDataReader sqlDataReader = sqlCommand.ExecuteReader())
                    {
                        while (sqlDataReader.Read())
                        {
                            if (sqlDataReader.Read())
                            {
                                AltAddressList.Add(new AltAddressModel
                                {
                                    Address = Convert.ToString(sqlDataReader.GetValue(0)),
                                    houseNumber = Convert.ToString(sqlDataReader.GetValue(1)),
                                    houseNumberSuffix = Convert.ToString(sqlDataReader.GetValue(2)),
                                    streetPrefix = Convert.ToString(sqlDataReader.GetValue(3)),
                                    streetName = Convert.ToString(sqlDataReader.GetValue(4)),
                                    streetSuffix = Convert.ToString(sqlDataReader.GetValue(5)),
                                    Thoroughfare = Convert.ToString(sqlDataReader.GetValue(6)),
                                    unitType = Convert.ToString(sqlDataReader.GetValue(7)),
                                    unitValue = Convert.ToString(sqlDataReader.GetValue(8)),
                                    elevationType = Convert.ToString(sqlDataReader.GetValue(9)),
                                    elevationValue = Convert.ToString(sqlDataReader.GetValue(10)),
                                    structureType = Convert.ToString(sqlDataReader.GetValue(11)),
                                    structureValue = Convert.ToString(sqlDataReader.GetValue(12)),
                                    rangeStartNumber = Convert.ToString(sqlDataReader.GetValue(13)),
                                    rangeEndNumber = Convert.ToString(sqlDataReader.GetValue(14)),
                                    rangeSideType = Convert.ToString(sqlDataReader.GetValue(15)),
                                    City = Convert.ToString(sqlDataReader.GetValue(16)),
                                    State = Convert.ToString(sqlDataReader.GetValue(17)),
                                    ZipCode = Convert.ToString(sqlDataReader.GetValue(18))
                                });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (ex != null) _logger.LogError(ex, "GetBroadbandAlternateAddress(" + ExternalQuoteLocationProductID + ")");
                }
                return AltAddressList;
            }
        }


    }
}
