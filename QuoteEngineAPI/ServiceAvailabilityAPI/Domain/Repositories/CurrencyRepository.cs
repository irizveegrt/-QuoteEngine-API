using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.Caching;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using Domain.SARepositories.Extensions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RestSharp;
using ServiceAvailabilityAPI.Models;

namespace Domain.Repositories
{
    /// <summary>
    /// This class is part of the Quoting Engine API and is responsible for caching and retrieving currency exchange rates, namely CAD to USD
    /// </summary>
    public class CurrencyRespository
    {
        #region Fields

        /// <summary>
        /// An instance of ILogger used for logging.
        /// </summary>
        private ILogger _logger;

        /// <summary>
        /// An instance of ServerConfiguration used to access the server configuration settings.
        /// </summary>
        protected readonly ServerConfiguration _config;

        /// <summary>
        /// An instance of DatabaseOptions used for database connection settings.
        /// </summary>
        private DatabaseOptions _databaseOptions;

        /// <summary>
        /// A SemaphoreSlim object used to limit the number of threads that can access a resource or pool of resources concurrently.
        /// </summary>
        private static SemaphoreSlim _cacheSemaphore = new SemaphoreSlim(1, 1);

        /// <summary>
        /// An instance of IMemoryCache used for caching data.
        /// </summary>
        private readonly IMemoryCache _memoryCache;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CurrencyRespository"/> class.
        /// </summary>
        /// <param name="logger">The logger used for logging events in the application.</param>
        /// <param name="databaseOptions">The options for the database connection.</param>
        /// <param name="memoryCache">The memory cache used for caching data.</param>
        /// <param name="config">The server configuration options.</param>
        public CurrencyRespository(
            ILogger<CurrencyRespository> logger,
            IOptions<DatabaseOptions> databaseOptions,
            IMemoryCache memoryCache,
            IOptionsMonitor<ServerConfiguration> config
        )
        {
            _logger = logger;
            _databaseOptions = databaseOptions.Value;
            _memoryCache = memoryCache;
            _config = config.CurrentValue;
        }

        /// <summary>
        /// Gets the exchange rate from Canadian Dollar (CAD) to United States Dollar (USD).
        /// </summary>
        /// <returns>The exchange rate from CAD to USD.</returns>
        /// <remarks>
        /// If the exchange rate is not in the cache, it fetches the exchange rate and stores it in the cache with a sliding expiration of 24 hours.
        /// </remarks>
        public async Task<decimal> GetCADToUSDRate()
        {
            if (!_memoryCache.TryGetValue("CADtoUSDRate", out decimal cadToUsdRate))
            {
                _logger.LogInformation("Fetching CAD rate and saving to cache");
                await _cacheSemaphore.WaitAsync();
                try
                {
                    cadToUsdRate = await FetchExchangeRate("USD", "CAD");

                    var cacheOptions = new MemoryCacheEntryOptions().SetSlidingExpiration(
                        TimeSpan.FromHours(24)
                    );

                    _memoryCache.Set("CADtoUSDRate", cadToUsdRate, cacheOptions);
                    _logger.LogInformation("Cached the CAD rate sucessfully");
                }
                finally
                {
                    _cacheSemaphore.Release();
                }
            }

            return cadToUsdRate;
        }

