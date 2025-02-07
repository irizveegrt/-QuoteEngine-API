using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Domain.Configuration;
using Domain.Model;
using Domain.SAModel;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SqlServer.Server;
using QE.Business.Entities;

namespace ServiceAvailabilityAPI.Repositories
{
    /// <summary>
    /// The DIARepository class is part of the Quoting Engine API. It is responsible for interacting with the database to fetch and store quote related data to the DIA product.
    /// </summary>
    public class DIARepository
    {
        /// <summary>
        /// Private instance of DatabaseOptions used to configure the database connection.
        /// </summary>
        private DatabaseOptions _databaseOptions;

        /// <summary>
        /// Private instance of ILogger used for logging any events or errors that occur within the DIARepository class.
        /// </summary>
        private ILogger _logger;

        /// <summary>
        /// Constructor for the DIARepository class. Initializes a new instance of the DIARepository class with the specified database options and logger factory.
        /// </summary>
        /// <param name="databaseOptions">An IOptions&lt;DatabaseOptions&gt; object that contains the configuration for the database connection.</param>
        /// <param name="loggerFactory">An ILoggerFactory object that will be used to create a logger for the DIARepository class.</param>
        public DIARepository(
            IOptions<DatabaseOptions> databaseOptions,
            ILoggerFactory loggerFactory
        )
        {
            _databaseOptions = databaseOptions.Value;
            _logger = loggerFactory.CreateLogger<DIARepository>();
        }

