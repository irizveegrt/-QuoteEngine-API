#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using EventBus.Messages.Events;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using Newtonsoft.Json;
using RestSharp;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using Location = EventBus.Messages.Events.NetworkIntelligenceApiV6Location;
#endregion

namespace ServiceAvailabilityAPI.Controllers
{
    /// <summary>
    /// This is the main controller for the Network Intelligence API. It handles all incoming HTTP requests and routes them to the appropriate services.
    /// </summary>
    [ApiController]
    [Route("api/networkintelligence")]
    public class NetworkIntelligenceController : ControllerBase
    {
        #region Fields

        /// <summary>
        /// The logger service, used for logging any events, errors or information regarding the operations of the Network Intelligence API.
        /// </summary>
        private readonly ILogger<NetworkIntelligenceController> _logger;

        /// <summary>
        /// The server configuration object, which holds all the necessary configuration values for the server.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The Network Intelligence service, which contains the business logic for handling and processing network intelligence data.
        /// </summary>
        public readonly NetworkIntelligenceService _networkIntelligenceService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkIntelligenceController"/> class.
        /// </summary>
        /// <param name="logger">The logger service.</param>
        /// <param name="config">The server configuration.</param>
        /// <param name="networkIntelligenceService">The network intelligence service.</param>
        /// <param name="quoteRepository">The quote repository.</param>
        /// <param name="cmsApiClient">The CMS API client.</param>
        /// <param name="cmsService">The CMS service.</param>
        public NetworkIntelligenceController(
            ILogger<NetworkIntelligenceController> logger,
            IOptionsMonitor<ServerConfiguration> config,
            NetworkIntelligenceService networkIntelligenceService
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _networkIntelligenceService = networkIntelligenceService;
        }

        /// <summary>
        /// Calls the Connected2Fiber Network Intelligence and returns the response
        /// </summary>
        /// <param name="location">Represents NetworkIntelligenceApiV6Location, where fields used are Street, City and State</param>
        /// <returns></returns>
        /// <remarks>
        /// This function sends an HTTP GET request to the Connected Base API using the provided proxy URL and location information.
        /// The request includes headers for the API key and content type. The function follows redirects, throws on any error, and has a timeout of 15 seconds.
        /// </remarks>
        [HttpPost("CallNetworkIntelligenceDirectAPIv6")]
        public async Task<object> CallNetworkIntelligenceDirectAPIv6(
            [FromBody] NetworkIntelligenceApiV6Location location
        )
        {
            var options = new RestClientOptions(_config.NetworkIntelligenceApiV6Config.BaseUrl)
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000,
            };

            var requestUrl = _networkIntelligenceService.StreetAddressToUrl(
                _config.NetworkIntelligenceApiV6Config.BaseUrl,
                location
            );

            var client = new RestClient(options);
            client.AddDefaultHeader(
                "Ocp-Apim-Subscription-Key",
                _config.NetworkIntelligenceApiV6Config.PrimaryKey
            );

            RestRequest request = new RestRequest(requestUrl, Method.Get);
            request.AddHeader("Accept", "application/json;odata=verbose");
            request.AddHeader("Body", string.Empty);

            var apiResult = await client.ExecuteAsync(request);