        /// <summary>
        /// Asynchronously fetches the exchange rate between two specified currencies.
        /// </summary>
        /// <param name="baseCurrency">The base currency for which the exchange rate is to be fetched.</param>
        /// <param name="currency">The currency to which the base currency is to be converted.</param>
        /// <returns>
        /// A <see cref="Task{TResult}"/> representing the result of the asynchronous operation.
        /// The task result contains the exchange rate as a decimal.
        /// </returns>
        /// <remarks>
        /// This method first tries to fetch the exchange rate from a stored procedure. If the stored procedure returns null,
        /// or if the exchange rate from the stored procedure is more than 30 days old, it fetches the exchange rate from an API.
        /// If the exchange rate from the API is greater than 0, it saves the exchange rate to the database and returns it.
        /// If the exchange rate from the stored procedure is less than or equal to 30 days old, it returns the exchange rate from the stored procedure.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference exception occurs in the method.</exception>
        /// <exception cref="Exception">Thrown when an exception that is not a <see cref="NullReferenceException"/> occurs in the method.</exception>
        public async Task<decimal> FetchExchangeRate(string baseCurrency, string currency)
        {
            decimal exchangeRate = 0;
            try
            {
                /*
                 1. Make call to get stored proc
                2. Returns Exchange Value and Last Updated
                3. If Last Updated > 30 days from now
                3a. Yes: 1. Make HTTP Request to Exchange API
                               2. Make call to saved proc
                4: Return Exchange Value
                 */
                CurrencyExchange cadToUsd = await FetchExchangeFromProc(baseCurrency, currency);
                if (cadToUsd == null)
                {
                    // Nothing was found in DB for the requested exchange rate
                    // GET from The Exchange API
                    decimal rateFromApi = await FetchExchangeRateFromAPI(baseCurrency, currency);

                    if (rateFromApi > 0)
                    {
                        exchangeRate = rateFromApi;
                        var dbSave = await SaveExchangeToDB(baseCurrency, currency, exchangeRate);
                    }
                }
                else
                {
                    // Check date logic
                    // If need new rate, fetch and save
                    // Otherwise return the rate
                    if (DateTime.Now.Subtract(cadToUsd.LastUpdated).Days > 30)
                    {
                        decimal rateFromApi = await FetchExchangeRateFromAPI(
                            baseCurrency,
                            currency
                        );

                        if (rateFromApi > 0)
                        {
                            exchangeRate = rateFromApi;
                            var dbSave = await SaveExchangeToDB(
                                baseCurrency,
                                currency,
                                exchangeRate
                            );
                        }
                    }
                    else
                    {
                        exchangeRate = cadToUsd.ExchangeValue;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1e5f384e-ed77-4afe-9b7c-dcb09bda90e5) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (94fcb659-be9a-494f-849e-01dc964da5e2) Exception: {ex.Message}"
                );
            }

            return exchangeRate;
        }

        /// <summary>
        /// Fetches the exchange rate from an external API.
        /// </summary>
        /// <param name="baseCurrency">The base currency for which the exchange rate is to be fetched.</param>
        /// <param name="currency">The currency to which the base currency is to be converted.</param>
        /// <returns>
        /// Returns the exchange rate as a decimal. If the exchange rate cannot be fetched, the method returns 0.
        /// </returns>
        /// <remarks>
        /// This method uses the RestSharp library to send a GET request to the external API. The API key and base URL are fetched from the application's configuration.
        /// The response from the API is expected to be in JSON format. If the response is valid JSON, it is deserialized into an ExchangeAPIResults object.
        /// If the deserialized object contains the requested currency, the exchange rate is extracted and returned.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when the API response is null or does not contain the requested currency.</exception>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during the execution of the method.</exception>
        public async Task<decimal> FetchExchangeRateFromAPI(string baseCurrency, string currency)
        {
            decimal result = 0;
            ExchangeAPIResults exchangeResults = new ExchangeAPIResults();
            _logger.LogInformation($"Calling Exchange API for {currency} Rate");
            try
            {
                var restClient = new RestClient();

                var restRequest = new RestRequest(_config.ExchangeAPIConfig.BaseUrl, Method.Get)
                    .AddQueryParameter("apikey", _config.ExchangeAPIConfig.APIKey)
                    .AddQueryParameter("base_currency", baseCurrency)
                    .AddQueryParameter("currencies", currency);

                var responseJson = (await restClient.ExecuteAsync(restRequest)).Content;

                if (HelperClass.IsValidJson(responseJson))
                {
                    exchangeResults = JsonConvert.DeserializeObject<ExchangeAPIResults>(
                        responseJson
                    );

                    if (exchangeResults?.data != null && exchangeResults.data.ContainsKey(currency))
                    {
                        result = exchangeResults.data[currency].value;
                        _logger.LogInformation(
                            $"Received from the Exchange API the {currency} rate: {result}"
                        );
                    }
                    else
                    {
                        _logger.LogWarning($"Did not receive {currency} rate from Exchange API");
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1b0119d7-de23-431c-a241-3968ecc585b7) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (19a275db-37d6-4af6-8e81-5b957ed9463c) Exception: {ex.Message}"
                );
            }

            return result;
        }

