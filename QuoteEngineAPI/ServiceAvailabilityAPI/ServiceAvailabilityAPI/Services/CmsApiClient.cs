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
using Microsoft.Extensions.Caching.Memory;
using System.Threading;
using System.Runtime.Caching;
#endregion

namespace NetworkIntelligence.Services
{
    public class CmsApiClient
    {
        public CmsApiClient(ILogger<CmsApiClient> logger, IOptionsMonitor<ServerConfiguration> config, IMemoryCache memoryCache)
        {
            _logger = logger;
            _config = config.CurrentValue;
            _memoryCache = memoryCache;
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
            } catch (Exception ex) {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (6d000b5c-186b-470f-95a4-f777723025b7) Exception: {ex.Message}");
            }

            return _accessToken;
        }

        public async Task<CmsApiResponseWrapper> QueryProductCost(IEnumerable<CmsApiRequest> cmsApiRequests, string callType)
        {
            CmsApiResponseWrapper cmsApiResponseWrapper = null;
            try
            {
                _logger.LogDebug("CmsApiClient.QueryProductCost {0}", cmsApiRequests);

                var accessToken = await GetAccessToken();

                if (string.IsNullOrEmpty(accessToken)) throw new Exception("Failed to obtain Access Token!");

                var jsonElement = JsonDocument.Parse(JsonConvert.SerializeObject(cmsApiRequests)).RootElement;

                var restClient = new RestClient();

                string responseString = _config.CmsApiConfig.CmsBaseUrl + "/api/productcost/";

                responseString +=
                      callType == "Equipment" ? "EquipmentAndSoftwareQuery"
                    : callType == "Guardian" ? "GuardianQuery"
                    : callType == "POTS" ? "PotsQuery"
                    : callType == "EPIK" ? "EpikQuery"
                    : callType == "MOBILITY" ? "MobilityQuery"
                    : callType == "VOIP" ? "VoipQuery"
                    : "broadbandquery";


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
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (e9258699-fead-4a2d-b107-4cff3b726374) Exception: {ex.Message}");

                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message);
            }

            return cmsApiResponseWrapper;
        }

        public async Task<CmsApiResponseWrapperVendorMap> QueryVendorMap()
        {
            CmsApiResponseWrapperVendorMap cmsApiResponseWrapper = null;

            //await _cacheSemaphore.WaitAsync();
            try
            {
                if (!_memoryCache.TryGetValue("VendorMapping", out cmsApiResponseWrapper))
                {
                    cmsApiResponseWrapper = await QueryVendorMapFromAPI();

                    var cacheOptions = new MemoryCacheEntryOptions()
                        .SetSlidingExpiration(TimeSpan.FromHours(4));

                    _memoryCache.Set("VendorMapping", cmsApiResponseWrapper, cacheOptions);
                }
            }
            catch(Exception e)
            {
                //_cacheSemaphore.Release();
            }

            _logger.LogInformation($"{LoggingUtils.GetCallerName()}: Collected {cmsApiResponseWrapper.Data.Count} Items from the cache");
            return cmsApiResponseWrapper;
        }
        public async Task<CmsApiResponseWrapperVendorMap> QueryVendorMapFromAPI()
        {
            CmsApiResponseWrapperVendorMap cmsApiResponseWrapper = null;
            List<CmsApiRequestVendorMap> cmsApiRequests =new();
            cmsApiRequests.Add(new CmsApiRequestVendorMap { VendorStreamName = "Masterstream" });

            try
            {
                _logger.LogDebug("CmsApiClient.QueryVendorMap");

                var accessToken = await GetAccessToken();

                if (string.IsNullOrEmpty(accessToken)) throw new Exception("Failed to obtain Access Token!");

                var jsonElement = JsonDocument.Parse(JsonConvert.SerializeObject(cmsApiRequests)).RootElement;

                var restClient = new RestClient();

                string responseString = string.Empty;

                responseString = _config.CmsApiConfig.CmsBaseUrl + "/api/vendormap/CmsVendorQuery";


                var restRequest = new RestRequest(responseString, Method.Post)
                    .AddHeader("Authorization", "Bearer " + accessToken)
                    .AddHeader("Content-Type", "application/json")
                    .AddJsonBody(jsonElement);

                _logger.LogInformation("CMS Request JSON {0}", jsonElement.ToString());

                var responseJson = (await restClient.ExecuteAsync(restRequest)).Content;

                if (HelperClass.IsValidJson(responseJson))
                {
                    cmsApiResponseWrapper = JsonConvert.DeserializeObject<CmsApiResponseWrapperVendorMap>(responseJson, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                }

                if (cmsApiResponseWrapper == null) throw new Exception("CMS API Null Respone Error");

                cmsApiResponseWrapper.CheckError();
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (A929AE55-035C-4F71-9B48-6CAE80347751) Exception: {ex.Message}");

                cmsApiResponseWrapper = new CmsApiResponseWrapperVendorMap(cmsApiRequests, ex.Message);
            }

            return cmsApiResponseWrapper;
        }
        

        #region Helpers
        #endregion

        #region Fields
        protected readonly ILogger _logger;
        protected readonly ServerConfiguration _config;
        protected static   DateTime _accessTokenExpiration = DateTime.MinValue;
        protected static   string   _accessToken;
        //private static SemaphoreSlim _cacheSemaphore = new SemaphoreSlim(1, 1);
        private readonly IMemoryCache _memoryCache;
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
