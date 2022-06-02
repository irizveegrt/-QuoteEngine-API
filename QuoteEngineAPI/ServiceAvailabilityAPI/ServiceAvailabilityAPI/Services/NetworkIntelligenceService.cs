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

        public async Task<bool> QueryCmsApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent, bool updateSql = true)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryCmsApi LocationID- ", connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>(); CmsApiResponseWrapper cmsApiResponseWrapper = null;

            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                foreach (int quoteRequestLocationProductId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                {
                    cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(quoteRequestLocationProductId);

                    if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                    {
                        foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                        {
                            cmsApiRequests.Add(new CmsApiRequest(cmsProductDetailsDto));
                        }

                        //RequestID
                        List<int> _PIMResponseIds = cmsApiRequests.Select(i => Convert.ToInt32( i.CallerQueryId)).ToList();
                        int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_PIMResponseIds, Convert.ToInt32(InternalSourceType.CMS));

                        cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests);

                        if (RequestDbId!=-1 || cmsApiResponseWrapper != null)
                        {
                            if (await _broadbandRepository.SaveCmsApiResponse(RequestDbId, cmsApiResponseWrapper))
                            {
                                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.CompletedCMS.ToString());
                                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.CompletedPIM.ToString());
                                continue;
                            }
                            else //saved failed
                            {

                            }

                        }
                        //else //No returned from CMS Api or save failed
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.ErrorCMS.ToString());
                            
                        }
                        
                    }
                    else
                    {
                        _logger.LogInformation("No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct](" + quoteRequestLocationProductId + "), skipping...");
                        //update status- Final 
                        await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.NoPIMProductFound.ToString());

                    }


                }//end for loop

                

            }
            catch (Exception ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message); _logger.LogError("NetworkIntelligenceService:QueryCmsApi", ex);
                return false;
            }

            return true;
        }

        public async Task<bool> FindCheapestProduct(int quoteRequestLocationProductId)
        {
            PreferredProductDtos selectedItem= await FindPreferredProduct(quoteRequestLocationProductId);
            if (selectedItem != null)
                await _broadbandRepository.UpdateDefaultFlag(selectedItem.PartnerResponseLocationProductID);
            return true;
        }
        public async Task<PreferredProductDtos> FindPreferredProduct(int quoteRequestLocationProductId)
        {
           // bool blnRtn = false;
            var listProduct = await _broadbandRepository.GetBroadbandResponseProducts(quoteRequestLocationProductId);

            PreferredProductDtos selectedProduct1 = listProduct.FirstOrDefault();
            PreferredProductDtos selectedProduct2 = listProduct.LastOrDefault(); //:Only 2 in list for A3 accessType and A3 accessType2 

           if(listProduct.Count() == 0)
            {
                return null;
            }
           else if(listProduct.Count() ==1)
            {
                return selectedProduct1;
            }
            else if (listProduct.Count() > 1)
            {
                selectedProduct2 = listProduct.LastOrDefault();
                //And Proceed below
            }

            PreferredProductDtos requestedItem = new PreferredProductDtos()
            {
                PerferredProduct1 = "Requested",
                DownloadSpeedInKbps = selectedProduct1.RequestedDownloadSpeed * 1024,
                UploadSpeedInKbps = selectedProduct1.RequestedUploadSpeed * 1024
            };
            List<PreferredProductDtos> listCollection = new List<PreferredProductDtos>()
            {
               // requestedItem,
                new PreferredProductDtos()
                {
                    PerferredProduct1 = "PerferredProduct1",
                    DownloadSpeedInKbps = selectedProduct1.RequestedDownloadSpeed * 1024,
                    UploadSpeedInKbps = selectedProduct1.RequestedUploadSpeed * 1024
                },
                new PreferredProductDtos()
                {
                    PerferredProduct1 = "PerferredProduct2",
                    DownloadSpeedInKbps = selectedProduct2.RequestedDownloadSpeed * 1024,
                    UploadSpeedInKbps = selectedProduct2.RequestedUploadSpeed * 1024
                }
            };
            listCollection.OrderBy(x => x.DownloadSpeedInKbps).ThenBy(y => y.UploadSpeedInKbps);
          
            
            if (selectedProduct1.PerferredProduct1 == selectedProduct2.PerferredProduct2) // When both Same e.g CABLE and CABLE
            {
               int idown= decimal.Compare(selectedProduct1.DownloadSpeedInKbps, selectedProduct2.DownloadSpeedInKbps);
               int iup = decimal.Compare(selectedProduct1.UploadSpeedInKbps, selectedProduct2.UploadSpeedInKbps);

                if(idown == 0 && iup == 0 )
                {
                    //Check Price only when same speed
                    int iPrice = decimal.Compare(selectedProduct1.Price, selectedProduct2.Price);
                    if (iPrice==0) return selectedProduct1;
                    else if (iPrice < 0) return selectedProduct1; //s1 is less than s2
                    else if (iPrice > 0) return selectedProduct2;
                }
                else if (idown == 0 && iup != 0) //same down but different up
                {
                    var returnMultiple = listCollection.Where(x => x.UploadSpeedInKbps >= requestedItem.UploadSpeedInKbps)
                        .OrderBy(o => o.UploadSpeedInKbps);

                    var selected = returnMultiple.FirstOrDefault();
                    if (selected.PerferredProduct1 == "PerferredProduct1")
                    {
                        return selectedProduct1;
                    }
                    else
                        return selectedProduct2;
                }
                else if(idown != 0 )
                {
                    //Different speed
                    var returnMultiple = listCollection.Where(x => x.DownloadSpeedInKbps >= requestedItem.DownloadSpeedInKbps)
                        .OrderBy(o => o.DownloadSpeedInKbps);

                    var selected = returnMultiple.FirstOrDefault(); //Pick closet one.
                    if (selected.PerferredProduct1 == "PerferredProduct1")
                    {
                        return selectedProduct1;
                    }
                    else
                        return selectedProduct2;
                }
                
                
            }
            else
            {
                if (selectedProduct1.PerferredProduct1 == "CABLE" && selectedProduct1.PerferredProduct1 == selectedProduct1.AccessType)
                    return selectedProduct1;
                else if ( //selectedProduct1.PerferredProduct1 == "FIBER" &&
                    selectedProduct1.PerferredProduct1 == selectedProduct1.ProductGroup && selectedProduct1.AccessType == "DRY LOOP")
                    return selectedProduct1;
                else
                    return selectedProduct2;
            }
           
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
