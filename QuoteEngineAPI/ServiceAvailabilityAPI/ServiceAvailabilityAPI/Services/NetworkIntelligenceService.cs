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
using NetworkIntelligence.Models;
using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;
#endregion

namespace NetworkIntelligence.Services
{
    public class NetworkIntelligenceService
    {
        public NetworkIntelligenceService(ILogger<NetworkIntelligenceService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, QuoteDataStoreRepository quoteDataStoreRepository, NetworkIntelligenceRepository networkIntelligenceRepository)
        {
            _logger = logger; _config = config.CurrentValue; _quoteRepository = quoteRepository; _quoteDataStoreRepository = quoteDataStoreRepository; _networkIntelligenceRepository = networkIntelligenceRepository;
        }

        public async Task<IEnumerable<NetworkIntelligenceResponseDto>> QueryNetworkIntelligenceApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryNetworkIntelligenceApi", connectedToFiberBroadbandEvent);

            List<NetworkIntelligenceResponseDto> dtos = new List<NetworkIntelligenceResponseDto>(); string responseJson = string.Empty;

            int quoteRequestId = await _quoteRepository.GetQuoteRequeatIdFromLocationId(connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            foreach (Location location in connectedToFiberBroadbandEvent.Locations)
            {
                var dto = new NetworkIntelligenceResponseDto(quoteRequestId, connectedToFiberBroadbandEvent.QuoteRequestLocationId, location);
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

                    await _quoteDataStoreRepository.InsertMessage(quoteRequestId, responseJson);

                    dto = JsonConvert.DeserializeObject<NetworkIntelligenceResponseDto>(responseJson, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                    var bl = dto.Body.Location;
                    if (!dto.IsSuccessful && string.IsNullOrEmpty(bl.Street) && string.IsNullOrEmpty(bl.City))
                    {
                        bl.Street = location.Street; bl.City = location.City; bl.State = location.State; bl.Country = location.Country;
                    }

                    dto.QuoteRequestId         = quoteRequestId;
                    dto.QuoteRequestLocationId = connectedToFiberBroadbandEvent.QuoteRequestLocationId; dtos.Add(dto);

                    if (!await _networkIntelligenceRepository.SaveApiQueryResponse(dto))
                        _logger.LogError("QueryNetworkIntelligenceApi Failed SaveApiQueryResponse", dto);
                } 
                catch (Exception ex) { dto.Message = ex.Message; dtos.Add(dto); _logger.LogError("QueryNetworkIntelligenceApi", ex); }
            }

            return dtos; 
        }

        #region Helpers
        protected string StreetAddressToUrl(string baseUrl, Location Location) => baseUrl +"&address="+ Location.Street +","+ Location.City +","+ Location.State +","+ Location.Country;
        #endregion

        #region Fields
        private readonly ILogger<NetworkIntelligenceService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly QuoteDataStoreRepository _quoteDataStoreRepository;
        private readonly NetworkIntelligenceRepository _networkIntelligenceRepository;
        #endregion
    }
}
