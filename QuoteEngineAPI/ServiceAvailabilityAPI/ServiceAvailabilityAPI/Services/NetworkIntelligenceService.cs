#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using DomainQE.Models;
using Elastic.Apm.Api;
using Elastic.Apm.StackExchange.Redis;
using EventBus.Messages.Core;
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
using StackExchange.Redis;
using static Domain.Model.RedisEnums;
using static DomainQE.Models.Shared;
using static ServiceAvailabilityAPI.Models.NetworkIntelligenceResponseDto.NetworkIntelligenceResponseBody.NetworkIntelligenceResponseData.NetworkIntelligenceResponseBroadband;
using Location = EventBus.Messages.Events.NetworkIntelligenceApiV6Location;
#endregion

namespace NetworkIntelligence.Services
{
    /// <summary>
    /// The NetworkIntelligenceService class provides methods for querying network intelligence APIs, building silver APIs, and finding the cheapest and preferred products based on quote request location product IDs.
    /// </summary>
    /// <remarks>
    /// This class contains methods for:
    /// 1. Querying the network intelligence API and saving the response based on the product type.
    /// 2. Querying the building silver API with the provided IBBRequest and product type, and returning a BuildingSilverResponseDto object containing the API response.
    /// 3. Querying the broadband market types based on the given zip code.
    /// 4. Finding the cheapest product based on the given quote request location product ID and updating the default flag accordingly.
    /// 5. Finding the preferred product based on the given quote request location product ID.
    /// </remarks>
    public class NetworkIntelligenceService
    {
        #region Fields
        private readonly ILogger<NetworkIntelligenceService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly BroadbandRepository _broadbandRepository;
        private readonly CmsService _cmsService;
        private readonly PimService _pimService;
        private readonly CarriersService _carriersService;

        /// <summary>
        /// The configuration to connect to Redis
        /// </summary>
        private ConfigurationOptions redisConfig;

        /// <summary>
        /// Configuration for Building Silver - Connection Limits
        /// </summary>
        private SlidingWindowRateLimiterOptions _buildingSilverOptions;
        #endregion
        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkIntelligenceService"/> class.
        /// </summary>
        /// <param name="logger">The logger used to log information and errors.</param>
        /// <param name="config">The configuration options for the server.</param>
        /// <param name="quoteRepository">The repository used to manage quotes.</param>
        /// <param name="broadbandRepository">The repository used to manage broadband data.</param>
        /// <param name="cmsService">The client used to interact with the CMS API.</param>
        /// <param name="pimService">The service used to interact with the PIM.</param>
        /// <param name="carriersService">Used for calling Ebonded Carriers</param>
        /// <remarks>
        /// This constructor is used to initialize the NetworkIntelligenceService with necessary dependencies.
        /// </remarks>
        public NetworkIntelligenceService(
            ILogger<NetworkIntelligenceService> logger,
            IOptionsMonitor<ServerConfiguration> config,
            QuoteRepository quoteRepository,
            BroadbandRepository broadbandRepository,
            CmsService cmsService,
            PimService pimService,
            CarriersService carriersService
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _quoteRepository = quoteRepository;
            _broadbandRepository = broadbandRepository;
            _cmsService = cmsService;
            _pimService = pimService;
            _carriersService = carriersService;

            redisConfig = new ConfigurationOptions
            {
                AbortOnConnectFail = false,
                ConnectRetry = 30,
                ConnectTimeout = 1500,
                SyncTimeout = 1500,
                EndPoints = { _config.RedisConfig.Url },
                User = _config.RedisConfig.User,
                Password = _config.RedisConfig.Password,
                Ssl = true,
            };

            _buildingSilverOptions = new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 180,                  // 180 requests
                Window = TimeSpan.FromSeconds(60),  // Per 60 seconds.
                SegmentsPerWindow = 60,             // 60 seconds are divided into 60 segments.
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            };
            
        }

        /// <summary>
        /// Gets the Connect Base API Response: Network Intelligence or Building Silver
        /// </summary>
        /// <param name="location">The address location</param>
        /// <param name="db">10 = Network Intelligence, 11 = Building Silver</param>
        /// <returns></returns>
        protected string RedisGetConnectBaseResponse(NetworkIntelligenceApiV6Location location, int db)
        {
            string cacheResponse = string.Empty;

            if (_config.RedisConfig.Enabled)
            {
                RedisModel redisModel = new RedisModel();
                var connectingSpan = APM.getChildSpan("RedisConnecting", "Redis");

                try
                {
                    _logger.LogInformation($"Connecting to Redis for NI");
                    ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(redisConfig);
                    redis.UseElasticApm();

                    if (redis.IsConnected)
                    {
                        _logger.LogInformation($"Connected to Redis for NI");
                        APM.endSpan(connectingSpan);
                        var niCache = redis.GetDatabase(db);
                        var redisValue = niCache.StringGet(redisModel.GetAddressHaskKey(location));

                        if (redisValue.HasValue)
                        {
                            _logger.LogInformation($"Redis Found Value in Cache for: NI");
                            cacheResponse = redisValue.ToString();
                        }
                        else
                        {
                            _logger.LogInformation($"Redis Failed to Find Value in Cache for NI");
                        }

                        redis.Close();
                    }
                    else
                    {
                        _logger.LogInformation($"Failed to Connect to Redis for NI");
                        APM.endSpan(connectingSpan);
                    }
                }
                catch (Exception ex)
                {
                    APM.spanCaptureException(connectingSpan, ex);
                    cacheResponse = string.Empty;
                    _logger.LogError($"Error interacting with Redis: {ex.Message}");
                    APM.endSpan(connectingSpan);
                }
            }

            return cacheResponse;
        }

        /// <summary>
        /// Saves the Connect Base API Response to Redis
        /// </summary>
        /// <param name="location">The address location</param>
        /// <param name="cbAPIResponse">The JSON API response in string format</param>
        /// <param name="db">10 = Network Intelligence, 11 = Building Silver</param>
        protected async void RedisSaveConnectBaseResponse(
            NetworkIntelligenceApiV6Location location,
            string cbAPIResponse,
            int db
        )
        {
            if (_config.RedisConfig.Enabled)
            {
                RedisModel redisModel = new RedisModel();
                var connectingSpan = APM.getChildSpan("RedisConnecting", "Redis");

                try
                {
                    _logger.LogInformation($"Connecting to Redis for NI");
                    ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(redisConfig);
                    redis.UseElasticApm();

                    if (redis.IsConnected)
                    {
                        _logger.LogInformation($"Connected to Redis for NI");
                        APM.endSpan(connectingSpan);

                        var currentCache = redis.GetDatabase(db);
                        DateTime currentDateTime = DateTime.Now;
                        var expireTimeSpan = currentDateTime.AddDays(90) - currentDateTime;

                        currentCache.StringSet(
                            redisModel.GetAddressHaskKey(location),
                            cbAPIResponse,
                            expireTimeSpan
                        );

                        redis.Close();
                    }
                    else
                    {
                        _logger.LogInformation($"Failed to Connect to Redis for NI");
                        APM.endSpan(connectingSpan);
                    }
                }
                catch (Exception ex)
                {
                    APM.spanCaptureException(connectingSpan, ex);
                    _logger.LogError($"Error interacting with Redis: {ex.Message}");
                    APM.endSpan(connectingSpan);
                }
            }
        }

