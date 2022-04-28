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
#endregion

namespace NetworkIntelligence.Services
{
    public class NetworkIntelligenceService
    {
        public NetworkIntelligenceService(ILogger<NetworkIntelligenceService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, NetworkIntelligenceRepository networkIntelligenceRepository, IPublishEndpoint publishEndpoint)
        {
            _logger = logger; _config = config.CurrentValue; _quoteRepository = quoteRepository; _networkIntelligenceRepository = networkIntelligenceRepository;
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


        #region Helpers
        protected string StreetAddressToUrl(string baseUrl, Location Location) => baseUrl +"&address="+ Location.Street +","+ Location.City +","+ Location.State +","+ Location.Country;

        protected string StreetAddressToUrlForBuildingAPI(string baseUrl, Location Location) => baseUrl + "&streetAddress=" + Location.Street + "&city=" + Location.City + "&state=" + Location.State;
        
        #endregion

        #region Fields
        private readonly ILogger<NetworkIntelligenceService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly NetworkIntelligenceRepository _networkIntelligenceRepository;
        private readonly IPublishEndpoint _publishEndpoint;
        #endregion
    }
}
