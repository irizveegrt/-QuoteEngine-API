#region Using
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using Elastic.Apm.Api;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RestSharp;
#endregion

namespace NetworkIntelligence.Services
{
    /// <summary>
    /// The CmsApiClient class is responsible for interacting with the CMS API. It provides methods to query the API based on product type and retrieve access tokens.
    /// </summary>
    public class CmsApiClient
    {
        #region Fields

        /// <summary>
        /// An instance of ILogger used for logging.
        /// </summary>
        protected readonly ILogger _logger;

        /// <summary>
        /// An instance of ServerConfiguration used to access the server configuration settings.
        /// </summary>
        protected readonly ServerConfiguration _config;

        /// <summary>
        /// A DateTime object representing the expiration time of the access token.
        /// </summary>
        protected static DateTime _accessTokenExpiration = DateTime.MinValue;

        /// <summary>
        /// A string representing the access token used for API calls.
        /// </summary>
        protected static string _accessToken;

        #endregion

        /// <summary>
        /// Initializes a new instance of the CmsApiClient class.
        /// </summary>
        /// <param name="logger">An instance of ILogger used for logging.</param>
        /// <param name="config">An instance of IOptionsMonitor used to access the server configuration settings.</param>
        public CmsApiClient(
            ILogger<CmsApiClient> logger,
            IOptionsMonitor<ServerConfiguration> config
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
        }

        /// <summary>
        /// Asynchronously queries the CMS API with a collection of CmsApiRequest objects and a specified call type.
        /// </summary>
        /// <param name="cmsApiRequests">An IEnumerable of CmsApiRequest objects to be sent to the CMS API.</param>
        /// <param name="callType">A string representing the type of API call to make. Supported call types are "Equipment", "Guardian", "POTS", "EPIK", "EDGEBOOT", "MOBILITY", and "VOIP".</param>
        /// <returns>A Task that represents the asynchronous operation, with a CmsApiResponseWrapper object containing the API response data.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the API call.</exception>
        /// <exception cref="Exception">Thrown when an error occurs during the API call or when the API returns a null response.</exception>
        public async Task<CmsApiResponseWrapper> Query(
            IEnumerable<CmsApiRequest> cmsApiRequests,
            string callType
        )
        {
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            ISpan childSpan = APM.getChildSpan("CMS-API", "CMS");

            try
            {
                _logger.LogDebug("CmsApiClient.Query {0}", cmsApiRequests);

                var accessToken = await GetAccessToken();

                if (string.IsNullOrEmpty(accessToken))
                    throw new Exception("Failed to obtain Access Token!");

                var jsonElement = JsonDocument
                    .Parse(JsonConvert.SerializeObject(cmsApiRequests))
                    .RootElement;

                var restClient = new RestClient();

                string responseString = string.Empty;

                responseString =
                    callType == "Equipment"
                        ? _config.CmsApiConfig.CmsBaseUrl + "/EquipmentAndSoftwareQuery"
                    : callType == "Guardian" ? _config.CmsApiConfig.CmsBaseUrl + "/GuardianQuery"
                    : callType == "POTS" ? _config.CmsApiConfig.CmsBaseUrl + "/PotsQuery"
                    : callType == "EPIK" ? _config.CmsApiConfig.CmsBaseUrl + "/EpikQuery"
                    : callType == "EDGEBOOT" ? _config.CmsApiConfig.CmsBaseUrl + "/EdgeBootQuery"
                    : callType == "MOBILITY" ? _config.CmsApiConfig.CmsBaseUrl + "/MobilityQuery"
                    : callType == "VOIP" ? _config.CmsApiConfig.CmsBaseUrl + "/VoipQuery"
                    : _config.CmsApiConfig.CmsBaseUrl + "/broadbandquery";

                var restRequest = new RestRequest(responseString, Method.Post)
                    .AddHeader("Authorization", "Bearer " + accessToken)
                    .AddHeader("Content-Type", "application/json")
                    .AddJsonBody(jsonElement);

                _logger.LogInformation("CMS Request JSON {0}", jsonElement.ToString());

                var responseJson = (await restClient.ExecuteAsync(restRequest)).Content;

                if (HelperClass.IsValidJson(responseJson))
                {
                    cmsApiResponseWrapper = JsonConvert.DeserializeObject<CmsApiResponseWrapper>(
                        responseJson,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }
                    );
                }

                if (cmsApiResponseWrapper == null)
                    throw new Exception("CMS API Null Respone Error");

                cmsApiResponseWrapper.CheckError();
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (078014b7-635b-4c05-ae37-8c2b3061ed8d) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.spanCaptureException(childSpan, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (e9258699-fead-4a2d-b107-4cff3b726374) Exception: {ex.Message}"
                );
                APM.spanCaptureException(childSpan, ex);
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
            }
            finally
            {
                APM.endSpan(childSpan);
            }