        /// <summary>
        /// Updates the status of quote details to 'PendingNetworkIntelligence' for each product ID in the provided list.
        /// </summary>
        /// <param name="quoteRequestLocationProductIds">A list of product IDs for which the quote detail status needs to be updated.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        protected async Task PendingNetworkIntelligence(List<int> quoteRequestLocationProductIds)
        {
            foreach (int productId in quoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(
                    productId,
                    QuoteDetailStatus.PendingNetworkIntelligence.ToString()
                );
        }

        /// <summary>
        /// Updates the status of quote details to 'FailedNetworkIntelligence' for each product ID in the provided list.
        /// </summary>
        /// <param name="quoteRequestLocationProductIds">A list of product IDs for which the quote detail status needs to be updated.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        protected async Task FailedNetworkIntelligence(List<int> quoteRequestLocationProductIds)
        {
            foreach (int productId in quoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(
                    productId,
                    QuoteDetailStatus.FailedNetworkIntelligence.ToString()
                );
        }

        /// <summary>
        /// Updates the status of quote details to 'NetworkIntelligenceTimeOut' for each product ID in the provided list.
        /// </summary>
        /// <param name="quoteRequestLocationProductIds">A list of product IDs for which the quote detail status needs to be updated.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        protected async Task NetworkIntelligenceTimeOut(List<int> quoteRequestLocationProductIds)
        {
            foreach (int productId in quoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(
                    productId,
                    QuoteDetailStatus.NetworkIntelligenceTimeOut.ToString()
                );
        }

        /// <summary>
        /// Updates the status of quote details to 'FailedNoAddressNetworkIntelligence' for each product ID in the provided list.
        /// </summary>
        /// <param name="quoteRequestLocationProductIds">A list of product IDs for which the quote detail status needs to be updated.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        protected async Task NoAddressNetworkIntelligence(List<int> quoteRequestLocationProductIds)
        {
            foreach (int productId in quoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(
                    productId,
                    QuoteDetailStatus.FailedNoAddressNetworkIntelligence.ToString()
                );
        }

        /// <summary>
        /// Updates the status of quote details to 'NotVOCEligibleLocation' for each product ID in the provided list.
        /// </summary>
        /// <param name="quoteRequestLocationProductIds">A list of product IDs for which the quote detail status needs to be updated.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        protected async Task NotVOCEligibleLocation(List<int> quoteRequestLocationProductIds)
        {
            foreach (int productId in quoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(
                    productId,
                    QuoteDetailStatus.NotVOCEligibleLocation.ToString()
                );
        }

        /// <summary>
        /// Perform NI api call and also save the response based on ProductType
        /// ProductType = Broadband [default]
        /// ProductType = Broadband, VOC
        /// </summary>
        /// <param name="quoteRequestId"></param>
        /// <param name="quoteRequestLocationId"></param>
        /// <param name="quoteRequestLocationProductIds"></param>
        /// <param name="location"></param>
        /// <param name="productType"></param>
        /// <param name="parallel">Optional flag to indicate if Network Intelligence and Building Silver were called in parallel. If true, saving occurs in Caller</param>
        /// <returns></returns>
        public async Task<NetworkIntelligenceResponseDto> QueryNetworkIntelligenceApi(
            int quoteRequestId,
            int quoteRequestLocationId,
            List<int> quoteRequestLocationProductIds,
            NetworkIntelligenceApiV6Location location,
            string productType = "Broadband",
            bool parallel = false
        )
        {
            _logger.LogInformation(
                "NetworkIntelligenceService:QueryNetworkIntelligenceApi - QuoteRequestLocationId {0}",
                quoteRequestLocationId
            );
            ISpan span = APM.getSpan("NetworkIntelligence", "ConnectBase");

            NetworkIntelligenceResponseDto dto = new NetworkIntelligenceResponseDto();
            int cntRetry = 0;
            bool isSuccess = false;

            // Update status: PendingNetworkIntelligence
            await PendingNetworkIntelligence(quoteRequestLocationProductIds);

            int requestId = await _broadbandRepository.SaveQueryRequest(
                (int)ServiceRequestType.NetworkIntelligence,
                quoteRequestLocationId
            );
            dto = new NetworkIntelligenceResponseDto(
                requestId,
                quoteRequestId,
                quoteRequestLocationId,
                location,
                productType
            );

            try
            {
                string cachedNIResponse = RedisGetConnectBaseResponse(location, 10);
                string responseJson = string.Empty;
                // TODO: Check NI API Redis Cache
                // If found, skip the HTTP request portion
                // If not do it

                if (string.IsNullOrEmpty(cachedNIResponse))
                {
                    var requestUrl = StreetAddressToUrl(
                        _config.NetworkIntelligenceApiV6Config.BaseUrl,
                        location
                    );

                    _logger.LogDebug("QueryNetworkIntelligenceApi URL [" + requestUrl + "]");

                    var client = new RestClient();
                    client.AddDefaultHeader(
                        "Ocp-Apim-Subscription-Key",
                        _config.NetworkIntelligenceApiV6Config.PrimaryKey
                    );

                    RestRequest request = new RestRequest(requestUrl, Method.Get);
                    request.AddHeader("Accept", "application/json;odata=verbose");
                    request.AddHeader("Body", string.Empty);
                    request.Timeout = TimeSpan.FromSeconds(120);

                    RestResponse restResponse;

                    while (!isSuccess && cntRetry < 5)
                    {
                        restResponse = await client.ExecuteAsync(request);
                        responseJson = restResponse.Content;

                        _logger.LogInformation(
                            "NetworkIntelligenceService:QueryNetworkIntelligenceApi "
                                + quoteRequestLocationId
                                + " Response: "
                                + responseJson
                        );

                        if (restResponse.StatusCode != System.Net.HttpStatusCode.OK)
                        {
                            if (restResponse.StatusCode != System.Net.HttpStatusCode.NotFound)
                            {
                                _logger.LogInformation(
                                    "NetworkIntelligenceService:QueryNetworkIntelligenceApi Response: "
                                        + responseJson
                                );

                                #region retry logic
                                cntRetry++;

                                if (cntRetry < 5)
                                {
                                    ISpan childSpan = APM.getChildSpan(
                                        "NetworkIntelligence-Polling",
                                        "ConnectBase"
                                    );
                                    request = new RestRequest(requestUrl, Method.Get);
                                    request.AddHeader("Accept", "application/json;odata=verbose");
                                    request.AddHeader("Body", string.Empty);
                                    request.Timeout = TimeSpan.FromSeconds(120);

                                    _logger.LogInformation(
                                        $"{LoggingUtils.GetCallerName()}: QRL: [{quoteRequestLocationId}] | Retry Count {cntRetry} | Sleeping for 10s"
                                    );

                                    Thread.Sleep(10000);

                                    APM.endSpan(childSpan);
                                }
                                #endregion
                            }
                            else
                            {
                                string niResponseMessage =
                                    "Fail response in QueryNetworkIntelligenceApi "
                                    + quoteRequestLocationId
                                    + " statusCode: "
                                    + restResponse.StatusCode.ToString()
                                    + " description:"
                                    + restResponse.StatusDescription;
                                if (
                                    restResponse.StatusDescription.Contains(
                                        "Not Found",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                {
                                    niResponseMessage = niResponseMessage.Replace(
                                        "Fail",
                                        restResponse.StatusDescription,
                                        StringComparison.InvariantCultureIgnoreCase
                                    );
                                    _logger.LogInformation(niResponseMessage);
                                    dto.Message = niResponseMessage;
                                    dto.Status = "Fail";

                                    await NoAddressNetworkIntelligence(
                                        quoteRequestLocationProductIds
                                    );
                                    return dto;
                                }
                                else
                                {
                                    throw new Exception(niResponseMessage);
                                }
                            }
                        }
                        else
                        {
                            isSuccess = true;
                            break;
                        }
                    }

                    if (string.IsNullOrEmpty(responseJson) && !isSuccess)
                    {
                        throw new Exception("Failed API call [" + requestUrl + "]");
                    }

                    dto = JsonConvert.DeserializeObject<NetworkIntelligenceResponseDto>(
                        responseJson,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }
                    );

                    RedisSaveConnectBaseResponse(location, responseJson, 10);
                }
                else
                {
                    isSuccess = true;
                    dto = JsonConvert.DeserializeObject<NetworkIntelligenceResponseDto>(
                        cachedNIResponse,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }
                    );
                }

                var bl = dto.Body.Location;
                if (
                    !dto.IsSuccessful
                    && string.IsNullOrEmpty(bl.Street)
                    && string.IsNullOrEmpty(bl.City)
                )
                {
                    bl.Street = location.Street;
                    bl.City = location.City;
                    bl.State = location.State;
                    bl.Country = location.Country;
                }

                dto.RequestId = requestId;
                dto.QuoteRequestId = quoteRequestId;
                dto.QuoteRequestLocationId = quoteRequestLocationId;
                dto.ProductCallType = productType;

                if (dto.Status == "fail")
                {
                    throw new Exception(
                        "Fail response in QueryNetworkIntelligenceApi Message: "
                            + dto.Message
                            + " and status: "
                            + dto.Status
                    );
                }

                // check for Cableco mapping (coax/hfc) exist in broadband results
                var isCableCo =
                    dto.Body.Data.CableCo != null
                    && dto.Body.Data.CableCo?.Type?.ToLower() == "cableco"
                        ? true
                        : false;
                var isCoaxHFC = dto
                    .Body.Data.Broadband.Result.Where(p =>
                        p.AccessMedia != null && p.AccessMedia.ToLower() == "coax/hfc"
                    )
                    .FirstOrDefault();

                _logger.LogInformation(
                    "NetworkIntelligenceService:QueryNetworkIntelligenceApi Response isCableCo: "
                        + isCableCo
                );
                _logger.LogInformation(
                    "NetworkIntelligenceService:QueryNetworkIntelligenceApi Response isCoaxHFC: "
                        + isCoaxHFC
                );

                if (
                    (isCableCo && isCoaxHFC != null)
                    || //: CableCo exists but not any CoaxHFC
                    (
                        isCableCo
                        && !string.IsNullOrEmpty(dto.Body.Data.CableCo.CableProvider)
                        && dto.Body.Data.CableCo.CableProvider.ToString()
                            .Equals("FIDELITY COMMUNICATIONS")
                    ) //:Fidelity Comm is CableCos but used as Coax
                ) //Adding record to save in NI Response
                {
                    var NIResponseBrodbandResult = new NetworkIntelligenceResponseBroadbandResult();
                    NIResponseBrodbandResult.AccessMedia = "Coax/HFC";
                    NIResponseBrodbandResult.MaxAdDown = 1000;
                    NIResponseBrodbandResult.MaxAdUp = 35;
                    NIResponseBrodbandResult.MaxCirDown = 0;
                    NIResponseBrodbandResult.MaxCirUp = 0;
                    NIResponseBrodbandResult.Tech = "Cable Modem - C DOCSIS 3.1";
                    NIResponseBrodbandResult.ProviderName = dto.Body.Data.CableCo?.CableProvider;

                    _logger.LogInformation(
                        "NetworkIntelligenceService:QueryNetworkIntelligenceApi NIResponseBrodbandResult Count: "
                            + dto.Body.Data.Broadband.Result.Count().ToString()
                    );

                    var result = dto.Body.Data.Broadband.Result;
                    //Add Coax/HFC mapping in results collection to save into DB
                    Array.Resize(ref result, result.Length + 1);
                    result[result.Length - 1] = NIResponseBrodbandResult;
                    dto.Body.Data.Broadband.Result = result;
                    _logger.LogInformation(
                        "NetworkIntelligenceService:QueryNetworkIntelligenceApi NIResponseBrodbandResult Count: "
                            + dto.Body.Data.Broadband.Result.Count().ToString()
                    );
                }

                var _isCable = false;
                #region  Perform by ProductType to find if Cable if available. Only save the Cable providers from NI Broadband reponse
                if (productType == "VOC")
                {
                    List<string> _Providers = new List<string>()
                    {
                        "COMCAST",
                        "COX COMMUNICATIONS",
                        "SPECTRUM",
                    };

                    var _listBroadbandCableOnly = dto
                        .Body.Data.Broadband.Result.Where(b =>
                            _Providers.Contains(b.ProviderName) && b.AccessMedia == "Coax/HFC"
                        )
                        .ToList<NetworkIntelligenceResponseBroadbandResult>();
                    if (_listBroadbandCableOnly?.ToList().Count > 0)
                    {
                        _isCable = true;
                    }

                    //Removing Not Cable from NI Broadband result
                    dto.Body.Data.Broadband.Result = _listBroadbandCableOnly.ToArray();

                    //Removing Telco: need to confirm
                    dto.Body.Data.Telco = null;

                    //Update Status if No cable provider found
                    if (!_isCable)
                    {
                        await NotVOCEligibleLocation(quoteRequestLocationProductIds);
                        dto.Status = "NotVOCEligibleLocation";
                        return dto;
                    }
                }
                #endregion

                if (
                    !parallel && !await _broadbandRepository.SaveNetworkIntelligenceApiResponse(dto)
                )
                    throw new Exception("Save Failed SaveApiQueryResponse NI");

                dto.Status = "success";
            }
            catch (TimeoutException ex)
            {
                await NetworkIntelligenceTimeOut(quoteRequestLocationProductIds);

                dto.Message = ex.Message;
                dto.Status = "Fail";
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (25dba102-5fbb-4daf-b357-974ba6c97046) TimeOutException: {ex.Message}"
                );

                APM.spanCaptureException(span, ex);
            }
            catch (NullReferenceException ex)
            {
                await FailedNetworkIntelligence(quoteRequestLocationProductIds);

                dto.Message = ex.Message;
                dto.Status = "Fail";
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (8cec9451-55a7-40be-870d-af509c71af9b) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                APM.spanCaptureException(span, ex);
            }
            catch (Exception ex)
            {
                await FailedNetworkIntelligence(quoteRequestLocationProductIds);

                dto.Message = ex.Message;
                dto.Status = "Fail";
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (f52d1cdc-3b06-4a9a-8030-a659425ddcde) Exception: {ex.Message}"
                );

                APM.spanCaptureException(span, ex);
            }
            finally
            {
                APM.endSpan(span);
            }

            return dto;
        }

        /// <summary>
        /// Updates the status of quote details to 'FailedBuildingSilver' for each product ID in the provided list.
        /// This method is used when the process of building a silver quote fails.
        /// </summary>
        /// <param name="quoteRequestLocationProductIds">
        /// A list of product IDs for which the quote detail status needs to be updated to 'FailedBuildingSilver'.
        /// </param>
        /// <remarks>
        /// This method iterates over each product ID in the provided list and updates its status in the quote repository.
        /// The status is set to 'FailedBuildingSilver', indicating that the attempt to build a silver quote was unsuccessful.
        /// </remarks>
        protected async Task FailedBuildingSilver(List<int> quoteRequestLocationProductIds)
        {
            foreach (int productId in quoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(
                    productId,
                    QuoteDetailStatus.FailedBuildingSilver.ToString()
                );
        }

        /// <summary>
        /// Updates the status of quote details to 'BuildingSilverTimeOut' for each product ID in the provided list.
        /// This method is used when the process of building a silver quote times out.
        /// </summary>
        /// <param name="quoteRequestLocationProductIds">
        /// A list of product IDs for which the quote detail status needs to be updated to 'BuildingSilverTimeOut'.
        /// </param>
        /// <remarks>
        /// This method iterates over each product ID in the provided list and updates its status in the quote repository.
        /// The status is set to 'BuildingSilverTimeOut', indicating that the attempt to build a silver quote has timed out.
        /// </remarks>
        protected async Task BuildingSilverTimeOut(List<int> quoteRequestLocationProductIds)
        {
            foreach (int productId in quoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(
                    productId,
                    QuoteDetailStatus.BuildingSilverTimeOut.ToString()
                );
        }

        /// <summary>
        /// Queries the Building Silver API with the provided IBBRequest and product type, and returns a BuildingSilverResponseDto object containing the API response.
        /// </summary>
        /// <param name="quoteRequestId">The ID associated to the Quote Request</param>
        /// <param name="quoteRequestLocationId">The Request Location ID</param>
        /// <param name="quoteRequestLocationProductIds">The Product Location IDs</param>
        /// <param name="location">The address/location info</param>
        /// <param name="productType">A string representing the product type for the query.</param>
        /// <param name="parallel">Optional flag if function is being called in Parallel with Network Intelligence or not</param>
        /// <param name="accessType">Optional accessType passed in Quote</param>
        /// <param name="oneIntake">Optional oneIntake passed in Quote</param>
        /// <returns>A Task that represents the asynchronous operation, containing a BuildingSilverResponseDto object with the API response data.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Updates the status of each product ID in the connectedToFiberBroadbandEvent to PendingBuildingSilver.
        /// 2. Saves the query request to the broadband repository.
        /// 3. Constructs the API request URL and headers.
        /// 4. Sends the API request and retries up to 5 times if the response status code is 504.
        /// 5. If the response is successful, deserializes the JSON response and saves it to the broadband repository.
        /// 6. Updates the status of each product ID based on the response data.
        /// 7. Handles various exceptions and updates the status of each product ID accordingly.
        /// </remarks>
        public async Task<BuildingSilverResponseDto> QueryBuildingSilverApi(
            int quoteRequestId,
            int quoteRequestLocationId,
            List<int> quoteRequestLocationProductIds,
            NetworkIntelligenceApiV6Location location,
            string productType,
            bool parallel = false,
            string accessType = "",
            bool oneIntake = false
        )
        {
            _logger.LogInformation(
                "NetworkIntelligenceService:QueryBuildingSilverApi- QuoteRequestLocationId {0}",
                quoteRequestLocationId
            );
            ISpan span = APM.getSpan($"BuildingSilver-{productType}", "ConnectBase");

            BuildingSilverResponseDto dto;

            //Update status: PendingBuildingSilver
            foreach (int productId in quoteRequestLocationProductIds)
                await _quoteRepository.UpdateQuoteDetailStatus(
                    productId,
                    QuoteDetailStatus.PendingBuildingSilver.ToString()
                );

            int requestId = await _broadbandRepository.SaveQueryRequest(
                Convert.ToInt32(Domain.Model.ServiceRequestType.BuildingSilver),
                quoteRequestLocationId
            );

            dto = new BuildingSilverResponseDto(requestId, quoteRequestId, quoteRequestLocationId);

            try
            {
                string cachedBSResponse = RedisGetConnectBaseResponse(location, 11);
                string responseJson = string.Empty;
                bool isSuccessful = false;

                if (string.IsNullOrEmpty(cachedBSResponse))
                {
                    var requestUrl = StreetAddressToUrlForBuildingAPI(
                        _config.ConnectedWorldBuildingSilverConfig.BaseUrl,
                        location
                    );

                    _logger.LogDebug("QueryBuildingSilverApi URL [" + requestUrl + "]");

                    var client = new RestClient();
                    client.AddDefaultHeader(
                        "Ocp-Apim-Subscription-Key",
                        _config.ConnectedWorldBuildingSilverConfig.PrimaryKey
                    );                    
                    
                    var rateLimitedClient = new SlidingWindowRateLimiterRestClient(client, _buildingSilverOptions);

                    RestRequest request = new RestRequest(requestUrl, Method.Get);
                    request.AddHeader("Accept", "application/json;odata=verbose");
                    request.AddHeader("Body", string.Empty);
                    request.Timeout = TimeSpan.FromSeconds(120);

                    int cntRetry = 0;
                    string responseCode = string.Empty;
                    string responseDescription = string.Empty;
                    while (!isSuccessful && cntRetry < 5)
                    {
                        var restResponse = await rateLimitedClient.ExecuteAsync(request);
                        var restResult = restResponse;
                        responseJson = restResult.Content;
                        responseCode = restResult.StatusCode.ToString();
                        responseDescription = restResult.StatusDescription;

                        _logger.LogInformation(
                            $"NetworkIntelligenceService:QueryBuildingSilverApi [{quoteRequestLocationId}] - Response: {responseJson}"
                        );

                        if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                        {
                            isSuccessful = true;
                            dto.Message =
                                "Received a successful response from Building Silver for the provided location.";
                        }
                        else if (restResult.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                        {
                            cntRetry++;
                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()}: [{quoteRequestLocationId}] - Too many requests, will try again in 15 seconds. Retry Count {cntRetry}"
                            );
                            await Task.Delay(15000);
                        }
                        else if (restResult.StatusCode != System.Net.HttpStatusCode.NotFound)
                        {
                            cntRetry++;
                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()}: [{quoteRequestLocationId}] - Retry Count {cntRetry}"
                            );

                            request = new RestRequest(requestUrl, Method.Get);
                            request.AddHeader("Accept", "application/json;odata=verbose");
                            request.AddHeader("Body", string.Empty);
                            request.Timeout = TimeSpan.FromSeconds(120);
                        }
                        else
                        {
                            string bldingSilverResponseMessage =
                                "Fail response in QueryBuildingSilverApi "
                                + quoteRequestLocationId
                                + " statusCode: "
                                + restResult.StatusCode.ToString()
                                + " description: "
                                + restResult.StatusDescription;
                            if (
                                restResult.StatusDescription.Contains(
                                    "Not Found",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            {
                                bldingSilverResponseMessage = bldingSilverResponseMessage.Replace(
                                    "Fail",
                                    restResult.StatusDescription,
                                    StringComparison.InvariantCultureIgnoreCase
                                );
                                _logger.LogInformation(bldingSilverResponseMessage);
                                dto.Message = bldingSilverResponseMessage;
                                dto.Status = "Fail";
                                if (
                                    StringHelper.CompareString(
                                        productType,
                                        "GRID-true",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && StringHelper.CompareString(
                                        accessType,
                                        "BB",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && oneIntake
                                )
                                {
                                    dto.Body.results = new BuildingSilverApiResponseResult[1];
                                    dto.Message =
                                        "Building Silver returned a 404 - Not Found response for the specified location. Being a OneIntake Quote, processing will continue as forced prequalification.";
                                    dto.Status = "Pass";
                                    isSuccessful = true;

                                    var simulatedApiResponse = new BuildingSilverApiResponseBody();

                                    var result = new BuildingSilverApiResponseResult
                                    {
                                        provider = "GRANITE TELECOMMUNICATIONS LLC",
                                        customField = new Customfield { locationstype = "" },
                                        street = location.Street,
                                        city = location.City,
                                        state = location.State,
                                        postal = location.Zip,
                                        latitude = "0",
                                        longitude = "0",
                                        buildingCategory = new[] { "" },
                                    };

                                    simulatedApiResponse.results =
                                        new BuildingSilverApiResponseResult[1];
                                    simulatedApiResponse.results[0] = result;

                                    responseJson = JsonConvert.SerializeObject(
                                        simulatedApiResponse
                                    );
                                }
                                else
                                {
                                    return dto;
                                }
                            }
                            else
                            {
                                throw new Exception(bldingSilverResponseMessage);
                            }
                        }
                    }

                    if (!isSuccessful)
                    {
                        throw new Exception(
                            "Fail Retry attempt in QueryBuildingSilverApi"
                                + quoteRequestLocationId
                                + " statusCode: "
                                + responseCode
                                + "description:"
                                + responseDescription
                        );
                    }
                    else
                    {
                        RedisSaveConnectBaseResponse(location, responseJson, 11);
                    }
                }
                else
                {
                    isSuccessful = true;
                    responseJson = cachedBSResponse;
                }

                if (HelperClass.IsValidJson(responseJson))
                {
                    var responseDto = JsonConvert.DeserializeObject<BuildingSilverApiResponseBody>(
                        responseJson,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }
                    );

                    dto.RequestId = requestId;
                    dto.QuoteRequestId = quoteRequestId;
                    dto.QuoteRequestLocationId = quoteRequestLocationId;
                    dto.Body = responseDto;
                    dto.Status = responseDto.results != null ? "Success" : "Fail";
                    if (!parallel)
                    {
                        bool success =
                            responseDto.results != null
                                ? await _broadbandRepository.SaveBuildingApiQueryResponse(
                                    dto,
                                    productType,
                                    accessType: accessType,
                                    oneIntake: oneIntake
                                )
                                : false;
                        if (!success)
                        {
                            throw new Exception("Save Failed SaveApiQueryResponse BS");
                        }
                    }
                }
            }
            catch (TimeoutException ex)
            {
                await BuildingSilverTimeOut(quoteRequestLocationProductIds);
                dto.Message = ex.Message;
                dto.Status = "Fail";
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (c292447a-2d93-4e3b-aa3e-d0ced71fc446) TimeOutException: {ex.Message}"
                );

                APM.spanCaptureException(span, ex);
            }
            catch (NullReferenceException ex)
            {
                await FailedBuildingSilver(quoteRequestLocationProductIds);

                dto.Message = ex.Message;
                dto.Status = "Fail";
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (3071c915-f62a-44b1-896f-07588a1e5751) Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                APM.spanCaptureException(span, ex);
            }
            catch (Exception ex)
            {
                await FailedBuildingSilver(quoteRequestLocationProductIds);

                dto.Message = ex.Message;
                dto.Status = "Fail";
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (7435c04a-6083-441f-a817-9d205417ea55) Exception: {ex.Message}"
                );

                APM.spanCaptureException(span, ex);
            }
            finally
            {
                APM.endSpan(span);
            }

            return dto;
        }

        /// <summary>
        /// Queries the broadband market types based on the given zip code.
        /// </summary>
        /// <param name="zipCode">The zip code to search for broadband market types, with or without a hyphen.</param>
        /// <param name="broadbandRepository">Broadband Repo with Sproc call for Get BB Market Type</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an enumerable collection of MarketTypeDtos objects.</returns>
        public static async Task<IEnumerable<MarketTypeDtos>> QueryBBMarketType(
            string zipCode,
            BroadbandRepository broadbandRepository
        )
        {
            ISpan span = APM.getSpan("MarketTypes", "custom");

            try
            {
                var listMarketType = await broadbandRepository.GetBroadBandMarketType(
                    zipCode.Split('-')[0]
                );

                return listMarketType;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);

                throw;
            }
            finally
            {
                APM.endSpan(span);
            }
        }

        /// <summary>
        /// Asynchronously finds the cheapest product based on the given quote request location product ID and updates the default flag accordingly.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product to find the cheapest product for.</param>
        /// <returns>A boolean value indicating whether the operation was successful or not.</returns>
        public async Task<bool> FindCheapestProduct(int quoteRequestLocationProductId)
        {
            ISpan span = APM.getSpan("FindPreferredProduct", "custom");

            try
            {
                PreferredProductDtos selectedItem = await FindPreferredProduct(
                    quoteRequestLocationProductId
                );  
                if (selectedItem != null)
                {
                    await _broadbandRepository.UpdateDefaultFlag(
                        selectedItem.PartnerResponseLocationProductID                        
                    );
                }
                else
                {
                    await _broadbandRepository.UpdateDefaultFlagByDefaultAnyOneCarrier(
                        quoteRequestLocationProductId
                    );
                }
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);

                throw;
            }
            finally
            {
                APM.endSpan(span);
            }

            return true;
        }

        /// <summary>
        /// Asynchronously finds the cheapest product based on the given quote request location product ID and updates the default flag accordingly.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product to find the cheapest product for.</param>
        /// <returns>A boolean value indicating whether the operation was successful or not.</returns>
        public async Task<bool> FindProductRankingPreferredProduct(int quoteRequestLocationProductId)
        {
            ISpan span = APM.getSpan("FindProductRankingCheapestPreferredProduct", "custom");

            try
            {              

                PreferredProductDtos selectedItem = await FindCheapestPreferredProductForProductRanking(
                    quoteRequestLocationProductId
                );
                
                if (selectedItem != null)
                {
                    await _broadbandRepository.UpdateProductRankingFlag(
                        selectedItem.PartnerResponseLocationProductID,
                        selectedItem.PimResponseID
                    );
                }
                else
                {
                    await _broadbandRepository.UpdateDefaultFlagByDefaultAnyOneCarrier(
                        quoteRequestLocationProductId
                    );
                }
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);

                throw;
            }
            finally
            {
                APM.endSpan(span);
            }

            return true;
        }
        public async Task<bool> FindCheapestEpikProduct(int quoteRequestLocationProductId)
        {
            PreferredProductDtos selectedItem = await FindPreferredEpikProduct(
                quoteRequestLocationProductId
            );
            if (selectedItem != null)
            {
                await _broadbandRepository.UpdateDefaultFlag(
                    selectedItem.PartnerResponseLocationProductID
                );
            }
            else
            {
                await _broadbandRepository.UpdateDefaultFlagByDefaultAnyOneCarrier(
                    quoteRequestLocationProductId
                );
            }
            return true;
        }

