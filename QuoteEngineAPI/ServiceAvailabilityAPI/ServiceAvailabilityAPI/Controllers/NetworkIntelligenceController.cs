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
    [ApiController]
    [Route("api/networkintelligence")]
    public class NetworkIntelligenceController : ControllerBase
    {
        public NetworkIntelligenceController(ILogger<NetworkIntelligenceController> logger, IOptionsMonitor<ServerConfiguration> config, NetworkIntelligenceService networkIntelligenceService, QuoteRepository quoteRepository, CmsApiClient cmsApiClient, CmsService cmsService)
        {
            _logger = logger; 
            _config = config.CurrentValue; 
            _networkIntelligenceService = networkIntelligenceService; 
            _quoteRepository = quoteRepository;
            _cmsApiClient = cmsApiClient; 
            _cmsService = cmsService;
        }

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

        [HttpPost("networkintelligencequery")]
        public async Task<NetworkIntelligenceResponseDto> NetworkIntelligenceQuery(NetworkIntelligenceRequest networkIntelligenceRequest)
        {
            _logger.LogInformation("NetworkIntelligenceController:NetworkIntelligenceQuery ", networkIntelligenceRequest);

            ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent = networkIntelligenceRequest;

            var result = await _networkIntelligenceService.QueryNetworkIntelligenceApi(await PreLoadData(connectedToFiberBroadbandEvent), false);

            _logger.LogInformation("NetworkIntelligenceController:NetworkIntelligenceQuery ", result);

            return result;
        }


        [HttpPost("cmsapiqueryProductCost")]
        public async Task<CmsApiResponseWrapper> CmsApiQuery(IEnumerable<CmsApiRequest> cmsApiRequests, string ProductType)
        {
            _logger.LogInformation("NetworkIntelligenceController:CmsApiDirectQuery ", cmsApiRequests);

            var result = await _cmsApiClient.QueryProductCost(cmsApiRequests, callType: ProductType);

            _logger.LogInformation("NetworkIntelligenceController:QueryProductCost ", result);

            return result;
        }

        [HttpPost("cmsapiqueryVendorMap")]
        public async Task<CmsApiResponseWrapperVendorMap> CmsApiQuery()
        {
            _logger.LogInformation("NetworkIntelligenceController:CmsApiDirectQuery ");

            var result = await _cmsApiClient.QueryVendorMap();

            _logger.LogInformation("NetworkIntelligenceController:QueryVendorMap ", result);

            return result;
        }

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
        [NonAction] 
        protected string StreetAddressToUrl(string baseUrl, Location Location) => baseUrl + "&address=" + Location.Street + "," + Location.City + "," + Location.State + "," + Location.Country;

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

        #region Fields
        private readonly ILogger<NetworkIntelligenceController> _logger;
        private readonly ServerConfiguration _config;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly QuoteRepository _quoteRepository;
        private readonly CmsApiClient _cmsApiClient;
        private readonly CmsService _cmsService;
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