            return cmsApiResponseWrapper;
        }

        /// <summary>
        /// Asynchronously retrieves an access token for the CMS API.
        /// </summary>
        /// <remarks>
        /// This method checks if the current access token is expired or not. If it is expired, it will request a new access token
        /// by sending a POST request to the CMS API's authentication URL with the required client credentials.
        /// If the request is successful, the access token and its expiration time will be updated.
        /// In case of any exceptions, appropriate error logs will be generated.
        /// </remarks>
        /// <returns>
        /// A string representing the access token. If the token is not available or an exception occurs, an empty string will be returned.
        /// </returns>
        protected async Task<string> GetAccessToken()
        {
            try
            {
                if (DateTime.Compare(DateTime.Now, _accessTokenExpiration) >= 0)
                {
                    _accessToken = string.Empty;

                    using (var httpClient = new HttpClient())
                    {
                        var authData = new List<KeyValuePair<string, string>>();
                        authData.Add(
                            new KeyValuePair<string, string>(
                                "client_id",
                                _config.CmsApiConfig.CmsClientId
                            )
                        );
                        authData.Add(
                            new KeyValuePair<string, string>(
                                "client_secret",
                                _config.CmsApiConfig.CmsClientSecret
                            )
                        );
                        authData.Add(
                            new KeyValuePair<string, string>("grant_type", "client_credentials")
                        );

                        HttpContent httpContent = new FormUrlEncodedContent(authData);
                        httpContent.Headers.ContentType = new MediaTypeHeaderValue(
                            "application/x-www-form-urlencoded"
                        );

                        var httpResponse = await httpClient.PostAsync(
                            _config.CmsApiConfig.CmsAuthUrl,
                            httpContent
                        );
                        if (httpResponse != null)
                        {
                            var jsonResult = await httpResponse.Content.ReadAsStringAsync();

                            if (!string.IsNullOrEmpty(jsonResult))
                            {
                                var authResults = JsonConvert.DeserializeObject<TokenResponse>(
                                    jsonResult
                                );
                                _accessTokenExpiration = DateTime.Now.AddSeconds(
                                    Convert.ToInt32((authResults?.Expires))
                                );
                                _accessToken = authResults?.AccessToken;
                            }
                        }
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (2ab23c3e-12dc-411b-9fda-70decaa9e787) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (6d000b5c-186b-470f-95a4-f777723025b7) Exception: {ex.Message}"
                );
            }

            return _accessToken;
        }

        #region Internal Type
        record TokenResponse
        {
            [JsonProperty(PropertyName = "Token_Type")]
            public string TokenType { get; init; }

            [JsonProperty(PropertyName = "Access_token")]
            public string AccessToken { get; init; }

            [JsonProperty(PropertyName = "expires_in")]
            public string Expires { get; init; }

            [JsonProperty(PropertyName = "status")]
            public string Status { get; init; }
        }
        #endregion
    }
}
