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
using ServiceAvailabilityAPI.Model;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using Location = EventBus.Messages.Events.NetworkIntelligenceApiV6Location;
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

        public async Task<NetworkIntelligenceResponseDto> QueryNetworkIntelligenceApi(IBBRequest connectedToFiberBroadbandEvent, bool updateSql = true)
        {
            async Task FailedNetworkIntelligence()
            {
                foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                    await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.FailedNetworkIntelligence.ToString());
            }

            _logger.LogInformation("NetworkIntelligenceService:QueryNetworkIntelligenceApi", connectedToFiberBroadbandEvent);

            NetworkIntelligenceResponseDto dto = new NetworkIntelligenceResponseDto();

            // Update status: PendingNetworkIntelligence
            if (updateSql)
                foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                    await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.PendingNetworkIntelligence.ToString());

            int requestId = await _broadbandRepository.SaveQueryRequest((int)ServiceRequestType.NetworkIntelligence, connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            // foreach (Location location in connectedToFiberBroadbandEvent.Locations)
            Location location = connectedToFiberBroadbandEvent.Locations;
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

                    if (responseJson == null) throw new Exception("Failed API call ["+ requestUrl +"]");

                    dto = JsonConvert.DeserializeObject<NetworkIntelligenceResponseDto>(responseJson, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                    var bl = dto.Body.Location;
                    if (!dto.IsSuccessful && string.IsNullOrEmpty(bl.Street) && string.IsNullOrEmpty(bl.City))
                    {
                        bl.Street = location.Street; bl.City = location.City; bl.State = location.State; bl.Country = location.Country;
                    }

                    dto.RequestId = requestId;
                    dto.QuoteRequestId = connectedToFiberBroadbandEvent.QuoteRequestId;
                    dto.QuoteRequestLocationId = connectedToFiberBroadbandEvent.QuoteRequestLocationId;

                    if (!await _broadbandRepository.SaveNetworkIntelligenceApiResponse(dto))
                        throw new Exception("Failed SaveApiQueryResponse");

                    dto.Status = "success";
                } 
                catch (Exception ex) 
                {
                    await FailedNetworkIntelligence();

                    dto.Message = ex.Message; dto.Status = "Fail"; _logger.LogError("QueryNetworkIntelligenceApi", ex);
                }
            }

            return dto; 
        }

        public async Task<BuildingSilverResponseDto> QueryBuildingSilverApi(IBBRequest connectedToFiberBroadbandEvent)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryBuildingSilverApi", connectedToFiberBroadbandEvent);
             BuildingSilverResponseDto dto;

            //Update status: PendingBuildingSilver
            foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.PendingBuildingSilver.ToString());

            int requestId = await _broadbandRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.BuildingSilver), connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            //foreach (Location location in connectedToFiberBroadbandEvent.Locations) // :is Single Location
            {
                Location location = connectedToFiberBroadbandEvent.Locations;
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

                    int iblnRtn = responseDto.results != null ? await _broadbandRepository.SaveBuildingApiQueryResponse(dto) : 1; 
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

        public async Task<IEnumerable<MarketTypeDtos>> QueryBBMarketType(string zipCode)
        {
            var listMarketType = await _broadbandRepository.GetBroadBandMarketType(zipCode.Split('-')[0]);

            return listMarketType;
        }


        public async Task<bool> FindCheapestProduct(int quoteRequestLocationProductId)
        {
            PreferredProductDtos selectedItem= await FindPreferredProduct(quoteRequestLocationProductId);
            if (selectedItem != null)
                await _broadbandRepository.UpdateDefaultFlag(selectedItem.PartnerResponseLocationProductID);
            return true;
        }

        /// <summary>
        /// Rule1: If Vendor: Granite then take this as Preferred Product
        /// Rule2: If Vendor: GRANITE RURAL BROADBAND then skip and thenfind best
        /// Rule3: If More than one Vendor: Selected first from PerferredProduct and if not matched then PerferredProduct2
        /// Match Criteria: First by Speed and then Price
        /// </summary>
        /// <param name="quoteRequestLocationProductId"></param>
        /// <returns></returns>
        public async Task<PreferredProductDtos> FindPreferredProduct(int quoteRequestLocationProductId)
        {
           // bool blnRtn = false;
            var listProduct = await _broadbandRepository.GetBroadbandResponseProducts(quoteRequestLocationProductId);

            if (listProduct.Count() == 0)
            {
                return null;
            }

            var givenProductInfo = listProduct.FirstOrDefault();

            if (listProduct.Any(v => v.VendorName == "Granite"))
                return listProduct.FirstOrDefault(v => v.VendorName == "Granite");

            else if (listProduct.Any(v => v.VendorName == "GRANITE RURAL BROADBAND"))
            {
                listProduct = listProduct.Where(v => v.VendorName != "GRANITE RURAL BROADBAND");
            }

            if (listProduct.Count() == 1)
            {
                return listProduct.FirstOrDefault();
            }
            else if (listProduct.Count() == 0)
            {
                return null;
            }
            //else Proceed below

            //1. Prepare for Speed Mapping in same unit - Kbps
            PreferredProductDtos requestedSpeed = new PreferredProductDtos()
            {
                PerferredProduct1 = "Requested",
                DownloadSpeedInKbps = givenProductInfo.RequestedDownloadSpeed * 1024,
                UploadSpeedInKbps = givenProductInfo.RequestedUploadSpeed * 1024
            };


            //2. Group by PreferredType and order it
            List<PreferredProductDtos> preferredProductsType1 = new();
            List<PreferredProductDtos> preferredProductsType2 = new();

            preferredProductsType1 = listProduct.Where(a => a.AccessType == givenProductInfo.PerferredProduct1 ||
                a.ProductGroup == givenProductInfo.PerferredProduct1).ToList();

            preferredProductsType1.ForEach(a => a.customType = "A");

            preferredProductsType2 = listProduct.Where(a => a.AccessType == givenProductInfo.PerferredProduct2 ||
                a.ProductGroup == givenProductInfo.PerferredProduct2).ToList();

            preferredProductsType2.ForEach(a => a.customType = "B");

            //if (preferredProductsType1 != null && preferredProductsType1.Count() > 0)
            //{
            //    preferredProductsType2 = listProduct.Where(a => a.AccessType == selectedProduct1.PerferredProduct2).ToList();
            //}
            //else if (preferredProductsType1 == null || preferredProductsType1.Count() == 0) //accessType not finding then look at ProductGroup
            //{
            //    preferredProductsType1 = listProduct.Where(a => a.ProductGroup == selectedProduct1.PerferredProduct1).ToList();
            //    preferredProductsType2 = listProduct.Where(a => a.AccessType == selectedProduct1.PerferredProduct2).ToList();
            //}

            List<String> preferences = new List<String> {"A","B" };
            //listProduct.Select(s=>s.PerferredProduct1).FirstOrDefault() ,
            //listProduct.Select(s=>s.PerferredProduct2).FirstOrDefault()};


            //grouping
            var selectType1BySpeed = preferredProductsType1.Where(s => s.DownloadSpeedInKbps >= requestedSpeed.DownloadSpeedInKbps &&
                                             s.UploadSpeedInKbps >= requestedSpeed.UploadSpeedInKbps)
                                   .OrderBy(z => z.Price).ToList();
            var selectType2BySpeed = preferredProductsType2.Where(s => s.DownloadSpeedInKbps >= requestedSpeed.DownloadSpeedInKbps &&
                                             s.UploadSpeedInKbps >= requestedSpeed.UploadSpeedInKbps)
                                   .OrderBy(z => z.Price).ToList();
            if (selectType1BySpeed.Count > 1 &&  selectType2BySpeed.Count > 1 )
            {
                var sortedByPrice = selectType1BySpeed.Union(selectType2BySpeed)
                    .OrderBy(a => preferences.IndexOf(a.customType))
                    .ThenBy(z => z.Price);
                return sortedByPrice.FirstOrDefault();
            }
            else
            {
                if (preferredProductsType1.Count == 1)  //:Alwyas select Default Option : Preferred Product1
                    return preferredProductsType1.FirstOrDefault();
                else //if no PreProd 1 then chose remaining option
                    return preferredProductsType2.FirstOrDefault();
            }
            /* Commented
            //var selectType1BySpeed = preferredProductsType1.Where(s => s.DownloadSpeedInKbps >= requestedSpeed.DownloadSpeedInKbps &&
            //                                 s.UploadSpeedInKbps >= requestedSpeed.UploadSpeedInKbps)
            //                       .OrderBy(x => x.DownloadSpeedInKbps).ThenBy(y => y.UploadSpeedInKbps).ThenBy(z => z.Price);
            //var selectType2BySpeed = preferredProductsType2.Where(s => s.DownloadSpeedInKbps >= requestedSpeed.DownloadSpeedInKbps &&
            //                                 s.UploadSpeedInKbps >= requestedSpeed.UploadSpeedInKbps)
            //                       .OrderBy(x => x.DownloadSpeedInKbps).ThenBy(y => y.UploadSpeedInKbps).ThenBy(z => z.Price);

            if (selectType1BySpeed != null && selectType2BySpeed != null)
            {
                var PP1 = selectType1BySpeed.FirstOrDefault();
                var PP2 = selectType2BySpeed.FirstOrDefault();

                int idown = decimal.Compare(PP1.DownloadSpeedInKbps, PP2.DownloadSpeedInKbps);
                int iup = decimal.Compare(PP1.UploadSpeedInKbps, PP2.UploadSpeedInKbps);

                if (idown == 0 && iup == 0) //same down and up speed
                {
                    //Check Price only when same speed and Pick cheapeast one
                    int iPrice = decimal.Compare(PP1.Price, PP2.Price);
                    if (iPrice == 0) return PP1;
                    else if (iPrice < 0) return PP1; //s1 is less than s2
                    else if (iPrice > 0) return PP2;
                }
                else if (idown == 0 && iup != 0) //same down but different up
                {
                    if(iup<0)
                    {
                        return PP1;
                    }
                    else if(iup>0)
                    {
                        return PP2;
                    }
                    
                }
                else if (idown != 0) //Different speed
                {

                    if (idown < 0)
                    {
                        return PP1;
                    }
                    else if (idown > 0)
                    {
                        return PP2;
                    }
                   
                }
            }    
            */
           

                
               
           
            return null;
        }

        #region Helpers
        protected string StreetAddressToUrl(string baseUrl, Location Location) => baseUrl +"&address="+ Location.Street +","+ Location.City +","+ Location.State +","+ Location.Country;

        protected string StreetAddressToUrlForBuildingAPI(string baseUrl, Location Location) => baseUrl + "&streetAddress=" + Location.Street + "&city=" + Location.City + "&state=" + Location.State;
        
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
