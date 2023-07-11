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
using Domain.Model;
using ServiceAvailabilityAPI.Models;
using NetworkIntelligence.Services;
using Location = EventBus.Messages.Events.NetworkIntelligenceApiV6Location;
using System.Runtime.Serialization;
using ServiceAvailabilityAPI.Services;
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
        private readonly NetworkIntelligenceService _networkIntelligenceService;

        /// <summary>
        /// The Quote Repository, which is responsible for managing and storing all the quote data.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// The CMS API client, which is used to interact with the CMS API.
        /// </summary>
        private readonly CmsApiClient _cmsApiClient;

        /// <summary>
        /// The CMS service, which contains the business logic for handling and processing CMS data.
        /// </summary>
        private readonly CmsService _cmsService;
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
        public NetworkIntelligenceController(ILogger<NetworkIntelligenceController> logger, IOptionsMonitor<ServerConfiguration> config, NetworkIntelligenceService networkIntelligenceService, QuoteRepository quoteRepository, CmsApiClient cmsApiClient, CmsService cmsService)
        {
            _logger = logger;
            _config = config.CurrentValue;
            _networkIntelligenceService = networkIntelligenceService;
            _quoteRepository = quoteRepository;
            _cmsApiClient = cmsApiClient;
            _cmsService = cmsService;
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
        [HttpPost("callconnectedbaseviaproxy")]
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

        /// <summary>
        /// Handles a POST request for querying network intelligence data.
        /// </summary>
        /// <param name="networkIntelligenceRequest">The request object containing the necessary data for querying network intelligence.</param>
        /// <param name="productType">The type of product for which the network intelligence data is being queried.</param>
        /// <returns>A NetworkIntelligenceResponseDto object containing the results of the network intelligence query.</returns>
        /// <remarks>
        /// This method logs the incoming request and the resulting response. It also converts the networkIntelligenceRequest object to a ConnectedToFiberBroadbandEvent object
        /// and calls the QueryNetworkIntelligenceApi method of the _networkIntelligenceService with the preloaded data and product type.
        /// </remarks>
        [HttpPost("networkintelligencequery")]
        public async Task<NetworkIntelligenceResponseDto> NetworkIntelligenceQuery(NetworkIntelligenceRequest networkIntelligenceRequest, string productType)
        {
            _logger.LogInformation("NetworkIntelligenceController:NetworkIntelligenceQuery ", networkIntelligenceRequest);

            ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent = networkIntelligenceRequest;

            var result = await _networkIntelligenceService.QueryNetworkIntelligenceApi(await PreLoadData(connectedToFiberBroadbandEvent), productType ,false);

            _logger.LogInformation("NetworkIntelligenceController:NetworkIntelligenceQuery ", result);

            return result;
        }

        /// <summary>
        /// Handles a POST request to query the CMS API with a collection of CMS API requests and a product type.
        /// </summary>
        /// <param name="cmsApiRequests">An enumerable collection of <see cref="CmsApiRequest"/> objects to be sent to the CMS API.</param>
        /// <param name="ProductType">A string representing the product type for the CMS API call.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation, with a <see cref="CmsApiResponseWrapper"/> object containing the results of the CMS API query.</returns>
        /// <remarks>
        /// This method logs the input and output of the CMS API query for debugging purposes.
        /// </remarks>
        [HttpPost("cmsapiquery")]
        public async Task<CmsApiResponseWrapper> CmsApiQuery(IEnumerable<CmsApiRequest> cmsApiRequests, string ProductType)
        {
            _logger.LogInformation("NetworkIntelligenceController:CmsApiDirectQuery ", cmsApiRequests);

            var result = await _cmsApiClient.Query(cmsApiRequests, callType: ProductType);

            _logger.LogInformation("NetworkIntelligenceController:CmsApiQuery ", result);

            return result;
        }

        /// <summary>
        /// Queries the CMS API for broadband availability at a specific location.
        /// </summary>
        /// <param name="quoteRequestLocationId">The unique identifier of the location to check for broadband availability.</param>
        /// <returns>A boolean value indicating whether broadband is available at the specified location.</returns>
        /// <remarks>
        /// This function logs the start and end of the process, and calls the PreLoadData method to prepare the data for querying the CMS API.
        /// </remarks>
        [HttpPost("querycmsapiBB")]
        //public async Task<CmsApiResponseWrapper> QueryCmsApi(int quoteRequestLocationId)
            public async Task<bool> QueryCmsApiForBroadband(int quoteRequestLocationId)
        {
            _logger.LogInformation("NetworkIntelligenceController:CmsApiQuery ["+ quoteRequestLocationId +"]");

            var connectedToFiberBroadbandEvent = await PreLoadData(quoteRequestLocationId);
                
            var result = await _cmsService.QueryCmsApiForBroadBand(connectedToFiberBroadbandEvent);

            _logger.LogInformation("NetworkIntelligenceController:CmsApiQuery ", result);

            return result;
        }

        /// <summary>
        /// Queries the CMS API for Guardian using the provided quote request location product ID.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID to query the CMS API for Guardian.</param>
        /// <returns>A boolean value indicating whether the query was successful or not.</returns>
        /// <remarks>
        /// This function logs the information about the query and the result.
        /// </remarks>
        [HttpPost("querycmsapiGuardian")]
        //public async Task<CmsApiResponseWrapper> QueryCmsApi(int quoteRequestLocationId)
        public async Task<bool> QueryCmsApiForGuardian(int quoteRequestLocationProductId)
        {
            _logger.LogInformation("NetworkIntelligenceController:CmsApiQuery [" + quoteRequestLocationProductId + "]");

           // var connectedToFiberBroadbandEvent = await PreLoadData(quoteRequestLocationId);

            var result = await _cmsService.QueryCmsApiForGuardian(quoteRequestLocationProductId);

            _logger.LogInformation("NetworkIntelligenceController:CmsApiQuery ", result);

            return result;
        }

        #region Helper

        /// <summary>
        /// Converts a street address to a URL by appending it to the base URL.
        /// </summary>
        /// <param name="baseUrl">The base URL to append the address to.</param>
        /// <param name="Location">A Location object containing the street address, city, state, and country.</param>
        /// <returns>A string representing the URL with the appended street address.</returns>
        /// <remarks>
        /// This method is marked as NonAction, meaning it cannot be called as an action method in a controller.
        /// </remarks>
        [NonAction] 
        protected string StreetAddressToUrl(string baseUrl, Location Location) => baseUrl + "&address=" + Location.Street + "," + Location.City + "," + Location.State + "," + Location.Country;

        /// <summary>
        /// Preloads data for the ConnectedToFiberBroadbandEvent object by setting its QuoteRequestId and QuoteRequestLocationProductIds properties.
        /// </summary>
        /// <param name="connectedToFiberBroadbandEvent">The ConnectedToFiberBroadbandEvent object to preload data for.</param>
        /// <returns>A ConnectedToFiberBroadbandEvent object with preloaded data.</returns>
        /// <remarks>
        /// This method is marked as NonAction, meaning it cannot be called as an action method in a controller.
        /// The method performs the following steps:
        /// 1. Sets the QuoteRequestId property of the ConnectedToFiberBroadbandEvent object using the GetQuoteRequeatIdFromLocationId method of the _quoteRepository.
        /// 2. Retrieves a list of quote request location products using the GetLocationProductsByLocationId method of the _quoteRepository.
        /// 3. Filters the list of quote request location products to only include those with a ProductFamily of "BROADBAND".
        /// 4. Adds the QuoteRequestLocationProductId of each filtered broadband product to the QuoteRequestLocationProductIds property of the ConnectedToFiberBroadbandEvent object.
        /// </remarks>
        [NonAction]
        protected async Task<ConnectedToFiberBroadbandEvent> PreLoadData(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent)
        {
            connectedToFiberBroadbandEvent.QuoteRequestId = await _quoteRepository.GetQuoteRequeatIdFromLocationId(connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            var quoteRequestLocationProducts = await _quoteRepository.GetLocationProductsByLocationId(connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            var nroadbandProducts = quoteRequestLocationProducts.Where(p => p.ProductFamily.ToUpper() == "BROADBAND");

            foreach (var broadbandProduct in nroadbandProducts)
                connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds.Add(broadbandProduct.QuoteRequestLocationProductId);

            return connectedToFiberBroadbandEvent;
        }

        /// <summary>
        /// Preloads data for a ConnectedToFiberBroadbandEvent object by fetching relevant information from the database using the provided quoteRequestLocationId.
        /// </summary>
        /// <param name="quoteRequestLocationId">The ID of the quote request location to fetch data for.</param>
        /// <returns>A ConnectedToFiberBroadbandEvent object with preloaded data.</returns>
        /// <remarks>
        /// This method is marked as NonAction, meaning it cannot be called as an action method in a controller.
        /// The method performs the following tasks:
        /// 1. Initializes a new ConnectedToFiberBroadbandEvent object with the provided quoteRequestLocationId.
        /// 2. Fetches the QuoteRequestId from the database using the provided quoteRequestLocationId.
        /// 3. Fetches a list of quote request location products associated with the provided quoteRequestLocationId.
        /// 4. Filters the list of products to only include broadband products.
        /// 5. Adds the QuoteRequestLocationProductId of each broadband product to the ConnectedToFiberBroadbandEvent object.
        /// </remarks>
        [NonAction]
        protected async Task<ConnectedToFiberBroadbandEvent> PreLoadData(int quoteRequestLocationId)
        {
            var connectedToFiberBroadbandEvent = new ConnectedToFiberBroadbandEvent { QuoteRequestLocationId = quoteRequestLocationId };

            connectedToFiberBroadbandEvent.QuoteRequestId = await _quoteRepository.GetQuoteRequeatIdFromLocationId(quoteRequestLocationId);

            var quoteRequestLocationProducts = await _quoteRepository.GetLocationProductsByLocationId(connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            var nroadbandProducts = quoteRequestLocationProducts.Where(p => p.ProductType.ToUpper() == "BROADBAND");

            foreach (var broadbandProduct in nroadbandProducts)
                connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds.Add(broadbandProduct.QuoteRequestLocationProductId);

            return connectedToFiberBroadbandEvent;
        }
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