        /// <summary>
        /// Finds the cheapest PIM product for the Epik Wireline Access Broadband quote, the cheapest product
        /// </summary>
        /// <param name="quoteRequestLocationProductId"></param>
        /// <returns>The PIM item that is the cheapest</returns>
        public async Task<PreferredProductDtos> FindPreferredEpikProduct(
            int quoteRequestLocationProductId
        )
        {
            var listProduct = await _broadbandRepository.GetBroadbandResponseProducts(
                quoteRequestLocationProductId
            );

            if (listProduct.Count() == 0)
            {
                return null;
            }

            listProduct = listProduct.OrderBy(x => x.Price).ToList();

            return listProduct.FirstOrDefault();
        }

        /// <summary>
        /// Rule1: If Vendor: Granite then take this as Preferred Product
        /// Rule2: If Vendor: GRANITE RURAL BROADBAND then skip and thenfind best
        /// Rule3: If More than one Vendor: Selected first from PerferredProduct and if not matched then PerferredProduct2
        /// Match Criteria: First by Speed and then Price
        /// </summary>
        /// <param name="quoteRequestLocationProductId"></param>
        /// <returns></returns>
        public async Task<PreferredProductDtos> FindPreferredProduct(
            int quoteRequestLocationProductId
        )
        {
            // bool blnRtn = false;
            var listProduct = await _broadbandRepository.GetBroadbandResponseProducts(
                quoteRequestLocationProductId
            );

            if (listProduct.Count() == 0)
            {
                return null;
            }

            var givenProductInfo = listProduct.FirstOrDefault();

            if (listProduct.Any(v => v.VendorName == "Granite"))
                return listProduct.FirstOrDefault(v => v.VendorName == "Granite");
            else if (listProduct.Any(v => v.VendorName == "GRANITE RURAL BROADBAND"))
            {
                if (listProduct.Count() == 1)
                    return listProduct.FirstOrDefault();
                else //Exclude this Vendor from list
                    listProduct = listProduct.Where(v => v.VendorName != "GRANITE RURAL BROADBAND");
            }
            else if (
                listProduct.Any(v =>
                    StringHelper.CompareString(
                        v.VendorName,
                        "Walmart ISP",
                        StringHelper.ComparisonType.Equals
                    )
                )
            )
            {
                if (listProduct.Count() == 1)
                    return listProduct.FirstOrDefault();
                else //Exclude this Vendor from list
                    listProduct = listProduct.Where(v =>
                        StringHelper.CompareString(
                            v.VendorName,
                            "Walmart ISP",
                            StringHelper.ComparisonType.Equals
                        )
                    );
            }

            if (listProduct.Count() == 1)
            {
                return listProduct.FirstOrDefault();
            }
            else if (listProduct.Count() == 0)
            {
                return null;
            }
            //else Proceed below

            //1. Prepare for Speed Mapping in same unit - Kbps
            PreferredProductDtos requestedSpeed = new PreferredProductDtos()
            {
                PerferredProduct1 = "Requested",
                DownloadSpeedInKbps = (decimal)(givenProductInfo.RequestedDownloadSpeed * 1024),
                UploadSpeedInKbps = (decimal)(givenProductInfo.RequestedUploadSpeed * 1024),
            };

            //2. Group by PreferredType and order it
            List<PreferredProductDtos> preferredProductsType1 = new();
            List<PreferredProductDtos> preferredProductsType2 = new();

            // How to add DSL as access type
            // Pick up Copper then Line Share

            preferredProductsType1 = listProduct
                .Where(a =>
                    !string.IsNullOrEmpty(a.ProductGroup)
                    && !string.IsNullOrEmpty(a.AccessType)
                    && !string.IsNullOrEmpty(givenProductInfo.PerferredProduct1)
                    && (
                        a.AccessType.Equals(
                            givenProductInfo.PerferredProduct1,
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || a.ProductGroup.Equals(
                            givenProductInfo.PerferredProduct1,
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || (
                            givenProductInfo.PerferredProduct1.Equals(
                                "DSL",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && (
                                (
                                    a.ProductGroup.Equals(
                                        "Copper",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    && a.AccessType.Equals(
                                        "Dry Loop",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                || (
                                    a.ProductGroup.Equals(
                                        "Copper",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    && a.AccessType.Equals(
                                        "Line Share",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                        )
                    )
                )
                .ToList();

            preferredProductsType1.ForEach(a => a.customType = "A");

            preferredProductsType2 = listProduct
                .Where(a =>
                    !string.IsNullOrEmpty(a.ProductGroup)
                    && !string.IsNullOrEmpty(a.AccessType)
                    && !string.IsNullOrEmpty(givenProductInfo.PerferredProduct2)
                    && (
                        a.AccessType.Equals(
                            givenProductInfo.PerferredProduct2,
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || a.ProductGroup.Equals(
                            givenProductInfo.PerferredProduct2,
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        || (
                            givenProductInfo.PerferredProduct2.Equals(
                                "DSL",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && (
                                (
                                    a.ProductGroup.Equals(
                                        "Copper",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    && a.AccessType.Equals(
                                        "Dry Loop",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                || (
                                    a.ProductGroup.Equals(
                                        "Copper",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                    && a.AccessType.Equals(
                                        "Line Share",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                        )
                    )
                )
                .ToList();

            preferredProductsType2.ForEach(a => a.customType = "B");

            List<String> preferences = new List<String> { "A", "B" };

            //grouping
            var selectType1BySpeed = preferredProductsType1
                .Where(s =>
                    s.DownloadSpeedInKbps >= requestedSpeed.DownloadSpeedInKbps
                    && s.UploadSpeedInKbps >= requestedSpeed.UploadSpeedInKbps
                )
                .OrderBy(z => z.Price)
                .ToList();
            var selectType2BySpeed = preferredProductsType2
                .Where(s =>
                    s.DownloadSpeedInKbps >= requestedSpeed.DownloadSpeedInKbps
                    && s.UploadSpeedInKbps >= requestedSpeed.UploadSpeedInKbps
                )
                .OrderBy(z => z.Price)
                .ToList();
            if (selectType1BySpeed.Count > 1 && selectType2BySpeed.Count > 1)
            {
                var sortedByPrice = selectType1BySpeed
                    .Union(selectType2BySpeed)
                    .OrderBy(a => preferences.IndexOf(a.customType))
                    .ThenBy(z => z.Price);
                return sortedByPrice.FirstOrDefault();
            }
            else //No speed matched and match by Price only
            {
                if (preferredProductsType1.Count >= 1) //:Alwyas select Default Option : Preferred Product1
                {
                    if (preferredProductsType1.Count == 1)
                        return preferredProductsType1.FirstOrDefault();
                    else
                    {
                        if (selectType1BySpeed.Count() > 1)
                        {
                            var sortedByPrice = selectType1BySpeed.OrderBy(z => z.Price);

                            return sortedByPrice.FirstOrDefault();
                        }
                        else
                        {
                            PreferredProductDtos selectedProduct = null;

                            if (
                                !preferredProductsType1.All(s =>
                                    StringHelper.CompareString(
                                        s.ProductAlias,
                                        "N/A",
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                            )
                            {
                                var otherSpeeds = preferredProductsType1
                                    .Where(q =>
                                        !StringHelper.CompareString(
                                            q.ProductAlias,
                                            "N/A",
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                    .ToList();

                                selectedProduct = otherSpeeds
                                    .OrderBy(z => z.Price)
                                    .FirstOrDefault();
                            }
                            else
                            {
                                selectedProduct = preferredProductsType1
                                    .OrderBy(z => z.Price)
                                    .FirstOrDefault();
                            }

                            return selectedProduct;
                        }
                    }
                }
                else if (preferredProductsType2.Count >= 1)
                {
                    if (preferredProductsType2.Count == 1)
                        return preferredProductsType2.FirstOrDefault();
                    else
                    {
                        if (selectType2BySpeed.Count() > 1)
                        {
                            var sortedByPrice = selectType2BySpeed.OrderBy(z => z.Price);

                            return sortedByPrice.FirstOrDefault();
                        }
                        else
                        {
                            PreferredProductDtos selectedProductTwo = null;

                            if (
                                !preferredProductsType2.All(s =>
                                    StringHelper.CompareString(
                                        s.ProductAlias,
                                        "N/A",
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                            )
                            {
                                var otherSpeeds = preferredProductsType2
                                    .Where(q =>
                                        !StringHelper.CompareString(
                                            q.ProductAlias,
                                            "N/A",
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                    .ToList();

                                selectedProductTwo = otherSpeeds
                                    .OrderBy(z => z.Price)
                                    .FirstOrDefault();
                            }
                            else
                            {
                                selectedProductTwo = preferredProductsType2
                                    .OrderBy(z => z.Price)
                                    .FirstOrDefault();
                            }

                            return selectedProductTwo;
                        }
                    }
                }
            }

            // No matching to PreferredProduct1 and PreferredProduct2 then find by cheapeast
            return listProduct.OrderBy(z => z.Price).FirstOrDefault();
        }

        /// <summary>
        /// Retrieves broadband products for a given location and selects the most suitable product based on requested download speed,
        /// price, building status (preferring "OnNet"), and preferred access types.
        /// The selection prioritizes products that meet or exceed the requested speed, are OnNet, and fall within a $5 range of the cheapest option.
        /// If multiple OnNet products are available at the same price, preferred access types are used to break ties.
        /// Falls back to the cheapest product if no OnNet match is found.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID used to fetch broadband products for a specific location.</param>
        /// <returns>
        /// PreferredProductDtos representing the selected product, or <c>null</c> if no suitable product is found.
        /// </returns>

        public async Task<PreferredProductDtos> FindCheapestPreferredProductForProductRanking(int quoteRequestLocationProductId)
        {
            var listProduct = await _broadbandRepository.GetBroadbandResponseProductsForProductRanking(
               quoteRequestLocationProductId
           );

            // Existing Logic for Granite, GRANITE RURAL BROADBAND and Walmart ISP
            if (listProduct.Count() == 0)
            {
                return null;
            }
            
            if (listProduct.Any(v => v.VendorName == "Granite"))
                return listProduct.FirstOrDefault(v => v.VendorName == "Granite");
            else if (listProduct.Any(v => v.VendorName == "GRANITE RURAL BROADBAND"))
            {
                if (listProduct.Count() == 1)
                    return listProduct.FirstOrDefault();
                else //Exclude this Vendor from list
                    listProduct = listProduct.Where(v => v.VendorName != "GRANITE RURAL BROADBAND");
            }
            else if (
                listProduct.Any(v =>
                    StringHelper.CompareString(
                        v.VendorName,
                        "Walmart ISP",
                        StringHelper.ComparisonType.Equals
                    )
                )
            )
            {
                if (listProduct.Count() == 1)
                    return listProduct.FirstOrDefault();
                else //Exclude this Vendor from list
                    listProduct = listProduct.Where(v =>
                        StringHelper.CompareString(
                            v.VendorName,
                            "Walmart ISP",
                            StringHelper.ComparisonType.Equals
                        )
                    );
            }

            if (listProduct.Count() == 1)
            {
                return listProduct.FirstOrDefault();
            }
            else if (listProduct.Count() == 0)
            {
                return null;
            }
            
            //Else Proceed below with new Logic            

            if (listProduct.Count() == 0)
                return null;

            var givenProductInfo = listProduct.FirstOrDefault();           

            // Convert requested speeds to Kbps for comparison
            decimal requestedDownspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;
            decimal requestedUploadspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;

            // Step 1: Find all products at or above requested speed
            var productsMeetingRequestedSpeed = listProduct
                .Where(p =>
                    p.DownloadSpeedInKbps >= requestedDownspeed)
                .ToList();           

            List<PreferredProductDtos> speedQualifiedProducts;

            if (productsMeetingRequestedSpeed.Any())
            {
                speedQualifiedProducts = productsMeetingRequestedSpeed;
            }
            else
            {
                speedQualifiedProducts = listProduct
                                             .Where(p => p.DownloadSpeedInKbps < requestedDownspeed)
                                             .OrderByDescending(p => p.DownloadSpeedInKbps).ToList();

                return speedQualifiedProducts.FirstOrDefault();
            }

            // Step 2: Sort by MRC (Price), cheapest first
            speedQualifiedProducts = speedQualifiedProducts.OrderBy(p => p.Price).ToList();
            if (!speedQualifiedProducts.Any())
                return null;

            var cheapest = speedQualifiedProducts.FirstOrDefault();
            var cheapestMrc = cheapest.Price;

            // Step 3: If cheapest is ON NET, select it
            if (StringHelper.CompareString(cheapest.BuildingStatus.Replace("-", "").Replace(" ", ""), "OnNet", StringHelper.ComparisonType.Contains))
                return cheapest;

            // Step 4: Look for ON NET circuit within $5 of cheapest MRC

            var onNetMrcThreshold = 5;

            var onNetWithinMinimumDollarValue = speedQualifiedProducts
                .Where(p =>
                    StringHelper.CompareString(p.BuildingStatus.Replace("-", "").Replace(" ", ""), "OnNet", StringHelper.ComparisonType.Contains) &&
                    Math.Abs(p.Price - cheapestMrc) <= onNetMrcThreshold)
                .ToList();

            if (onNetWithinMinimumDollarValue.Any())
            {
                // Step 5: If multiple ON NET at same cheapest rate, use preferred access type
                var minOnNetPrice = onNetWithinMinimumDollarValue.Min(p => p.Price);
                var onNetCheapest = onNetWithinMinimumDollarValue.Where(p => p.Price == minOnNetPrice).ToList();

                if (onNetCheapest.Count == 1)
                    return onNetCheapest.FirstOrDefault();

                // Use preferred access type for deciding among tied On Net products. First 2 in list are from submitted Quote. 
                // If submitted Quote is having Preferred Types as empty then following list is used.
                var preferredAccessTypesList = new[] { 
                    givenProductInfo.PerferredProduct1, 
                    givenProductInfo.PerferredProduct2,
                    "FIBER",            // 1st Preference
                    "CABLE",            // 2nd Preference
                    "COPPER-DRY-LOOP",  // 3rd Preference
                    "COPPER-LINE-SHARE" // 4th Preference
                };

                foreach (var preferredAccessType in preferredAccessTypesList)
                {
                    string productGroup = null;
                    string accessType = null;

                    if (!string.IsNullOrEmpty(preferredAccessType) && StringHelper.CompareString(preferredAccessType, "FIBER", StringHelper.ComparisonType.Contains))
                    {
                        productGroup = "FIBER";
                        accessType = "DRY LOOP";
                    }
                    else if (!string.IsNullOrEmpty(preferredAccessType) && StringHelper.CompareString(preferredAccessType, "CABLE", StringHelper.ComparisonType.Contains))
                    {
                        productGroup = "COAX";
                        accessType = "CABLE";
                    }
                    else if (!string.IsNullOrEmpty(preferredAccessType) && StringHelper.CompareString(preferredAccessType, "COPPER-DRY-LOOP", StringHelper.ComparisonType.Equals))
                    {
                        productGroup = "COPPER";
                        accessType = "DRY LOOP";
                    }
                    else if (!string.IsNullOrEmpty(preferredAccessType) && StringHelper.CompareString(preferredAccessType, "COPPER-LINE-SHARE", StringHelper.ComparisonType.Equals))
                    {
                        productGroup = "COPPER";
                        accessType = "LINE SHARE";
                    }

                    if (productGroup != null && accessType != null)
                    {
                        var preferred = onNetCheapest
                            .Where(p => StringHelper.CompareString(p.ProductGroup, productGroup, StringHelper.ComparisonType.Contains) &&
                                        StringHelper.CompareString(p.AccessType, accessType, StringHelper.ComparisonType.Contains))
                            .ToList();

                        if (preferred.Count == 1)
                            return preferred.FirstOrDefault();

                        if (preferred.Count > 1)
                            return preferred.OrderBy(p => p.VendorName).FirstOrDefault();
                    }
                }                
            }

            // Step 6: If no ON NET within $5, return the #1 cheapest circuit
            return cheapest;
        }       

        #region Helpers
        /// <summary>
        /// Converts a street address to a URL by appending the address components to the base URL.
        /// </summary>
        /// <param name="baseUrl">The base URL to which the address components will be appended.</param>
        /// <param name="Location">A Location object containing the street address, city, state, and country.</param>
        /// <returns>A string representing the URL with the appended address components.</returns>
        /// <remarks>
        /// The function uses the HelperClass.cleanStringToAlphaNumeric method to clean the street address before appending it to the URL.
        /// The resulting URL will have the format: baseUrl&amp;address=Street,City,State,Country
        /// </remarks>
        public string StreetAddressToUrl(string baseUrl, Location Location) =>
            baseUrl
            + "&address="
            + HelperClass.cleanStringToAlphaNumeric(Location.Street)
            + (
                string.IsNullOrEmpty(Location.Street2)
                    ? ""
                    : " " + HelperClass.cleanStringToAlphaNumeric(Location.Street2)
            )
            + ","
            + Location.City
            + ","
            + Location.State
            + ","
            + Location.Country;

        /// <summary>
        /// Converts a street address to a URL format for use with a building API.
        /// </summary>
        /// <param name="baseUrl">The base URL of the building API.</param>
        /// <param name="Location">A Location object containing the street address, city, and state.</param>
        /// <returns>A string representing the complete URL with the street address, city, and state appended as query parameters.</returns>
        /// <remarks>
        /// This function takes a base URL and a Location object, and appends the street address, city, and state as query parameters.
        /// The street address is cleaned to be alphanumeric using the HelperClass.cleanStringToAlphaNumeric method.
        /// </remarks>
        public string StreetAddressToUrlForBuildingAPI(string baseUrl, Location Location) =>
            baseUrl
            + "&streetAddress="
            + HelperClass.cleanStringToAlphaNumeric(Location.Street)
            + (
                string.IsNullOrEmpty(Location.Street2)
                    ? ""
                    : " " + HelperClass.cleanStringToAlphaNumeric(Location.Street2)
            )
            + "&city="
            + Location.City
            + "&state="
            + Location.State
            + "&country="
            + Location.Country;

        #endregion

        /// <summary>
        /// Processes the broadband request by querying various APIs, finding the cheapest product, and invoking CMS API for each product in NI, BS and CarrierService.
        /// Once NI with carrier is there; PIM and CMS call is performed by productwise of that location.
        /// It also includes to set ReadFlag (aka Default flag) to set to 't' among multiple existence of carriers
        /// </summary>
        /// <param name="connectedToFiberBroadbandEvent">An object implementing the IBBRequest interface, containing information about the broadband request.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Creates a ConnectedToFiberBroadbandResponseEvent object and populates it with data from the input IBBRequest object.
        /// 2. Queries the Network Intelligence API for broadband information.
        /// 3. Queries the BB Market Type based on the location's zip code.
        /// 4. If the Network Intelligence API query is successful, queries the Building Silver API for broadband information.
        /// 5. If the Building Silver API query is successful, queries the Ebonded Vendors.
        /// 6. For each product ID in the QuoteRequestLocationProductIds, queries the PIM service for broadband information and finds the cheapest product.
        /// 7. Invokes the CMS API for each product ID with the cheapest product flag set to true.
        /// 8. Logs the exit information.
        /// 9. Sends the ConnectedToFiberBroadbandResponseEvent object to the ServiceResponseBBQueue.
        /// </remarks>
        public async Task<bool> ProcessBroadBand(IBBRequest connectedToFiberBroadbandEvent)
        {
            bool result = await QueryConnectBaseParallel(
                connectedToFiberBroadbandEvent.QuoteRequestId,
                connectedToFiberBroadbandEvent.QuoteRequestLocationId,
                connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds,
                connectedToFiberBroadbandEvent.Locations
            );

            if (result == true)
            {
                await _carriersService.QueryEbondedVendors(
                    connectedToFiberBroadbandEvent.QuoteRequestLocationId,
                    connectedToFiberBroadbandEvent.Locations,
                    "Broadband"
                );
                var marketType = await QueryBBMarketType(
                    connectedToFiberBroadbandEvent.Locations.Zip,
                    _broadbandRepository
                );

                #region pim - FindCheapeastProduct and cms invocation

                //PIM Call invocation: with Default Flag set with Cheapest product and CMS API call
                foreach (
                    int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds
                )
                {
                    var _pimResponse = await _pimService.QueryForBB(
                        connectedToFiberBroadbandEvent.QuoteBusinessUnit,
                        connectedToFiberBroadbandEvent.QuoteCurrencyType,
                        productId,
                        marketType,
                        companyId: connectedToFiberBroadbandEvent.CompanyID
                    );

                    if (_pimResponse != null)
                    {
                        // await FindCheapestProduct(productId);
                        await FindProductRankingPreferredProduct(productId);

                        if (
                            !_pimResponse.data.Any(x =>
                                StringHelper.CompareString(
                                    x.productCodeDesc,
                                    "Granite Unmatched Router",
                                    StringHelper.ComparisonType.Equals
                                )
                            ) && Shared.IsA3OrDev(connectedToFiberBroadbandEvent.CompanyID)
                        )
                        {
                            await _cmsService.QueryCmsApiForBroadBandByProduct(
                                productId,
                                connectedToFiberBroadbandEvent.QuoteCurrencyType
                            );
                        }
                    }
                }
                #endregion
            }

            _logger.LogInformation(
                "Process Broadband EXIT {0}",
                JsonConvert.SerializeObject(connectedToFiberBroadbandEvent)
            );

            return true;
        }

        /// <summary>
        /// Queries the Connect Base APIs, NetworkIntelligence and BuildingSilver,
        /// </summary>
        /// <param name="quoteRequestId"></param>
        /// <param name="quoteRequestLocationId"></param>
        /// <param name="quoteRequestLocationProductIds"></param>
        /// <param name="location"></param>
        /// <param name="product">Optional param namely for Epik</param>
        /// <returns></returns>
        public async Task<bool> QueryConnectBaseParallel(
            int quoteRequestId,
            int quoteRequestLocationId,
            List<int> quoteRequestLocationProductIds,
            NetworkIntelligenceApiV6Location location,
            string product = "Broadband"
        )
        {
            bool result = false;
            Task<NetworkIntelligenceResponseDto> niTask = QueryNetworkIntelligenceApi(
                quoteRequestId,
                quoteRequestLocationId,
                quoteRequestLocationProductIds,
                location,
                product,
                true
            );
            Task<BuildingSilverResponseDto> bsTask = QueryBuildingSilverApi(
                quoteRequestId,
                quoteRequestLocationId,
                quoteRequestLocationProductIds,
                location,
                product,
                true
            );

            await Task.WhenAll(niTask, bsTask);

            NetworkIntelligenceResponseDto niDto = await niTask;
            BuildingSilverResponseDto bsDto = await bsTask;

            if (
                niDto != null
                && niDto?.Status.ToUpper() == "SUCCESS"
                && bsDto != null
                && bsDto?.Status.ToUpper() == "SUCCESS"
            )
            {
                // Save both with 1 sproc
                if (!await _broadbandRepository.SaveConnectBaseResponses(niDto, bsDto))
                {
                    await FailedNetworkIntelligence(quoteRequestLocationProductIds);
                }
                else
                {
                    result = true;
                }
            }
            else if (niDto != null && niDto?.Status.ToUpper() == "SUCCESS")
            {
                if (!await _broadbandRepository.SaveNetworkIntelligenceApiResponse(niDto))
                {
                    await FailedNetworkIntelligence(quoteRequestLocationProductIds);
                }
                else
                {
                    result = true;
                }
            }
            else if (bsDto != null && bsDto?.Status.ToUpper() == "SUCCESS")
            {
                // Save bs
                if (!await _broadbandRepository.SaveBuildingApiQueryResponse(bsDto, "Broadband"))
                {
                    await FailedBuildingSilver(quoteRequestLocationProductIds);
                }
            }
            else
            {
                // Something bad happened, handle it
                await FailedNetworkIntelligence(quoteRequestLocationProductIds);
            }

            return result;
        }

        /// <summary>
        /// Processes Quote Updates for the Broadband product
        /// </summary>
        /// <param name="updateEvent">The IDs and Vendors with Speeds requested</param>
        /// <returns></returns>
        public async Task<bool> ProcessBroadbandUpdate(UpdateBroadbandEvent updateEvent)
        {
            ISpan span = APM.getSpan("Update", "custom");

            try
            {
                foreach (var location in updateEvent.QuoteRequestLocations)
                {
                    foreach (var locationProduct in location.QuoteRequestLocationProducts)
                    {
                        int quoteLocationProductID = 0;
                        GraniteSpeedAndUnit downloadSpeed = new GraniteSpeedAndUnit(
                            locationProduct.DownloadSpeedInMbps
                        );
                        GraniteSpeedAndUnit uploadSpeed = new GraniteSpeedAndUnit(
                            locationProduct.UploadSpeedInMbps
                        );
                        if (
                            int.TryParse(
                                locationProduct.QuoteLocationProductID,
                                out quoteLocationProductID
                            )
                            && downloadSpeed.getSpeedInMbps() != 0
                            && (
                                uploadSpeed.getSpeedInMbps() != 0
                                || StringHelper.CompareString(
                                    locationProduct.Vendor,
                                    "Granite Rural",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                        )
                        {
                            ISpan childSpan = APM.getSpan("Update-Location-Product", "custom");
                            childSpan.SetLabel(
                                "Quote-Update-Info",
                                $"QRL: {location.QuoteLocationID} | QLP: {locationProduct.QuoteLocationProductID}"
                            );
                            childSpan.SetLabel("QRL-ID", location.QuoteLocationID);
                            childSpan.SetLabel("QLP-ID", locationProduct.QuoteLocationProductID);

                            await _quoteRepository.UpdateQuoteDetailStatus(
                                int.Parse(locationProduct.QuoteLocationProductID),
                                QuoteDetailStatus.ProductandPricingPending.ToString()
                            );
                            // GET PIM DETAILS FOR UPDATE QUOTE
                            var pimDetails =
                                await _broadbandRepository.GetBroadbandPIMQuoteDetailsByVendor(
                                    quoteLocationProductID,
                                    locationProduct.Vendor,
                                    downloadSpeed,
                                    uploadSpeed
                                );

                            foreach (var details in pimDetails)
                            {
                                PimResponse pimResponse = null;

                                if (
                                    StringHelper.CompareString(
                                        details.GraniteVendor,
                                        "ATT",
                                        StringHelper.ComparisonType.Contains
                                    )
                                )
                                {
                                    List<PimSearch> _listPimSearchRecord =
                                        await _pimService.QueryForBB_GetPIMSearchRecord_BB_ATT(
                                            details,
                                            QuoteType.QuoteUpdate
                                        );

                                    pimResponse =
                                        await _pimService.QueryForBB_ProcessResponse_BB_ATT(
                                            details.BusinessUnit,
                                            details.CurrencyType,
                                            details.QuoteLocationProductID,
                                            details,
                                            _listPimSearchRecord,
                                            QuoteType.QuoteUpdate
                                        );
                                }
                                else
                                {
                                    List<PimSearch> _listPimSearchRecord =
                                        await _pimService.QueryForBB_GetPIMSearchRecord_BB(
                                            details,
                                            details.MarketType,
                                            QuoteType.QuoteUpdate
                                        );

                                    pimResponse = await _pimService.QueryForBB_ProcessResponse_BB(
                                        details.BusinessUnit,
                                        details.CurrencyType,
                                        details.QuoteLocationProductID,
                                        details,
                                        _listPimSearchRecord,
                                        QuoteType.QuoteUpdate
                                    );
                                }

                                if (pimResponse != null)
                                {
                                    await _quoteRepository.UpdateQuoteDetailStatus(
                                        quoteLocationProductID,
                                        QuoteDetailStatus.CompletedPIM.ToString()
                                    );

                                    if (
                                        !pimResponse.data.Any(x =>
                                            StringHelper.CompareString(
                                                x.productCodeDesc,
                                                "Granite Unmatched Router",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                    )
                                    {
                                        await _quoteRepository.UpdateQuoteDetailStatus(
                                            quoteLocationProductID,
                                            QuoteDetailStatus.ProductandPricingPending.ToString()
                                        );
                                        await _cmsService.QueryCmsApiForBroadBandByProduct(
                                            quoteLocationProductID,
                                            "USD",
                                            QuoteType.QuoteUpdate
                                        );
                                    }
                                }
                            }

                            APM.endSpan(childSpan);
                        }
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (37d2f203-879c-466e-9b26-284b4e329ea4) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.spanCaptureException(span, ex);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (4d784282-944b-47f1-8a4c-d21cdb09cfdb) Broadband Unhanlded Exception: {ex.Message}"
                );
                APM.spanCaptureException(span, ex);
                return false;
            }
            finally
            {
                APM.endSpan(span);
            }

            return true;
        }

        /// <summary>
        /// Attempts to find the Building Name from the Database first, if it isn't found, it will then attempt to get a Building Name from the Building Silver API.
        /// </summary>
        /// <param name="quoteRequestId">quoteRequestId for keeping details in log for tracking.</param>
        /// <param name="productType">A string representing the product type for keeping details in log for tracking.</param>
        /// <param name="location">location object for passing to for the query.</param>
        /// <returns></returns>
        public async Task<string> FetchBuildingName(
            int quoteRequestId,
            string productType,
            Location location
        )
        {
            var dbName = await _quoteRepository.GetBuildingName(
                location.Street,
                location.City,
                location.State,
                location.Zip
            );

            if (!string.IsNullOrEmpty(dbName))
            {
                return dbName;
            }
            else
            {
                return await QueryBuildingSilverApiForBuildingName(
                    quoteRequestId,
                    productType,
                    location
                );
            }
        }

        /// <summary>
        /// Queries the Building Silver API and returns BuildingName.
        /// </summary>
        /// <param name="quoteRequestId">quoteRequestId for keeping details in log for tracking.</param>
        /// <param name="productType">A string representing the product type for keeping details in log for tracking.</param>
        /// <param name="location">location object for passing to for the query.</param>
        /// <returns>Returns Building Name for passed location object.</returns>
        /// <remarks>
        /// </remarks>
        public async Task<string> QueryBuildingSilverApiForBuildingName(
            int quoteRequestId,
            string productType,
            Location location
        )
        {
            _logger.LogInformation(
                "NetworkIntelligenceService:QueryBuildingSilverApiForBuildingName - QuoteRequestLocationId "
                    + quoteRequestId
                    + " for Product Type - "
                    + productType
            );
            string BuildingName = "";
            ISpan span = APM.getSpan($"BuildingSilver-{productType}-BuildingName", "ConnectBase");

            try
            {
                var requestUrl = StreetAddressToUrlForBuildingAPI(
                    _config.ConnectedWorldBuildingSilverConfig.BaseUrl,
                    location
                );

                _logger.LogDebug("QueryBuildingSilverApiForBuildingName URL [" + requestUrl + "]");

                var client = new RestClient();
                client.AddDefaultHeader(
                    "Ocp-Apim-Subscription-Key",
                    _config.ConnectedWorldBuildingSilverConfig.PrimaryKey
                );                               

                var rateLimitedClient = new SlidingWindowRateLimiterRestClient(client, _buildingSilverOptions);

                RestRequest request = new RestRequest(requestUrl, Method.Get);
                request.AddHeader("Accept", "application/json;odata=verbose");
                request.AddHeader("Body", string.Empty);
                request.Timeout = TimeSpan.FromSeconds(120);

                int cntRetry = 0;
                bool isSuccessful = false;
                string responseJson = string.Empty;
                string responseCode = string.Empty;
                string responseDescription = string.Empty;
                while (!isSuccessful && cntRetry < 5)
                {
                    var restResult = await rateLimitedClient.ExecuteAsync(request);
                    responseJson = restResult.Content;
                    responseCode = restResult.StatusCode.ToString();
                    responseDescription = restResult.StatusDescription;

                    _logger.LogInformation(
                        "NetworkIntelligenceService:QueryBuildingSilverApiForBuildingName - QuoteRequestId "
                            + quoteRequestId
                            + " for Product Type - "
                            + productType
                            + " for Retry Count "
                            + cntRetry
                            + " Response: "
                            + responseJson
                    );

                    if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        isSuccessful = true;
                    }
                    else if (restResult.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                    {
                        cntRetry++;
                        _logger.LogInformation(
                       "NetworkIntelligenceService:QueryBuildingSilverApiForBuildingName - QuoteRequestId "
                           + quoteRequestId
                           + " for Product Type - "
                           + productType
                           + ". Too many requests, will try again in 15 seconds. Retry Count "
                           + cntRetry
                        );
                        await Task.Delay(15000);
                    }
                    else if ((int)restResult.StatusCode == 504) //>=400
                    {
                        cntRetry++;
                    }
                    else
                    {
                        if (
                            (bool)(
                                restResult?.StatusDescription?.Contains(
                                    "Not Found",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                        )
                        {
                            break;
                        }
                        else
                        {
                            cntRetry++;
                        }
                    }
                }

                if (
                    HelperClass.IsValidJson(responseJson)
                    && !StringHelper.CompareString(
                        responseJson,
                        @"{""statusCode"":404,""message"":""No Values Returned""}",
                        StringHelper.ComparisonType.Contains
                    )
                )
                {
                    var responseDto = JsonConvert.DeserializeObject<BuildingSilverApiResponseBody>(
                        responseJson,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }
                    );

                    var locationsList = responseDto
                        .results.Where(item =>
                            !string.IsNullOrEmpty(item.provider)
                            && (
                                item.provider.Equals(
                                    "GRANITE TELECOMMUNICATIONS LLC",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                || item.provider.Equals(
                                    "Walmart Tenant Access",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            && !string.IsNullOrEmpty(item.buildingname)
                            && !item.buildingname.Contains(
                                location.Street,
                                StringComparison.InvariantCultureIgnoreCase
                            )
                        )
                        .FirstOrDefault();

                    BuildingName = !string.IsNullOrEmpty(locationsList?.buildingname)
                        ? locationsList?.buildingname
                        : "";
                }
            }
            catch (TimeoutException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (716bb5ce-aead-4d48-9cd6-be533119ecb2) TimeOutException: {ex.Message}"
                );
                APM.spanCaptureException(span, ex);
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (5b96826f-d509-4afc-84ad-8dadb0318164) Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.spanCaptureException(span, ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (12ccece9-d2df-4214-bf59-91bed6fb3230) Exception: {ex.Message}"
                );
                APM.spanCaptureException(span, ex);
            }
            finally
            {
                APM.endSpan(span);
            }

            return BuildingName;
        }

        /// <summary>
        /// The SlidingWindowRateLimiterRestClient class wraps a RestClient with sliding window rate limiting,
        /// ensuring no more than a configured number of REST requests are executed per time window (e.g., 180 requests per 60 seconds).
        /// </summary>
        /// <remarks>
        /// This class provides:
        /// 1. A simple mechanism to rate-limit outbound REST API calls using the sliding window algorithm,
        ///    protecting downstream services from overload and complying with external rate-limiting requirements.
        /// 2. Static global rate limiting: All instances of this class share a single rate limiter,
        ///    ensuring that the configured request limit is enforced application-wide.
        /// 3. Configurable rate limiting: The rate limits (permit limit, window duration, segments-per-window, etc.)
        ///    can be specified at construction (the first constructed instance sets these options for all instances).
        /// 4. Automatic response handling: Requests exceeding the configured limit are rejected with a
        ///    '429 Too Many Requests' HTTP response, enabling caller applications to handle rate-limit responses gracefully.
        /// </remarks>
        public class SlidingWindowRateLimiterRestClient
        {
            private readonly RestClient _client;

            // Configurable static limiter (shared across all instances)
            private static SlidingWindowRateLimiter? _rateLimiter;
            private static readonly object _lock = new object();

            // Provides default options
            private static SlidingWindowRateLimiterOptions GetDefaultOptions() => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 180,                                 // Default - 180 requests allowed
                Window = TimeSpan.FromSeconds(60),                 // Default - Per 60 seconds
                SegmentsPerWindow = 60,                            // Default - 60 segments (1/s granularity)
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            };

            public SlidingWindowRateLimiterRestClient(
                RestClient client,
                SlidingWindowRateLimiterOptions? options = null)
            {
                _client = client;

                // Static initialization with first options provided
                if (_rateLimiter == null)
                {
                    lock (_lock)
                    {
                        if (_rateLimiter == null)
                        {
                            _rateLimiter = new SlidingWindowRateLimiter(options ?? GetDefaultOptions());
                        }
                    }
                }
            }

            public async Task<RestResponse> ExecuteAsync(RestRequest request, CancellationToken cancellationToken = default)
            {
                if (_rateLimiter == null)
                    throw new InvalidOperationException("Rate limiter not initialized.");

                using var lease = await _rateLimiter.AcquireAsync(1, cancellationToken);

                if (lease.IsAcquired)
                {
                    return await _client.ExecuteAsync(request, cancellationToken);
                }
                else
                {
                    return new RestResponse
                    {
                        StatusCode = System.Net.HttpStatusCode.TooManyRequests,
                        Content = "Too many requests."                      
                    };
                }
            }
        }
    }
}
