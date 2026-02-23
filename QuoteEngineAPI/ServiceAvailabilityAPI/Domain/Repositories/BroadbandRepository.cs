#region Using
using Domain.Configuration;
using Domain.Model;
using Domain.Repositories;
using Domain.SARepositories.Extensions;
using DomainQE.Models;
using Elastic.Apm.Api;
using Elasticsearch.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ServiceAvailabilityAPI.Model;
using ServiceAvailabilityAPI.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using static DomainQE.Models.Shared;
using NIBroadbandResult = ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseData.NetworkIntelligenceResponseBroadband.NetworkIntelligenceResponseBroadbandResult;
using NILocation = ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseLocation;
using NITelco = ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseData.NetworkIntelligenceResponseTelco;

#endregion

namespace ServiceAvailabilityAPI.Repositories
{
    /// <summary>
    /// The BroadbandRepository class is responsible for managing the broadband data in the Quoting Engine. It interacts with the database and other repositories to provide the necessary data for the Quoting Engine.
    /// </summary>
    public class BroadbandRepository
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BroadbandRepository"/> class.
        /// </summary>
        /// <param name="logger">The logger used for logging any issues or information.</param>
        /// <param name="databaseOptions">The options for the database connection.</param>
        /// <param name="quoteRepository">The repository for managing quote data.</param>
        /// <param name="broadbandExt">The extension for managing broadband data caching.</param>
        public BroadbandRepository(
            ILogger<BroadbandRepository> logger,
            IOptions<ServerConfiguration> databaseOptions,
            QuoteRepository quoteRepository,
            BroadbandRepositoryExtCaching broadbandExt
        )
        {
            _logger = logger;
            _databaseOptions = databaseOptions.Value;
            _quoteRepository = quoteRepository;
            _broadbandExt = broadbandExt;
        }

        /// <summary>
        /// Asynchronously saves the Network Intelligence API response to the database using a stored procedure.
        /// </summary>
        /// <param name="dto">A NetworkIntelligenceResponseDto object containing the data to be saved.</param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating whether the save operation was successful or not.</returns>
        /// <exception cref="Exception">Thrown when the provided dto is null or has an invalid RequestId.</exception>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the save operation.</exception>
        /// <exception cref="Exception">Thrown when an error occurs during the save operation, with the error message provided by the errInfoOut parameter.</exception>
        public async Task<bool> SaveNetworkIntelligenceApiResponse(
            NetworkIntelligenceResponseDto dto
        )
        {
            bool isSuccessful = false;

            if (dto == null || dto.RequestId < 1)
                throw new Exception(
                    "Null or Invalid Network Intelligence Response ["
                        + (dto == null ? "n/a" : dto.QuoteRequestLocationId.ToString())
                        + "]"
                );

            try
            {
                var providerMapping = await _broadbandExt.GetProviderMapping();

                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();
                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[SaveNetworkIntelligenceResponse]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendParameters(
                            sqlCommand,
                            dto,
                            providerMapping
                        );
                        sqlCommand.CommandTimeout = 600;
                        await sqlCommand.ExecuteNonQueryAsync();

                        if (
                            errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());

                        isSuccessful = true;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                isSuccessful = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (e2358058-7c01-454d-b251-aea8c532239d) [{(dto != null ? dto.QuoteRequestLocationId.ToString() : "n/a")}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                isSuccessful = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (04cc0a4e-ba02-442b-b6df-9c646ba1cce5) [{(dto != null ? dto.QuoteRequestLocationId.ToString() : "n/a")}], Exception: {ex.Message}"
                );
            }

            return isSuccessful;
        }

        /// <summary>
        /// Asynchronously saves the responses from Network Intelligence and Building Silver to the database.
        /// </summary>
        /// <param name="niDto">The Network Intelligence response data transfer object containing the response details.</param>
        /// <param name="bsDto">The Building Silver response data transfer object containing the response details.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a boolean value indicating whether the save operation was successful.
        /// </returns>
        /// <remarks>
        /// This method validates the input DTOs and throws an exception if they are null or have invalid request IDs. It retrieves provider mapping data and executes a stored procedure to save the responses.
        /// The method logs errors in case of exceptions, including null reference and general exceptions.
        /// </remarks>
        /// <exception cref="Exception">Thrown when the input DTOs are null or have invalid request IDs, or when the stored procedure execution returns an error.</exception>
        public async Task<bool> SaveConnectBaseResponses(
            NetworkIntelligenceResponseDto niDto,
            BuildingSilverResponseDto bsDto
        )
        {
            bool isSuccessful = false;

            if (niDto == null || niDto.RequestId < 1)
                throw new Exception(
                    "Null or Invalid Network Intelligence Response ["
                        + (niDto == null ? "n/a" : niDto.QuoteRequestLocationId.ToString())
                        + "]"
                );
            if (bsDto == null || bsDto.RequestId < 1)
                throw new Exception(
                    "Null or Invalid Building Silver Response ["
                        + (niDto == null ? "n/a" : niDto.QuoteRequestLocationId.ToString())
                        + "]"
                );

            try
            {
                var providerMapping = await _broadbandExt.GetProviderMapping();

                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();
                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[SaveConnectBaseResponses]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendConnectBaseParameters(
                            sqlCommand,
                            niDto,
                            bsDto,
                            providerMapping
                        );
                        sqlCommand.CommandTimeout = 600;
                        await sqlCommand.ExecuteNonQueryAsync();

                        if (
                            errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());

                        isSuccessful = true;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                isSuccessful = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (b6822153-daf0-4edf-b0be-570eba227c32) [{(niDto != null ? niDto.QuoteRequestLocationId.ToString() : "n/a")}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                isSuccessful = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (6d16c906-1ff1-47c0-8b9a-befb7e136d32) [{(niDto != null ? niDto.QuoteRequestLocationId.ToString() : "n/a")}], Exception: {ex.Message}"
                );
            }

            return isSuccessful;
        }

        /// <summary>
        /// Asynchronously saves a query request to the database using a stored procedure.
        /// </summary>
        /// <param name="requestTypeId">The ID of the request type.</param>
        /// <param name="quoteRequestLocationId">The ID of the quote request location.</param>
        /// <returns>
        /// An integer representing the ID of the saved request. If the request is not saved successfully, returns -1.
        /// </returns>
        /// <remarks>
        /// This method uses the "Serviceability.SavePartnerRequest" stored procedure to save the request.
        /// It also logs any NullReferenceException or other exceptions that may occur during the process.
        /// </remarks>
        public async Task<int> SaveQueryRequest(int requestTypeId, int quoteRequestLocationId)
        {
            int requestId = -1;

            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[SavePartnerRequest]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendRequestParameters(
                            sqlCommand,
                            requestTypeId,
                            quoteRequestLocationId
                        );

                        await sqlConnection.OpenAsync();
                        await sqlCommand.ExecuteNonQueryAsync();
                        requestId = Convert.ToInt32(
                            sqlCommand.Parameters["PartnerRequestID"].Value.ToString()
                        );
                        //using (SqlDataReader reader = await sqlCommand.ExecuteReaderAsync())
                        //{
                        //	if (await reader.ReadAsync()) requestId = reader.GetInt32("PartnerRequestID");
                        //}

                        if (
                            requestId < 1
                            && errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (2a63f79d-5411-40ea-a61f-c118cf3cbe4c) [{quoteRequestLocationId}], RequestTypeID: {requestTypeId}, Null Reference Exception: ${ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (d70f94d1-7c7a-47c1-9b8a-54316d0d9f52) [{quoteRequestLocationId}], RequestTypeID: {requestTypeId}, Exception: ${ex.Message}"
                );
            }

            return requestId;
        }

        /// <summary>
        /// Asynchronously saves the building API query response to the database using a stored procedure.
        /// </summary>
        /// <param name="dto">A BuildingSilverResponseDto object containing the building API response data.</param>
        /// <param name="productType">A string representing the product type associated with the building API response.</param>
        /// <param name="oneIntake">Optional oneIntake passed in Quote</param>
        /// <param name="accessType">Optional accessType passed in Quote</param>
        /// <returns>
        /// An integer value representing the success status of the operation:
        /// 1 - Initial value, indicating the operation has not yet been executed.
        /// 2 - The operation was successful.
        /// -1 - An exception occurred during the operation.
        /// </returns>
        /// <exception cref="Exception">Thrown when the provided dto is null or has an invalid QuoteRequestId.</exception>
        /// <exception cref="NullReferenceException">Thrown when a null reference exception occurs during the operation.</exception>
        /// <exception cref="Exception">Thrown when an exception occurs during the operation.</exception>
        public async Task<bool> SaveBuildingApiQueryResponse(
            BuildingSilverResponseDto dto,
            string productType,
            string accessType = "",
            bool oneIntake = false
        )
        {
            bool isSuccessful = false;

            if (dto == null || dto.QuoteRequestId < 1)
                throw new Exception(
                    "Null or Invalid Building Api Response ["
                        + (dto == null ? "n/a" : dto.QuoteRequestLocationId.ToString())
                        + "]"
                );

            try
            {
                var providerMapping = await _broadbandExt.GetProviderMapping();

                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();

                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[SaveBuildingSilverResponse]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                            CommandTimeout = 600,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendParameters_BuildingSilver(
                            sqlCommand,
                            dto,
                            providerMapping,
                            productType,
                            accessType: accessType,
                            oneIntake: oneIntake
                        );

                        await sqlCommand.ExecuteNonQueryAsync();

                        if (
                            errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());

                        isSuccessful = true;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                isSuccessful = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (5f575902-8abf-415f-9dc8-e4ecfa2c1ab2) [{(dto != null ? dto.QuoteRequestLocationId.ToString() : "n/a")}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                isSuccessful = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (6dcedebc-e24f-4af8-bd77-ac2e400a429c) [{(dto != null ? dto.QuoteRequestLocationId.ToString() : "n/a")}], Exception: {ex.Message}"
                );
            }

            return isSuccessful;
        }

        /// <summary>
        /// Asynchronously retrieves a list of Connected2FiberResponseDto objects based on the provided quoteRequestLocationProductId.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product to retrieve the Connected2FiberResponseDto objects for.</param>
        /// <returns>A Task that represents the asynchronous operation, containing a list of Connected2FiberResponseDto objects.</returns>
        /// <remarks>
        /// This method connects to the database using the QuotingConnectionString and executes the stored procedure [InternalService].[GetPIMDetailsByLocationProduct].
        /// It reads the data from the SqlDataReader and maps it to Connected2FiberResponseDto objects, which are then added to a list.
        /// If there are no records found or an error occurs during the execution of the stored procedure, an exception is thrown and logged.
        /// </remarks>
        public async Task<List<Connected2FiberResponseDto>> GetPIMDetails(
            int quoteRequestLocationProductId
        )
        {
            var dtos = new List<Connected2FiberResponseDto>();
            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();

                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[InternalService].[GetPIMDetailsByLocationProduct]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                        sqlCommand.Parameters.Add(
                            new SqlParameter(
                                "QuoteLocationProductID",
                                quoteRequestLocationProductId
                            )
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(
                                    new Connected2FiberResponseDto
                                    {
                                        PartnerResponseLocationProductID = sqlDataReader.GetInt32(
                                            "PartnerResponseLocationProductID"
                                        ),
                                        QuoteLocationProductID = sqlDataReader.GetInt32(
                                            "QuoteLocationProductID"
                                        ),
                                        ProductDesc = sqlDataReader.GetStringEx("ProductDesc"),
                                        ProviderName = sqlDataReader.GetStringEx("ProviderName"),
                                        ProductName = sqlDataReader.GetStringEx("ProductName"),
                                        ProductType = sqlDataReader.GetStringEx("ProductType"),
                                        AccessType = sqlDataReader.GetStringEx("AccessType"),
                                        A3IpQuantity = sqlDataReader.GetInt32("A3IpQuantity"),
                                        IpType = sqlDataReader.GetStringEx("IpType"),
                                        Term = sqlDataReader.GetStringEx("Term"),
                                        DownloadCircuitSpeedinMbps =
                                            sqlDataReader.GetNullableDecimal(
                                                "DownloadCircuitSpeedinMbps"
                                            ),
                                        UploadCircuitSpeedinMbps = sqlDataReader.GetNullableDecimal(
                                            "UploadCircuitSpeedinMbps"
                                        ),

                                        CarrierMaxDownloadSpeedInKbps =
                                            sqlDataReader.GetNullableDecimal("MaxDownloadSpeed"),
                                        CarrierMaxUploadSpeedInKbps =
                                            sqlDataReader.GetNullableDecimal("MaxUploadSpeed"),

                                        State = sqlDataReader.GetStringEx("State"),
                                        Country = sqlDataReader.GetStringEx("Country"),
                                        ProductFamily = sqlDataReader.GetStringEx("ProductFamily"),
                                        GraniteProductGroup = sqlDataReader.GetStringEx(
                                            "GraniteProductGroup"
                                        ),
                                        GraniteAccessType = sqlDataReader.GetStringEx(
                                            "GraniteAccessType"
                                        ),
                                        GraniteVendor = sqlDataReader.GetStringEx("GraniteVendor"),
                                        GraniteProductAlias = sqlDataReader.GetStringEx(
                                            "GraniteProductAlias"
                                        ),
                                        GraniteSpeed = sqlDataReader.GetStringEx("GraniteSpeed"),
                                        GraniteSpeedUnit = sqlDataReader.GetStringEx(
                                            "GraniteSpeedUnit"
                                        ),
                                        ProductServiceLevelTier = sqlDataReader.GetStringEx(
                                            "ProductServiceLevelTier"
                                        ),
                                        GraniteProductDetail3 = sqlDataReader.GetStringEx(
                                            "GraniteProductDetail3"
                                        ),
                                        //market needed for windstream tiers
                                        Market = sqlDataReader.GetStringEx("GraniteMarket"),
                                        GridLevelTier = sqlDataReader.GetStringEx("GridLevelTier"),
                                        EpikBB = StringHelper.CompareString(sqlDataReader.GetStringEx("EpikBB"), "Epik", StringHelper.ComparisonType.Contains),
                                        Notes = sqlDataReader.GetStringEx("Notes"),
                                    }
                                );
                            }
                        }

