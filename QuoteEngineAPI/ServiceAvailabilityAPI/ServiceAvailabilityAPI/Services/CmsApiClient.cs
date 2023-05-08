#region Using
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RestSharp;
using Domain.Configuration;
using Domain.Model;
#endregion

namespace NetworkIntelligence.Services
{
    public class CmsApiClient
    {
        public CmsApiClient(ILogger<CmsApiClient> logger, IOptionsMonitor<ServerConfiguration> config)
        {
            _logger = logger;
            _config = config.CurrentValue; 
        }

        public async Task<CmsApiResponseWrapper> Query(IEnumerable<CmsApiRequest> cmsApiRequests, string callType)
        {
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            try
            {
                _logger.LogDebug("CmsApiClient.Query {0}", cmsApiRequests);

                var accessToken = await GetAccessToken();

                if (string.IsNullOrEmpty(accessToken)) throw new Exception("Failed to obtain Access Token!");

                var jsonElement = JsonDocument.Parse(JsonConvert.SerializeObject(cmsApiRequests)).RootElement;

                var restClient = new RestClient();

                string responseString = string.Empty;

                responseString =
                      callType == "Equipment" ? _config.CmsApiConfig.CmsBaseUrl + "/EquipmentAndSoftwareQuery"
                    : callType == "Guardian" ? _config.CmsApiConfig.CmsBaseUrl + "/GuardianQuery"
                    : callType == "POTS" ? _config.CmsApiConfig.CmsBaseUrl + "/PotsQuery"
                    : callType == "EPIK" ? _config.CmsApiConfig.CmsBaseUrl + "/EpikQuery"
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
                    cmsApiResponseWrapper = JsonConvert.DeserializeObject<CmsApiResponseWrapper>(responseJson, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                }

                if (cmsApiResponseWrapper == null) throw new Exception("CMS API Null Respone Error");

                cmsApiResponseWrapper.CheckError();
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (078014b7-635b-4c05-ae37-8c2b3061ed8d) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (e9258699-fead-4a2d-b107-4cff3b726374) Exception: {ex.Message}");

                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
            }

            return cmsApiResponseWrapper;
        }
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
                        authData.Add(new KeyValuePair<string, string>("client_id", _config.CmsApiConfig.CmsClientId));
                        authData.Add(new KeyValuePair<string, string>("client_secret", _config.CmsApiConfig.CmsClientSecret));
                        authData.Add(new KeyValuePair<string, string>("grant_type", "client_credentials"));

                        HttpContent httpContent = new FormUrlEncodedContent(authData);
                        httpContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

                        var httpResponse = await httpClient.PostAsync(_config.CmsApiConfig.CmsAuthUrl, httpContent);
                        if (httpResponse != null)
                        {
                            var jsonResult = await httpResponse.Content.ReadAsStringAsync();

                            if (!string.IsNullOrEmpty(jsonResult))
                            {
                                var authResults        = JsonConvert.DeserializeObject<TokenResponse>(jsonResult);
                                _accessTokenExpiration = DateTime.Now.AddSeconds(Convert.ToInt32((authResults?.Expires)));
                                _accessToken           = authResults?.AccessToken;
                            }
                        }

                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (2ab23c3e-12dc-411b-9fda-70decaa9e787) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex) 
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (6d000b5c-186b-470f-95a4-f777723025b7) Exception: {ex.Message}");
            }

            return _accessToken;
        }

        #region Helpers
        #endregion

        #region Fields
        protected readonly ILogger _logger;
        protected readonly ServerConfiguration _config;
        protected static   DateTime _accessTokenExpiration = DateTime.MinValue;
        protected static   string   _accessToken;
        #endregion

        #region Internal Type
        record TokenResponse
        {
            [JsonProperty(PropertyName = "Token_Type")]   public string TokenType   { get; init; }
            [JsonProperty(PropertyName = "Access_token")] public string AccessToken { get; init; }
            [JsonProperty(PropertyName = "expires_in")]   public string Expires     { get; init; }
            [JsonProperty(PropertyName = "status")]       public string Status      { get; init; }
        }
        #endregion
    }
}
