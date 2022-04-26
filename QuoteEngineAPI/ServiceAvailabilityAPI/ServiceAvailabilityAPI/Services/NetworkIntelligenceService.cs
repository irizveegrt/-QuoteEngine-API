#region Using
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RestSharp;
using Domain.Configuration;
using ServiceAvailabilityAPI.Repositories;
using EventBus.Messages.Events;
using ServiceAvailabilityAPI.Models;
using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;
using MassTransit;
using QE.Business.Entities;
using System.Linq;
using Domain.Model;
using ServiceAvailabilityAPI.Services;
#endregion

namespace NetworkIntelligence.Services
{
    public class NetworkIntelligenceService
    {
        public NetworkIntelligenceService(ILogger<NetworkIntelligenceService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, NetworkIntelligenceRepository networkIntelligenceRepository,
            PimService pimService, IPublishEndpoint publishEndpoint)
        {
            _logger = logger; _config = config.CurrentValue; _quoteRepository = quoteRepository; _networkIntelligenceRepository = networkIntelligenceRepository;
            _pimService = pimService;
            _publishEndpoint = publishEndpoint;
        }

        public async Task<IEnumerable<NetworkIntelligenceResponseDto>> QueryNetworkIntelligenceApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryNetworkIntelligenceApi", connectedToFiberBroadbandEvent);

            List<NetworkIntelligenceResponseDto> dtos = new List<NetworkIntelligenceResponseDto>(); string responseJson = string.Empty;

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(connectedToFiberBroadbandEvent.QuoteRequestLocationId, QuoteDetailStatus.PendingNetworkIntelligence.ToString());

            int requestId = await _networkIntelligenceRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.NetworkIntelligence), connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            foreach (Location location in connectedToFiberBroadbandEvent.Locations)
            {
                var dto = new NetworkIntelligenceResponseDto(requestId, connectedToFiberBroadbandEvent.QuoteRequestId, connectedToFiberBroadbandEvent.QuoteRequestLocationId, location);
                try
                {
                    var requestUrl = StreetAddressToUrl(_config.NetworkIntelligenceApiV6Config.BaseUrl, location);
                            
                    _logger.LogDebug("QueryNetworkIntelligenceApi URL ["+ requestUrl +"]");

                    var client = new RestClient();
                    client.AddDefaultHeader("Ocp-Apim-Subscription-Key", _config.NetworkIntelligenceApiV6Config.PrimaryKey);

                    RestRequest request = new RestRequest(requestUrl, Method.Get);
                    request.AddHeader("Accept", "application/json;odata=verbose");
                    request.AddHeader("Body", string.Empty);

                    responseJson = (await client.ExecuteAsync(request)).Content; 

                    dto = JsonConvert.DeserializeObject<NetworkIntelligenceResponseDto>(responseJson, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                    var bl = dto.Body.Location;
                    if (!dto.IsSuccessful && string.IsNullOrEmpty(bl.Street) && string.IsNullOrEmpty(bl.City))
                    {
                        bl.Street = location.Street; bl.City = location.City; bl.State = location.State; bl.Country = location.Country;
                    }

                    dto.RequestId = requestId;
                    dto.QuoteRequestId         = connectedToFiberBroadbandEvent.QuoteRequestId;
                    dto.QuoteRequestLocationId = connectedToFiberBroadbandEvent.QuoteRequestLocationId;
                    dtos.Add(dto);

                    if (!await _networkIntelligenceRepository.SaveApiQueryResponse(dto))
                        _logger.LogError("QueryNetworkIntelligenceApi Failed SaveApiQueryResponse", dto);
                    else
                        dto.Status = "sucess";
                } 
                catch (Exception ex) { dto.Message = ex.Message; dtos.Add(dto); _logger.LogError("QueryNetworkIntelligenceApi", ex); }
            }

            return dtos; 
        }

        public async Task<BuildingSilverResponseDto> QueryBuildingSilverApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryBuildingSilverApi", connectedToFiberBroadbandEvent);
             BuildingSilverResponseDto dto;

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(connectedToFiberBroadbandEvent.QuoteRequestLocationId, QuoteDetailStatus.PendingBuildingSilver.ToString());

