using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using Domain.Repositories;
using Domain.SAModel;
using DomainQE.Models;
using EbondedCarrier.Services;
using EventBus.Messages.Events;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using RestSharp.Authenticators;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using StackExchange.Redis;
using static NetworkIntelligence.Services.NetworkIntelligenceService;

namespace ServiceAvailabilityAPI.Controllers
{
    /// <summary>
    /// The ServiceAvailabilityController class is a controller in the API that handles service availability requests.
    /// It checks the availability of various carriers at a given address.
    /// </summary>
    [ApiController]
    [Route("ServiceAvailability")]
    public class ServiceAvailabilityController : ControllerBase
    {
        /// <summary>
        /// The ILogger instance used for logging in the ServiceAvailabilityController class.
        /// </summary>
        private readonly ILogger<ServiceAvailabilityController> _logger;

        /// <summary>
        /// The DIARepository instance used for accessing the service availability data.
        /// </summary>
        private readonly DIARepository _serviceAvailabilityRepository;

        /// <summary>
        /// The ServerConfiguration instance used for accessing the server configuration.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The DIAService instance used for accessing the DIA service.
        /// </summary>
        private readonly DIAService _diaService;

        /// <summary>
        /// The Quote Repository, which is responsible for managing and storing all the quote data.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        private readonly CurrencyRespository _currencyRespository;

        /// <summary>
        /// The service responsible for managing network intelligence.
        /// </summary>
        private readonly NetworkIntelligenceService _networkIntelligenceService;

        /// <summary>
        /// The repository for accessing and managing data related to broadband.
        /// </summary>
        private readonly BroadbandRepository _broadbandRepository;

        /// <summary>
        /// The PimService instance used for accessing the PIM service.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// The CMS API client, which is used to interact with the CMS API.
        /// </summary>
        private readonly CmsApiClient _cmsApiClient;

        /// <summary>
        /// The CMS service, which contains the business logic for handling and processing CMS data.
        /// </summary>
        private readonly CmsService _cmsService;

        private readonly EbondedCarrierService _ebondedCarrierService;

        /// <summary>
        /// Initializes a new instance of the ServiceAvailabilityController class.
        /// </summary>
        /// <param name="serviceAvailabilityRepository">The DIARepository instance to use.</param>
        /// <param name="config">The IOptionsMonitor instance to use for server configuration.</param>
        /// <param name="logger">The ILogger instance to use for logging.</param>
        /// <param name="diaService">The DIAService instance to use.</param>
        /// <param name="quoteRepository">The quoteRepository instance to use.</param>
        /// <param name="pimService">The PimService instance to use.</param>
        /// <param name="cmsApiClient">The cmsApiClient instance to use.</param>
        /// <param name="cmsService">The cmsService instance to use.</param>
        public ServiceAvailabilityController(
            DIARepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityController> logger,
            DIAService diaService,
            QuoteRepository quoteRepository,
            NetworkIntelligenceService networkIntelligenceService,
            BroadbandRepository broadbandRepository,
            PimService pimService,
            CmsApiClient cmsApiClient,
            CmsService cmsService,
            CurrencyRespository currencyRespository,
            EbondedCarrierService ebondedCarrierService
        )
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
            _quoteRepository = quoteRepository;
            _currencyRespository = currencyRespository;
            _networkIntelligenceService = networkIntelligenceService;
            _broadbandRepository = broadbandRepository;
            _ebondedCarrierService = ebondedCarrierService;
            _diaService = diaService;

            _pimService = pimService;

            _cmsApiClient = cmsApiClient;
            _cmsService = cmsService;
        }