        /// <summary>
        /// Saves a ServiceAvailabilityRequest to the database using a stored procedure.
        /// </summary>
        /// <param name="newServiceAvailability">The ServiceAvailabilityRequest object to be saved.</param>
        /// <param name="stringconfig">An optional configuration string, default is an empty string.</param>
        /// <param name="rfqNumber">An optional RFQ number, default is an empty string.</param>
        /// <returns>
        /// An asynchronous Task containing an integer representing the PartnerRequestID of the saved ServiceAvailabilityRequest.
        /// If the save is unsuccessful or the input is null, the returned integer will be 0.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute a stored procedure named "Serviceability.SavePartnerRequest" with various parameters.
        /// The method also logs an error if the input ServiceAvailabilityRequest is null.
        /// </remarks>
        public async Task<int> SaveServiceAvailabilityRequest(
            ServiceAvailabilityRequest newServiceAvailability,
            string stringconfig = "",
            string rfqNumber = ""
        )
        {
            if (newServiceAvailability == null)
            {
                _logger.LogError(
                    $"Error in SaveServiceAvailabilityRequest, no request type present on ServiceAvailability submitted."
                );
                return 0;
            }

            var p = new DynamicParameters();

            p.Add(
                "@RequestTypeID",
                value: newServiceAvailability.RequestTypeID,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@QuoteRequestLocationProductIDs",
                GetIDsTableParameter(newServiceAvailability).AsTableValuedParameter("[dbo].[IDs]")
            );

            p.Add(
                "@RFQNumber",
                value: rfqNumber,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@configString",
                value: stringconfig,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@PartnerRequestID",
                value: null,
                dbType: DbType.Int32,
                direction: ParameterDirection.Output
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

            using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
            await cnn.QueryAsync(
                "Serviceability.SavePartnerRequest",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@PartnerRequestID") == null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
            }

            return (p.Get<dynamic>("@PartnerRequestID") == null)
                ? 0
                : p.Get<int>("@PartnerRequestID");
        }

        /// <summary>
        /// Generates a list of SqlDataRecord objects containing the ID of the ServiceAvailabilityRequest.
        /// </summary>
        /// <param name="req">The ServiceAvailabilityRequest object containing the QuoteRequestLocationProductID.</param>
        /// <returns>A list of SqlDataRecord objects with a single record containing the ID of the ServiceAvailabilityRequest.</returns>
        private List<SqlDataRecord> GetIDsTableParameter(ServiceAvailabilityRequest req)
        {
            var dataTable = new List<SqlDataRecord>();
            SqlMetaData[] metaData = { new SqlMetaData("ID", SqlDbType.Int) };

            var record = new SqlDataRecord(metaData);
            record.SetValue(0, req.QuoteRequestLocationProductID);
            dataTable.Add(record);

            return dataTable;
        }

        /// <summary>
        /// Asynchronously saves the response of an RFQ (Request for Quote) from the EasyQuote service into the database.
        /// </summary>
        /// <param name="partnerRequestID">The ID of the partner request.</param>
        /// <param name="mSPostResponse">An object containing the response data from the EasyQuote service.</param>
        /// <param name="errorMsg">An optional error message, if any error occurred during the process (default is an empty string).</param>
        /// <returns>
        /// A task that represents the asynchronous save operation. The task result contains the ID of the saved partner response, or 0 if the save was unsuccessful.
        /// </returns>
        /// <remarks>
        /// This method uses a stored procedure named "Serviceability.SavePostRFQResponse" to save the response data into the database.
        /// It also logs an error if the partnerRequestID is 0, indicating that there is no request type present on the ServiceAvailability submitted.
        /// </remarks>
        public async Task<int> SaveRFQEasyQuoteResponse(
            int partnerRequestID,
            MSPostResponse mSPostResponse,
            string errorMsg = ""
        )
        {
            if (partnerRequestID == 0)
            {
                _logger.LogError(
                    $"Error in SaveRFQEasyQuoteResponse, no request type present on ServiceAvailability submitted."
                );
                return 0;
            }

            var p = new DynamicParameters();

            p.Add(
                "@PartnerRequestID",
                value: partnerRequestID,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );

            if (!string.IsNullOrEmpty(errorMsg))
            {
                p.Add(
                    "@PartnerStatus",
                    value: "Error",
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@PartnerMessage",
                    value: errorMsg,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
            }
            else
            {
                p.Add(
                    "@PartnerStatus",
                    value: "Completed",
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
            }

            p.Add(
                "@RFQTrackingNumber",
                value: mSPostResponse == null ? null : mSPostResponse.rfqTrackNum.ToString(),
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@RFQID",
                value: mSPostResponse == null ? null : mSPostResponse.rfqId,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@RFQNotes",
                value: mSPostResponse == null ? null : mSPostResponse.rfqNote,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@CallRemaining",
                value: mSPostResponse == null ? null : mSPostResponse.callRemaining,
                dbType: DbType.Int64,
                direction: ParameterDirection.Input
            );

            p.Add(
                "@PartnerResponseID",
                value: null,
                dbType: DbType.Int32,
                direction: ParameterDirection.Output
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

            using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
            await cnn.QueryAsync(
                "Serviceability.SavePostRFQResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@PartnerResponseID") == null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
            }

            return (p.Get<dynamic>("@PartnerResponseID") == null)
                ? 0
                : p.Get<int>("@PartnerResponseID");
        }

        /// <summary>
        /// Asynchronously saves all quote details and response information to the database using a stored procedure.
        /// </summary>
        /// <param name="partnerRequestID">The partner request ID associated with the quote details.</param>
        /// <param name="quoteLocationProductID">The quote location product ID associated with the quote details.</param>
        /// <param name="rfqNumber">The RFQ number associated with the quote details.</param>
        /// <param name="quoteDetail">An MSResponse object containing the quote detail information.</param>
        /// <param name="productType">The product type associated with the quote details.</param>
        /// <param name="accessType">The access type associated with the quote details.</param>
        /// <param name="errorMsg">(Optional) An error message to be saved with the quote details. Default is an empty string.</param>
        /// <returns>
        /// An integer representing the response ID of the saved quote details. Returns 0 if the partnerRequestID is 0 or if the response ID is null.
        /// Returns -99 if there are no sqlDataRecords.
        /// </returns>
        public async Task<int> SaveAllQuoteDetailsPlusResponse(
            int partnerRequestID,
            int quoteLocationProductID,
            string rfqNumber,
            MSResponse quoteDetail,
            string productType,
            string accessType,
            string errorMsg = ""
        )
        {
            if (partnerRequestID == 0)
            {
                _logger.LogError(
                    $"Error in SaveAllQuoteDetailsPlusResponse, no request type present on ServiceAvailability submitted."
                );
                return 0;
            }

            var p = new DynamicParameters();

            p.Add(
                "@PartnerRequestID",
                value: partnerRequestID,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@RFQNumber",
                value: rfqNumber,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@RFQNotes",
                value: "",
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );

            if (string.IsNullOrEmpty(errorMsg))
            {
                p.Add(
                    "@RFQStatus",
                    value: "Completed",
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                List<SqlDataRecord> sqlDataRecords = GetDIADetailResponseParameter(
                    quoteLocationProductID,
                    quoteDetail,
                    rfqNumber,
                    productType,
                    accessType
                );
                if (sqlDataRecords.Count > 0)
                    p.Add(
                        "@LocationProductData",
                        sqlDataRecords.AsTableValuedParameter("[Serviceability].[AllQuoteDetail]")
                    );
                else
                    return -99;
            }
            else
            {
                p.Add(
                    "@RFQStatus",
                    value: errorMsg == "No quotes returned." ? "Completed" : "Error",
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@PartnerMessage",
                    value: errorMsg,
                    dbType: DbType.String,
                    direction: ParameterDirection.Input
                );
            }
            p.Add(
                "@ResponseID",
                value: null,
                dbType: DbType.Int32,
                direction: ParameterDirection.Output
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

            using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
            await cnn.QueryAsync(
                "Serviceability.SaveAllQuoteDetailsResponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            if (p.Get<dynamic>("@ResponseID") == null)
            {
                var errInfo = p.Get<dynamic>("@ErrInfo");
                var errCode = p.Get<dynamic>("@ReturnCode");
            }

            return (p.Get<dynamic>("@ResponseID") == null) ? 0 : p.Get<int>("@ResponseID");
        }

        /// <summary>
        /// Generates a list of SqlDataRecord objects containing quote details and related information.
        /// </summary>
        /// <param name="quoteLocationProductID">An integer representing the Quote Location Product ID.</param>
        /// <param name="quoteDetail">An MSResponse object containing quote details.</param>
        /// <param name="rfqNumber">A string representing the RFQ (Request for Quote) number.</param>
        /// <param name="productType">A string representing the product type.</param>
        /// <param name="accessType">A string representing the Access type.</param>
        /// <returns>A list of SqlDataRecord objects containing quote details and related information.</returns>
        /// <remarks>
        /// This function processes the quote details and related information from the MSResponse object and
        /// creates a list of SqlDataRecord objects with the appropriate data. It also handles various data
        /// transformations and mappings for specific fields.
        /// </remarks>
        private List<SqlDataRecord> GetDIADetailResponseParameter(
            int quoteLocationProductID,
            MSResponse quoteDetail,
            string rfqNumber,
            string productType,
            string accessType
        )
        {
            var dataTable = new List<SqlDataRecord>();

            try
            {
                SqlMetaData[] metaData =
                {
                    new SqlMetaData("RowID", SqlDbType.Int),
                    new SqlMetaData("QuoteLocationProductID", SqlDbType.Int),
                    new SqlMetaData("RFQNumber", SqlDbType.VarChar, 100),
                    new SqlMetaData("ProviderId", SqlDbType.Int),
                    new SqlMetaData("TermMonths", SqlDbType.Int),
                    new SqlMetaData("ProviderName", SqlDbType.VarChar, 100),
                    new SqlMetaData("ExternalQuoteLocationId", SqlDbType.VarChar, 255),
                    new SqlMetaData("ExternalQuoteId", SqlDbType.VarChar, 255),
                    new SqlMetaData("LocationName", SqlDbType.VarChar, 255),
                    new SqlMetaData("Npanxx", SqlDbType.VarChar, 10),
                    new SqlMetaData("address", SqlDbType.VarChar, 150),
                    new SqlMetaData("City", SqlDbType.VarChar, 50),
                    new SqlMetaData("State", SqlDbType.VarChar, 50),
                    new SqlMetaData("Zip", SqlDbType.VarChar, 15),
                    new SqlMetaData("ReadFlag", SqlDbType.VarChar, 1),
                    new SqlMetaData("LocationServiceStatus", SqlDbType.VarChar, 10),
                    new SqlMetaData("LocationBecameReadyOn", SqlDbType.VarChar, 200),
                    new SqlMetaData("ProductSku", SqlDbType.VarChar, 255),
                    new SqlMetaData("ProductName", SqlDbType.VarChar, 255),
                    new SqlMetaData("ProductClass", SqlDbType.VarChar, 50),
                    new SqlMetaData("ProductSubClass", SqlDbType.VarChar, 50),
                    new SqlMetaData("ProductGroup", SqlDbType.VarChar, 50),
                    new SqlMetaData("ProductSubGroup", SqlDbType.VarChar, 25),
                    new SqlMetaData("ProductType", SqlDbType.VarChar, 25),
                    new SqlMetaData("ProductSubType", SqlDbType.VarChar, 30),
                    new SqlMetaData("Distance", SqlDbType.VarChar, 30),
                    new SqlMetaData("PerLocComments", SqlDbType.VarChar, 100),
                    new SqlMetaData("AmountType", SqlDbType.VarChar, 10),
                    new SqlMetaData("Instance", SqlDbType.VarChar, 100),
                    new SqlMetaData("Market", SqlDbType.VarChar, 100),
                    new SqlMetaData("SubMarket", SqlDbType.VarChar, 100),
                    new SqlMetaData("DistMin", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("DistMax", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("UnitMin", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("UnitMax", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("Quantity", SqlDbType.Int),
                    new SqlMetaData("Amount", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("Cost", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("Markup", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("Discount", SqlDbType.Decimal, 18, 2),
                    new SqlMetaData("Total", SqlDbType.Decimal, 8, 2),
                    new SqlMetaData("PromotionGroup", SqlDbType.VarChar, 100),
                    new SqlMetaData("PromotionName", SqlDbType.VarChar, 100),
                    new SqlMetaData("PromotionCode", SqlDbType.VarChar, 100),
                    //To Granite Transformation
                    new SqlMetaData("GraniteProductFamily", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteProductType", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteProductDescription", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteProductGroup", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteProductDetail1", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteProductDetail2", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteProductDetail3", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteAccessType", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteVendor", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteSpeed", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteSpeedUnit", SqlDbType.VarChar, 100),
                    new SqlMetaData("GraniteNetworkStatus", SqlDbType.VarChar, 100),
                    new SqlMetaData("BuildingName", SqlDbType.VarChar, 255),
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
                                record.SetValue(
                                    record.GetOrdinal("QuoteLocationProductID"),
                                    quoteLocationProductID
                                );
                                record.SetValue(record.GetOrdinal("RFQNumber"), rfqNumber);

                                record.SetValue(record.GetOrdinal("TermMonths"), qd.term_months);

                                record.SetValue(record.GetOrdinal("ProviderId"), pd.provider_id);
                                record.SetValue(
                                    record.GetOrdinal("ProviderName"),
                                    pd.provider_name
                                );

                                Location_Info _location_Info = loc.location_info;

                                record.SetValue(
                                    record.GetOrdinal("LocationName"),
                                    _location_Info.location_name
                                );
                                record.SetValue(record.GetOrdinal("Npanxx"), _location_Info.npanxx);
                                record.SetValue(
                                    record.GetOrdinal("address"),
                                    _location_Info.address
                                );
                                record.SetValue(record.GetOrdinal("City"), _location_Info.city);
                                record.SetValue(record.GetOrdinal("State"), _location_Info.state);
                                record.SetValue(record.GetOrdinal("Zip"), _location_Info.zip);
                                //record.SetValue(record.GetOrdinal("ReadFlag"), _location_Info.read);
                                record.SetValue(
                                    record.GetOrdinal("LocationServiceStatus"),
                                    _location_Info.service_status
                                );
                                record.SetValue(
                                    record.GetOrdinal("LocationBecameReadyOn"),
                                    _location_Info.became_ready_on
                                ); // Convert.ToDateTime(_location_Info.became_ready_on));
                                record.SetValue(
                                    record.GetOrdinal("BuildingName"),
                                    _location_Info.building_name
                                );

                                Quote_Location_Info _quote_location_info = loc.quote_location_info;
                                record.SetValue(
                                    record.GetOrdinal("ExternalQuoteLocationId"),
                                    _quote_location_info.quote_location_id
                                );
                                record.SetValue(
                                    record.GetOrdinal("ExternalQuoteId"),
                                    _quote_location_info.external_quote_id
                                );
                                record.SetValue(
                                    record.GetOrdinal("ReadFlag"),
                                    _quote_location_info.show
                                );                              

                                record.SetValue(record.GetOrdinal("ProductSku"), sku.sku);
                                record.SetValue(record.GetOrdinal("ProductName"), sku.name);
                                record.SetValue(record.GetOrdinal("ProductClass"), sku._class);
                                record.SetValue(record.GetOrdinal("ProductSubClass"), sku.subclass);
                                record.SetValue(record.GetOrdinal("ProductGroup"), sku.group);
                                record.SetValue(record.GetOrdinal("ProductSubGroup"), sku.subgroup);
                                record.SetValue(record.GetOrdinal("ProductType"), sku.type);
                                record.SetValue(record.GetOrdinal("ProductSubType"), sku.subtype);
                                record.SetValue(record.GetOrdinal("Distance"), sku.distance);
                                record.SetValue(
                                    record.GetOrdinal("PerLocComments"),
                                    sku.per_loc_comments
                                );
                                record.SetValue(record.GetOrdinal("AmountType"), sku.amount_type);
                                record.SetValue(record.GetOrdinal("Instance"), sku.instance);
                                record.SetValue(record.GetOrdinal("Market"), sku.market);
                                record.SetValue(record.GetOrdinal("SubMarket"), sku.submarket);

                                record.SetValue(
                                    record.GetOrdinal("DistMin"),
                                    Convert.ToDecimal(sku.dist_min)
                                );
                                record.SetValue(
                                    record.GetOrdinal("DistMax"),
                                    Convert.ToDecimal(sku.dist_max)
                                );
                                record.SetValue(
                                    record.GetOrdinal("UnitMin"),
                                    Convert.ToDecimal(sku.unit_min)
                                );
                                record.SetValue(
                                    record.GetOrdinal("UnitMax"),
                                    Convert.ToDecimal(sku.unit_max)
                                );

                                record.SetValue(
                                    record.GetOrdinal("Quantity"),
                                    Convert.ToInt32(sku.qty)
                                );
                                record.SetValue(
                                    record.GetOrdinal("Amount"),
                                    Convert.ToDecimal(sku.amount)
                                );
                                record.SetValue(
                                    record.GetOrdinal("Cost"),
                                    Convert.ToDecimal(sku.cost)
                                );
                                record.SetValue(
                                    record.GetOrdinal("Markup"),
                                    Convert.ToDecimal(sku.markup)
                                );
                                record.SetValue(
                                    record.GetOrdinal("Discount"),
                                    Convert.ToDecimal(sku.discount)
                                );
                                record.SetValue(
                                    record.GetOrdinal("Total"),
                                    Convert.ToDecimal(sku.total)
                                );
                                record.SetValue(
                                    record.GetOrdinal("PromotionGroup"),
                                    sku.promotion_group
                                );
                                record.SetValue(
                                    record.GetOrdinal("PromotionName"),
                                    sku.promotion_code
                                );
                                record.SetValue(
                                    record.GetOrdinal("PromotionCode"),
                                    sku.promotion_code
                                );

                                /*

                                //To Granite Transformation
                                string[] strTransform = new string[] { }; //e.g: "subgroup": "100M FastE",
                                var strAccess = string.Empty;

                                var strSpeed = string.Empty;
                                if (!string.IsNullOrEmpty(sku.subgroup))
                                {
                                    strTransform = sku.subgroup.Split(" ");
                                    strAccess =
                                        strTransform.Length > 0 ? strTransform[0] : string.Empty; //e.g  exceptional:  "subgroup": "Standard"
                                }

                                if (strTransform.Length == 2)
                                {
                                    strAccess =
                                        strTransform[1]
                                            .Equals("DS1", StringComparison.OrdinalIgnoreCase)
                                            ? "T1"
                                        : strTransform[1]
                                            .Equals("ANY", StringComparison.OrdinalIgnoreCase)
                                            ? "ANY"
                                        : strTransform[1]
                                            .Equals("EOC", StringComparison.OrdinalIgnoreCase)
                                            ? "EOC"
                                        : strTransform[1]
                                            .Equals("EoFW", StringComparison.OrdinalIgnoreCase)
                                            ? "FW"
                                        : strTransform[1]
                                            .Equals("FASTE", StringComparison.OrdinalIgnoreCase)
                                            ? (
                                                pd.provider_name.Equals("Granite Grid")
                                                    ? "FE TAIL"
                                                    : "FE"
                                            )
                                        : strTransform[1]
                                            .Equals("GIGE", StringComparison.OrdinalIgnoreCase)
                                            ? (
                                                pd.provider_name.Equals("Granite Grid")
                                                    ? "GE TAIL"
                                                    : "GE"
                                            )
                                        : strTransform[1]
                                            .Equals("FIBPLS", StringComparison.OrdinalIgnoreCase)
                                            ? strTransform[1] //TBD
                                        : strTransform[1];

                                    strSpeed = strTransform[0].Replace("M", "");
                                }
                                else if (
                                    !string.IsNullOrEmpty(sku.subgroup)
                                    && sku.subgroup.Equals("DS-1")
                                ) //e.g "subgroup": "DS-1",
                                {
                                    strAccess = "T1";
                                    strSpeed = sku.type;
                                }
                                else
                                {
                                    continue;
                                }

                                */

                                //To Granite Transformation
                                string[] strTransform = new string[] { };                                

                                var strSpeed = string.Empty;
                                if (!string.IsNullOrEmpty(sku.subgroup))
                                {
                                    strTransform = sku.subgroup.Split(" ");                                  
                                }

                                if (strTransform.Length == 2)
                                {
                                    strSpeed = strTransform[0].Replace("M", "");
                                }
                                else if (
                                    !string.IsNullOrEmpty(sku.subgroup)
                                    && sku.subgroup.Equals("DS-1")
                                ) //e.g "subgroup": "DS-1",
                                {                                   
                                    strSpeed = sku.type;
                                }
                                else
                                {
                                    continue;
                                }

                                /* Pim Category: Granite* fields used in Pim inputs */

                                record.SetValue(record.GetOrdinal("GraniteAccessType"), accessType);
                                record.SetValue(
                                    record.GetOrdinal("GraniteVendor"),
                                    DoMapVendor(pd.provider_name, productType)
                                );

                                record.SetValue(
                                    record.GetOrdinal("GraniteNetworkStatus"),
                                    DoMapVendorToGrtNewtork(pd.provider_name)
                                );

                                string strConvertUnit = "KBPS";
                                string strConvertSpeed = ConvertToKBPS(
                                    strSpeed,
                                    out strConvertUnit
                                );
                                record.SetValue(record.GetOrdinal("GraniteSpeed"), strConvertSpeed);
                                record.SetValue(
                                    record.GetOrdinal("GraniteSpeedUnit"),
                                    strConvertUnit
                                ); //e.g 100M
                                // TODO network status?
                                dataTable.Add(record);
                            }
                        }
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a9023e40-c18d-4d96-932f-3c25b33ea2d5) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (882e3d75-4085-41d9-90a1-7f044b98ae7c) Exception: {ex.Message}"
                );
            }

            return dataTable;
        }

        /// <summary>
        /// Maps a given provider name and product type to a standardized vendor name.
        /// </summary>
        /// <param name="providerName">The name of the provider to be mapped.</param>
        /// <param name="produtType">The type of the product associated with the provider.</param>
        /// <returns>Returns a standardized vendor name based on the input provider name and product type.</returns>
        /// <remarks>
        /// This function uses a switch statement to match the input provider name with a standardized vendor name.
        /// The StringComparison.InvariantCultureIgnoreCase option is used to make the comparison case-insensitive.
        /// In some cases, the product type is also considered to determine the appropriate vendor name.
        /// If no match is found, the function returns the input provider name in uppercase.
        /// </remarks>
        public string DoMapVendor(string providerName, string produtType)
        {
            switch (providerName)
            {
                case string s
                    when s.StartsWith("AT&T", StringComparison.InvariantCultureIgnoreCase):
                    return "ATT";

                case string s
                    when s.StartsWith("Alta", StringComparison.InvariantCultureIgnoreCase):
                    return "Alta Fiber";

                case string s
                    when s.StartsWith("Comcast", StringComparison.InvariantCultureIgnoreCase):
                    return "Comcast";

                case string s when s.StartsWith("Cox", StringComparison.InvariantCultureIgnoreCase):
                    return "COX";

                case "Consolidated Legacy":
                case "FairPoint":
                case "Consolidated Communications":
                    return "CONSOLIDATED";

                case "FairPoint PRI":
                    return "FAIRPOINT";

                case string s
                    when s.StartsWith("Beyond Reach", StringComparison.InvariantCultureIgnoreCase):
                    return "BEYONDREACH";

                case string s
                    when s.StartsWith("Frontier", StringComparison.InvariantCultureIgnoreCase):
                    return "Frontier";

                case string s
                    when s.StartsWith("CenturyLink", StringComparison.InvariantCultureIgnoreCase):
                case "Lumen":
                    return "CENTURYLINK";
                case string x
                    when x.StartsWith("Level 3", StringComparison.InvariantCultureIgnoreCase):
                {
                    if (produtType == "GSE")
                        return "Level 3";
                    else
                        return "CENTURYLINK";
                }

                case string s
                    when s.StartsWith("Verizon", StringComparison.InvariantCultureIgnoreCase):
                    return "Verizon";

                case string s
                    when s.StartsWith("Windstream", StringComparison.InvariantCultureIgnoreCase):
                    return "Windstream";

                case string s when s.StartsWith("WOW", StringComparison.InvariantCultureIgnoreCase):
                    return "WOW";

                case string s
                    when s.StartsWith("Ziply", StringComparison.InvariantCultureIgnoreCase):
                    return "ZIPLY FIBER";

                case string s
                    when s.StartsWith("Lightpath", StringComparison.InvariantCultureIgnoreCase):
                    return "Altice - Lightpath";

                case string s
                    when s.StartsWith("FirstLight", StringComparison.InvariantCultureIgnoreCase):
                    return "First Light Fiber";

                case string s
                    when s.StartsWith("Logix", StringComparison.InvariantCultureIgnoreCase):
                    return "Alpheus";

                case string s
                    when s.StartsWith("Granite", StringComparison.InvariantCultureIgnoreCase):
                    //Granite Grid , Granite Fiber
                    return "Granite";

                case string s
                    when s.StartsWith("Rogers", StringComparison.InvariantCultureIgnoreCase):
                    return "RCN";

                case string s
                    when s.StartsWith("Midco", StringComparison.InvariantCultureIgnoreCase):
                    return "MIDCO";

                case string s when s.StartsWith("TPx", StringComparison.InvariantCultureIgnoreCase):
                    return "TPX";

                case string s
                    when s.StartsWith("2pifi", StringComparison.InvariantCultureIgnoreCase):
                    return "2PIFI";

                case string s
                    when s.StartsWith("Everstream", StringComparison.InvariantCultureIgnoreCase):
                    return "EVER STREAM";

                case string s
                    when s.StartsWith("C Spire", StringComparison.InvariantCultureIgnoreCase):
                    return "CSPIRE";

                case string s
                    when s.StartsWith("Shaw", StringComparison.InvariantCultureIgnoreCase):
                    return "SHAW";

                case string s
                    when s.StartsWith("Uniti", StringComparison.InvariantCultureIgnoreCase):
                    return "UNITI";

                case string s
                    when s.StartsWith("Zayo", StringComparison.InvariantCultureIgnoreCase):
                    return "ZAYO";

                default:
                    return providerName.ToUpper();
            }
        }

        /// <summary>
        /// Maps a given provider name to either "OnNet" or "OffNet" based on the provider's presence in predefined lists of OnNet and OffNet providers.
        /// </summary>
        /// <param name="providerName">The name of the provider to be mapped.</param>
        /// <returns>Returns "OnNet" if the provider is found in the OnNet list, "OffNet" if the provider is found in the OffNet list, or "OffNet" if the provider is not found in either list.</returns>
        public string DoMapVendorToGrtNewtork(string providerName)
        {
            List<string> strOnNet = new List<string>()
            {
                "Alpheus",
                " AltaFiber",
                "Altice",
                "Arvig",
                "AT&T ASE",
                "AT&T Blitz",
                "AT&T Promo Tier",
                "Atlantic Broadband",
                "Bell Canada",
                "Comcast Fiber",
                "Comcast HFC",
                "Consolidated Legacy",
                "Cox",
                "Cox HFC",
                "Crown Castle",
                "C Spire",
                "CenturyLink MOE",
                "CenturyLink+",
                "Cincinnati Bell",
                "Everstream",
                "FairPoint",
                "FiberLight",
                "FirstLight",
                "Frontier - EPATH",
                "Granite Fiber",
                "Granite Grid",
                "Hargray",
                "IndaTel",
                "Level 3 (TWT)",
                "Lightpath",
                "Logix",
                "LS Networks",
                "Mediacom",
                "MetroNet",
                "Midco",
                "Midco HFC",
                "Pilot Fiber",
                "Rogers",
                "Rogers - HFC",
                "Segra",
                "Shaw - EoD",
                "Shentel",
                "Sparklight",
                "Spectrum",
                "Telus",
                "Uniti",
                "UPN",
                "Verizon",
                "Verizon TLS",
                "Vyve",
                "Wave",
                "Walmart Tenant Access",
                "Windstream",
                "Windstream - API",
                "Windstream API",
                "WOW HFC",
                "WOW!",
                "Zayo",
                "Ziply",
            };

            List<string> strOffNet = new List<string>()
            {
                "Accelecom",
                "123Net",
                "2pifi",
                "AireSpring",
                "Alaska Communications",
                "Allstream",
                "Altafiber (DIA)",
                "AT&T ADI",
                "Beyond Reach",
                "Breezeline",
                "Brightspeed",
                "Claro",
                "CenturyLink",
                "Centurylink Fiber+",
                "Cogent",
                "Comcast EDI",
                "Conterra",
                "COX DIA Essentials",
                "Dobson",
                "Frontier",
                "Frontier -EIA",
                "GCI",
                "GeoLinks",
                "Great Plains",
                "GTT",
                "Hawaii Telecom",
                "Hunter Communications",
                "Level 3 (Legacy)",
                "Liberty",
                "McDonough Telco",
                "Nex-Tech",
                "Nitel",
                "Paxio",
                "PenTel",
                "Ritter",
                "Shaw",
                "Skywire",
                "SPECTRUM FIA",
                "Southern Light",
                "Summit",
                "Towerstream",
                "UNITI DIA",
                "TPx",
                "TPx Communications",
                "Verizon - IDE Essentials",
                "Verizon IDE",
                "Verizon PRI",
                "Fairpoint PRI",
                "Vexus",
                "Windstream Fixed Wireless",
            };

            if (
                strOnNet.Exists(i =>
                    i.Equals(providerName, StringComparison.InvariantCultureIgnoreCase)
                )
            )
            {
                return "OnNet";
            }
            else if (
                strOffNet.Exists(i =>
                    i.Equals(providerName, StringComparison.InvariantCultureIgnoreCase)
                )
            )
            {
                return "OffNet";
            }

            return "OffNet";
        }

        /// <summary>
        /// Granite uses Kbps speed in PIM
        /// </summary>
        /// <param name="strSpeed"></param>
        /// <param name="unit"></param>
        /// <returns></returns>
        public string ConvertToKBPS(string strSpeed, out string unit)
        {
            unit = "KBPS";
            if (Convert.ToDecimal(strSpeed) >= 1000)
            {
                strSpeed = ((Convert.ToDecimal(strSpeed) / 1000) * 1024 * 1024).ToString();
                unit = "KBPS";
            }
            else
                strSpeed = (Convert.ToDecimal(strSpeed) * 1024).ToString();

            return strSpeed;
        }

        /// <summary>
        /// Asynchronously retrieves a tuple containing the count and a list of PimSearch objects based on the provided partnerResponseID.
        /// </summary>
        /// <param name="partnerResponseID">An integer representing the partner response ID to filter the results.</param>
        /// <returns>
        /// A tuple containing:
        /// - An integer representing the count of PimSearch objects retrieved.
        /// - A list of PimSearch objects filtered by the provided partnerResponseID.
        /// </returns>
        /// <remarks>
        /// This method connects to the database using the QuotingConnectionString, and retrieves the required data from the
        /// [Serviceability].[PartnerResponseLocationProductDetail] table using a SQL query. The query selects specific columns
        /// and renames them to match the PimSearch object properties. The results are filtered by the provided partnerResponseID.
        /// </remarks>
        public async Task<(int, List<PimSearch>)> GetServiceabilityResponse_inline(
            int partnerResponseID
        )
        {
            using (var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString))
            {
                var parameters = new { RecordId = partnerResponseID };
                var query = string.Format(
                    @"select 
					partnerResponseLocationProductID [CallerQueryId], GraniteProductFamily [ProductFamily],
					GraniteProductType [ProductType], 'LAYER 3' [ProductGroup],
					'FE' [AccessType], 'MONTHLY SERVICE' [ProductDetail1],null [ProductDetail2], 
					'AireSpring' [VendorName], null [StateCode], null [CostLevelTier], 
					concat(TermMonth/12,' YR' ) [ContractTerm],
					(GraniteSpeed*1024) [DownloadSpeedInKbps] ,(GraniteSpeed*1024) [UploadSpeedInKbps]
					from  [Serviceability].[PartnerResponseLocationProductDetail]
					where PartnerResponseId = @RecordId
				"
                );

                var productList = await cnn.QueryAsync<PimSearch>(query, parameters);

                return (
                    productList == null ? 0 : productList.Count(),
                    productList == null ? null : productList.ToList()
                );
            }
        }

        /// <summary>
        /// Asynchronously retrieves the RFQ (Request for Quote) tracking number for a specific quote request location product, partner request, and product type.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The unique identifier of the quote request location product.</param>
        /// <param name="partnerRequestId">The unique identifier of the partner request. If the input is an empty string or null, it will be converted to 0.</param>
        /// <param name="productType">The type of the product for which the RFQ tracking number is being requested.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the RFQ tracking number as a string. If no tracking number is found, an empty string is returned.</returns>
        /// <remarks>
        /// This method connects to the Quoting database using the provided connection string and executes a SQL query to fetch the RFQ tracking number.
        /// The query is performed on the quote.QuoteRequestLocationProduct, Serviceability.PartnerRequestQuoteLocationProduct, and Serviceability.PartnerResponse tables.
        /// The query filters the results based on the input parameters and a specific created date.
        /// </remarks>
        public async Task<string> GetRFQTrackingNumber(
            int quoteRequestLocationProductId,
            string partnerRequestId,
            string productType
        )
        {
            using (var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString))
            {
                //var parameters = new { QuoteRequestLocationProductId = quoteRequestLocationProductId, PartnerRequestId = partnerRequestId };
                int PartnerRequestId = string.IsNullOrEmpty(partnerRequestId)
                    ? 0
                    : Int32.Parse(partnerRequestId);
                var p = new DynamicParameters();
                p.Add(
                    "@PartnerRequestId",
                    value: PartnerRequestId,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@QuoteRequestLocationProductId",
                    value: quoteRequestLocationProductId,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                p.Add(
                    "@ProductType",
                    value: productType,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );
                var query = string.Format(
                    @"select distinct r.RFQTrackingNumber from quote.QuoteRequestLocationProduct pr
				join [Serviceability].PartnerRequestQuoteLocationProduct q ON pr.QuoteRequestLocationProductId = q.QuoteRequestLocationProductId
				join [Serviceability].PartnerResponse r on q.PartnerRequestId = r.PartnerRequestId
				where pr.ProductType = @ProductType
				and pr.CreatedDate > '9/1/2022'	
				and pr.QuoteRequestLocationProductId = @QuoteRequestLocationProductId
				and q.PartnerRequestId = @PartnerRequestId
				"
                );
                var rfqTrackNo = await cnn.QueryAsync<string>(
                    query,
                    param: p,
                    commandType: CommandType.Text,
                    commandTimeout: 600
                );
                var rfqTrackNos = rfqTrackNo.Count() > 0 ? rfqTrackNo.ToList().ToArray() : null;
                return rfqTrackNos != null ? rfqTrackNos[0].ToString() : "";
            }
        }

        /// <summary>
        /// Asynchronously retrieves the PartnerRequestId associated with the given QuoteRequestLocationProductId.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The QuoteRequestLocationProductId to search for in the database.</param>
        /// <returns>A Task&lt;string&gt; representing the PartnerRequestId as a string, or an empty string if not found.</returns>
        /// <remarks>
        /// This method connects to the Quoting database and queries the [Quoting].[Serviceability].[PartnerRequestQuoteLocationProduct] table.
        /// It selects the TOP (1) PartnerRequestId where the QuoteRequestLocationProductId matches the provided parameter.
        /// The method uses Dapper to execute the query and returns the result as a string.
        /// </remarks>
        public async Task<string> GetPartnerRequestId(int quoteRequestLocationProductId)
        {
            using (var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString))
            {
                var p = new DynamicParameters();
                p.Add(
                    "@QuoteRequestLocationProductId",
                    value: quoteRequestLocationProductId,
                    dbType: DbType.Int32,
                    direction: ParameterDirection.Input
                );

                var query = string.Format(
                    @"SELECT TOP (1)[PartnerRequestId]
					FROM [Quoting].[Serviceability].[PartnerRequestQuoteLocationProduct]
					Where QuoteRequestLocationProductId = @QuoteRequestLocationProductId
				"
                );
                var PartnerId = await cnn.QueryAsync<int>(
                    query,
                    param: p,
                    commandType: CommandType.Text,
                    commandTimeout: 600
                );
                var PartnerIds = PartnerId.Count() > 0 ? PartnerId.ToList().ToArray() : null;
                return PartnerIds != null ? PartnerIds[0].ToString() : "";
            }
        }

        /// <summary>
        /// Asynchronously retrieves serviceability response data for the PIM Proccess from the database using a stored procedure.
        /// </summary>
        /// <param name="partnerResponseID">The partner response ID to filter the results.</param>
        /// <returns>
        /// A tuple containing:
        /// - An integer value representing the status of the operation (0 for null results, 2 for successful retrieval).
        /// - An IEnumerable of dynamic objects representing the first result set.
        /// - A List of GraniteDefaultRateAndCost objects representing the second result set.
        /// </returns>
        /// <remarks>
        /// This method uses Dapper to execute the "InternalService.GetPIMDetailsByReponse" stored procedure with the provided parameters.
        /// It then reads the results into two separate collections and returns them as a tuple.
        /// </remarks>
        public async Task<(
            int,
            IEnumerable<dynamic> resultSet,
            List<GraniteDefaultRateAndCost> resultGraniteRateSet
        )> GetServiceabilityResponse(int partnerResponseID)
        {
            var p = new DynamicParameters();

            p.Add(
                "@PartnerResponseID",
                value: partnerResponseID,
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

            using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
            //var results = await cnn.QueryAsync<dynamic>("InternalService.GetPIMDetailsByReponse", param: p, commandType: CommandType.StoredProcedure, commandTimeout: 600);
            var results = await cnn.QueryMultipleAsync(
                "InternalService.GetPIMDetailsByReponse",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            var result1 = results.Read<dynamic>();
            var result2 = results.Read<GraniteDefaultRateAndCost>();
            return results == null ? (0, null, null) : (2, result1, result2.ToList());
        }

        public async Task<(
            int,
            IEnumerable<dynamic> resultSet,
            List<GraniteDefaultRateAndCost> resultGraniteRateSet
        )> GetDIAUpdateDetails(int quoteLocationProductID, string vendor, decimal speedInMbps)
        {
            var p = new DynamicParameters();
            var mappedVendor = DoMapVendor(vendor, "");
            p.Add(
                "@QuoteLocationProductID",
                value: quoteLocationProductID,
                dbType: DbType.Int32,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@Vendor",
                value: mappedVendor,
                dbType: DbType.String,
                direction: ParameterDirection.Input
            );
            p.Add(
                "@Speed",
                value: speedInMbps,
                dbType: DbType.Decimal,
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

            using var cnn = new SqlConnection(_databaseOptions.QuotingConnectionString);
            var results = await cnn.QueryMultipleAsync(
                "InternalService.GetPIMDetailsForDIAUpdateQuote",
                param: p,
                commandType: CommandType.StoredProcedure,
                commandTimeout: 600
            );

            var result1 = results.Read<dynamic>();
            var result2 = results.Read<GraniteDefaultRateAndCost>();
            return results == null ? (0, null, null) : (2, result1, result2.ToList());
        }
    }
}
