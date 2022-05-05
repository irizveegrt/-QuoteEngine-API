#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RestSharp;
using EventBus.Messages.Events;
using Domain.Configuration;
using Domain.Model;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;
using QE.Business.Entities;
#endregion

namespace NetworkIntelligence.Services
{
    public class CmsApiClient
    {
        public CmsApiClient(ILogger<CmsApiClient> logger, IOptionsMonitor<ServerConfiguration> config)
        {
            _logger = logger; _config = config.CurrentValue; 
        }

        public async Task<PimResponse> Query(int quoteRequestLocationProductID, IEnumerable<Connected2FiberResponseDto> connectFiberResponses, IEnumerable<PimSearch> cmsQueries)
        {
            PimResponse pimResponse = null;

            try
            {
                Connected2FiberResponseDto connectedResponse = connectFiberResponses.FirstOrDefault(); // Shoudl be a single record e.g. Comcast, Verizon etc
                int? downloadSpeedInKbps = (int)(connectedResponse.DownloadCircuitSpeedinMbps * 1024),
                     uploadSpeedInKbps   = (int)(connectedResponse.UploadCircuitSpeedinMbps * 1024);

                List<int> partnerResponseLocationProductIds = cmsQueries.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();

                // int requestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_partnerResponseLocationProductID, Convert.ToInt32(InternalSourceType.PIM));
                var accessToken = await GetAccessToken();

                if (!string.IsNullOrEmpty(accessToken))
                {
                    var queryJson = JsonConvert.SerializeObject(cmsQueries).ToArray();

                }
                else throw new Exception("Invalid Access Token");


            } catch (Exception ex) { _logger.LogError("Query", ex); }


            return pimResponse;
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
            } catch (Exception ex) { _logger.LogError("GetAccessToken", ex); }

            return _accessToken;
        }

        #region Helpers
        protected string StreetAddressToUrl(string baseUrl, Location Location) => baseUrl +"&address="+ Location.Street +","+ Location.City +","+ Location.State +","+ Location.Country;

        protected string StreetAddressToUrlForBuildingAPI(string baseUrl, Location Location) => baseUrl + "&streetAddress=" + Location.Street + "&city=" + Location.City + "&state=" + Location.State;
        
        protected async Task<List<PimSearch>> GetPIMSearchRecord_BB(List<Connected2FiberResponseDto> _connectFiberResponseList)
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            await Task.Run(() =>
            {

                int countMrc = 0;
                foreach (var item in _connectFiberResponseList)
                {
                    var _term = item.Term.ToLower().Contains("mtm") ? item.Term.ToUpper() : string.Concat(item.Term.Trim(), " YR");
                    //1.Circuit
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                            ProductFamily = item.ProductFamily.ToUpper(),
                            ProductType = "SERVICE",
                            ProductGroup = item.GraniteProductGroup,
                            AccessType = item.GraniteAccessType,//cable
                            ProductDesc = "INTERNET ACCESS",
                            ProductDetail1 = item.IpType, //static or dynamic
                            ProductDetail2= "MONTHLY SERVICE",
                            StateCode=item.State,
                            VendorName = item.GraniteVendor,
                            ContractTerm = _term
                            ////DownloadSpeedInKbps = (Convert.ToInt32(item.DownloadCircuitSpeedinMbps) * 1024),
                            ////UploadSpeedInKbps = (Convert.ToInt32(item.UploadCircuitSpeedinMbps) * 1024)

                            
                        });

                    //2. BB IP Block
                    if (item.A3IpQuantity >=1 && item.IpType.ToUpper().Equals("STATIC"))
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                ProductFamily = item.ProductFamily,
                                ProductType = "FEATURE",
                                ProductGroup = item.GraniteProductGroup,
                                AccessType = item.GraniteAccessType,
                                ProductDesc = "INTERNET ACCESS",
                                ProductDetail1 = item.IpType, 
                                ProductDetail2 = "IP BLOCK",

                                VendorName = item.GraniteVendor,
                                ContractTerm = _term,
                                IpQuantity = item.A3IpQuantity,

                                //to confirm
                                StateCode = item.State,
                                ProductCode = string.Format("BB-CC-IP{0}-001", item.A3IpQuantity)//todo: remove later after Jillian remove duplicate

                            });
                    }

                    //3. Router/Equipment : Default requested Always
                    if (item.Term.ToLower().Contains("mtm") || Convert.ToInt32(item.Term) < 3)
                    {
                        listPimSearch.Add(
                                  new PimSearch()
                                  {
                                      CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                      ProductFamily = item.ProductFamily,
                                      ProductType = "EQUIPMENT",
                                      ProductDesc = "MODEM",
                                      ProductDetail1 = "DEVICE",
                                      VendorName = item.GraniteVendor,
                                      ContractTerm = _term,
                                      ProductCode = "BB-MO-001"
                                  });


                    }


                }

                
            });

            return listPimSearch;
        }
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