        /// <summary>
        /// Sends a POST request to a specified proxy URL with a JSON payload.
        /// </summary>
        /// <param name="requestTestMSPOST">An object containing the proxy URL and JSON payload to be sent in the request.</param>
        /// <returns>Returns the content of the response from the POST request as an object.</returns>
        /// <remarks>
        /// This function creates a RestClient with the specified proxy URL and options, including a 15-second timeout.
        /// It then sends a POST request to the "v2/rfqeasyquote" endpoint with the JSON payload provided in the input object.
        /// The function uses HttpBasicAuthenticator for authentication with token1 and tokenSecret1 from the configuration.
        /// </remarks>
        [HttpPost]
        [Route("CallMSPOSTViaProxy")]
        public async Task<object> CallMSPOSTViaProxy([FromBody] RequestTestMSPOST requestTestMSPOST)
        {
            //var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            var options = new RestClientOptions(requestTestMSPOST.proxyUrl + "/api/rest")
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000,
            };

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestTestMSPOST.jsonPayload);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;
            var client = new RestClient(options)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1),
            };

            var request = new RestRequest("v2/rfqeasyquote", Method.Post).AddJsonBody(
                requestBodyJsonElement
            );

            var responseMSPost = await client.ExecuteAsync(request);

            return responseMSPost.Content;
        }

        /// <summary>
        /// Represents an HTTP GET method to retrieve the exchange rate from CAD to USD.
        /// </summary>
        /// <returns>
        /// A <see cref="Task"/> representing the asynchronous operation. The task result contains the exchange rate from CAD to USD.
        /// </returns>
        [HttpGet]
        [Route("CADtoUSD")]
        public async Task<decimal> CallGetCADtoUSD()
        {
            var result = await _currencyRespository.GetCADToUSDRate();
            return result;
        }

        /// <summary>
        /// Used for testing initial connection Redis
        /// </summary>
        /// <returns>Message of connection status</returns>
        [HttpGet]
        [Route("RedisTest")]
        public string RedisTestConnection()
        {
            string result = string.Empty;
            var redisConfig = new ConfigurationOptions
            {
                EndPoints = { _config.RedisConfig.Url },
                User = _config.RedisConfig.User,
                Password = _config.RedisConfig.Password,
                Ssl = true,
                AbortOnConnectFail = false,
                ConnectRetry = 5,
                ConnectTimeout = 1500,
                SyncTimeout = 1500,
            };

            try
            {
                ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(redisConfig);

                if (redis.IsConnected)
                {
                    result =
                        $"Connection Succeeded to: {JsonConvert.SerializeObject(redisConfig.EndPoints)}";
                    redis.Close();
                }
                else
                {
                    result =
                        $"Connection Failed to: {JsonConvert.SerializeObject(redisConfig.EndPoints)}";
                }
            }
            catch (Exception ex)
            {
                result =
                    $"Connection Failed to: {JsonConvert.SerializeObject(redisConfig.EndPoints)}, with the error: {ex.Message}";
            }

            return result;
        }

        /// <summary>
        /// Used for testing Prod connection Redis
        /// </summary>
        /// <returns>Message of connection status</returns>
        [HttpGet]
        [Route("RedisProdTest")]
        public string RedisProdTestConnection()
        {
            string result = string.Empty;
            var redisConfig = new ConfigurationOptions
            {
                EndPoints = { "qe-redis.granitenet.com:6379" },
                User = _config.RedisConfig.User,
                Password = _config.RedisConfig.Password,
                Ssl = true,
                AbortOnConnectFail = false,
                ConnectRetry = 5,
                ConnectTimeout = 1500,
                SyncTimeout = 1500,
            };

            try
            {
                ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(redisConfig);

                if (redis.IsConnected)
                {
                    result =
                        $"Connection Succeeded to: {JsonConvert.SerializeObject(redisConfig.EndPoints)}";
                    redis.Close();
                }
                else
                {
                    result =
                        $"Connection Failed to: {JsonConvert.SerializeObject(redisConfig.EndPoints)}";
                }
            }
            catch (Exception ex)
            {
                result =
                    $"Connection Failed to: {JsonConvert.SerializeObject(redisConfig.EndPoints)}, with the error: {ex.Message}";
            }

            return result;
        }

        /// <summary>
        /// Endpoint to control the Redis Caching mechanism
        /// </summary>
        /// <param name="devKey">The key for dev to use</param>
        /// <param name="enabled"></param>
        /// <returns></returns>
        [HttpPost]
        [Route("RedisEnable")]
        public string RedisEnable(string devKey, bool enabled)
        {
            if (devKey == "cffa6d9b3ec76e054745debe5383e4406cbde9abbac776ce653aebf39c057104")
            {
                _logger.LogInformation($"{LoggingUtils.GetCallerName()}: Redis Caching Enabled called with correct dev key. Setting to: {enabled}");
                _config.RedisConfig.Enabled = enabled;

                return $"Set Redis Caching to: {_config.RedisConfig.Enabled}";
            }
            else
            {
                _logger.LogInformation($"{LoggingUtils.GetCallerName()}: Redis Caching Enabled called with INVALID dev key. Skipping...");
                return "Invalid Key.";
            }
        }

        /// <summary>
        /// This function makes an asynchronous GET request to an external API via a proxy using the provided RequestTestMSGET object.
        /// </summary>
        /// <param name="requestTestMSGET">An object containing the necessary information for the GET request, including the proxy URL and RFQ number.</param>
        /// <returns>Returns an object containing the response from the external API.</returns>
        /// <remarks>
        /// The function constructs a RestClient with the specified options, including following redirects, throwing on any error, and a 15-second timeout.
        /// It then sets the authenticator for the client using the provided token and token secret from the configuration.
        /// The function creates a RestRequest with the specified endpoint and RFQ number, and sends the request using the RestClient.
        /// </remarks>
        [HttpPost]
        [Route("CallMSGETViaProxy")]
        public async Task<object> CallMSGETViaProxy([FromBody] RequestTestMSGET requestTestMSGET)
        {
            //var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            var options = new RestClientOptions(requestTestMSGET.proxyUrl + "/api/rest")
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000,
            };

            var client = new RestClient(options)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2),
            };

            var request = new RestRequest(
                "v2/allquotedetailsplus/" + requestTestMSGET.RFQNum,
                Method.Get
            );

            var response = await client.GetAsync<object>(request);

            return response;
        }

        #region PIM Query

        /// <summary>
        /// Queries the PIM API for Broadband information based on the given parameters.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The unique identifier for the quote request location product.</param>
        /// <param name="zipcode">The zipcode for the location of the quote request.</param>
        /// <param name="quoteBusinessUnit">The business unit associated with the quote request.</param>
        /// <returns>A PimResponse object containing the results of the PIM API query.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the quoteRequestLocationProductId for informational purposes.
        /// 2. Retrieves the market type based on the provided zipcode.
        /// 3. Updates the quote detail status to ProductandPricingPending.
        /// 4. Retrieves a list of Connected2FiberResponseDto objects for the given quoteRequestLocationProductId.
        /// 5. If the list is not empty, iterates through the list and processes each Connected2FiberResponseDto object based on the GraniteVendor value.
        /// 6. If the list is empty, updates the quote detail status to NoCarrierFound.
        /// 7. Returns the PimResponse object containing the results of the PIM API query.
        /// </remarks>
        [HttpPost("PIMQueryForBroadband")]
        public async Task<PimResponse> PIMQueryForBroadband(
            int quoteRequestLocationProductId,
            string zipcode,
            string quoteBusinessUnit,
            string quoteCurrencyType
        )
        {
            _logger.LogInformation(
                "QueryPIMApiBB for BroabBand QuoteRequestLocationProductId - {0}",
                quoteRequestLocationProductId
            );

            PimResponse _pimResponse = null;

            var marketType = await QueryBBMarketType(zipcode, _broadbandRepository);

            //Update status: ProductandPricingPending
            await _quoteRepository.UpdateQuoteDetailStatus(
                quoteRequestLocationProductId,
                QuoteDetailStatus.ProductandPricingPending.ToString()
            );

            var _connectFiberResponseList = await _broadbandRepository.GetPIMDetails(
                quoteRequestLocationProductId
            );

            if (_connectFiberResponseList != null && _connectFiberResponseList.Count > 0)
            {
                int i = 0;
                foreach (Connected2FiberResponseDto dto in _connectFiberResponseList)
                {
                    ++i;

                    if (dto.GraniteVendor.ToUpper() == "ATT")
                    {
                        List<PimSearch> _listPimSearchRecord =
                            await _pimService.QueryForBB_GetPIMSearchRecord_BB_ATT(dto);
                        _pimResponse = await _pimService.QueryForBB_ProcessResponse_BB_ATT(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteCurrencyType: quoteCurrencyType,
                            quoteRequestLocationProductId,
                            dto,
                            _listPimSearchRecord
                        );
                    }
                    else
                    {
                        List<PimSearch> _listPimSearchRecord =
                            await _pimService.QueryForBB_GetPIMSearchRecord_BB(dto, marketType);
                        _pimResponse = await _pimService.QueryForBB_ProcessResponse_BB(
                            quoteBusinessUnit: quoteBusinessUnit,
                            quoteCurrencyType: quoteCurrencyType,
                            quoteRequestLocationProductId,
                            dto,
                            _listPimSearchRecord
                        );
                    }
                }
            }
            else
            {
                //Update status: NoCarrierFound - no saved of required Data
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.NoCarrierFound.ToString()
                );
            }
            return _pimResponse;
        }

        [HttpPost("VerizonV2Address")]
        public async Task<EbondedCarrierRequest.Verizon.V2AddressInput> CheckVerizonV2Address(
            int quoteLocationProductID,
            StandardizedAddress standardizedAddress
        )
        {
            return await _ebondedCarrierService.VerizonV2AddressMapper(
                quoteLocationProductID,
                standardizedAddress
            );
        }

        /// <summary>
        /// Handles HTTP GET request for retrieving equipment information based on the provided parameters.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">An integer representing the quote request location product ID.</param>
        /// <param name="product">A Product_DB object containing product information.</param>
        /// <returns>A PimResponse object containing the equipment information.</returns>
        [HttpGet("PIMQueryForEquipment/{quoteRequestLocationProductId}")]
        public async Task<PimResponse> PIMQueryForEquipment(
            int quoteRequestLocationProductId,
            Product_DB product
        )
        {
            _logger.LogInformation("Get Equipment request - received");

            PimResponse pimResponse = await _pimService.QueryForEquipment(
                quoteRequestLocationProductId,
                product
            );
            return pimResponse;
        }

        /// <summary>
        /// Handles HTTP GET request for Service Availability PIM Lookup.
        /// </summary>
        /// <param name="quoteRequestLocationProductID">The Quote Request Location Product ID.</param>
        /// <param name="partnerResponseId">The Partner Response ID.</param>
        /// <returns>A PimResponse object containing the service availability information.</returns>
        /// <remarks>
        /// This method queries the PIM service for DIA (Dedicated Internet Access) service availability
        /// based on the provided Quote Request Location Product ID and Partner Response ID.
        /// </remarks>
        [HttpGet("PIMQueryForDIAProduct/{partnerResponseId}")]
        public async Task<PimResponse> PIMQueryForDIAProduct(
            int quoteRequestLocationProductID,
            Int32 partnerResponseId
        )
        {
            _logger.LogInformation(
                "Get ServiceAvailability request - received ",
                partnerResponseId
            );

            PimResponse pimResponse = await _pimService.QueryForDIA(
                quoteRequestLocationProductID,
                partnerResponseId,
                "DIA",
                quoteCurrencyType: "USD",
                true
            );

            return pimResponse;
        }

        #endregion

        #region CMS Query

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
        public async Task<CmsApiResponseWrapper> CmsApiQuery(
            IEnumerable<CmsApiRequest> cmsApiRequests,
            string ProductType
        )
        {
            _logger.LogInformation(
                "NetworkIntelligenceController:CmsApiDirectQuery ",
                cmsApiRequests
            );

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
        [HttpPost("cmsqueryBroadband/{quoteRequestLocationId}")]
        //public async Task<CmsApiResponseWrapper> QueryCmsApi(int quoteRequestLocationId)
        public async Task<bool> CmsQueryBroadband(int quoteRequestLocationId)
        {
            _logger.LogInformation(
                "ServiceAvailabilityController:CmsApiQuery [" + quoteRequestLocationId + "]"
            );

            var connectedToFiberBroadbandEvent = await PreLoadData(quoteRequestLocationId);

            var result = await _cmsService.QueryCmsApiForBroadBand(connectedToFiberBroadbandEvent);

            _logger.LogInformation("ServiceAvailabilityController:CmsApiQuery ", result);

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
        [HttpPost("cmsqueryGuardian/{quoteRequestLocationProductId}")]
        //public async Task<CmsApiResponseWrapper> QueryCmsApi(int quoteRequestLocationId)
        public async Task<bool> QueryCmsApiForGuardian(int quoteRequestLocationProductId)
        {
            _logger.LogInformation(
                "ServiceAvailabilityController:CmsApiQuery [" + quoteRequestLocationProductId + "]"
            );

            // var connectedToFiberBroadbandEvent = await PreLoadData(quoteRequestLocationId);

            var result = await _cmsService.QueryCmsApiForGuardian(quoteRequestLocationProductId);

            _logger.LogInformation("ServiceAvailabilityController:CmsApiQuery ", result);

            return result;
        }

        #endregion


        #region Helper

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
        protected async Task<ConnectedToFiberBroadbandEvent> PreLoadData(
            ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent
        )
        {
            connectedToFiberBroadbandEvent.QuoteRequestId =
                await _quoteRepository.GetQuoteRequeatIdFromLocationId(
                    connectedToFiberBroadbandEvent.QuoteRequestLocationId
                );

            var quoteRequestLocationProducts =
                await _quoteRepository.GetLocationProductsByLocationId(
                    connectedToFiberBroadbandEvent.QuoteRequestLocationId
                );

            var nroadbandProducts = quoteRequestLocationProducts.Where(p =>
                p.ProductFamily.ToUpper() == "BROADBAND"
            );

            foreach (var broadbandProduct in nroadbandProducts)
                connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds.Add(
                    broadbandProduct.QuoteRequestLocationProductId
                );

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
            var connectedToFiberBroadbandEvent = new ConnectedToFiberBroadbandEvent
            {
                QuoteRequestLocationId = quoteRequestLocationId,
            };

            connectedToFiberBroadbandEvent.QuoteRequestId =
                await _quoteRepository.GetQuoteRequeatIdFromLocationId(quoteRequestLocationId);

            var quoteRequestLocationProducts =
                await _quoteRepository.GetLocationProductsByLocationId(
                    connectedToFiberBroadbandEvent.QuoteRequestLocationId
                );

            var nroadbandProducts = quoteRequestLocationProducts.Where(p =>
                p.ProductType.ToUpper() == "BROADBAND"
            );

            foreach (var broadbandProduct in nroadbandProducts)
                connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds.Add(
                    broadbandProduct.QuoteRequestLocationProductId
                );

            return connectedToFiberBroadbandEvent;
        }
        #endregion
    }
}
