#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using EventBus.Messages.Events;
using RestSharp;
using ServiceAvailabilityAPI.Repositories;
using Domain.Configuration;
using ServiceAvailabilityAPI.Models;
using NetworkIntelligence.Services;
using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;
using System.Runtime.Serialization;
#endregion

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("api/networkintelligence")]
    public class NetworkIntelligenceController : ControllerBase
    {
        public NetworkIntelligenceController(ILogger<NetworkIntelligenceController> logger, IOptionsMonitor<ServerConfiguration> config, NetworkIntelligenceService networkIntelligenceService, QuoteRepository quoteRepository)
        {
            _logger = logger; _config = config.CurrentValue; _networkIntelligenceService = networkIntelligenceService; _quoteRepository = quoteRepository;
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

        [HttpPost("query")]
        public async Task<NetworkIntelligenceResponseDto> Query(NetworkIntelligenceRequest networkIntelligenceRequest)
        {
            _logger.LogInformation("NetworkIntelligenceController:Query", networkIntelligenceRequest);

            ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent = networkIntelligenceRequest;

            var result = await _networkIntelligenceService.QueryNetworkIntelligenceApi(await PreLoadSpaghettiCodeData(connectedToFiberBroadbandEvent), false);

            _logger.LogInformation("NetworkIntelligenceController:Result", result);

            return result;
        }

        #region Helper
        [NonAction] 
        protected string StreetAddressToUrl(string baseUrl, Location Location) => baseUrl + "&address=" + Location.Street + "," + Location.City + "," + Location.State + "," + Location.Country;

        [NonAction]
        protected async Task<ConnectedToFiberBroadbandEvent> PreLoadSpaghettiCodeData(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent)
        {
            connectedToFiberBroadbandEvent.QuoteRequestId = await _quoteRepository.GetQuoteRequeatIdFromLocationId(connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            var quoteRequestLocationProducts = await _quoteRepository.GetLocationProductsByLocationId(connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            var nroadbandProducts = quoteRequestLocationProducts.Where(p => p.ProductFamily.ToUpper() == "BROADBAND");

            foreach (var broadbandProduct in nroadbandProducts)
                connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds.Add(broadbandProduct.QuoteRequestLocationProductId);

            return connectedToFiberBroadbandEvent;
        }
        #endregion

        #region Fields
        private readonly ILogger<NetworkIntelligenceController> _logger;
        private readonly ServerConfiguration _config;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly QuoteRepository _quoteRepository;
        #endregion
    }

    #region Override Model
    public class NetworkIntelligenceRequest : ConnectedToFiberBroadbandEvent
    {
        // Hide IntegrationBaseEvent memebers
        protected new Guid Id;
        protected new DateTime CreationDate;

        protected new int QuoteRequestId { get; set; }
        protected new List<int> QuoteRequestLocationProductIds { get; set; }
    }
    #endregion
}
