#region Using
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using EventBus.Messages.Events;
using ServiceAvailabilityAPI.Repositories;
using Domain.Configuration;
using ServiceAvailabilityAPI.Models;
using NetworkIntelligence.Services;
using System.Text.Json;
using RestSharp;
using RestSharp.Authenticators;
#endregion
using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("api/networkintelligence")]
    public class NetworkIntelligenceController : ControllerBase
    {
        public NetworkIntelligenceController(ILogger<NetworkIntelligenceController> logger, IOptionsMonitor<ServerConfiguration> config, NetworkIntelligenceService networkIntelligenceService, NetworkIntelligenceRepository networkIntelligenceRepository)
        {
            _logger = logger; _config = config.CurrentValue; _networkIntelligenceService = networkIntelligenceService; _networkIntelligenceRepository = networkIntelligenceRepository;
        }
        [HttpPost]
        [Route("CallConnectedBaseViaProxy")]
        public async Task<object> CallConnectedBaseViaProxy([FromBody] RequestTestC2FTest requestTestC2FTest)
        {
            var baseURL = requestTestC2FTest.proxyUrl + "/network-intelligence/v6/all?validation=true";
            //var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            var options = new RestClientOptions(baseURL)
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000
            };
            var requestUrl = StreetAddressToUrl(baseURL, requestTestC2FTest.Locations[0]);

            var client = new RestClient(options);
            client.AddDefaultHeader("Ocp-Apim-Subscription-Key", _config.NetworkIntelligenceApiV6Config.PrimaryKey);

            RestRequest request = new RestRequest(requestUrl, Method.Get);
            request.AddHeader("Accept", "application/json;odata=verbose");
            request.AddHeader("Body", string.Empty);

            var response = await client.ExecuteAsync(request);

            return response;

        }

        protected string StreetAddressToUrl(string baseUrl, Location Location) => baseUrl + "&address=" + Location.Street + "," + Location.City + "," + Location.State + "," + Location.Country;

        private object StreetAddressToUrl(string baseUrl, object location)
        {
            throw new NotImplementedException();
        }

        [HttpPost("query")]
        public async Task<IEnumerable<NetworkIntelligenceResponseDto>> Query(NetworkIntelligenceRequest networkIntelligenceRequest)
        {
            _logger.LogInformation("NetworkIntelligenceController:Query", networkIntelligenceRequest);

            var result = await _networkIntelligenceService.QueryNetworkIntelligenceApi(networkIntelligenceRequest);

            _logger.LogInformation("NetworkIntelligenceController:Result", result);

            return result;
        }

        #region Fields
        private readonly ILogger<NetworkIntelligenceController> _logger;
        private readonly ServerConfiguration _config;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly NetworkIntelligenceRepository _networkIntelligenceRepository;
        #endregion
    }

    #region Override Model
    public class NetworkIntelligenceRequest : ConnectedToFiberBroadbandEvent
    {
        // Hide IntegrationBaseEvent memebers
        protected new Guid Id;
        protected new DateTime CreationDate;
    }
    #endregion
}