        /// <summary>
        /// Fetches the exchange rate from the stored procedure.
        /// </summary>
        /// <param name="baseCurrency">The base currency for which the exchange rate is to be fetched.</param>
        /// <param name="currency">The currency to which the base currency is to be converted.</param>
        /// <returns>
        /// Returns a <see cref="CurrencyExchange"/> object that contains the exchange rate information.
        /// </returns>
        /// <remarks>
        /// This method fetches the exchange rate from the stored procedure '[InternalService].[GetExchangeRate]'.
        /// It uses the provided base currency and the currency to which it is to be converted as parameters for the stored procedure.
        /// The method returns a <see cref="CurrencyExchange"/> object that contains the exchange rate information.
        /// If the method fails to fetch the exchange rate, it logs the error and returns null.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when the method fails to fetch the exchange rate due to a null reference.</exception>
        /// <exception cref="Exception">Thrown when the method fails to fetch the exchange rate due to an unknown error.</exception>
        public async Task<CurrencyExchange> FetchExchangeFromProc(
            string baseCurrency,
            string currency
        )
        {
            var dtos = new List<CurrencyExchange>();
            CurrencyExchange resultValue = null;
            _logger.LogInformation($"Calling DB for {currency} Rate");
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
                            "[InternalService].[GetExchangeRate]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendParameters(sqlCommand);

                        sqlCommand.Parameters.Add(new SqlParameter("Base", baseCurrency));
                        sqlCommand.Parameters.Add(new SqlParameter("Currency", currency));

                        using (SqlDataReader sqlDataReader = await sqlCommand.ExecuteReaderAsync())
                        {
                            while (await sqlDataReader.ReadAsync())
                            {
                                dtos.Add(
                                    new CurrencyExchange
                                    {
                                        Base = sqlDataReader.GetStringEx("Base"),
                                        Currency = sqlDataReader.GetStringEx("Currency"),
                                        ExchangeValue = sqlDataReader.GetDecimal("ExchangeValue"),
                                        LastUpdated = sqlDataReader.GetDateTime("LastUpdated"),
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
                        {
                            throw new Exception(errInfoOut.Value.ToString());
                        }
                        else
                        {
                            var cadRate = dtos.Where(x =>
                                    x.Base == baseCurrency && x.Currency == currency
                                )
                                .FirstOrDefault();
                            if (cadRate != null)
                            {
                                resultValue = cadRate;
                                _logger.LogInformation(
                                    $"Received from the DB the {currency} rate: {resultValue.ExchangeValue}"
                                );
                            }
                            else
                            {
                                _logger.LogWarning($"Did not receive {currency} rate from the DB");
                            }
                        }
                        sqlConnection.Close();
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (da8c601c-f6b2-4c79-bb4e-70ef3f11d820) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (53444a2c-14fc-4329-9ee2-66d90ca0f9e7) Exception: {ex.Message}"
                );
            }

            return resultValue;
        }

        /// <summary>
        /// This method is used to save the exchange rate to the database.
        /// </summary>
        /// <param name="baseCurrency">The base currency for the exchange rate.</param>
        /// <param name="currency">The currency to which the base currency is being exchanged.</param>
        /// <param name="exchangeValue">The value of the exchange rate.</param>
        /// <returns>
        /// Returns a boolean value indicating whether the exchange rate was successfully saved to the database.
        /// </returns>
        /// <remarks>
        /// This method uses a stored procedure named "[InternalService].[SaveExchangeRate]" to save the exchange rate to the database.
        /// The method also logs any exceptions that occur during the execution of the stored procedure.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference exception occurs during the execution of the stored procedure.</exception>
        /// <exception cref="Exception">Thrown when a general exception occurs during the execution of the stored procedure.</exception>
        public async Task<bool> SaveExchangeToDB(
            string baseCurrency,
            string currency,
            decimal exchangeValue
        )
        {
            var result = false;
            _logger.LogInformation($"Saving {currency} exchange rate: {exchangeValue}");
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
                            "[InternalService].[SaveExchangeRate]",
                            sqlConnection
                        )
                        {
                            CommandType = CommandType.StoredProcedure,
                        }
                    )
                    {
                        SqlParameter errInfoOut = AppendParameters(sqlCommand);

                        sqlCommand.Parameters.Add(new SqlParameter("Base", baseCurrency));
                        sqlCommand.Parameters.Add(new SqlParameter("Currency", currency));
                        sqlCommand.Parameters.Add(new SqlParameter("ExchangeValue", exchangeValue));

                        await sqlCommand.ExecuteNonQueryAsync();

                        if (
                            errInfoOut.Value != DBNull.Value
                            && !string.IsNullOrEmpty(errInfoOut.Value.ToString())
                        )
                        {
                            result = false;
                            _logger.LogWarning(
                                $"Failed to save {currency} exchange rate to the DB"
                            );
                        }
                        else
                        {
                            result = true;
                            _logger.LogInformation($"Sucessfully saved {currency} rate to the DB");
                        }
                        sqlConnection.Close();
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (da8c601c-f6b2-4c79-bb4e-70ef3f11d820) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (53444a2c-14fc-4329-9ee2-66d90ca0f9e7) Exception: {ex.Message}"
                );
            }

