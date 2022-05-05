#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;
#endregion

namespace NetworkIntelligence.Services
{
    public class NetworkIntelligenceService
    {
        public NetworkIntelligenceService(ILogger<NetworkIntelligenceService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, BroadbandRepository broadbandRepository, CmsApiClient cmsApiClient, PimService pimService)
        {
            _logger = logger; _config = config.CurrentValue; _quoteRepository = quoteRepository; _broadbandRepository = broadbandRepository;
             _cmsApiClient = cmsApiClient; _pimService = pimService;
        }

        public async Task<NetworkIntelligenceResponseDto> QueryNetworkIntelligenceApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent, bool updateSql = true)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryNetworkIntelligenceApi", connectedToFiberBroadbandEvent);

            NetworkIntelligenceResponseDto dto = new NetworkIntelligenceResponseDto();

            // Update status: PendingNetworkIntelligence
            if (updateSql)
                foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                    await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.PendingNetworkIntelligence.ToString());

            int requestId = await _broadbandRepository.SaveQueryRequest((int)ServiceRequestType.NetworkIntelligence, connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            // foreach (Location location in connectedToFiberBroadbandEvent.Locations)
            Location location = connectedToFiberBroadbandEvent.Locations.FirstOrDefault();
            {
                 dto = new NetworkIntelligenceResponseDto(requestId, connectedToFiberBroadbandEvent.QuoteRequestId, connectedToFiberBroadbandEvent.QuoteRequestLocationId, location);
                try
                {
                    var requestUrl = StreetAddressToUrl(_config.NetworkIntelligenceApiV6Config.BaseUrl, location);
                            
                    _logger.LogDebug("QueryNetworkIntelligenceApi URL ["+ requestUrl +"]");

                    var client = new RestClient();
                    client.AddDefaultHeader("Ocp-Apim-Subscription-Key", _config.NetworkIntelligenceApiV6Config.PrimaryKey);

                    RestRequest request = new RestRequest(requestUrl, Method.Get);
                    request.AddHeader("Accept", "application/json;odata=verbose");
                    request.AddHeader("Body", string.Empty);

                    var responseJson = (await client.ExecuteAsync(request)).Content; 

                    dto = JsonConvert.DeserializeObject<NetworkIntelligenceResponseDto>(responseJson, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                    var bl = dto.Body.Location;
                    if (!dto.IsSuccessful && string.IsNullOrEmpty(bl.Street) && string.IsNullOrEmpty(bl.City))
                    {
                        bl.Street = location.Street; bl.City = location.City; bl.State = location.State; bl.Country = location.Country;
                    }

                    dto.RequestId              = requestId;
                    dto.QuoteRequestId         = connectedToFiberBroadbandEvent.QuoteRequestId;
                    dto.QuoteRequestLocationId = connectedToFiberBroadbandEvent.QuoteRequestLocationId;


                    if (!await _broadbandRepository.SaveApiQueryResponse(dto))
                    {
                        _logger.LogError("QueryNetworkIntelligenceApi Failed SaveApiQueryResponse", dto);

                        //Update status: FailedNetworkIntelligence
                        foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                            await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.FailedNetworkIntelligence.ToString());

                    }
                    else
                        dto.Status = "success";
                } 
                catch (Exception ex) { dto.Message = ex.Message; dto.Status = "Fail"; _logger.LogError("QueryNetworkIntelligenceApi", ex); }
            }

            return dto; 
        }

        public async Task<BuildingSilverResponseDto> QueryBuildingSilverApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryBuildingSilverApi", connectedToFiberBroadbandEvent);
             BuildingSilverResponseDto dto;

            //Update status: PendingBuildingSilver
            foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.PendingBuildingSilver.ToString());

            int requestId = await _broadbandRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.BuildingSilver), connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            //foreach (Location location in connectedToFiberBroadbandEvent.Locations) // :is Single Location
            {
                Location location = connectedToFiberBroadbandEvent.Locations[0];
                 dto = new BuildingSilverResponseDto(requestId, connectedToFiberBroadbandEvent.QuoteRequestId, connectedToFiberBroadbandEvent.QuoteRequestLocationId);

                try
                {
                    var requestUrl = StreetAddressToUrlForBuildingAPI(_config.ConnectedWorldBuildingSilverConfig.BaseUrl, location);

                    _logger.LogDebug("QueryBuildingSilverApi URL [" + requestUrl + "]");

                    var client = new RestClient();
                    client.AddDefaultHeader("Ocp-Apim-Subscription-Key", _config.ConnectedWorldBuildingSilverConfig.PrimaryKey);

                    RestRequest request = new RestRequest(requestUrl, Method.Get);
                    request.AddHeader("Accept", "application/json;odata=verbose");
                    request.AddHeader("Body", string.Empty);

                    string responseJson = (await client.ExecuteAsync(request)).Content;

                    var responseDto = JsonConvert.DeserializeObject<BuildingSilverApiResponseBody>(responseJson, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                    dto.RequestId = requestId;
                    dto.QuoteRequestId = connectedToFiberBroadbandEvent.QuoteRequestId;
                    dto.QuoteRequestLocationId = connectedToFiberBroadbandEvent.QuoteRequestLocationId;
                    dto.Body = responseDto;

                    int iblnRtn = await _broadbandRepository.SaveBuildingApiQueryResponse(dto);
                    if (iblnRtn == 1)
                    {
                        dto.Status = "NoProviderMappingFound";

                        //Update status: NoRecordFound
                        foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                            await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.NoRecordFound.ToString());

                    }
                    else if (iblnRtn==2)
                        dto.Status = "success";
                    else
                    {
                        //Update status: FailedBuildingSilver
                        foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                            await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.FailedBuildingSilver.ToString());

                        _logger.LogError("QueryBuildingSilverApi Failed SaveApiQueryResponse", dto);
                    }
                
                }
                catch (Exception ex) { dto.Message = ex.Message;dto.Status = "Fail";  _logger.LogError("QueryNetworkIntelligenceApi", ex); }
            }

            return dto;
        }

        public async Task<bool> QueryPIMApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryPIMApi", connectedToFiberBroadbandEvent);

            PimResponse _pimResponse = null;

            //Update status: ProductandPricingPending
            foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.ProductandPricingPending.ToString());

            //var locationProducts = await _quoteRepository.GetLocationProductsByLocationId(connectedToFiberBroadbandEvent.QuoteRequestLocationId);
            //var locationProductsBBOnly = locationProducts.Where(l => !string.IsNullOrWhiteSpace(l.ProductType) && l.ProductType.ToLower() == "broadband");

            //foreach(QuoteRequestLocationProduct lp in locationProductsBBOnly)
            foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
            {
                var _connectFiberResponseList = await _broadbandRepository.GetConnected2FiberResponse(productId);

                List<PimSearch> _listPimSearchRecord = await GetPIMSearchRecord_BB(_connectFiberResponseList);

                _pimResponse = await _pimService.QueryPIMApi(productId, _connectFiberResponseList, _listPimSearchRecord);

            }

            return true;
        }

        public async Task<CmsApiResponseWrapper> QueryCmsApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent, bool updateSql = true)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryCmsApi", connectedToFiberBroadbandEvent); CmsApiResponseWrapper cmsApiResponseWrapper = null;

            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                foreach (int quoteRequestLocationProductId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                {
                    var cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(quoteRequestLocationProductId);

                    if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                    {
                        foreach (var cmsProductDetailsDto in cmsProductDetailsDtos) cmsApiRequests.Add(new CmsApiRequest(cmsProductDetailsDto));
                    }
                    else
                        _logger.LogInformation("No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct](" + quoteRequestLocationProductId + "), skipping...");
                }

                if (cmsApiRequests.Count < 1)
                    throw new Exception("No CMS Products found for Quote Request Location ID [" + connectedToFiberBroadbandEvent.QuoteRequestLocationId + "], " +
                                        "Quote Request Location ProductIds ["+ String.Join(",", connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds.Select(x => x.ToString()).ToArray()) + "]");

                cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests);

                // TODO: Persist.
            } 
            catch (Exception ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message); _logger.LogError("NetworkIntelligenceService:QueryCmsApi", ex);
            }

            return cmsApiResponseWrapper;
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
                               //Get IpQuantity = item.A3IpQuantity or higher than this

                                StateCode = item.State
                                //ProductCode = string.Format("BB-CC-IP{0}-001", item.A3IpQuantity)//todo: remove later after Jillian remove duplicate

                            });
                    }

                    //3. Installation: 
                    if (item.Term.ToLower().Contains("mtm") || Convert.ToInt32(item.Term) < 3)
                    {
                        listPimSearch.Add(
                                  new PimSearch()
                                  {
                                      CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                      ProductFamily = item.ProductFamily,
                                      ProductType = "SERVICE",
                                      ProductGroup=item.GraniteProductGroup,
                                      AccessType= item.GraniteAccessType,
                                      ProductDetail1 = item.IpType,
                                      ProductDetail2= "INSTALLATION",
                                      VendorName = item.GraniteVendor,
                                      ContractTerm = _term,
                                      ProductAlias=null
                                  });


                    }

                    //4: Modem : Always Added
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

                    break;
                }

                
            });

            return listPimSearch;
        }
        #endregion

        #region Fields
        private readonly ILogger<NetworkIntelligenceService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly BroadbandRepository _broadbandRepository;
        private readonly CmsApiClient _cmsApiClient;
        private readonly PimService _pimService;
        #endregion
    }
}