            var response = JsonConvert.DeserializeObject<NetworkIntelligenceResponseDto>(
                apiResult.Content.ToString(),
                new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }
            );
            return response;
        }

        /// <summary>
        /// Calls the Connected2Fiber Building Silver API and returns the response
        /// </summary>
        /// <param name="location">Represents NetworkIntelligenceApiV6Location, where fields used are Street, City and State</param>
        /// <returns></returns>
        /// <remarks>
        /// This function sends an HTTP GET request to the Connected Base API using the provided proxy URL and location information.
        /// The request includes headers for the API key and content type. The function follows redirects, throws on any error, and has a timeout of 15 seconds.
        /// </remarks>
        [HttpPost("CallBuildingDirectAPIv5")]
        public async Task<object> CallBuildingDirectAPIv5(
            [FromBody] NetworkIntelligenceApiV6Location location
        )
        {
            var requestUrl = _networkIntelligenceService.StreetAddressToUrlForBuildingAPI(
                _config.ConnectedWorldBuildingSilverConfig.BaseUrl,
                location
            );
            _logger.LogInformation($"Building Silver Request: {requestUrl}");

            var client = new RestClient();
            client.AddDefaultHeader(
                "Ocp-Apim-Subscription-Key",
                _config.ConnectedWorldBuildingSilverConfig.PrimaryKey
            );

            RestRequest request = new RestRequest(requestUrl, Method.Get);
            request.AddHeader("Accept", "application/json;odata=verbose");
            request.AddHeader("Body", string.Empty);
            request.Timeout = 120000;

            var restResponse = await client.ExecuteAsync(request);
            string responseJson = restResponse.Content;
            _logger.LogInformation($"Building Silver Response: {responseJson}");
            var response = JsonConvert.DeserializeObject<BuildingSilverApiResponseBody>(
                responseJson.ToString(),
                new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }
            );
            return response;
        }

        /// <summary>
        /// Calls the Connected Base API via a proxy and returns the response.
        /// </summary>
        /// <param name="requestTestC2FTest">An object containing the proxy URL and location information.</param>
        /// <returns>An object containing the API response.</returns>
        /// <remarks>
        /// This function sends an HTTP GET request to the Connected Base API using the provided proxy URL and location information.
        /// The request includes headers for the API key and content type. The function follows redirects, throws on any error, and has a timeout of 15 seconds.
        /// </remarks>
        [HttpPost("CallNetworkIntelligenceViaProxy")]
        public async Task<object> CallNetworkIntelligenceViaProxy(
            [FromBody] RequestTestC2FTest requestTestC2FTest
        )
        {
            var baseURL =
                requestTestC2FTest.proxyUrl + "/network-intelligence/v6/all?validation=true";
            //var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            var options = new RestClientOptions(baseURL)
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000,
            };
            var requestUrl = _networkIntelligenceService.StreetAddressToUrl(
                baseURL,
                requestTestC2FTest.Locations[0]
            );

            var client = new RestClient(options);
            client.AddDefaultHeader(
                "Ocp-Apim-Subscription-Key",
                _config.NetworkIntelligenceApiV6Config.PrimaryKey
            );

            RestRequest request = new RestRequest(requestUrl, Method.Get);
            request.AddHeader("Accept", "application/json;odata=verbose");
            request.AddHeader("Body", string.Empty);

            var response = await client.ExecuteAsync(request);

            return response;
        }
        ///////// <summary>
        ///////// Handles a POST request for querying network intelligence data.
        ///////// </summary>
        ///////// <param name="networkIntelligenceRequest">The request object containing the necessary data for querying network intelligence.</param>
        ///////// <param name="productType">The type of product for which the network intelligence data is being queried.</param>
        ///////// <returns>A NetworkIntelligenceResponseDto object containing the results of the network intelligence query.</returns>
        ///////// <remarks>
        ///////// This method logs the incoming request and the resulting response. It also converts the networkIntelligenceRequest object to a ConnectedToFiberBroadbandEvent object
        ///////// and calls the QueryNetworkIntelligenceApi method of the _networkIntelligenceService with the preloaded data and product type.
        ///////// </remarks>
        //////[HttpPost("NetworkIntelligenceQuoteProductQuery")]
        //////public async Task<NetworkIntelligenceResponseDto> NetworkIntelligenceQuoteProductQuery(NetworkIntelligenceRequest networkIntelligenceRequest, string productType)
        //////{
        //////    _logger.LogInformation("NetworkIntelligenceController:NetworkIntelligenceQuery ", networkIntelligenceRequest);

        //////    ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent = networkIntelligenceRequest;

        //////    var result = await _networkIntelligenceService.QueryNetworkIntelligenceApi(await PreLoadData(connectedToFiberBroadbandEvent), productType ,false);

        //////    _logger.LogInformation("NetworkIntelligenceController:NetworkIntelligenceQuery ", result);

        //////    return result;
        //////}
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