                        if (
                            dtos == null
                            || dtos.Count < 1
                                && errInfoOut.Value != DBNull.Value
                                && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (4ea10c8c-b726-4dcb-acaf-b3a4e4f0e889) [{quoteRequestLocationProductId}], Null Reference Exception: ${ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (ac9276f3-3033-49a9-88bc-fab7470d6e1d) [{quoteRequestLocationProductId}], Exception: ${ex.Message}"
                );
            }

            return dtos;
        }

        /// <summary>
        /// Gets the PIM Request Information for a specific vendor and speeds
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The Quote Request Location Product ID</param>
        /// <param name="vendor">The Vendor, IE: Comcast</param>
        /// <param name="downloadSpeed">The download speed</param>
        /// <param name="uploadSpeed">The Upload speed</param>
        /// <returns>List of PIM Request details by Vendor and Speed</returns>
        public async Task<List<Connected2FiberResponseDto>> GetBroadbandPIMQuoteDetailsByVendor(
            int quoteRequestLocationProductId,
            string vendor,
            GraniteSpeedAndUnit downloadSpeed,
            GraniteSpeedAndUnit uploadSpeed
        )
        {
            var dtos = new List<Connected2FiberResponseDto>();
            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();

                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[InternalService].[GetPIMDetailsForUpdateQuote]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        sqlCommand.Parameters.Add(
                            new SqlParameter(
                                "QuoteLocationProductID",
                                quoteRequestLocationProductId
                            )
                        );
                        sqlCommand.Parameters.Add(new SqlParameter("Vendor", vendor));
                        sqlCommand.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                var zip = sqlDataReader.GetStringEx("ZipCode");
                                var marketType = await GetBroadBandMarketType(zip);

                                dtos.Add(
                                    new Connected2FiberResponseDto
                                    {
                                        PartnerResponseLocationProductID = sqlDataReader.GetInt32(
                                            "QuoteLocationProductID"
                                        ),
                                        QuoteLocationProductID = sqlDataReader.GetInt32(
                                            "QuoteLocationProductID"
                                        ),
                                        ProductDesc =
                                            sqlDataReader.GetStringEx("ProductDesc") ?? "",
                                        ProviderName = sqlDataReader.GetStringEx("ProviderName"),
                                        ProductName = sqlDataReader.GetStringEx("ProductName"),
                                        ProductType = sqlDataReader.GetStringEx("ProductType"),
                                        A3IpQuantity = sqlDataReader.GetInt32("IpQuantity"),
                                        IpType = sqlDataReader.GetStringEx("IpType"),
                                        Term = sqlDataReader.GetStringEx("Term"),
                                        DownloadCircuitSpeedinMbps = downloadSpeed.getSpeedInMbps(),
                                        UploadCircuitSpeedinMbps = uploadSpeed.getSpeedInMbps(),

                                        State = sqlDataReader.GetStringEx("State"),
                                        Country = sqlDataReader.GetStringEx("Country"),
                                        ProductFamily =
                                            sqlDataReader.GetStringEx("ProductFamily") ?? "",
                                        GraniteProductGroup = sqlDataReader.GetStringEx(
                                            "GraniteProductGroup"
                                        ),
                                        GraniteAccessType = sqlDataReader.GetStringEx(
                                            "GraniteAccessType"
                                        ),
                                        GraniteVendor = sqlDataReader.GetStringEx("GraniteVendor"),
                                        GraniteProductAlias = sqlDataReader.GetStringEx(
                                            "ProductAlias"
                                        ),
                                        MarketType = marketType,
                                        BusinessUnit = sqlDataReader.GetStringEx(
                                            "QuoteBusinessUnit"
                                        ),
                                        CurrencyType = sqlDataReader.GetStringEx("CurrencyType"),
                                    }
                                );
                            }
                        }

                        if (
                            dtos == null
                            || dtos.Count < 1
                                && errInfoOut.Value != DBNull.Value
                                && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (cb6961cd-d51f-449e-86d5-0194d14fb216) [{quoteRequestLocationProductId}], Null Reference Exception: ${ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (5c289c5f-a5a0-45ea-8c68-a4be87ba8f0f) [{quoteRequestLocationProductId}], Exception: ${ex.Message}"
                );
            }

            return dtos;
        }

        /// <summary>
        /// Asynchronously retrieves a list of CmsProductDetailsDto objects based on the provided quoteRequestLocationProductId.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product to fetch the CMS product details for.</param>
        /// <param name="quoteType">The Quote Type to help build the CMS Details</param>
        /// <returns>A Task that represents the asynchronous operation, containing a list of CmsProductDetailsDto objects.</returns>
        /// <exception cref="NullReferenceException">Thrown when there is a null reference exception while processing the data.</exception>
        /// <exception cref="Exception">Thrown when there is an error while processing the data, or when the ErrInfo output parameter from the stored procedure is not empty.</exception>
        /// <remarks>
        /// This method connects to the database using the QuotingConnectionString, and executes the [InternalService].[GetCMSDetailsByLocationProduct] stored procedure.
        /// The stored procedure takes several input parameters, including SessionID, QuoteLocationProductID, MachineName, AppCorrelationID, and ApplicationName.
        /// It also has two output parameters: ErrInfo and ReturnCode.
        /// The method reads the data from the SqlDataReader and maps it to a list of CmsProductDetailsDto objects.
        /// If the list is empty and the ErrInfo output parameter is not empty, an exception is thrown with the ErrInfo value as the message.
        /// </remarks>
        public async Task<List<CmsProductDetailsDto>> GetCmsProductDetails(
            int quoteRequestLocationProductId,
            QuoteType quoteType = QuoteType.A3
        )
        {
            var dtos = new List<CmsProductDetailsDto>();
            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    string sprocName = "";

                    if (quoteType != QuoteType.OneIntake && quoteType != QuoteType.QuoteUpdate)
                    {
                        sprocName = "[InternalService].[GetCMSDetailsByLocationProduct]";
                    }
                    else
                    {
                        sprocName = "[InternalService].[GetCMSDetailsForUpdateQuote]";
                    }

                    await sqlConnection.OpenAsync();
                    using (
                        SqlCommand sqlCommand = new SqlCommand(sprocName, sqlConnection)
                        {
                            CommandType = CommandType.StoredProcedure,
                            CommandTimeout = 600,
                        }
                    )
                    {
                        sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                        sqlCommand.Parameters.Add(
                            new SqlParameter(
                                "QuoteLocationProductID",
                                quoteRequestLocationProductId
                            )
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(
                                    new CmsProductDetailsDto
                                    {
                                        QuoteRequestLocationProductId = sqlDataReader.GetInt32(
                                            "QuoteRequestLocationProductId"
                                        ),
                                        QuoteRequestLocationId = sqlDataReader.GetInt32(
                                            "QuoteRequestLocationId"
                                        ),
                                        ResponseId = sqlDataReader.GetInt32("ResponseId"),
                                        //PartnerResponseLocationProductId		= sqlDataReader.GetInt32("PartnerResponseLocationProductId"),
                                        PIMResponseId = sqlDataReader.GetInt32("PIMResponseId"),
                                        PimProductPricingId = sqlDataReader.IsDBNull(
                                            "PimProductPricingId"
                                        )
                                            ? null
                                            : sqlDataReader.GetInt32("PimProductPricingId"),
                                        PimHasError = sqlDataReader.GetBoolean("HasError"),
                                        PimError = sqlDataReader.GetStringEx("RowError"),
                                        Currency = sqlDataReader.GetStringEx("Currency"),
                                        Price = sqlDataReader.GetDecimal("Price"),
                                        ProductFamily = sqlDataReader.GetStringEx("ProductFamily"),
                                        ProductType = sqlDataReader.GetStringEx("ProductType"),
                                        AccessType = sqlDataReader.GetStringEx("AccessType"),
                                        A3AccessType = sqlDataReader.GetStringEx("A3AccessType"),
                                        ProductGroup = sqlDataReader.GetStringEx("ProductGroup"),
                                        ProductDesc = sqlDataReader.GetStringEx("ProductDesc"),
                                        ProductDetail1 = sqlDataReader.GetStringEx(
                                            "ProductDetail1"
                                        ),
                                        ProductDetail2 = sqlDataReader.GetStringEx(
                                            "ProductDetail2"
                                        ),
                                        CMSProductElementType = sqlDataReader.GetStringEx(
                                            "CMSProductElementType"
                                        ),
                                        CMSProductLayer = sqlDataReader.GetStringEx(
                                            "CMSProductLayer"
                                        ),
                                        CMSProductType = sqlDataReader.GetStringEx(
                                            "CMSProductType"
                                        ),
                                        VendorName = sqlDataReader.GetStringEx("VendorName"),
                                        StateCode = sqlDataReader.GetStringEx("StateCode"),
                                        ProductCode = sqlDataReader.GetStringEx("ProductCode"),
                                        ProductCodeDesc = sqlDataReader.GetStringEx(
                                            "ProductCodeDesc"
                                        ),
                                        ProductAlias = sqlDataReader.GetStringEx("ProductAlias"),
                                        Country = sqlDataReader.GetStringEx("Country"),
                                        IpQuantity = sqlDataReader.IsDBNull("IpQuantity")
                                            ? 0
                                            : sqlDataReader.GetInt32("IpQuantity"),
                                        DownloadSpeedInKbps = sqlDataReader.GetDecimal(
                                            "DownloadSpeedInKbps"
                                        ),
                                        UploadSpeedInKbps = sqlDataReader.GetDecimal(
                                            "UploadSpeedInKbps"
                                        ),
                                        ContractTerm = sqlDataReader.GetStringEx("ContractTerm"),
                                        ServiceLevelTier = sqlDataReader.GetStringEx(
                                            "ServiceLevelTier"
                                        ),
                                        CostLevelTier = sqlDataReader.GetStringEx("CostLevelTier"),
                                        VolumeTier = sqlDataReader.GetStringEx("VolumeTier"),
                                        Market = sqlDataReader.GetStringEx("Market"),
                                        DataPlan = sqlDataReader.GetStringEx("DataPlan"),
                                        RateGroup = sqlDataReader.GetStringEx("RateGroup"),
                                        UsageGroup = sqlDataReader.GetStringEx("UsageGroup"),
                                        Fixed = sqlDataReader.GetStringEx("Fixed"),
                                    }
                                );
                            }

                            if (
                                dtos == null
                                || dtos.Count < 1
                                    && errInfoOut.Value != null
                                    && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                            )
                                throw new Exception(errInfoOut.Value.ToString());
                        }
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (46721c38-5787-4a50-89c2-f59e4af458e2) [{quoteRequestLocationProductId}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (419bc71f-33e9-49f4-b698-543faa096810) [{quoteRequestLocationProductId}], Exception: {ex.Message}"
                );
            }

            return dtos;
        }

        /// <summary>
        /// Asynchronously saves the CMS API response to the database using a stored procedure.
        /// </summary>
        /// <param name="quoteRequestId">The unique identifier of the quote request.</param>
        /// <param name="dto">An instance of the CmsApiResponseWrapper containing the CMS API response data.</param>
        /// <returns>A Task&lt;bool&gt; representing the success or failure of the save operation. True if the save is successful, false otherwise.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the save operation.</exception>
        /// <exception cref="Exception">Thrown when an error occurs during the save operation.</exception>
        public async Task<bool> SaveCmsApiResponse(int quoteRequestId, CmsApiResponseWrapper dto)
        {
            bool isSuccessful = true;
            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();
                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[InternalService].[SaveCMSResponse]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendParameters(sqlCommand, quoteRequestId, dto);

                        await sqlCommand.ExecuteNonQueryAsync();

                        if (
                            errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                isSuccessful = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (70e43ff4-f4f0-4284-92e9-c2ef6199151c) [{quoteRequestId} : ({dto?.Status})], Null Reference Exception: ${ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                isSuccessful = false;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a5feda6c-b6b9-4813-a03c-a83c0588ef77) [{quoteRequestId} : ({dto?.Status})], Exception: ${ex.Message}"
                );
            }

            return isSuccessful;
        }

        /// <summary>
        /// Asynchronously updates the default flag for a given PartnerResponseLocationProductID by executing a stored procedure.
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The ID of the PartnerResponseLocationProduct to update the Product Ranking flag for.</param>
        /// <param name="PimResponseID"></param>
        /// <param name="FlagToUpdate"></param>
        /// <returns>
        /// An integer representing the request ID. A value of -1 indicates an error occurred during the update process.
        /// </returns>
        /// <remarks>
        /// This method connects to the database using the QuotingConnectionString and executes the "Serviceability.UpdateProductRankingFlag" stored procedure.
        /// It passes several parameters to the stored procedure, including the PartnerResponseLocationProductID, SessionID, MachineName, AppCorrelationID, and ApplicationName.
        /// The ErrInfo and ReturnCode output parameters are used to handle any errors that may occur during the execution of the stored procedure.
        /// </remarks>
        public async Task<int> UpdateProductRankingFlag(int PartnerResponseLocationProductID, int PimResponseID = 0, string FlagToUpdate = "CheapestPreferredFlag")
        {
            int requestId = -1;

            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[UpdateProductRankingFlag]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                            CommandTimeout = 600,
                        }
                    )
                    {
                        DataTable dataTable = new DataTable();
                        dataTable.Columns.Add("ID", typeof(int));

                        var row = dataTable.NewRow();
                        row["ID"] = PartnerResponseLocationProductID;
                        dataTable.Rows.Add(row);

                        DataTable pimTable = new DataTable();
                        pimTable.Columns.Add("ID", typeof(int));

                        if (PimResponseID != 0)
                        {
                            var pimRow = pimTable.NewRow();
                            pimRow["ID"] = PimResponseID;
                            pimTable.Rows.Add(pimRow);
                        }

                        sqlCommand.Parameters.Add(
                            new SqlParameter("UpdateFlag", FlagToUpdate)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );

                        sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                        sqlCommand.Parameters.Add(
                            new SqlParameter("PartnerResponseLocationProductIDs", dataTable)
                        );

                        sqlCommand.Parameters.Add(
                            new SqlParameter("@PimIDs", pimTable)
                        );

                        sqlCommand.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        SqlParameter returnCodeOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        await sqlConnection.OpenAsync();
                        await sqlCommand.ExecuteNonQueryAsync();

                        var ret = returnCodeOut.Value;

                        if (
                            requestId < 1
                            && errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (FED8CB3C-965D-4A0B-8611-77BBAAF1384D) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                return requestId;
            }
            catch (Exception ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (197344ea-3f5f-437c-8469-4cf3a9674a30) Exception: {ex.Message}"
                );

                return requestId;
            }

            return requestId;
        }

        /// <summary>
        /// Asynchronously updates the default flag for a given PartnerResponseLocationProductID by executing a stored procedure.
        /// </summary>
        /// <param name="PartnerResponseLocationProductID">The ID of the PartnerResponseLocationProduct to update the default flag for.</param>
        /// <returns>
        /// An integer representing the request ID. A value of -1 indicates an error occurred during the update process.
        /// </returns>
        /// <remarks>
        /// This method connects to the database using the QuotingConnectionString and executes the "Serviceability.UpdateA3DefaultShowFlag" stored procedure.
        /// It passes several parameters to the stored procedure, including the PartnerResponseLocationProductID, SessionID, MachineName, AppCorrelationID, and ApplicationName.
        /// The ErrInfo and ReturnCode output parameters are used to handle any errors that may occur during the execution of the stored procedure.
        /// </remarks>
        public async Task<int> UpdateDefaultFlag(int PartnerResponseLocationProductID)
        {
            int requestId = -1;

            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[UpdateA3DefaultShowFlag]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                            CommandTimeout = 600,
                        }
                    )
                    {
                        DataTable dataTable = new DataTable();
                        dataTable.Columns.Add("ID", typeof(int));

                        var row = dataTable.NewRow();
                        row["ID"] = PartnerResponseLocationProductID;
                        dataTable.Rows.Add(row);

                        sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                        sqlCommand.Parameters.Add(
                            new SqlParameter("PartnerResponseLocationProductIDs", dataTable)
                        );

                        sqlCommand.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        SqlParameter returnCodeOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        await sqlConnection.OpenAsync();
                        await sqlCommand.ExecuteNonQueryAsync();

                        var ret = returnCodeOut.Value;

                        if (
                            requestId < 1
                            && errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (FED8CB3C-965D-4A0B-8611-77BBAAF1384D) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                return requestId;
            }
            catch (Exception ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (197344ea-3f5f-437c-8469-4cf3a9674a30) Exception: {ex.Message}"
                );

                return requestId;
            }

            return requestId;
        }
        /// <summary>
        /// Asynchronously updates the default flag for a specific quote request location product by executing a stored procedure.
        /// Update Default flag = t when No Pim product is found for none of carrier of the LocationProduct
        /// </summary>
        /// <param name="quoteRequestLocationProductID">The ID of the quote request location product to update the default flag for.</param>
        /// <returns>
        /// An integer representing the request ID. A value of -1 indicates an error occurred during the update process.
        /// </returns>
        /// <remarks>
        /// This method connects to the database using the QuotingConnectionString and calls the stored procedure "Serviceability.UpdateA3DefaultShowFlagByLocationProduct".
        /// It passes several parameters to the stored procedure, including the quoteRequestLocationProductID, and handles any exceptions that may occur during the process.
        /// </remarks>
        public async Task<int> UpdateDefaultFlagByDefaultAnyOneCarrier(
            int quoteRequestLocationProductID
        )
        {
            int requestId = -1;

            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[UpdateA3DefaultShowFlagByLocationProduct]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                            CommandTimeout = 600,
                        }
                    )
                    {
                        sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                        sqlCommand.Parameters.Add(
                            new SqlParameter(
                                "QuoteRequestLocationProductID",
                                quoteRequestLocationProductID
                            )
                        );

                        sqlCommand.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        SqlParameter returnCodeOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        await sqlConnection.OpenAsync();
                        await sqlCommand.ExecuteNonQueryAsync();

                        var ret = returnCodeOut.Value;

                        if (
                            requestId < 1
                            && errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (7bdc4551-6660-41c9-9f45-42e75f49a313) [{quoteRequestLocationProductID}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                return requestId;
            }
            catch (Exception ex)
            {
                requestId = -1;
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (063f86ce-b7e4-436d-b192-bf2e15e3cb50) [{quoteRequestLocationProductID}], Exception: {ex.Message}"
                );

                return requestId;
            }

            return requestId;
        }

        /// <summary>
        /// Updates the PIM Response Table for OneIntake BB Quotes. Updates the BBIsAdditionalSpeed based on AccessType 1/2
        /// </summary>
        /// <param name="quoteRequestLocationProductID">The ID of the Quote Request Location Product ID</param>
        /// <returns>A bool if the SQL DB Sproc ran sucessfully</returns>
        public async Task<bool> OneIntakeBBUpdateDefaultFlag(int quoteRequestLocationProductID)
        {
            bool success = false;

            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[UpdateOneIntakeBB]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                            CommandTimeout = 600,
                        }
                    )
                    {
                        sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                        sqlCommand.Parameters.Add(
                            new SqlParameter(
                                "QuoteLocationProductID",
                                quoteRequestLocationProductID
                            )
                        );

                        sqlCommand.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        SqlParameter returnCodeOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        await sqlConnection.OpenAsync();
                        await sqlCommand.ExecuteNonQueryAsync();

                        if (
                            errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                        {
                            throw new Exception(errInfoOut.Value.ToString());
                        }
                        else
                        {
                            success = true;
                        }
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (f393856c-9f29-40c5-a3fc-fe35e45e179a) [{quoteRequestLocationProductID}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (47fc9f7f-32c7-40a4-b475-e13e638d0b3f) [{quoteRequestLocationProductID}], Exception: {ex.Message}"
                );
            }

            return success;
        }

        /// <summary>
        /// Asynchronously retrieves a list of preferred broadband response products based on the given quote request location product ID.
        /// </summary>
        /// <param name="quoteRequestLocationProductID">The quote request location product ID used to filter the preferred products.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an enumerable collection of PreferredProductDtos objects.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the execution of the method.</exception>
        /// <exception cref="Exception">Thrown when an error occurs while retrieving the preferred products or when the ErrInfo output parameter from the stored procedure is not empty or null.</exception>
        /// <remarks>
        /// This method connects to the database using the QuotingConnectionString, and executes the [Serviceability].[GetBroadbandResponseProducts] stored procedure.
        /// The stored procedure takes several input parameters, including SessionID, QuoteRequestLocationProductID, MachineName, AppCorrelationID, and ApplicationName.
        /// It also has two output parameters: ErrInfo and ReturnCode.
        /// The method reads the data returned by the stored procedure and maps it to a list of PreferredProductDtos objects.
        /// If the ErrInfo output parameter is not empty or null, an exception is thrown with the ErrInfo value as the message.
        /// </remarks>
        public async Task<IEnumerable<PreferredProductDtos>> GetBroadbandResponseProducts(
            int quoteRequestLocationProductID
        )
        {
            var dtos = new List<PreferredProductDtos>();
            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();

                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[GetBroadbandResponseProducts]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                        sqlCommand.Parameters.Add(
                            new SqlParameter(
                                "QuoteRequestLocationProductID",
                                quoteRequestLocationProductID
                            )
                        );

                        sqlCommand.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        SqlParameter returnCodeOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(
                                    new PreferredProductDtos
                                    {
                                        PartnerResponseLocationProductID = sqlDataReader.GetInt32(
                                            "PartnerResponseLocationProductID"
                                        ),
                                        PerferredProduct1 = sqlDataReader.GetStringEx(
                                            "PerferredProduct1"
                                        ),
                                        PerferredProduct2 =
                                            sqlDataReader.GetStringEx("PerferredProduct2") ?? "",
                                        RequestedDownloadSpeed = sqlDataReader.GetNullableDecimal(
                                            "RequestedDownloadSpeed"
                                        ),
                                        RequestedUploadSpeed = sqlDataReader.GetNullableDecimal(
                                            "RequestedUploadSpeed"
                                        ),
                                        VendorName = sqlDataReader.GetStringEx("VendorName"),
                                        ProductGroup = sqlDataReader.GetStringEx("ProductGroup"),
                                        AccessType = sqlDataReader.GetStringEx("AccessType"),
                                        DownloadSpeedInKbps = sqlDataReader.GetDecimal(
                                            "DownloadSpeedInKbps"
                                        ),
                                        UploadSpeedInKbps = sqlDataReader.GetDecimal(
                                            "UploadSpeedInKbps"
                                        ),
                                        Price = sqlDataReader.GetDecimal("Price"),
                                        ProductAlias = sqlDataReader.GetStringEx("ProductAlias")                                       
                                    }
                                );
                            }
                        }

                        if (
                            dtos == null
                            || dtos.Count < 1
                                && errInfoOut.Value != DBNull.Value
                                && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8d99d768-def4-49cd-86c9-c3ba730b0872) [{quoteRequestLocationProductID}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (9078b977-cf35-4118-96fa-2c0acf19cbfc) [{quoteRequestLocationProductID}], Exception: {ex.Message}"
                );
            }

            return dtos;
        }

        /// <summary>
        /// Asynchronously retrieves a list of preferred broadband response products based on the given quote request location product ID.
        /// </summary>
        /// <param name="quoteRequestLocationProductID">The quote request location product ID used to filter the preferred products.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an enumerable collection of PreferredProductDtos objects.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the execution of the method.</exception>
        /// <exception cref="Exception">Thrown when an error occurs while retrieving the preferred products or when the ErrInfo output parameter from the stored procedure is not empty or null.</exception>
        /// <remarks>
        /// This method connects to the database using the QuotingConnectionString, and executes the [Serviceability].[GetBroadbandResponseProducts] stored procedure.
        /// The stored procedure takes several input parameters, including SessionID, QuoteRequestLocationProductID, MachineName, AppCorrelationID, and ApplicationName.
        /// It also has two output parameters: ErrInfo and ReturnCode.
        /// The method reads the data returned by the stored procedure and maps it to a list of PreferredProductDtos objects.
        /// If the ErrInfo output parameter is not empty or null, an exception is thrown with the ErrInfo value as the message.
        /// </remarks>
        public async Task<IEnumerable<PreferredProductDtos>> GetBroadbandResponseProductsForProductRanking(
            int quoteRequestLocationProductID            
        )
        {
            var dtos = new List<PreferredProductDtos>();
            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.QuotingConnectionString
                    )
                )
                {
                    await sqlConnection.OpenAsync();

                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[Serviceability].[GetBroadbandResponseProductsForProductRanking]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                        sqlCommand.Parameters.Add(
                            new SqlParameter(
                                "QuoteRequestLocationProductID",
                                quoteRequestLocationProductID
                            )
                        );

                        sqlCommand.Parameters.Add(
                            new SqlParameter("MachineName", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("AppCorrelationID", DBNull.Value)
                            {
                                SqlDbType = SqlDbType.VarChar,
                            }
                        );
                        sqlCommand.Parameters.Add(
                            new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                            {
                                SqlDbType = SqlDbType.VarChar,
                                Size = 100,
                            }
                        );
                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );
                        SqlParameter returnCodeOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ReturnCode",
                                SqlDbType = SqlDbType.Int,
                                Direction = ParameterDirection.Output,
                            }
                        );

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(
                                    new PreferredProductDtos
                                    {
                                        PartnerResponseLocationProductID = sqlDataReader.GetInt32(
                                            "PartnerResponseLocationProductID"
                                        ),
                                        PimResponseID = sqlDataReader.GetInt32(
                                            "PIMResponseId"
                                        ),
                                        PerferredProduct1 = sqlDataReader.GetStringEx(
                                            "PerferredProduct1"
                                        ),
                                        PerferredProduct2 =
                                            sqlDataReader.GetStringEx("PerferredProduct2") ?? "",
                                        RequestedDownloadSpeed = sqlDataReader.GetNullableDecimal(
                                            "RequestedDownloadSpeed"
                                        ),
                                        RequestedUploadSpeed = sqlDataReader.GetNullableDecimal(
                                            "RequestedUploadSpeed"
                                        ),
                                        VendorName = sqlDataReader.GetStringEx("VendorName"),
                                        ProductGroup = sqlDataReader.GetStringEx("ProductGroup"),
                                        AccessType = sqlDataReader.GetStringEx("AccessType"),
                                        DownloadSpeedInKbps = sqlDataReader.GetDecimal(
                                            "DownloadSpeedInKbps"
                                        ),
                                        UploadSpeedInKbps = sqlDataReader.GetDecimal(
                                            "UploadSpeedInKbps"
                                        ),
                                        Price = sqlDataReader.GetDecimal("Price"),
                                        ProductAlias = sqlDataReader.GetStringEx("ProductAlias"),
                                        BuildingStatus = sqlDataReader.GetStringEx("BuildingStatus"),
                                        EpikBB = StringHelper.CompareString(sqlDataReader.GetStringEx("EpikBB"), "Epik", StringHelper.ComparisonType.Equals)
                                    }
                                );
                            }
                        }

                        if (
                            dtos == null
                            || dtos.Count < 1
                                && errInfoOut.Value != DBNull.Value
                                && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8d99d768-def4-49cd-86c9-c3ba730b0872) [{quoteRequestLocationProductID}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (9078b977-cf35-4118-96fa-2c0acf19cbfc) [{quoteRequestLocationProductID}], Exception: {ex.Message}"
                );
            }

            return dtos;
        }

        /// <summary>
        /// Asynchronously retrieves a list of MarketTypeDtos objects representing broadband market types for a given zipcode.
        /// </summary>
        /// <param name="zipcode">A string representing the zipcode for which the broadband market types are to be retrieved.</param>
        /// <returns>
        /// A Task&lt;IEnumerable&lt;MarketTypeDtos&gt;&gt; representing the list of MarketTypeDtos objects for the given zipcode.
        /// In case of any errors, an empty list is returned and the error is logged.
        /// </returns>
        /// <exception cref="NullReferenceException">Thrown when there is a null reference exception while processing the data.</exception>
        /// <exception cref="Exception">Thrown when there is a general exception while processing the data.</exception>
        public async Task<IEnumerable<MarketTypeDtos>> GetBroadBandMarketType(string zipcode)
        {
            var dtos = new List<MarketTypeDtos>();
            try
            {
                using (
                    SqlConnection sqlConnection = new SqlConnection(
                        _databaseOptions.CornerstoneBroadbandConnection
                    )
                )
                {
                    await sqlConnection.OpenAsync();

                    using (
                        SqlCommand sqlCommand = new SqlCommand(
                            "[dbo].[GetCarrierMarketTypeByZip]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        sqlCommand.Parameters.Add(new SqlParameter("ZipCode", zipcode));

                        SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                            new SqlParameter
                            {
                                ParameterName = "ErrInfo",
                                SqlDbType = SqlDbType.VarChar,
                                Direction = ParameterDirection.Output,
                                Size = -1,
                            }
                        );

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(
                                    new MarketTypeDtos
                                    {
                                        Carrier = sqlDataReader.GetStringEx("Carrier"),
                                        MarketType = sqlDataReader.GetStringEx("MarketType"),
                                    }
                                );
                            }
                        }

                        if (
                            dtos == null
                            || dtos.Count < 1
                                && errInfoOut.Value != DBNull.Value
                                && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                            throw new Exception(errInfoOut.Value.ToString());
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (6d3c1739-f444-469e-b133-0c7778ede110) [{zipcode}], Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (fe313d1d-847c-4549-9b59-2ee2da7def17) [{zipcode}], Exception: {ex.Message}"
                );
            }

            return dtos;
        }

        #region Helpers

        /// <summary>
        /// Appends parameters to the given SqlCommand object based on the provided NetworkIntelligenceResponseDto and ProviderMappingDto objects.
        /// </summary>
        /// <param name="sqlCommand">The SqlCommand object to append parameters to.</param>
        /// <param name="niResponse">The NetworkIntelligenceResponseDto object containing the network intelligence response data.</param>
        /// <param name="providerMapping">An IEnumerable of ProviderMappingDto objects containing the provider mapping data.</param>
        /// <returns>A SqlParameter object containing the output error information.</returns>
        /// <remarks>
        /// This function creates a DataTable with various columns related to network intelligence and provider mapping data.
        /// It then populates the DataTable with the data from the provided NetworkIntelligenceResponseDto and ProviderMappingDto objects.
        /// The function also logs warnings for unmapped providers and providers that have already been accounted for.
        /// Finally, it appends the created DataTable and other parameters to the SqlCommand object and returns the SqlParameter object containing the output error information.
        /// </remarks>
        protected SqlParameter AppendParameters(
            SqlCommand sqlCommand,
            NetworkIntelligenceResponseDto niResponse,
            IEnumerable<ProviderMappingDto> providerMapping
        )
        {
            ISpan childSpan = APM.getChildSpan("NetworkIntelligence-Mapping", "custom");

            try
            {
                sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                sqlCommand.Parameters.Add(
                    new SqlParameter(
                        "ResponseDetails",
                        GetNetworkIntelligenceDataTable(niResponse, providerMapping)
                    )
                );
                sqlCommand.Parameters.Add(
                    new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
                );
                sqlCommand.Parameters.Add(
                    new SqlParameter("AppCorrelationID", DBNull.Value)
                    {
                        SqlDbType = SqlDbType.VarChar,
                    }
                );
                sqlCommand.Parameters.Add(
                    new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                    {
                        SqlDbType = SqlDbType.VarChar,
                        Size = 100,
                    }
                );
                SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                    new SqlParameter
                    {
                        ParameterName = "ErrInfo",
                        SqlDbType = SqlDbType.VarChar,
                        Direction = ParameterDirection.Output,
                        Size = -1,
                    }
                );
                sqlCommand.Parameters.Add(
                    new SqlParameter
                    {
                        ParameterName = "ReturnCode",
                        SqlDbType = SqlDbType.Int,
                        Direction = ParameterDirection.Output,
                    }
                );

                return errInfoOut;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(childSpan, ex);

                throw;
            }
            finally
            {
                APM.endSpan(childSpan);
            }
        }

        /// <summary>
        /// Constructs a DataTable containing building silver data based on the provided response and provider mapping.
        /// This method processes the BuildingSilverResponseDto and maps it to a DataTable structure, which includes
        /// various details about the building, provider, and product information.
        /// </summary>
        /// <param name="bsResponse">The response object containing building silver data from the API.</param>
        /// <param name="providerMapping">A collection of provider mappings used to map provider-specific data.</param>
        /// <param name="productType">The type of product being processed, which may affect how data is handled.</param>
        /// <param name="accessType">Optional accessType passed in Quote</param>
        /// <param name="oneIntake">Optional oneIntake passed in Quote</param>
        /// <returns>A DataTable populated with building silver data, including address, provider, and product details.</returns>
        /// <remarks>
        /// The method processes each result in the BuildingSilverResponseDto, mapping it to a DataRow in the DataTable.
        /// It includes special handling for certain providers and product types, such as "GRID" products and "GRANITE TELECOMMUNICATIONS LLC".
        /// If no Granite Telecommunications LLC entry exists for a GRID product type, it is added forcefully.
        /// </remarks>
        protected DataTable GetBuildingSilverDataTable(
            BuildingSilverResponseDto bsResponse,
            IEnumerable<ProviderMappingDto> providerMapping,
            string productType,
            string accessType = "",
            bool oneIntake = false
        )
        {
            #region Building Silver
            #region Create dataTable
            DataTable bsDataTable = new DataTable();
            bsDataTable.Columns.Add("RequestID", typeof(int));
            bsDataTable.Columns.Add("QuoteLocationID", typeof(int));
            bsDataTable.Columns.Add("ProductType", typeof(string));
            bsDataTable.Columns.Add("Address", typeof(string));
            bsDataTable.Columns.Add("City", typeof(string));
            bsDataTable.Columns.Add("State", typeof(string));
            bsDataTable.Columns.Add("ZipCode", typeof(string));
            bsDataTable.Columns.Add("MsaName", typeof(string));
            bsDataTable.Columns.Add("Latitude", typeof(decimal));
            bsDataTable.Columns.Add("Longitude", typeof(decimal));
            bsDataTable.Columns.Add("BuildingCategory", typeof(string));
            bsDataTable.Columns.Add("NetworkBuildStatus", typeof(string));
            bsDataTable.Columns.Add("BuildingConnectionStatus", typeof(string));
            bsDataTable.Columns.Add("ClliCode", typeof(string));
            bsDataTable.Columns.Add("LataName", typeof(string));
            bsDataTable.Columns.Add("AccessMedia", typeof(string));
            bsDataTable.Columns.Add("Provider", typeof(string));
            bsDataTable.Columns.Add("CustomProduct", typeof(string));

            bsDataTable.Columns.Add("NPA", typeof(string));
            bsDataTable.Columns.Add("NXX", typeof(string));
            bsDataTable.Columns.Add("BuildingSilverUniqueKey", typeof(string));
            bsDataTable.Columns.Add("BuildingSilverLocationID", typeof(string));

            bsDataTable.Columns.Add("GraniteProductFamily", typeof(string));
            bsDataTable.Columns.Add("GraniteProductType", typeof(string));
            bsDataTable.Columns.Add("GraniteProductDescription", typeof(string));
            bsDataTable.Columns.Add("GraniteProductGroup", typeof(string));
            bsDataTable.Columns.Add("GraniteProductDetail1", typeof(string));
            bsDataTable.Columns.Add("GraniteProductDetail2", typeof(string));
            bsDataTable.Columns.Add("GraniteProductDetail3", typeof(string));
            bsDataTable.Columns.Add("GraniteAccessType", typeof(string));
            bsDataTable.Columns.Add("GraniteVendor", typeof(string));
            bsDataTable.Columns.Add("GraniteSpeed", typeof(string));
            bsDataTable.Columns.Add("GraniteSpeedUnit", typeof(string));
            bsDataTable.Columns.Add("BuildingName", typeof(string));
            bsDataTable.Columns.Add("ReadFlag", typeof(string));
            bsDataTable.Columns.Add("GridLevelTier", typeof(string));
            bsDataTable.Columns.Add("MaxDownload", typeof(decimal));
            bsDataTable.Columns.Add("MaxUpload", typeof(decimal));
            bsDataTable.Columns.Add("Notes", typeof(string));
            bsDataTable.Columns.Add("GraniteProductAlias", typeof(string));
            #endregion

            string BuildingSilverBuildingConnectionStatus(
                string BuildingSilverResponse,
                ProviderMappingDto providerMap = null,
                BuildingSilverApiResponseResult bsResult = null
            )
            {
                if (IsProviderConsolidated(bsResult?.provider, providerMap?.GraniteProvider))
                {
                    if (
                        StringHelper.CompareString(
                            bsResult?.customField?.pon,
                            "Active",
                            StringHelper.ComparisonType.Equals
                        )
                    )
                    {
                        BuildingSilverResponse = "OnNet";
                    }
                    else if (
                        StringHelper.CompareString(
                            bsResult?.customField?.pon,
                            "Augment",
                            StringHelper.ComparisonType.Equals
                        )
                    )
                    {
                        BuildingSilverResponse = "NearNet";
                    }
                }
                else if (StringHelper.CompareString(providerMap?.GraniteProvider, "Granite Rural Broadband", StringHelper.ComparisonType.Equals))
                {
                    BuildingSilverResponse = "NearNet";
                }

                return BuildingSilverResponse switch
                {
                    "OnNet" => "LIT",
                    "NearNet" => "Near Net",
                    "OffNet" => "N/A",
                    "Prospect" => "N/A",
                    _ => BuildingSilverResponse,
                };
            }

            bool IsProviderConsolidated(string provider, string graniteProvider)
            {
                var validProviders = new HashSet<string>
                {
                    "CONSOLIDATED COMMUNICATIONS",
                    "FAIRPOINT",
                    "CONSOLIDATED",
                };

                return validProviders.Contains(provider?.ToUpper())
                    || validProviders.Contains(graniteProvider?.ToUpper());
            }

            void BSAddDataRow(
                ProviderMappingDto providerMap,
                BuildingSilverApiResponseResult bsResult
            )
            {
                var row = bsDataTable.NewRow();
                bsDataTable.Rows.Add(row);

                row["RequestID"] = bsResponse.RequestId;
                row["QuoteLocationID"] = bsResponse.QuoteRequestLocationId;
                string saveProductType = productType;

                if (
                    StringHelper.CompareString(
                        saveProductType,
                        "Grid",
                        StringHelper.ComparisonType.Contains
                    )
                )
                {
                    saveProductType = "Grid";
                }

                row["ProductType"] = saveProductType;

                row["Address"] = bsResult.street;
                row["City"] = bsResult.city;
                row["State"] = GetStateByName(bsResult.state.ToUpper().Trim());
                row["ZipCode"] = bsResult.postal;
                row["MsaName"] = bsResult.msaname;
                row["Latitude"] = bsResult.latitude;
                row["Longitude"] = bsResult.longitude;
                row["BuildingCategory"] = bsResult.buildingCategory.FirstOrDefault();
                row["NetworkBuildStatus"] = bsResult.networkBuildStatus;
                row["BuildingConnectionStatus"] = BuildingSilverBuildingConnectionStatus(
                    bsResult.buildingConnectionStatus,
                    providerMap,
                    bsResult
                );
                row["ClliCode"] = bsResult.cllicode;
                row["LataName"] = bsResult.lata;

                row["AccessMedia"] = bsResult.accessMediums?.FirstOrDefault();
                row["Provider"] = bsResult.provider;
                row["CustomProduct"] =
                    bsResult.provider.ToUpper() == "GRANITE TELECOMMUNICATIONS LLC"
                    && (
                        (
                            !string.IsNullOrEmpty(bsResult.customField?.locationstype)
                            && StringHelper.CompareString(
                                bsResult.customField?.locationstype,
                                "Expansion",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        || (
                            !string.IsNullOrEmpty(bsResult.customField?.locationstype)
                            && StringHelper.CompareString(
                                bsResult.customField?.locationstype,
                                "Proper",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                    )
                        ? bsResult?.customField?.locationstype
                        : providerMap?.CustomProducts;

                row["NPA"] = bsResult.npa;
                row["NXX"] = bsResult.nxx;
                row["BuildingSilverUniqueKey"] = bsResult.uniqueKey;
                row["BuildingSilverLocationID"] = bsResult.globalLocationId;

                row["GraniteAccessType"] = providerMap?.GraniteAccessType;
                row["GraniteVendor"] = providerMap?.GraniteProvider;
                row["GraniteProductGroup"] = providerMap?.GraniteProductGroup;
                
                if (StringHelper.CompareString(providerMap?.GraniteProvider, "COX", StringHelper.ComparisonType.Contains) &&
                    StringHelper.CompareString(bsResult.accessMediums?.FirstOrDefault(), "COAX", StringHelper.ComparisonType.Contains) &&
                   (StringHelper.CompareString(bsResult?.customPricingZone, "20", StringHelper.ComparisonType.Equals) ||
                    StringHelper.CompareString(bsResult?.customPricingZone, "50", StringHelper.ComparisonType.Equals)))
                {
                    row["Notes"] = "AccessMediums=COAX; CustomPricingZone=" + bsResult?.customPricingZone + ";" +
                                   (!string.IsNullOrEmpty(bsResponse?.Message?.ToString()) ? " BuildingSilverNote= " + bsResponse?.Message?.ToString() : "");
                } 
                else
                {
                    row["Notes"] = bsResponse?.Message?.ToString();
                }                  

                if (StringHelper.CompareString(bsResult.provider, "GRANITE TELECOMMUNICATIONS LLC", StringHelper.ComparisonType.Equals) || StringHelper.CompareString(bsResult.provider, "Walmart", StringHelper.ComparisonType.Contains))
                {
                    row["BuildingName"] = bsResult.buildingname;
                    row["ReadFlag"] = "t";
                    if (
                        StringHelper.CompareString(
                            productType,
                            "Grid-True",
                            StringHelper.ComparisonType.Equals
                        )
                        && StringHelper.CompareString(
                            accessType,
                            "BB",
                            StringHelper.ComparisonType.Equals
                        )
                        && oneIntake
                        && !StringHelper.CompareString(bsResult?.customPricingZone, "Tier", StringHelper.ComparisonType.Contains)
                    )
                    {
                        bsResult.customPricingZone = "Tier 2";
                    }
                    row["GridLevelTier"] = bsResult.customPricingZone;
                }

                if (
                    (
                        StringHelper.CompareString(bsResult.provider, "Altice", StringHelper.ComparisonType.Contains)
                        || StringHelper.CompareString(bsResult.provider, "Optimum", StringHelper.ComparisonType.Contains)
                    )
                    && bsResult.accessMediums.Length > 0
                    && bsResult.accessMediums[0] != null
                    && StringHelper.CompareString(bsResult.accessMediums[0], "Coax", StringHelper.ComparisonType.Contains)
                    && (
                        StringHelper.CompareString(bsResult?.customField?.market_type, "J", StringHelper.ComparisonType.Equals)
                        || StringHelper.CompareString(bsResult?.customField?.market_type, "Q", StringHelper.ComparisonType.Equals)
                    )
                )
                {
                    row["GraniteProductDetail3"] = "Limited";
                }

                if (StringHelper.CompareString(bsResult.provider, "Brightspeed", StringHelper.ComparisonType.Equals))
                {
                    row["GraniteProductAlias"] = bsResult.customPricingZone;
                }

                if (IsProviderConsolidated(bsResult?.provider, providerMap?.GraniteProvider))
                {
                    if (
                        StringHelper.CompareString(
                            bsResult?.customField?.pon,
                            "Active",
                            StringHelper.ComparisonType.Equals
                        )
                        || StringHelper.CompareString(
                            bsResult?.customField?.pon,
                            "Augment",
                            StringHelper.ComparisonType.Equals
                        )
                    )
                    {
                        GraniteSpeedAndUnit convertedMaxBandwidth = new GraniteSpeedAndUnit(
                            bsResult?.customField?.max_bandwidth.ToString() + "M"
                        );
                        var speedInKbps = convertedMaxBandwidth.getSpeedInKbps();

                        row["MaxDownload"] = speedInKbps;
                        row["MaxUpload"] = speedInKbps;
                    }
                }

                if (
                    StringHelper.CompareString(bsResult.provider, "Ziply", StringHelper.ComparisonType.Contains)
                    && !string.IsNullOrEmpty(bsResult.customField?.max_serviceable_speed ?? "")
                )
                {
                    var splitStringSpeeds = bsResult.customField.max_serviceable_speed.Split("/", StringSplitOptions.TrimEntries);

                    if (splitStringSpeeds.Length == 2)
                    {
                        GraniteSpeedAndUnit dl = new GraniteSpeedAndUnit(splitStringSpeeds[0]);
                        GraniteSpeedAndUnit ul = new GraniteSpeedAndUnit(splitStringSpeeds[1]);

                        row["MaxDownload"] = dl.getSpeedInKbps();
                        row["MaxUpload"] = ul.getSpeedInKbps();
                    }
                }
            }

            bool blnGraniteTelcomAdded = false;
            foreach (BuildingSilverApiResponseResult bsResult in bsResponse.Body.results)
            {
                ProviderMappingDto foundProduct = providerMapping
                    .Where(p =>
                        p.ProviderName?.ToLower() == bsResult.provider?.ToLower()
                        && bsResult.accessMediums != null
                        && p.ProductName?.ToLower() == bsResult.accessMediums[0]?.ToLower()
                    )
                    .FirstOrDefault();

                if (
                    foundProduct == null
                    && providerMapping
                        .Where(z =>
                            StringHelper.CompareString(
                                bsResult.provider,
                                z.ProviderName,
                                StringHelper.ComparisonType.Equals
                            ) && z.EbondedCarrier
                        )
                        .FirstOrDefault() != null
                )
                {
                    foundProduct = providerMapping
                        .Where(z =>
                            StringHelper.CompareString(
                                bsResult.provider,
                                z.ProviderName,
                                StringHelper.ComparisonType.Equals
                            ) && z.EbondedCarrier
                        )
                        .FirstOrDefault();
                }

                // US# 169102 - Brightspeed => GPON, BBF 2G.
                if (StringHelper.CompareString(bsResult.provider, "Brightspeed", StringHelper.ComparisonType.Equals))
                {
                    var bbbfRecordExists = bsResponse.Body.results.Any(bsResult =>
                                StringHelper.CompareString(bsResult.provider, "Brightspeed", StringHelper.ComparisonType.Equals) &&
                                StringHelper.CompareString(bsResult.buildingConnectionStatus.Replace(" ", ""), "OnNet", StringHelper.ComparisonType.Equals) &&
                                bsResult.accessMediums?.Length > 0 && StringHelper.CompareString(bsResult.accessMediums[0], "Fiber", StringHelper.ComparisonType.Equals) &&
                                StringHelper.CompareString(bsResult.customPricingZone.Replace(" ", ""), "BBF2G", StringHelper.ComparisonType.Equals));

                    var gponRecordExists = bsResponse.Body.results.Any(bsResult =>
                         StringHelper.CompareString(bsResult.provider, "Brightspeed", StringHelper.ComparisonType.Equals) &&
                         StringHelper.CompareString(bsResult.buildingConnectionStatus.Replace(" ", ""), "OnNet", StringHelper.ComparisonType.Equals) &&
                         bsResult.accessMediums?.Length > 0 && StringHelper.CompareString(bsResult.accessMediums[0], "Fiber", StringHelper.ComparisonType.Equals) &&
                         StringHelper.CompareString(bsResult.customPricingZone.Replace(" ", ""), "GPON", StringHelper.ComparisonType.Equals));

                    if (StringHelper.CompareString(bsResult.customPricingZone.Replace(" ", ""), "BBF2G", StringHelper.ComparisonType.Equals))
                    {
                        if (bbbfRecordExists)
                        {
                            foundProduct = providerMapping.Where(p => StringHelper.CompareString(bsResult.provider, p.ProviderName, StringHelper.ComparisonType.Equals)
                                           && StringHelper.CompareString(bsResult.accessMediums[0], p.ProductName, StringHelper.ComparisonType.Equals)
                                           && !string.IsNullOrEmpty(p.CustomProducts) && StringHelper.CompareString(p.CustomProducts.Replace(" ", ""), "BBF2G", StringHelper.ComparisonType.Equals)).FirstOrDefault();
                        }
                        else
                        {
                            continue;
                        }
                    }
                    else if (StringHelper.CompareString(bsResult.customPricingZone.Replace(" ", ""), "GPON", StringHelper.ComparisonType.Equals))
                    {
                        if (!bbbfRecordExists && gponRecordExists)
                        {
                            foundProduct = providerMapping.Where(p => StringHelper.CompareString(bsResult.provider, p.ProviderName, StringHelper.ComparisonType.Equals)
                                           && StringHelper.CompareString(bsResult.accessMediums[0], p.ProductName, StringHelper.ComparisonType.Equals)
                                           && !string.IsNullOrEmpty(p.CustomProducts) && StringHelper.CompareString(p.CustomProducts.Replace(" ", ""), "GPON", StringHelper.ComparisonType.Equals)).FirstOrDefault();
                        }
                        else
                        {
                            continue;
                        }
                    }
                    else if(!bbbfRecordExists && !gponRecordExists)
                    {

                        foundProduct = providerMapping
                            .Where(p =>
                                p.ProviderName?.ToLower() == bsResult.provider?.ToLower()
                                && bsResult.accessMediums != null
                                && p.ProductName?.ToLower() == bsResult.accessMediums[0]?.ToLower()
                                && p.CustomProducts?.ToLower() != "GPON" && p.CustomProducts?.ToLower().Replace(" ", "") != "BBF2G")
                            .FirstOrDefault();
                    }
                    else
                    {
                        continue;
                    }
                }

                if (bsResult.accessMediums != null && bsResult.accessMediums.Length > 0 &&
                    bsResult.accessMediums.Any(t => StringHelper.CompareString(t, "Fiber", StringHelper.ComparisonType.Equals)) == true)                    
                {
                    var fiberProviders = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                                                                                                   "Optimum",
                                                                                                   "Armstrong",
                                                                                                   "ArmstrongGraniteUpload",
                                                                                                   "CoxGraniteUpload",
                                                                                                   "GloFiberWholesaleByShentel",
                                                                                                   "Shentel",
                                                                                                   "MIDCO",
                                                                                                   "Sparklight",
                                                                                                   "Fidelity",
                                                                                                   "FidelityCommunications",
                                                                                                   "Hargray",
                                                                                                   "CableOne",
                                                                                                   "Vyve",
                                                                                                   "VyveBroadband",
                                                                                                   "Ziply",
                                                                                                   "ZiplyFiber",
                                                                                                   "WindstreamWholesale"
                                                                                               };

                    var provider = bsResult.provider.Replace(" ", "") ?? "";                    

                    if (fiberProviders.Contains(provider))
                    {
                        ProviderMappingDto FindProduct(IEnumerable<ProviderMappingDto> providerMapping, string provider)
                        {
                            return providerMapping.FirstOrDefault(p =>
                                   StringHelper.CompareString(provider, p.ProviderName.Replace(" ",""), StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(p.GraniteAccessType, "DRY LOOP", StringHelper.ComparisonType.Equals)
                                && StringHelper.CompareString(p.GraniteProductGroup, "FIBER", StringHelper.ComparisonType.Equals));
                        }
                       
                        var accessMediumDetail = bsResult.customField?.access_medium_detail;
                        var customPricingZone = bsResult.customPricingZone?.Replace(" ", "");
                        var buildingConnectionStatus = bsResult.buildingConnectionStatus?.Replace(" ", "");
                        var sparklightNetwork = bsResult.customField?.sparklight_network?.Replace(" ", "");
                        var product = bsResult.customField?.product ?? "";
                        var maxServiceableSpeed = bsResult.customField?.max_serviceable_speed ?? "";
                        foundProduct = null;

                        switch (provider)
                        {
                            // Optimum + FTTP
                            case var _ when StringHelper.CompareString(provider, "Optimum", StringHelper.ComparisonType.Equals) &&
                                            StringHelper.CompareString(accessMediumDetail, "FTTP", StringHelper.ComparisonType.Equals): 
                                foundProduct = FindProduct(providerMapping, provider);
                                break;

                            // Armstrong + FTTH
                            case var _ when (StringHelper.CompareString(provider, "Armstrong", StringHelper.ComparisonType.Equals) ||
                                             StringHelper.CompareString(provider, "ArmstrongGraniteUpload", StringHelper.ComparisonType.Equals)) && 
                                             StringHelper.CompareString(accessMediumDetail, "FTTH", StringHelper.ComparisonType.Equals): 
                                foundProduct = FindProduct(providerMapping, provider);
                                break;

                            // COX + GPON 
                            case var _ when StringHelper.CompareString(provider, "CoxGraniteUpload", StringHelper.ComparisonType.Equals) &&
                                            StringHelper.CompareString(accessMediumDetail, "GPON", StringHelper.ComparisonType.Equals): 
                                foundProduct = FindProduct(providerMapping, provider);
                                break;
                                
                            // GLO FIBER WHOLESALE + ZoneB + OnNet
                            case var _ when (StringHelper.CompareString(provider, "GloFiberWholesaleByShentel", StringHelper.ComparisonType.Equals) ||
                                             StringHelper.CompareString(provider, "Shentel", StringHelper.ComparisonType.Equals)) &&
                                             StringHelper.CompareString(customPricingZone, "ZoneB", StringHelper.ComparisonType.Equals) &&
                                             StringHelper.CompareString(buildingConnectionStatus, "OnNet", StringHelper.ComparisonType.Equals): 
                                foundProduct = FindProduct(providerMapping, provider);
                                break;

                            // MIDCO + FTTP
                            case var _ when StringHelper.CompareString(provider, "MIDCO", StringHelper.ComparisonType.Equals) &&
                                            StringHelper.CompareString(customPricingZone, "FTTP", StringHelper.ComparisonType.Equals): 
                                foundProduct = FindProduct(providerMapping, provider);
                                break;

                            // Sparklight/Hargray/CableOne/Fidelity + OnNet/NearNet + PonNetwork
                            case var _ when (StringHelper.CompareString(provider, "Sparklight", StringHelper.ComparisonType.Equals) ||
                                             StringHelper.CompareString(provider, "Hargray", StringHelper.ComparisonType.Equals) ||
                                             StringHelper.CompareString(provider, "CableOne", StringHelper.ComparisonType.Equals) ||
                                             StringHelper.CompareString(provider, "Fidelity", StringHelper.ComparisonType.Equals) ||
                                             StringHelper.CompareString(provider, "FidelityCommunications", StringHelper.ComparisonType.Equals)) &&
                                             (StringHelper.CompareString(buildingConnectionStatus, "OnNet", StringHelper.ComparisonType.Equals) ||
                                              StringHelper.CompareString(buildingConnectionStatus, "NearNet", StringHelper.ComparisonType.Equals)) &&
                                              StringHelper.CompareString(sparklightNetwork, "PonNetwork", StringHelper.ComparisonType.Equals): 
                                foundProduct = FindProduct(providerMapping, provider);
                                break;

                            // Vyve + GPONDIA 
                            case var _ when (StringHelper.CompareString(provider, "Vyve", StringHelper.ComparisonType.Equals) || 
                                             StringHelper.CompareString(provider, "VyveBroadband", StringHelper.ComparisonType.Equals)) &&
                                             StringHelper.CompareString(customPricingZone, "GPONDIA", StringHelper.ComparisonType.Equals): 
                                foundProduct = FindProduct(providerMapping, provider);
                                break;

                            case var _ when
                                            StringHelper.CompareString(provider, "Windstream", StringHelper.ComparisonType.Contains)
                                            && 
                                            (
                                                StringHelper.CompareString(customPricingZone, "TIER1", StringHelper.ComparisonType.Contains)
                                                || StringHelper.CompareString(customPricingZone, "TIER2", StringHelper.ComparisonType.Contains)
                                                || StringHelper.CompareString(customPricingZone, "TIER3", StringHelper.ComparisonType.Contains)
                                            ):
                                foundProduct = FindProduct(providerMapping, provider);
                                break;

                            case var _ when 
                                            StringHelper.CompareString(provider, "Ziply", StringHelper.ComparisonType.Contains)
                                            && StringHelper.CompareString(product, "BFI/WFI", StringHelper.ComparisonType.Equals)
                                            && StringHelper.CompareString(buildingConnectionStatus, "OnNet", StringHelper.ComparisonType.Equals)
                                            && !string.IsNullOrEmpty(maxServiceableSpeed):
                                foundProduct = FindProduct(providerMapping, provider);
                                break;

                            default:
                                foundProduct = null;
                                break;
                        }
                    }
                }

                if (
            bsResult.provider == "GRANITE TELECOMMUNICATIONS LLC"
            && StringHelper.CompareString(
                bsResult.customField.locationstype,
                "Expansion",
                StringHelper.ComparisonType.Equals
            )
        )
                {
                    foundProduct = providerMapping
                        .Where(p =>
                            p.ProviderName?.ToLower() == bsResult.provider?.ToLower()
                            && bsResult.accessMediums != null
                            && p.ProductName?.ToLower() == bsResult.accessMediums[0]?.ToLower()
                            && p.CustomProducts?.ToLower()
                                == bsResult.customField.locationstype?.ToLower()
                        )
                        .FirstOrDefault();
                }

                if (foundProduct == null)
                {
                    continue;
                }

                if (
                    StringHelper.CompareString(
                        foundProduct?.ProviderName,
                        "Metronet",
                        StringHelper.ComparisonType.Equals
                    )
                    && StringHelper.CompareString(
                        bsResult?.customPricingZone,
                        "Pricing Tier",
                        StringHelper.ComparisonType.Contains
                    )
                )
                {
                    int tierLevel = 0;
                    string[] tierSplit = bsResult.customPricingZone.Split(
                        " ",
                        StringSplitOptions.TrimEntries
                    );
                    var tierString = tierSplit
                        .Where(s => int.TryParse(s, out tierLevel))
                        .FirstOrDefault();

                    if (tierString != null && tierLevel > 2)
                    {
                        _logger.LogWarning(
                            "Provider from BS ["
                                + bsResult.provider
                                + "], Access Media ["
                                + bsResult.accessMediums[0]
                                + "],"
                                + " CustomProduct ["
                                + bsResult.customField?.customproducts
                                + "] Tier Level is Unqualified [Tier: "
                                + tierLevel
                                + "]"
                        );
                        continue;
                    }
                }

                _logger.LogWarning(
                    "Provider already accounted for BS ["
                        + (string.IsNullOrEmpty(bsResult?.provider) ? "" : bsResult.provider)
                        + "], Access Media ["
                        + (
                            bsResult?.accessMediums != null
                            && bsResult.accessMediums.Length > 0
                            && !string.IsNullOrEmpty(bsResult.accessMediums[0])
                                ? bsResult.accessMediums[0]
                                : ""
                        )
                        + "], CustomProduct ["
                        + (
                            string.IsNullOrEmpty(bsResult?.customField?.customproducts)
                                ? ""
                                : bsResult.customField.customproducts
                        )
                        + "]"
                );

                //Skip Adding Provider other than Granite Tel & Walmart for Grid
                if (
                    productType.Contains("GRID")
                    && !StringHelper.CompareString(bsResult?.provider, "GRANITE TELECOMMUNICATIONS LLC", StringHelper.ComparisonType.Equals)
                    && !StringHelper.CompareString(bsResult?.provider, "Walmart", StringHelper.ComparisonType.Contains)
                )
                {
                    _logger.LogWarning(
                        $"Provider already accounted for BS [\" {bsResult.provider} \"] is not Grid eligible"
                    );
                    continue;
                }

                if (
                    blnGraniteTelcomAdded
                    && StringHelper.CompareString(bsResult?.provider, "GRANITE TELECOMMUNICATIONS LLC", StringHelper.ComparisonType.Equals)
                ) //Skip Adding again this Granite provider is already added in datatable, regardless of productClass : Grid - E
                {
                    _logger.LogWarning(
                        $"{bsResult.provider} already Added for BS [\" {bsResult?.provider} \"] "
                    );
                    continue;
                }

                bool isProviderAdded = bsDataTable
                    .AsEnumerable()
                    .Any(row =>
                    {
                        string vendor = row.Field<string>("GraniteVendor");
                        string productGroup = row.Field<string>("GraniteProductGroup");
                        string accessType = row.Field<string>("GraniteAccessType");
                        string customPricingZone = row.Field<string>("GraniteProductAlias");

                        return (string.IsNullOrEmpty(vendor) ? "" : vendor)
                                == (
                                    string.IsNullOrEmpty(foundProduct.GraniteProvider)
                                        ? ""
                                        : foundProduct.GraniteProvider
                                )
                            && (string.IsNullOrEmpty(productGroup) ? "" : productGroup)
                                == (
                                    string.IsNullOrEmpty(foundProduct.GraniteProductGroup)
                                        ? ""
                                        : foundProduct.GraniteProductGroup
                                )
                            && (string.IsNullOrEmpty(accessType) ? "" : accessType)
                                == (
                                    string.IsNullOrEmpty(foundProduct.GraniteAccessType)
                                        ? ""
                                        : foundProduct.GraniteAccessType
                                )
                           && (string.IsNullOrEmpty(customPricingZone) ? "" : customPricingZone)
                                == (
                                    string.IsNullOrEmpty(foundProduct.CustomProducts)
                                        ? ""
                                        : foundProduct.CustomProducts
                                );
                    });

                if (isProviderAdded)
                {
                    _logger.LogWarning(
                        $"Provider already accounted for BS [\"{bsResult?.provider} \"]"
                    );
                    continue;
                }

                if (IsProviderConsolidated(bsResult?.provider, foundProduct?.GraniteProvider))
                {
                    if (string.IsNullOrEmpty(bsResult?.customField?.pon))
                    {
                        _logger.LogWarning(
                            $"Provider [\"{bsResult?.provider} \"] is having PON field as null or empty, so skipping..."
                        );
                        continue;
                    }
                }

                BSAddDataRow(foundProduct, bsResult);

                //Mark exists of GRANITE TELECOMMUNICATIONS LLC
                if (bsResult?.provider == "GRANITE TELECOMMUNICATIONS LLC")
                    blnGraniteTelcomAdded = true;
            }

            #region "Special Case After checking still all result reponse  when No Granite Tel comm exist for ProductType Grid - Add forcefully

            if (
                productType.Contains("GRID")
                && productType.Contains("true")
                && blnGraniteTelcomAdded == false
            ) //Grid+true
            {
                var providerMapGrt = providerMapping
                    .Where(p =>
                        p.ProviderName.ToLower() == "GRANITE TELECOMMUNICATIONS LLC".ToLower()
                    )
                    .FirstOrDefault();
                var bsFirst = bsResponse.Body.results.FirstOrDefault();

                BuildingSilverApiResponseResult bsGraniteTelCom =
                    new BuildingSilverApiResponseResult
                    {
                        provider = "GRANITE TELECOMMUNICATIONS LLC",

                        street = bsFirst.street,
                        city = bsFirst.city,
                        state = bsFirst.state,
                        postal = bsFirst.postal,

                        latitude = bsFirst.latitude,
                        longitude = bsFirst.longitude,

                        networkBuildStatus = "Connected",

                        //buildingConnectionStatus =""
                        buildingname = bsFirst.buildingname,
                    };

                bsGraniteTelCom.buildingCategory = new String[1]
                {
                    bsFirst.buildingCategory.FirstOrDefault().ToString(),
                };
                BSAddDataRow(providerMapGrt, bsGraniteTelCom);
            }
            #endregion
            #endregion           

            return bsDataTable;
        }

        /// <summary>
        /// Constructs a DataTable containing network intelligence data based on the provided response and provider mappings.
        /// This method processes the network intelligence response to extract relevant data about the location and available
        /// broadband services, and maps this data to a structured DataTable format for further processing or analysis.
        /// </summary>
        /// <param name="niResponse">The network intelligence response containing location and broadband data.</param>
        /// <param name="providerMapping">A collection of provider mappings used to map broadband results to Granite-specific data.</param>
        /// <returns>A DataTable populated with network intelligence data, including location details, provider information,
        /// and broadband service characteristics.</returns>
        /// <remarks>
        /// The method processes both telco and broadband data from the network intelligence response. It maps provider-specific
        /// data using the provided mappings and handles special cases such as Verizon-specific download/upload logic and
        /// skipping certain broadband results based on criteria (e.g., Coax/HFC with zero bandwidth).
        /// </remarks>
        protected DataTable GetNetworkIntelligenceDataTable(
            NetworkIntelligenceResponseDto niResponse,
            IEnumerable<ProviderMappingDto> providerMapping
        )
        {
            #region Network Intelligence
            NILocation location = niResponse.Body.Location;
            NITelco telco = niResponse.Body.Data.Telco;

            DataTable niDataTable = new DataTable();
            niDataTable.Columns.Add("RequestID", typeof(int));
            niDataTable.Columns.Add("QuoteLocationID", typeof(int));
            niDataTable.Columns.Add("ResponseStatus", typeof(string));
            niDataTable.Columns.Add("Address", typeof(string));
            niDataTable.Columns.Add("City", typeof(string));
            niDataTable.Columns.Add("State", typeof(string));
            niDataTable.Columns.Add("ZipCode", typeof(string));
            niDataTable.Columns.Add("Latitude", typeof(decimal));
            niDataTable.Columns.Add("Longitude", typeof(decimal));
            niDataTable.Columns.Add("NiProductType", typeof(string));
            niDataTable.Columns.Add("Provider", typeof(string));
            niDataTable.Columns.Add("BuildingClli", typeof(string));
            niDataTable.Columns.Add("SWCClli", typeof(string));
            niDataTable.Columns.Add("LataName", typeof(string));
            niDataTable.Columns.Add("Ocn", typeof(string));
            niDataTable.Columns.Add("OcnName", typeof(string));
            niDataTable.Columns.Add("NPA", typeof(string));
            niDataTable.Columns.Add("NXX", typeof(string));
            niDataTable.Columns.Add("AccessMedia", typeof(string));
            niDataTable.Columns.Add("Tech", typeof(string));
            niDataTable.Columns.Add("MaxDownload", typeof(decimal));
            niDataTable.Columns.Add("MaxUpload", typeof(decimal));
            niDataTable.Columns.Add("GraniteProductFamily", typeof(string));
            niDataTable.Columns.Add("GraniteProductType", typeof(string));
            niDataTable.Columns.Add("GraniteProductDescription", typeof(string));
            niDataTable.Columns.Add("GraniteProductGroup", typeof(string));
            niDataTable.Columns.Add("GraniteProductDetail1", typeof(string));
            niDataTable.Columns.Add("GraniteProductDetail2", typeof(string));
            niDataTable.Columns.Add("GraniteProductDetail3", typeof(string));
            niDataTable.Columns.Add("GraniteAccessType", typeof(string));
            niDataTable.Columns.Add("GraniteVendor", typeof(string));
            niDataTable.Columns.Add("GraniteSpeed", typeof(string));
            niDataTable.Columns.Add("GraniteSpeedUnit", typeof(string));

            void NIAddDataRow(
                ProviderMappingDto providerMap,
                NIBroadbandResult broadbandResult = null,
                bool isEbondedCarrierProvider = false,
                string NIProviderName = ""
            )
            {
                var row = niDataTable.NewRow();
                niDataTable.Rows.Add(row);
                row["RequestID"] = niResponse.RequestId;
                row["QuoteLocationID"] = niResponse.QuoteRequestLocationId;
                row["ResponseStatus"] = niResponse.Status;
                row["Address"] = location.Street;
                row["City"] = location.City;
                row["State"] = location.State;
                row["ZipCode"] = location.Postal;
                row["Latitude"] = location.Latitude;
                row["Longitude"] = location.Longitude;
                row["NiProductType"] = null; // niResponse.IsSuccessful? telco.Type: null;
                row["Provider"] =
                    broadbandResult != null ? broadbandResult.ProviderName
                    : isEbondedCarrierProvider ? NIProviderName
                    : null;
                row["BuildingClli"] = // niResponse.IsSuccessful? telco.BuildingClli: null;
                    row["SWCClli"] = // niResponse.IsSuccessful? telco.SwcClli: null;
                    row["LataName"] = // niResponse.IsSuccessful? telco.Lata: null;
                    row["Ocn"] = // niResponse.IsSuccessful? telco.Ocn: null;
                    row["OcnName"] = // niResponse.IsSuccessful? telco.OcnName: null;
                    row["NPA"] = // niResponse.IsSuccessful? telco.Npa: null;
                    row["NXX"] =
                        null; // niResponse.IsSuccessful? telco.Nxx: null;
                if (niResponse.IsSuccessful && broadbandResult != null)
                {
                    row["AccessMedia"] = broadbandResult.AccessMedia;
                    row["Tech"] = broadbandResult.Tech;

                    if (
                        broadbandResult.ProviderName.Contains(
                            "Verizon",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    {
                        row["MaxDownload"] =
                            broadbandResult.MaxAdDown == 0 && broadbandResult.MaxCirDown != 0
                                ? broadbandResult.MaxCirDown
                                : broadbandResult.MaxAdDown;
                        row["MaxUpload"] =
                            broadbandResult.MaxAdUp == 0 && broadbandResult.MaxCirUp != 0
                                ? broadbandResult.MaxCirUp
                                : broadbandResult.MaxAdUp;
                    }
                    else
                    {
                        row["MaxDownload"] = broadbandResult.MaxAdDown;
                        row["MaxUpload"] = broadbandResult.MaxAdUp;
                    }
                }
                else
                {
                    row["AccessMedia"] = null;
                    row["Tech"] = null;
                    row["MaxDownload"] = 0;
                    row["MaxUpload"] = 0;
                }

                // Granite
                row["GraniteProductFamily"] = niResponse.ProductCallType; // "Broadband";
                //row["GraniteProductType"]		 = "SERVICE";
                row["GraniteProductDescription"] = "INTERNET ACCESS";
                row["GraniteProductGroup"] =
                    broadbandResult == null
                        ? (isEbondedCarrierProvider ? providerMap.GraniteProductGroup : null)
                        : providerMap.GraniteProductGroup; // Teleco.lec specialization.
                row["GraniteProductDetail1"] = null;
                row["GraniteProductDetail2"] = "Monthly Service";
                row["GraniteProductDetail3"] = null;
                row["GraniteAccessType"] =
                    broadbandResult == null
                        ? (isEbondedCarrierProvider ? providerMap.GraniteAccessType : null)
                        : providerMap.GraniteAccessType; // Teleco.lec specialization.
                row["GraniteVendor"] = providerMap.GraniteProvider;
                row["GraniteSpeed"] = null;
                row["GraniteSpeedUnit"] = null;
            }

            var foundProviders = new List<ProviderMappingDto>();
            foreach (var broadbandResult in niResponse.Body.Data.Broadband.Result)
            {
                if (string.IsNullOrWhiteSpace(broadbandResult.ProviderName))
                    continue;

                ProviderMappingDto foundInternetProduct = providerMapping
                    .Where(p =>
                        p.ProviderName?.ToLower() == broadbandResult.ProviderName?.ToLower()
                        && p.ProductName?.ToLower() == broadbandResult.AccessMedia?.ToLower()
                    )
                    .FirstOrDefault();

                if (
                    foundInternetProduct == null
                    && providerMapping
                        .Where(z =>
                            StringHelper.CompareString(
                                broadbandResult.ProviderName,
                                z.ProviderName,
                                StringHelper.ComparisonType.Equals
                            ) && z.EbondedCarrier
                        )
                        .FirstOrDefault() != null
                )
                {
                    foundInternetProduct = providerMapping
                        .Where(z =>
                            StringHelper.CompareString(
                                broadbandResult.ProviderName,
                                z.ProviderName,
                                StringHelper.ComparisonType.Equals
                            ) && z.EbondedCarrier
                        )
                        .FirstOrDefault();
                }

                if (foundInternetProduct == null)
                {
                    _logger.LogWarning(
                        "No mapping found for Provider ["
                            + broadbandResult.ProviderName
                            + "], Access Media ["
                            + broadbandResult.AccessMedia
                            + "], Access Media ["
                            + broadbandResult.Tech
                            + "]"
                    );
                }
                else if (foundProviders.Contains(foundInternetProduct))
                {
                    _logger.LogWarning(
                        "Provider already accounted for ["
                            + broadbandResult.ProviderName
                            + "], Access Media ["
                            + broadbandResult.AccessMedia
                            + "], Access Media ["
                            + broadbandResult.Tech
                            + "], skipping..."
                    );
                }
                else
                {
                    if (foundInternetProduct != null)
                    {
                        //USER STORY 61689: If Coax/HFC and max_ad_down/up and max_cir_down/up is zero or null Skip adding in footprint provider
                        if (
                            broadbandResult.AccessMedia == "Coax/HFC"
                            && (
                                broadbandResult.MaxAdDown == 0
                                && broadbandResult.MaxAdUp == 0
                                && broadbandResult.MaxCirDown == 0
                                && broadbandResult.MaxCirUp == 0
                            )
                        )
                        {
                            //Skip adding in DataRow
                        }                        
                        else
                        {
                            foundProviders.Add(foundInternetProduct);
                            NIAddDataRow(foundInternetProduct, broadbandResult);
                        }
                    }
                }
            }
            #endregion

            #region - NetworkIntellgience - Telco, CableCo, Onnet, Nearnet
            var providersReturnedByNI = new List<string>();

            // Telco
            if (!string.IsNullOrWhiteSpace(niResponse?.Body?.Data?.Telco?.Lec))
                providersReturnedByNI.Add(niResponse.Body.Data.Telco.Lec);

            // CableCo
            if (!string.IsNullOrWhiteSpace(niResponse?.Body?.Data?.CableCo?.CableProvider))
                providersReturnedByNI.Add(niResponse.Body.Data.CableCo.CableProvider);

            // Onnet
            if (niResponse?.Body?.Data?.Onnet?.Providers != null)
            {
                providersReturnedByNI.AddRange(niResponse.Body.Data.Onnet.Providers);
            }

            // Nearnet
            if (niResponse?.Body?.Data?.Nearnet?.Providers != null)
            {
                providersReturnedByNI.AddRange(niResponse.Body.Data.Nearnet.Providers);
            }

            providersReturnedByNI = providersReturnedByNI.Distinct().ToList();

            foreach (var providerName in providersReturnedByNI)
            {
                if (string.IsNullOrWhiteSpace(providerName))
                {
                    continue;
                }

                ProviderMappingDto foundInternetProvider = providerMapping
                    .Where(p => p.ProviderName?.ToLower() == providerName?.ToLower())
                    .FirstOrDefault();

                ProviderMappingDto foundInternetProduct = foundInternetProvider;

                if (foundInternetProvider == null)
                {
                    _logger.LogWarning("No mapping found for Provider [" + providerName + "]");
                    continue;
                }

                if (foundProviders.Contains(foundInternetProvider))
                {
                    _logger.LogWarning(
                        "Provider already accounted for [" + providerName + "]" + ", skipping..."
                    );
                    continue;
                }

                if (
                    foundInternetProvider.EbondedCarrier
                    && foundProviders
                        .Where(x =>
                            StringHelper.CompareString(
                                x.ProviderName,
                                providerName,
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        .FirstOrDefault() == null
                )
                {
                    foundProviders.Add(foundInternetProvider);
                    NIAddDataRow(
                        foundInternetProvider,
                        null,
                        isEbondedCarrierProvider: true,
                        NIProviderName: providerName
                    );
                }
                else
                {
                    _logger.LogWarning(
                        "Provider not ebonded carrier [" + providerName + "]" + ", skipping..."
                    );
                }
            }
            #endregion

            #region US # 197381 - Skip prequaling Fiber products from NI

            var fiberRecordsToRemove = niDataTable.AsEnumerable()
                .Where(r =>
                    r.Field<string>("GraniteProductGroup")?.Trim().ToLower() == "fiber" &&
                    r.Field<string>("GraniteAccessType")?.ToLower().Replace(" ", "") == "dryloop"
                )
                .ToList();

            foreach (var row in fiberRecordsToRemove)
            {            
                row.Delete();
            }

            #endregion

            return niDataTable;
        }

        /// <summary>
        /// Returns the parameters needed to save both Network Intelligence and Building SIlver responses
        /// </summary>
        /// <param name="sqlCommand">Command to add the parameters to</param>
        /// <param name="niResponse">Network Intelligence Response DTO</param>
        /// <param name="bsResponse">Building Silver Response DTO</param>
        /// <param name="providerMapping">Connect Base Cached Provider Mapping</param>
        /// <returns></returns>
        protected SqlParameter AppendConnectBaseParameters(
            SqlCommand sqlCommand,
            NetworkIntelligenceResponseDto niResponse,
            BuildingSilverResponseDto bsResponse,
            IEnumerable<ProviderMappingDto> providerMapping
        )
        {
            ISpan childSpan = APM.getChildSpan("ConnectBase-Mapping", "Mapping");

            try
            {
                sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
                sqlCommand.Parameters.Add(
                    new SqlParameter(
                        "NetworkIntelligenceResponseDetails",
                        GetNetworkIntelligenceDataTable(niResponse, providerMapping)
                    )
                );
                sqlCommand.Parameters.Add(
                    new SqlParameter(
                        "BuildingSilverResponseDetails",
                        GetBuildingSilverDataTable(bsResponse, providerMapping, "Broadband")
                    )
                );
                sqlCommand.Parameters.Add(
                    new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
                );
                sqlCommand.Parameters.Add(
                    new SqlParameter("AppCorrelationID", DBNull.Value)
                    {
                        SqlDbType = SqlDbType.VarChar,
                    }
                );
                sqlCommand.Parameters.Add(
                    new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                    {
                        SqlDbType = SqlDbType.VarChar,
                        Size = 100,
                    }
                );
                SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                    new SqlParameter
                    {
                        ParameterName = "ErrInfo",
                        SqlDbType = SqlDbType.VarChar,
                        Direction = ParameterDirection.Output,
                        Size = -1,
                    }
                );
                sqlCommand.Parameters.Add(
                    new SqlParameter
                    {
                        ParameterName = "ReturnCode",
                        SqlDbType = SqlDbType.Int,
                        Direction = ParameterDirection.Output,
                    }
                );

                return errInfoOut;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(childSpan, ex);

                throw;
            }
            finally
            {
                APM.endSpan(childSpan);
            }
        }

        /// <summary>
        /// Appends parameters to the given SqlCommand object for the BuildingSilver stored procedure.
        /// </summary>
        /// <param name="sqlCommand">The SqlCommand object to append parameters to.</param>
        /// <param name="buildingSilverResponseDto">The BuildingSilverResponseDto object containing the response data from the Building Silver API.</param>
        /// <param name="providerMapping">An IEnumerable of ProviderMappingDto objects containing the provider mapping data.</param>
        /// <param name="productType">A string representing the product type (e.g. "GRID").</param>
        /// <param name="accessType">Optional accessType passed in Quote</param>
        /// <param name="oneIntake">Optional oneIntake passed in Quote</param>
        /// <returns>A SqlParameter object representing the output error information parameter for the SqlCommand.</returns>
        /// <remarks>
        /// This function creates a DataTable with the necessary columns for the BuildingSilver stored procedure, populates it with the data from the BuildingSilverResponseDto and provider mapping,
        /// and adds the DataTable and other required parameters to the SqlCommand object. It also handles specific conditions for the GRID product type.
        /// </remarks>
        protected SqlParameter AppendParameters_BuildingSilver(
            SqlCommand sqlCommand,
            BuildingSilverResponseDto buildingSilverResponseDto,
            IEnumerable<ProviderMappingDto> providerMapping,
            string productType,
            string accessType = "",
            bool oneIntake = false
        )
        {
            sqlCommand.Parameters.Add(
                new SqlParameter(
                    "ResponseDetails",
                    GetBuildingSilverDataTable(
                        buildingSilverResponseDto,
                        providerMapping,
                        productType,
                        accessType: accessType,
                        oneIntake: oneIntake
                    )
                )
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                {
                    SqlDbType = SqlDbType.VarChar,
                    Size = 100,
                }
            );
            SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                new SqlParameter
                {
                    ParameterName = "ErrInfo",
                    SqlDbType = SqlDbType.VarChar,
                    Direction = ParameterDirection.Output,
                    Size = -1,
                }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter
                {
                    ParameterName = "ReturnCode",
                    SqlDbType = SqlDbType.Int,
                    Direction = ParameterDirection.Output,
                }
            );

            return errInfoOut;
        }

        /// <summary>
        /// Appends parameters to a SqlCommand object, populates a DataTable with the provided CmsApiResponseWrapper data, and adds the DataTable as a parameter to the SqlCommand.
        /// </summary>
        /// <param name="sqlCommand">The SqlCommand object to append parameters to.</param>
        /// <param name="quoteRequestId">The quote request ID to be added as a parameter to the SqlCommand.</param>
        /// <param name="Responsedto">The CmsApiResponseWrapper object containing the data to be added to the DataTable.</param>
        /// <returns>Returns a SqlParameter object containing the error information, if any, from the SqlCommand execution.</returns>
        /// <remarks>
        /// The DataTable is populated with columns for various product and cost information, and rows are added for each CmsApiResponse in the CmsApiResponseWrapper's Data property.
        /// Additional parameters are added to the SqlCommand, including the quote request ID, response status, response error, and the populated DataTable.
        /// </remarks>
        protected SqlParameter AppendParameters(
            SqlCommand sqlCommand,
            int quoteRequestId,
            CmsApiResponseWrapper Responsedto
        )
        {
            DataTable dataTable = new DataTable();
            dataTable.Columns.Add("HasError", typeof(bool));
            dataTable.Columns.Add("RowError", typeof(string));
            dataTable.Columns.Add("PIMResponseId", typeof(int));
            dataTable.Columns.Add("CostItemID", typeof(int));
            dataTable.Columns.Add("Currency", typeof(string));
            dataTable.Columns.Add("Cost", typeof(decimal));
            dataTable.Columns.Add("ProductLayer", typeof(string));
            dataTable.Columns.Add("ProductType", typeof(string));
            dataTable.Columns.Add("ProductAccessType", typeof(string));
            dataTable.Columns.Add("ProductElementType", typeof(string));
            dataTable.Columns.Add("VendorName", typeof(string));
            dataTable.Columns.Add("Term", typeof(string));
            dataTable.Columns.Add("DownloadSpeedInKbps", typeof(decimal));
            dataTable.Columns.Add("UploadSpeedInKbps", typeof(decimal));
            dataTable.Columns.Add("ElementQuantity", typeof(int));
            dataTable.Columns.Add("State", typeof(string));
            dataTable.Columns.Add("Country", typeof(string));
            dataTable.Columns.Add("IpType", typeof(string));
            dataTable.Columns.Add("ProductAccessSubType", typeof(string));

            dataTable.Columns.Add("ProductName", typeof(string));
            dataTable.Columns.Add("ProductPartNumber", typeof(string));
            dataTable.Columns.Add("MSRP", typeof(decimal));
            dataTable.Columns.Add("DensityZone", typeof(string));
            dataTable.Columns.Add("OCN", typeof(string));
            dataTable.Columns.Add("Tier", typeof(string));
            dataTable.Columns.Add("City", typeof(string));
            dataTable.Columns.Add("OrderType", typeof(string));
            dataTable.Columns.Add("VolumeType", typeof(string));
            dataTable.Columns.Add("VolumeMin", typeof(int));
            dataTable.Columns.Add("VolumeMax", typeof(int));

            dataTable.Columns.Add("BundleProductType", typeof(string));
            dataTable.Columns.Add("BundleProductDescription", typeof(string));
            dataTable.Columns.Add("BundleProductCodeDescription", typeof(string));
            dataTable.Columns.Add("BundleName", typeof(string));

            List<CmsApiResponse> dto = Responsedto.Data.ToList();

            foreach (var cmsApiResponse in dto)
            {
                var row = dataTable.NewRow();
                dataTable.Rows.Add(row);
                row["HasError"] = cmsApiResponse.HasErrors;
                row["RowError"] = cmsApiResponse.HasErrors
                    ? String.Join(",", cmsApiResponse.Errors.Select(x => x.ToString()).ToArray())
                    : null;
                row["PIMResponseId"] = cmsApiResponse.CallerQueryId;
                row["CostItemID"] = cmsApiResponse.CostItemId;
                row["Currency"] = cmsApiResponse.Currency;
                row["Cost"] = cmsApiResponse.Cost;
                row["ProductLayer"] = cmsApiResponse.ProductLayer;
                row["ProductType"] = cmsApiResponse.ProductType;
                row["ProductAccessType"] = cmsApiResponse.ProductAccessType;
                row["ProductElementType"] = cmsApiResponse.ProductElementType;
                row["VendorName"] = cmsApiResponse.VendorName;
                row["Term"] = cmsApiResponse.Term;
                row["DownloadSpeedInKbps"] =
                    cmsApiResponse.DownloadSpeedInKb == null
                        ? 0.00
                        : cmsApiResponse.DownloadSpeedInKb;
                row["UploadSpeedInKbps"] =
                    cmsApiResponse.UploadSpeedInKb == null ? 0.00 : cmsApiResponse.UploadSpeedInKb;
                row["ElementQuantity"] =
                    cmsApiResponse.ElementQuantity == null ? 0 : cmsApiResponse.ElementQuantity;
                row["State"] = cmsApiResponse.State;
                row["Country"] = cmsApiResponse.Country;
                row["IpType"] = cmsApiResponse.IpType;
                row["ProductAccessSubType"] = cmsApiResponse.AccessSubType;

                row["ProductName"] = cmsApiResponse.ProductName?.ToString();
                row["ProductPartNumber"] = cmsApiResponse.ProductPartNumber?.ToString();
                row["MSRP"] = cmsApiResponse.Msrp == null ? DBNull.Value : cmsApiResponse.Msrp;

                row["DensityZone"] = cmsApiResponse.DensityZone?.ToString();
                row["OCN"] = cmsApiResponse.OperatingCompanyNumber?.ToString();
                row["Tier"] = cmsApiResponse.Tier?.ToString();
                row["City"] = cmsApiResponse.City?.ToString();
                row["OrderType"] = cmsApiResponse.OrderType?.ToString();
                row["VolumeType"] = cmsApiResponse.VolumeType?.ToString();
                row["VolumeMin"] =
                    cmsApiResponse.VolumeMin == null ? DBNull.Value : cmsApiResponse.VolumeMin;
                row["VolumeMax"] =
                    cmsApiResponse.VolumeMax == null ? DBNull.Value : cmsApiResponse.VolumeMax;

                row["BundleProductType"] = cmsApiResponse.BundleProductType?.ToString();
                row["BundleProductDescription"] =
                    cmsApiResponse.BundleProductDescription?.ToString();
                row["BundleProductCodeDescription"] =
                    cmsApiResponse.BundleProductCodeDescription?.ToString();
                row["BundleName"] = cmsApiResponse.BundleVendorName?.ToString();
            }

            sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
            sqlCommand.Parameters.Add(new SqlParameter("RequestID", quoteRequestId));
            sqlCommand.Parameters.Add(new SqlParameter("ResponseStatus", Responsedto.Status));
            sqlCommand.Parameters.Add(new SqlParameter("ResponseError", Responsedto.Error));
            sqlCommand.Parameters.Add(new SqlParameter("CMSDetails", dataTable));
            sqlCommand.Parameters.Add(
                new SqlParameter
                {
                    ParameterName = "ResponseID",
                    SqlDbType = SqlDbType.Int,
                    Direction = ParameterDirection.Output,
                }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                {
                    SqlDbType = SqlDbType.VarChar,
                    Size = 100,
                }
            );
            SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                new SqlParameter
                {
                    ParameterName = "ErrInfo",
                    SqlDbType = SqlDbType.VarChar,
                    Direction = ParameterDirection.Output,
                    Size = -1,
                }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter
                {
                    ParameterName = "ReturnCode",
                    SqlDbType = SqlDbType.Int,
                    Direction = ParameterDirection.Output,
                }
            );

            return errInfoOut;
        }

        /// <summary>
        /// Appends request parameters to the given SqlCommand object.
        /// </summary>
        /// <param name="sqlCommand">The SqlCommand object to which the parameters will be added.</param>
        /// <param name="requestTypeId">The integer value representing the request type ID.</param>
        /// <param name="quoteRequestLocationId">The integer value representing the quote request location ID.</param>
        /// <returns>Returns a SqlParameter object containing the output error information.</returns>
        /// <remarks>
        /// This function adds various parameters to the SqlCommand object, including:
        /// - SessionID
        /// - RequestTypeID
        /// - QuoteRequestLocationProductIDs
        /// - RFQNumber
        /// - ConfigString
        /// - PartnerRequestID (output)
        /// - MachineName
        /// - AppCorrelationID
        /// - ApplicationName
        /// - ErrInfo (output)
        /// - ReturnCode (output)
        /// </remarks>
        protected SqlParameter AppendRequestParameters(
            SqlCommand sqlCommand,
            int requestTypeId,
            int quoteRequestLocationId
        )
        {
            DataTable dataTable = new DataTable();
            var row = dataTable.NewRow();
            dataTable.Rows.Add(row);

            dataTable.Columns.Add("ID", typeof(int));
            row["ID"] = quoteRequestLocationId;

            sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
            sqlCommand.Parameters.Add(
                new SqlParameter("RequestTypeID", value: requestTypeId)
                {
                    SqlDbType = SqlDbType.Int,
                }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("QuoteRequestLocationProductIDs", dataTable)
            );

            sqlCommand.Parameters.Add(
                new SqlParameter("RFQNumber", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("ConfigString", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );

            sqlCommand.Parameters.Add(
                new SqlParameter("PartnerRequestID", DBNull.Value)
                {
                    SqlDbType = SqlDbType.Int,
                    Direction = ParameterDirection.Output,
                }
            );

            sqlCommand.Parameters.Add(
                new SqlParameter("MachineName", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("AppCorrelationID", DBNull.Value) { SqlDbType = SqlDbType.VarChar }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter("ApplicationName", _databaseOptions.ApplicationName)
                {
                    SqlDbType = SqlDbType.VarChar,
                    Size = 100,
                }
            );
            SqlParameter errInfoOut = sqlCommand.Parameters.Add(
                new SqlParameter
                {
                    ParameterName = "ErrInfo",
                    SqlDbType = SqlDbType.VarChar,
                    Direction = ParameterDirection.Output,
                    Size = -1,
                }
            );
            sqlCommand.Parameters.Add(
                new SqlParameter
                {
                    ParameterName = "ReturnCode",
                    SqlDbType = SqlDbType.Int,
                    Direction = ParameterDirection.Output,
                }
            );

            return errInfoOut;
        }

        /// <summary>
        /// GetStateByName is a protected method that returns the two-letter abbreviation of a given state or territory name.
        /// </summary>
        /// <param name="StateName">A string representing the full name of a state or territory in the United States.</param>
        /// <returns>A string containing the two-letter abbreviation of the given state or territory name. If the input is already a valid two-letter abbreviation, it returns the input unchanged. If the input is not a valid state or territory name, an exception is thrown.</returns>
        /// <exception cref="Exception">Thrown when the input is not a valid state or territory name.</exception>
        protected string GetStateByName(string StateName)
        {
            if (!string.IsNullOrWhiteSpace(StateName) && StateName.Length == 2)
                return StateName;

            switch (StateName.ToUpper())
            {
                case "ALABAMA":
                    return "AL";

                case "ALASKA":
                    return "AK";

                case "AMERICAN SAMOA":
                    return "AS";

                case "ARIZONA":
                    return "AZ";

                case "ARKANSAS":
                    return "AR";

                case "CALIFORNIA":
                    return "CA";

                case "COLORADO":
                    return "CO";

                case "CONNECTICUT":
                    return "CT";

                case "DELAWARE":
                    return "DE";

                case "DISTRICT OF COLUMBIA":
                    return "DC";

                case "FEDERATED STATES OF MICRONESIA":
                    return "FM";

                case "FLORIDA":
                    return "FL";

                case "GEORGIA":
                    return "GA";

                case "GUAM":
                    return "GU";

                case "HAWAII":
                    return "HI";

                case "IDAHO":
                    return "ID";

                case "ILLINOIS":
                    return "IL";

                case "INDIANA":
                    return "IN";

                case "IOWA":
                    return "IA";

                case "KANSAS":
                    return "KS";

                case "KENTUCKY":
                    return "KY";

                case "LOUISIANA":
                    return "LA";

                case "MAINE":
                    return "ME";

                case "MARSHALL ISLANDS":
                    return "MH";

                case "MARYLAND":
                    return "MD";

                case "MASSACHUSETTS":
                    return "MA";

                case "MICHIGAN":
                    return "MI";

                case "MINNESOTA":
                    return "MN";

                case "MISSISSIPPI":
                    return "MS";

                case "MISSOURI":
                    return "MO";

                case "MONTANA":
                    return "MT";

                case "NEBRASKA":
                    return "NE";

                case "NEVADA":
                    return "NV";

                case "NEW HAMPSHIRE":
                    return "NH";

                case "NEW JERSEY":
                    return "NJ";

                case "NEW MEXICO":
                    return "NM";

                case "NEW YORK":
                    return "NY";

                case "NORTH CAROLINA":
                    return "NC";

                case "NORTH DAKOTA":
                    return "ND";

                case "NORTHERN MARIANA ISLANDS":
                    return "MP";

                case "OHIO":
                    return "OH";

                case "OKLAHOMA":
                    return "OK";

                case "OREGON":
                    return "OR";

                case "PALAU":
                    return "PW";

                case "PENNSYLVANIA":
                    return "PA";

                case "PUERTO RICO":
                    return "PR";

                case "RHODE ISLAND":
                    return "RI";

                case "SOUTH CAROLINA":
                    return "SC";

                case "SOUTH DAKOTA":
                    return "SD";

                case "TENNESSEE":
                    return "TN";

                case "TEXAS":
                    return "TX";

                case "UTAH":
                    return "UT";

                case "VERMONT":
                    return "VT";

                case "VIRGIN ISLANDS":
                    return "VI";

                case "VIRGINIA":
                    return "VA";

                case "WASHINGTON":
                    return "WA";

                case "WEST VIRGINIA":
                    return "WV";

                case "WISCONSIN":
                    return "WI";

                case "WYOMING":
                    return "WY";

                //Canada State Province
                case "ALBERTA":
                    return "AB";
                case "BRITISH COLUMBIA":
                    return "BC";
                case "MANITOBA":
                    return "MB";
                case "NEW BRUNSWICK":
                    return "NB";
                case "NEWFOUNDLAND AND LABRADOR":
                    return "NL";
                case "NORTHWEST TERRITORIES":
                    return "NT";
                case "NOVA SCOTIA":
                    return "NS";
                case "NUNAVUT":
                    return "NU";
                case "ONTARIO":
                    return "ON";
                case "PRINCE EDWARD ISLAND":
                    return "PE";
                case "QUEBEC":
                    return "QC";
                case "SASKATCHEWAN":
                    return "SK";
                case "YUKON":
                    return "YT";
            }

            throw new Exception("Not Available State");
        }
        #endregion

        #region Fields
        private ILogger _logger;
        private ServerConfiguration _databaseOptions;
        private QuoteRepository _quoteRepository;
        private BroadbandRepositoryExtCaching _broadbandExt;
        #endregion
    }
}
