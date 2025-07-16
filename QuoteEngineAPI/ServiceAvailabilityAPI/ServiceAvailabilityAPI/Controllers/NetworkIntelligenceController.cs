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
        /// The request includes headers for the API key and content type. The function follows redirects, throws on any error, and has a timeout of 60 seconds.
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
                Timeout = TimeSpan.FromSeconds(60),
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
        /// The request includes headers for the API key and content type. The function follows redirects, throws on any error, and has a timeout of 60 seconds.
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
            request.Timeout = TimeSpan.FromSeconds(60);

            var restResponse = await client.ExecuteAsync(request);
            string responseJson = restResponse.Content;
            _logger.LogInformation($"Building Silver Response: {responseJson}");
            var response = JsonConvert.DeserializeObject<BuildingSilverApiResponseBody>(
                responseJson.ToString(),
                new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }
            );
            return response;
        }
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