            int requestId = await _networkIntelligenceRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.BuildingSilver), connectedToFiberBroadbandEvent.QuoteRequestLocationId);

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
                  
                    if (!await _networkIntelligenceRepository.SaveBuildingApiQueryResponse(dto))
                        _logger.LogError("QueryBuildingSilverApi Failed SaveApiQueryResponse", dto);
                }
                catch (Exception ex) { dto.Message = ex.Message;dto.Status = "Fail";  _logger.LogError("QueryNetworkIntelligenceApi", ex); }
            }

            return dto;
        }

        public async Task<bool> QueryPIMApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryPIMApi", connectedToFiberBroadbandEvent);

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(connectedToFiberBroadbandEvent.QuoteRequestLocationId, QuoteDetailStatus.ProductandPricingPending.ToString());

            var locationProducts = await _quoteRepository.GetLocationProductsByLocationId(connectedToFiberBroadbandEvent.QuoteRequestLocationId);
            var locationProductsBBOnly = locationProducts.Where(l => !string.IsNullOrWhiteSpace(l.ProductType) && l.ProductType.ToLower() == "broadband");

            foreach(QuoteRequestLocationProduct lp in locationProductsBBOnly)
            {
                var _listC2FResponse = await _networkIntelligenceRepository.GetConnected2FiberResponse(lp.QuoteRequestLocationProductId);

                List<PimSearch> _listPimSearchRecord =  await GetPIMSearchRecord_BB(_listC2FResponse);
               
                var _pimResponse = await _pimService.QueryPIMApi(_listPimSearchRecord,lp.QuoteRequestLocationProductId);

            }

            return true;
        }

        #region Helpers
        protected string StreetAddressToUrl(string baseUrl, Location Location) => baseUrl +"&address="+ Location.Street +","+ Location.City +","+ Location.State +","+ Location.Country;

        protected string StreetAddressToUrlForBuildingAPI(string baseUrl, Location Location) => baseUrl + "&streetAddress=" + Location.Street + "&city=" + Location.City + "&state=" + Location.State;
        
        protected async Task<List<PimSearch>> GetPIMSearchRecord_BB(List<Connected2FiberResponseDto> _searchList)
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            await Task.Run(() =>
            {

                int countMrc = 0;
                foreach (var item in _searchList)
                {
                    var _term = item.Term.ToLower().Contains("mtm") ? item.Term.ToUpper() : string.Concat(Convert.ToInt32(item.Term) / 12, " YR");
                    //1.Circuit
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                            ProductFamily = item.ProductFamily.ToUpper(),
                            ProductType = "SERVICE",
                            ProductGroup = "COAX",
                            AccessType = item.GraniteAccessType,//cable
                            ProductDesc = "INTERNET ACCESS",
                            ProductDetail1 = item.IpType, //static or dynamic
                            ProductDetail2= "MONTHLY SERVICE",
                            StateCode=item.State,
                            VendorName = item.GraniteVendor,
                            ContractTerm = _term,
                            DownloadSpeedInKbps = (Convert.ToInt32(item.DownloadCircuitSpeedinMbps) * 1024),
                            UploadSpeedInKbps = (Convert.ToInt32(item.UploadCircuitSpeedinMbps) * 1024)

                            
                        });

                    //2. BB IP Block
                    if (item.A3IpQuantity >1)
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                ProductFamily = item.ProductFamily,
                                ProductType = "FEATURE",
                                ProductGroup = "COAX",
                                AccessType = "CABLE",
                                ProductDesc= "INTERNET ACCESS",
                                ProductDetail1 = item.IpType,  //e.g IP type = "STATIC" / dynamic
                                ProductDetail2 = "IP BLOCK",
                               
                                VendorName = item.GraniteVendor,
                                ContractTerm = _term,
                                IpQuantity = item.A3IpQuantity,

                                //to confirm
                                StateCode= item.State,
                                ProductCode= "BB-CC-IP1-001,BB-CT-IP1-001 "




                            });
                    }

                    //3. Router/Equipment : Default requested Always
                    if (_term.ToUpper().Equals("MTM") || Convert.ToInt32(_term) < 3)
                    {
                        listPimSearch.Add(
                                  new PimSearch()
                                  {
                                      CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                      ProductFamily = "ACCESS",
                                      ProductType = "EQUIPMENT",
                                    ///ProductGroup = "RENTAL",
                                    //AccessType = N/A 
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
        private readonly ILogger<NetworkIntelligenceService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly NetworkIntelligenceRepository _networkIntelligenceRepository;
        private readonly PimService _pimService;
        private readonly IPublishEndpoint _publishEndpoint;
        #endregion
    }
}