            return result;
        }

        /// <summary>
        /// Appends a set of parameters to the given SqlCommand object, with optional quoteRequestLocationId parameter.
        /// </summary>
        /// <param name="sqlCommand">The SqlCommand object to which the parameters will be added.</param>
        /// <param name="quoteRequestLocationId">Optional parameter, default value is int.MinValue. If the value is greater than 0, a new SqlParameter with the name "QuoteRequestLocationID" will be added to the sqlCommand.</param>
        /// <returns>Returns a SqlParameter object with the name "ErrInfo", which is an output parameter of SqlDbType.VarChar and has a size of -1.</returns>
        /// <remarks>
        /// The following parameters are added to the sqlCommand object:
        /// - SessionID: Default value is 0.
        /// - QuoteRequestLocationID: Only added if quoteRequestLocationId is greater than 0.
        /// - MachineName: Default value is DBNull.Value, SqlDbType is SqlDbType.VarChar.
        /// - AppCorrelationID: Default value is DBNull.Value, SqlDbType is SqlDbType.VarChar.
        /// - ApplicationName: Value is _databaseOptions.ApplicationName, SqlDbType is SqlDbType.VarChar, Size is 100.
        /// - ErrInfo: SqlDbType is SqlDbType.VarChar, Direction is ParameterDirection.Output, Size is -1.
        /// - ReturnCode: SqlDbType is SqlDbType.Int, Direction is ParameterDirection.Output.
        /// </remarks>
        protected SqlParameter AppendParameters(
            SqlCommand sqlCommand,
            int quoteRequestLocationId = int.MinValue
        )
        {
            sqlCommand.Parameters.Add(new SqlParameter("SessionID", 0));
            if (quoteRequestLocationId > 0)
                sqlCommand.Parameters.Add(
                    new SqlParameter("QuoteRequestLocationID", quoteRequestLocationId)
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
    }
}
