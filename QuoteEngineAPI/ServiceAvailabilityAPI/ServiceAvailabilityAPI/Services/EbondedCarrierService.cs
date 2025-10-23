#region Using
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using Automatonymous;
using Domain.Configuration;
using Domain.Model;
using DomainQE.Models;
using Elastic.Apm.Api;
using Elastic.Apm.StackExchange.Redis;
using Elasticsearch.Net;
using EventBus.Messages.Events;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MoreLinq.Extensions;
using ServiceAvailabilityAPI.NAPService;
using Newtonsoft.Json;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Handlers;
using ServiceAvailabilityAPI.Handlers.Frontier;
using ServiceAvailabilityAPI.Handlers.Lumen;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using SpectrumSVC;
using StackExchange.Redis;
using static DomainQE.Models.Shared;
using static ServiceAvailabilityAPI.Models.EbondedCarrierRequest;
using static ServiceAvailabilityAPI.Models.MobilityGatewayResponse;
using static ServiceAvailabilityAPI.Models.TelusResponse;
using static ServiceAvailabilityAPI.Models.TelusResponse.AddressResponse;
using HttpMethod = System.Net.Http.HttpMethod;
using Location = EventBus.Messages.Events.NetworkIntelligenceApiV6Location;
#endregion

namespace EbondedCarrier.Services
{
    /// <summary>
    /// The EbondedCarrierService class provides functionality to query different carrier prequalification services using given input parameters,
    /// such as location, quote request location product ID, and product details. This class contains methods to query prequalification status
    /// for Comcast, Verizon, AT&amp;T, Spectrum, Brightspeed, Lumen, Frontier, and Windstream. It also includes helper methods to map input parameters
    /// and carrier responses to the required data structures.
    /// </summary>
    public class EbondedCarrierService
    {
        /// <summary>
        /// The logger used for logging events in the application.
        /// </summary>
        private readonly ILogger<EbondedCarrierService> _logger;

        /// <summary>
        /// The configuration settings for the server.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The repository that provides access to quote data.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// The repository that provides access to ebonded carrier data.
        /// </summary>
        private readonly EbondedCarrierRepository _ebondedCarrierRepository;

        /// <summary>
        /// The handlers for ebonded carrier events.
        /// </summary>
        private readonly EbondedCarrierHandlers _EbondedCarrierHandlers;

        /// <summary>
        /// The Pool for Spectrum load balancing, Spectrum can handle about 2 max concurrent requests
        /// </summary>
        private static SemaphoreSlim _spectrumPool = new SemaphoreSlim(2);

        /// <summary>
        /// The Pool for Comcast load balancing, Comcast can handle about 6 max concurrent requests
        /// </summary>
        private static SemaphoreSlim _comcastPool = new SemaphoreSlim(6);

        /// <summary>
        /// ATT Pool for Load Balancing
        /// </summary>
        private static SemaphoreSlim _attPool = new SemaphoreSlim(6);

        /// <summary>
        /// An instance of IMemoryCache used for caching data.
        /// </summary>
        private readonly IMemoryCache _memoryCache;

        /// <summary>
        /// Single request to get ATT Token and Cache it at a time
        /// </summary>
        private static SemaphoreSlim _attTokenCachePool = new SemaphoreSlim(1);

        /// <summary>
        /// Single request to get Lumen Token and Cache it at a time
        /// </summary>
        private static SemaphoreSlim _lumenTokenCachePool = new SemaphoreSlim(1);

        /// <summary>
        /// Windstream Pool for Load Balancing
        /// </summary>
        private static SemaphoreSlim _windstreamPool = new SemaphoreSlim(8);

        /// <summary>
        /// Lumen Pool for Load Balancing
        /// </summary>
        private static SemaphoreSlim _lumenBrightspeedPool = new SemaphoreSlim(8);

        /// <summary>
        /// Frontier Pool for Load Balancing
        /// </summary>
        private static SemaphoreSlim _frontierPool = new SemaphoreSlim(20);

        /// <summary>
        /// Verizon Pool for Load Balancing
        /// </summary>
        private static SemaphoreSlim _verizonPool = new SemaphoreSlim(5);

        /// <summary>
        /// Verizon V2 Pool for Load Balancing
        /// </summary>
        private static SemaphoreSlim _verizonV2Pool = new SemaphoreSlim(5);

        /// <summary>
        /// The configuration to connect to Redis
        /// </summary>
        private ConfigurationOptions redisConfig;

        /// <summary>
        /// Initializes a new instance of the <see cref="EbondedCarrierService"/> class.
        /// </summary>
        /// <param name="logger">The logger used for logging events in the application.</param>
        /// <param name="config">The configuration settings for the server.</param>
        /// <param name="quoteRepository">The repository that provides access to quote data.</param>
        /// <param name="ebondedCarrierRepository">The repository that provides access to ebonded carrier data.</param>
        /// <param name="ebondedCarrierHandlers">The handlers for ebonded carrier events.</param>
        /// <param name="memoryCache">The memory cache used for caching data.</param>
        /// <remarks>
        /// This constructor is used to inject dependencies into the <see cref="EbondedCarrierService"/> class.
        /// </remarks>
        public EbondedCarrierService(
            ILogger<EbondedCarrierService> logger,
            IOptionsMonitor<ServerConfiguration> config,
            QuoteRepository quoteRepository,
            EbondedCarrierRepository ebondedCarrierRepository,
            EbondedCarrierHandlers ebondedCarrierHandlers,
            IMemoryCache memoryCache
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _quoteRepository = quoteRepository;
            _ebondedCarrierRepository = ebondedCarrierRepository;
            _EbondedCarrierHandlers = ebondedCarrierHandlers;
            _memoryCache = memoryCache;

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
        }

        /// <summary>
        /// Gets the specific Carrier API Response from the Redis Cache
        /// </summary>
        /// <param name="database">The API (Database cache) to get from Redis</param>
        /// <param name="quoteRequestLocationProductId">The Quote Location Product ID</param>
        /// <param name="standardizedAddress">The Melissa Data Standardized Address</param>
        /// <returns>A string that is Empty if no Carrier Response, otherwise it will be the Carrier API Raw Response</returns>
        public string GetCarrierAPIResponse(
            RedisEnums.Databases database,
            int quoteRequestLocationProductId,
            StandardizedAddress standardizedAddress
        )
        {
            string cacheResponse = string.Empty;

            if (_config.RedisConfig.Enabled)
            {
                RedisModel redisModel = new RedisModel();
                var connectingSpan = APM.getChildSpan("RedisConnecting", "Redis");

                try
                {
                    _logger.LogInformation(
                        $"{database}: Connecting to Redis for {quoteRequestLocationProductId}"
                    );
                    ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(redisConfig);
                    redis.UseElasticApm();

                    if (redis.IsConnected)
                    {
                        _logger.LogInformation(
                            $"{database}: Connected to Redis for {quoteRequestLocationProductId}"
                        );
                        APM.endSpan(connectingSpan);
                        var windstreamCache = redis.GetDatabase(((int)database));
                        _logger.LogInformation(
                            $"{database}: Attempting to find in Redis Cache for: {quoteRequestLocationProductId}"
                        );
                        var redisValue = windstreamCache.StringGet(
                            redisModel.GetAddressHaskKey(standardizedAddress)
                        );

                        if (redisValue.HasValue)
                        {
                            _logger.LogInformation(
                                $"{database}: Redis Found Value in Cache for: {quoteRequestLocationProductId}"
                            );
                            cacheResponse = redisValue.ToString();
                        }
                        else
                        {
                            _logger.LogInformation(
                                $"{database}: Redis Failed to Find Value in Cache for: {quoteRequestLocationProductId}"
                            );
                        }

                        redis.Close();
                    }
                    else
                    {
                        _logger.LogInformation(
                            $"{database}: Failed to Connect to Redis for {quoteRequestLocationProductId}"
                        );
                        APM.endSpan(connectingSpan);
                    }
                }
                catch (Exception ex)
                {
                    APM.spanCaptureException(connectingSpan, ex);
                    cacheResponse = string.Empty;
                    _logger.LogError($"{database}: Error interacting with Redis: {ex.Message}");
                    APM.endSpan(connectingSpan);
                }
            }

            return cacheResponse;
        }

        #region ComastPrequal

        /// <summary>
        /// Queries Comcast for prequalification information based on the given EbondedCarrierEvent.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The IBBRequest object containing information required for querying Comcast prequalification.</param>
        /// <param name="sourceType">This is for determing the product.</param>
        /// <returns>
        /// A Task containing the EbondedCarrierResponse with prequalification information, if successful.
        /// If unsuccessful, the response will have a PrequalResponse of false and a Status of "failed".
        /// </returns>
        /// <exception cref="NullReferenceException">Thrown when a required field in the input object is null.</exception>
        /// <exception cref="Exception">Thrown when a general exception occurs during the process.</exception>
        public async Task<EbondedCarrierResponse> QueryComcastPrequal(
            IBBRequest ebondedCarrierEvent,
            string sourceType
        )
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation(
                    "EbondedCarrierService:QueryComcastPrequal {0}",
                    ebondedCarrierEvent
                );
                if (
                    ebondedCarrierEvent == null
                    || ebondedCarrierEvent.QuoteRequestLocationProductIds == null
                )
                {
                    _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED"
                    );
                    return dto;
                }

                StandardizedAddress standardizedAddress =
                    await _quoteRepository.GetStandardizedAddress(
                        ebondedCarrierEvent.QuoteRequestLocationProductIds.FirstOrDefault()
                    );
                dto = await QueryComcastPrequal(
                    standardizedAddress,
                    quoteRequestLocationProductId,
                    sourceType
                );
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (dc68d749-99e9-4d4c-bdeb-f3715c29e8e3) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (0ba3706d-9516-4ce2-abf2-4228e76f775c) Exception: {ex.Message}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }

        /// <summary>
        /// Queries Comcast for prequalification status of a location for a given quote request location product ID.
        /// </summary>
        /// <param name="standardizedAddress">The location object containing address information of the site.</param>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="sourceType">Source Type for determing product.</param>
        /// <param name="isCallFromController">Flag to save or not to the DB</param>
        /// <returns>
        /// A task representing the asynchronous operation, with a result of type EbondedCarrierResponse.
        /// The EbondedCarrierResponse object contains information about the prequalification status, request ID and prequalification response.
        /// </returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the operation.</exception>
        /// <exception cref="Exception">Thrown when all retry attempts fail or an unexpected exception occurs.</exception>
        public async Task<EbondedCarrierResponse> QueryComcastPrequal(
            StandardizedAddress standardizedAddress,
            int quoteRequestLocationProductId,
            string sourceType,
            bool isCallFromController = false
        )
        {
            EbondedCarrierResponse dto = null;
            ISpan childSpan = APM.getChildSpan("Comcast", "EbondedCarrier");

            _logger.LogInformation(
                "EbondedCarrierService:QueryComcastPrequal - " + quoteRequestLocationProductId
            );            

            try
            {
                int requestId = 0;
                // Update status: PendingDirectCarrier
                if (!isCallFromController)
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.PendingDirectCarrier.ToString()
                    );

                    requestId = await _quoteRepository.SaveQueryRequest(
                        Convert.ToInt32(Domain.Model.ServiceRequestType.NationalAccountPrequal),
                        quoteRequestLocationProductId
                    );
                }

                string cachedComcastResponse = GetCarrierAPIResponse(
                    RedisEnums.Databases.COMCAST,
                    quoteRequestLocationProductId,
                    standardizedAddress
                );
                PrequalifyOrderResponseType result = null;
                var soapInspector = new SoapInspectorBehavior();

                if (!string.IsNullOrEmpty(cachedComcastResponse))
                {
                    result = DeserializePrequalifyOrderResponseType(cachedComcastResponse);
                    _logger.LogInformation(
                        $"Comcast Cached Response exists for QuoteRequestLocationProductId's location - [{quoteRequestLocationProductId}]."
                    );
                }              

                if (string.IsNullOrEmpty(cachedComcastResponse))
                {
                    if (_config.ComcastAPIConfig.Enabled == false)
                    {
                        throw new Exception("API is disabled.");
                    }

                    await _comcastPool.WaitAsync();
                    PrequalifyOrderRequestType comcastRequest = new PrequalifyOrderRequestType();

                    // Add AuthToken and URL
                    comcastRequest.authToken = _config.ComcastAPIConfig.AuthToken;

                    // Add Location to Request
                    comcastRequest.siteDetails = new SiteDetails();

                    comcastRequest.siteDetails.address1 = standardizedAddress.Address1;
                    comcastRequest.siteDetails.address2 = standardizedAddress.Address2;
                    comcastRequest.siteDetails.city = standardizedAddress.City;
                    comcastRequest.siteDetails.state = standardizedAddress.State;
                    comcastRequest.siteDetails.zipCode = standardizedAddress.ZipCode;

                    var binding = new BasicHttpsBinding();
                    binding.ReceiveTimeout = TimeSpan.FromSeconds(60); // Increase timeout if needed
                    binding.SendTimeout = TimeSpan.FromSeconds(60); // Increase timeout if needed
                    var endpoint = new EndpointAddress(new Uri(_config.ComcastAPIConfig.ApiUrl));
                    dynamic channelFactory = new ChannelFactory<NAPServicePort>(binding, endpoint);
                    channelFactory.Endpoint.EndpointBehaviors.Add(soapInspector);
                    var serviceClient = channelFactory.CreateChannel();

                    // Implement retry logic
                    int maxRetries = 5;
                    int retryCount = 0;
                    bool success = false;

                    while (!success && retryCount < maxRetries)
                    {
                        try
                        {
                            result = await serviceClient.prequalifyOrderAsync(comcastRequest);
                            success = true;
                        }
                        catch (Exception ex)
                            when (ex is TimeoutException || ex is CommunicationException)
                        {
                            _logger.LogWarning(
                                $"{LoggingUtils.GetCallerName()}: Retry attempt for quoteRequestLocationProductId {quoteRequestLocationProductId}, count: {retryCount + 1}: {ex.Message}"
                            );
                            retryCount++;
                            if (retryCount >= maxRetries)
                            {
                                throw new Exception(
                                    $"All {maxRetries} retry attempts failed for quoteRequestLocationProductId {quoteRequestLocationProductId}. Last exception message: {ex.Message}"
                                );
                            }

                            Thread.Sleep(1500);
                        }
                    }

                    channelFactory.Close();
                }

                _logger.LogInformation(
                    "EbondedCarrierService:QueryComcastPrequal -  Response for QuoteRequestLocationProductId - "
                        + quoteRequestLocationProductId
                        + " recieved from "
                        + (string.IsNullOrEmpty(cachedComcastResponse) ? "API" : "Cache(database)")
                        + " - "
                        + Serializer.SerializeToXmlString(result)
                );

                // Save Comcast Response
                if (
                    !isCallFromController &&
                    await _ebondedCarrierRepository.SaveComcastRepsonse(
                        ComcastResponseMapper(
                            result,
                            requestId,
                            quoteRequestLocationProductId,
                            sourceType
                        )
                    )
                )
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = JsonConvert.SerializeObject(result).ToString();
                    if (
                        comcastMappedStatus(
                            result.orderDetails.siteDetails.prequalResults,
                            sourceType
                        ) == "Passed"
                    )
                    {
                        dto.Status = "success";
                        if (string.IsNullOrEmpty(cachedComcastResponse))
                        {
                            _ebondedCarrierRepository.SaveApiResponseToCache(
                                quoteRequestLocationProductId,
                                soapInspector.soapRequestForCache.Replace(
                                    _config.ComcastAPIConfig.AuthToken,
                                    "XXX"
                                ),
                                soapInspector.rawSoapResponseXml.Replace(
                                    "<?xml version=\"1.0\" encoding=\"utf-16\"?>",
                                    ""
                                ),
                                "Comcast",
                                standardizedAddress
                            );
                        }
                    }
                    else
                    {
                        dto.Status = "failed Carrier";
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            quoteRequestLocationProductId,
                            QuoteDetailStatus.FootprintFailed.ToString()
                        );
                    }
                }
                else if (isCallFromController)
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = JsonConvert.SerializeObject(result).ToString();
                }
                else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                }

                PrequalifyOrderResponseType DeserializePrequalifyOrderResponseType(string xml)
                {
                    if (string.IsNullOrWhiteSpace(xml))
                        throw new ArgumentNullException(nameof(xml));

                    XNamespace ns1 = "http://xml.comcast.com/nationalaccountsportal/types";
                    var elt = XDocument
                        .Parse(xml)
                        .Descendants(ns1 + "orderDetails")
                        .FirstOrDefault();

                    var res = new PrequalifyOrderResponseType();
                    if (elt != null)
                        using (var rdr = elt.CreateReader())
                            res.orderDetails = (OrderDetails)
                                new XmlSerializer(
                                    typeof(OrderDetails),
                                    new XmlRootAttribute("orderDetails")
                                    {
                                        Namespace = ns1.NamespaceName,
                                        IsNullable = true,
                                    }
                                ).Deserialize(rdr);

                    return res;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1628eee5-c656-4ca1-b00b-7a8bf922b0e8) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                // Update status: FootprintFailed
                if (!isCallFromController)
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                        ebondedCarrierFailed: true,
                        ebondedCarrierFailedVendorName: "Comcast"
                    );
                }
                
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (97e75520-eef0-484a-9d54-fbe075072996) Exception: {ex.Message}"
                );

                // Update status: FootprintFailed
                if (!isCallFromController)
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                        ebondedCarrierFailed: true,
                        ebondedCarrierFailedVendorName: "Comcast"
                    );
                }
                
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);
            }
            finally
            {
                _logger.LogInformation(
                    $"BroadbandServiceConsumer.Consume Comcast call was result: {dto.Status}"
                );

                _comcastPool.Release();
                APM.endSpan(childSpan);
            }

            return dto;
        }
        #endregion
        #region VerizonPrequal

        /// <summary>
        /// Queries Verizon Prequalification status for a given ConnectedToFiberBroadbandEvent object.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The ConnectedToFiberBroadbandEvent object containing location and product information.</param>
        /// <param name="standardizedAddress">The address to query</param>
        /// <returns>A Task that represents the asynchronous operation, with an EbondedCarrierResponse object containing the prequalification status and additional information.</returns>
        /// <exception cref="NullReferenceException">Thrown when required properties in the ConnectedToFiberBroadbandEvent object are null or missing.</exception>
        /// <exception cref="Exception">Thrown when an unspecified error occurs during the processing of the request.</exception>
        public async Task<EbondedCarrierResponse> QueryVerzionPrequal(
            ConnectedToFiberBroadbandEvent ebondedCarrierEvent
        )
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation(
                    "EbondedCarrierService:QueryVerzionPrequal {0}",
                    ebondedCarrierEvent
                );
                if (
                    ebondedCarrierEvent == null
                    || ebondedCarrierEvent.QuoteRequestLocationProductIds == null
                )
                {
                    _logger.LogInformation("EbondedCarrierService:QueryVerzionPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED"
                    );
                    return dto;
                }

                StandardizedAddress standardizedAddress =
                    await _quoteRepository.GetStandardizedAddress(
                        ebondedCarrierEvent.QuoteRequestLocationProductIds.FirstOrDefault()
                    );

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[
                    0
                ];

                dto = await QueryVerizonPrequal(standardizedAddress, quoteRequestLocationProductId);
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (9ea06876-02c7-4d70-b339-3f4a3a576cd8) Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (c042c56e-df12-4e35-afa7-610938f687c1) Exception: {ex.Message}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }

        /// <summary>
        /// Queries Verizon Prequalification API for a given location and quote request location product ID.
        /// </summary>
        /// <param name="standardizedAddress">The location object containing address information for the prequalification request.</param>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID associated with the prequalification request.</param>
        /// <returns>A task representing the asynchronous operation, with a result containing the EbondedCarrierResponse object.</returns>
        public async Task<EbondedCarrierResponse> QueryVerizonPrequal(
            StandardizedAddress standardizedAddress,
            int quoteRequestLocationProductId
        )
        {
            await _verizonPool.WaitAsync();

            EbondedCarrierResponse dto = null;
            ISpan childSpan = APM.getChildSpan("Verizon", "EbondedCarrier");

            //Results tables
            DataTable verizonResponse = _ebondedCarrierRepository.VerizonReponse();
            DataTable alternateAddressIn = _ebondedCarrierRepository.AlternateAddress();
            DataTable alternateAddressOut = _ebondedCarrierRepository.AlternateAddress();

            _logger.LogInformation(
                "EbondedCarrierService:QueryVerizonPrequal - {0}",
                quoteRequestLocationProductId
            );

            try
            {
                if (_config.VerizonAPIConfig.Enabled == false)
                {
                    throw new Exception("API is disabled.");
                }

                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.PendingDirectCarrier.ToString()
                );

                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.VerizonPrequal),
                    quoteRequestLocationProductId
                );

                EbondedCarrierRequest.Verizon.PrequalRequest verizonPrequalRequest =
                    new EbondedCarrierRequest.Verizon.PrequalRequest();

                //map verizon request
                verizonPrequalRequest = await VerizonRequestMapper(
                    standardizedAddress,
                    quoteRequestLocationProductId
                );

                X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadOnly);
                X509Certificate2 cert = null;
                X509Certificate2Collection certCollection = store.Certificates.Find(
                    X509FindType.FindBySubjectName,
                    _config.VerizonAPIConfig.CertName,
                    true
                );
                store.Close();

                if (certCollection.Count > 0)
                {
                    cert = certCollection[0];
                }
                else
                {
                    throw new Exception(
                        $"The Verizon Certificate was not found: {_config.VerizonAPIConfig.CertName}"
                    );
                }

                var handler = new HttpClientHandler();
                handler.ClientCertificates.Add(cert);
                string apiResult = "";

                //Call Verizon API
                var client = new HttpClient(handler);

                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                var verizonRequest = new HttpRequestMessage
                {
                    Method = HttpMethod.Post,
                    RequestUri = new Uri(_config.VerizonAPIConfig.APIUrl),
                    Headers =
                    {
                        { "authType", _config.VerizonAPIConfig.authType },
                        { "apiKey", _config.VerizonAPIConfig.apiKey },
                    },
                    Content = new StringContent(
                        JsonConvert.SerializeObject(verizonPrequalRequest),
                        Encoding.UTF8,
                        "application/json"
                    ),
                };

                verizonRequest.Content.Headers.ContentType = new MediaTypeHeaderValue(
                    "application/json"
                );

                HttpResponseMessage apiResponse;

                bool isSuccess = false;
                int retryAttempt = 0;

                while (!isSuccess && retryAttempt < 5)
                {
                    retryAttempt++;
                    apiResponse = await client.SendAsync(verizonRequest);

                    if (
                        apiResponse.StatusCode == HttpStatusCode.OK
                        || apiResponse.StatusCode == HttpStatusCode.BadRequest
                    )
                    {
                        _logger.LogInformation(
                            $"{LoggingUtils.GetCallerName()}: Verizon Request was Successful"
                        );
                        isSuccess = true;
                        apiResult = await apiResponse.Content.ReadAsStringAsync();
                        break;
                    }
                    else
                    {
                        verizonRequest = new HttpRequestMessage
                        {
                            Method = HttpMethod.Post,
                            RequestUri = new Uri(_config.VerizonAPIConfig.APIUrl),
                            Headers =
                            {
                                { "authType", _config.VerizonAPIConfig.authType },
                                { "apiKey", _config.VerizonAPIConfig.apiKey },
                            },
                            Content = new StringContent(
                                JsonConvert.SerializeObject(verizonPrequalRequest),
                                Encoding.UTF8,
                                "application/json"
                            ),
                        };

                        verizonRequest.Content.Headers.ContentType = new MediaTypeHeaderValue(
                            "application/json"
                        );

                        _logger.LogInformation(
                            $"{LoggingUtils.GetCallerName()}: Sleeping for {5000}ms to Query Verizon Again"
                        );

                        Thread.Sleep(5000);

                        _logger.LogInformation(
                            $"{LoggingUtils.GetCallerName()}: Verizon Retry Attempt #: {retryAttempt}"
                        );
                    }
                }

                if (isSuccess && HelperClass.IsValidJson(apiResult))
                {
                    VerizonResponse.ResponseObject result =
                        JsonConvert.DeserializeObject<VerizonResponse.ResponseObject>(apiResult);
                    verizonResponse = VerizonResponseMapper(
                        result,
                        requestId,
                        quoteRequestLocationProductId,
                        alternateAddressIn,
                        out alternateAddressOut
                    );

                    if (result.exactMatchAddressIndicator == "No")
                    {
                        System.Threading.Thread.Sleep(350);
                        verizonPrequalRequest = VerizonAutoAddressMapper(
                            result,
                            quoteRequestLocationProductId,
                            standardizedAddress
                        );
                        handler = new HttpClientHandler();
                        handler.ClientCertificates.Add(cert);

                        // Call Verizon API
                        client = new HttpClient(handler);

                        ServicePointManager.Expect100Continue = true;
                        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                        verizonRequest = new HttpRequestMessage
                        {
                            Method = HttpMethod.Post,
                            RequestUri = new Uri(_config.VerizonAPIConfig.APIUrl),
                            Headers =
                            {
                                { "authType", _config.VerizonAPIConfig.authType },
                                { "apiKey", _config.VerizonAPIConfig.apiKey },
                            },
                            Content = new StringContent(
                                JsonConvert.SerializeObject(verizonPrequalRequest),
                                Encoding.UTF8,
                                "application/json"
                            ),
                        };

                        verizonRequest.Content.Headers.ContentType = new MediaTypeHeaderValue(
                            "application/json"
                        );

                        isSuccess = false;
                        retryAttempt = 0;

                        while (!isSuccess && retryAttempt < 5)
                        {
                            retryAttempt++;
                            apiResponse = await client.SendAsync(verizonRequest);

                            if (
                                apiResponse.StatusCode == HttpStatusCode.OK
                                || apiResponse.StatusCode == HttpStatusCode.BadRequest
                            )
                            {
                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()}: Verizon Request was Successful"
                                );

                                isSuccess = true;
                                apiResult = await apiResponse.Content.ReadAsStringAsync();
                                break;
                            }
                            else
                            {
                                verizonRequest = new HttpRequestMessage
                                {
                                    Method = HttpMethod.Post,
                                    RequestUri = new Uri(_config.VerizonAPIConfig.APIUrl),
                                    Headers =
                                    {
                                        { "authType", _config.VerizonAPIConfig.authType },
                                        { "apiKey", _config.VerizonAPIConfig.apiKey },
                                    },
                                    Content = new StringContent(
                                        JsonConvert.SerializeObject(verizonPrequalRequest),
                                        Encoding.UTF8,
                                        "application/json"
                                    ),
                                };

                                verizonRequest.Content.Headers.ContentType =
                                    new MediaTypeHeaderValue("application/json");

                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()}: Sleeping for {5000}ms to Query Verizon Again"
                                );

                                Thread.Sleep(5000);

                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()}: Verizon Retry Attempt #: {retryAttempt}"
                                );
                            }
                        }

                        string jsonRequest = JsonConvert.SerializeObject(
                            verizonPrequalRequest,
                            new JsonSerializerSettings
                            {
                                NullValueHandling = NullValueHandling.Ignore,
                            }
                        );

                        //used for debugging
                        _logger.LogInformation(
                            "EbondedCarrierService:QueryVerizonPrequal - Request of QuoteRequestLocationProductId - "
                                + quoteRequestLocationProductId
                                + " - "
                                + jsonRequest
                        );

                        _logger.LogInformation(
                            "EbondedCarrierService:QueryVerizonPrequal - Response of QuoteRequestLocationProductId - "
                                + quoteRequestLocationProductId
                                + " - "
                                + apiResult
                        );

                        if (isSuccess && HelperClass.IsValidJson(apiResult))
                        {
                            result = JsonConvert.DeserializeObject<VerizonResponse.ResponseObject>(
                                apiResult
                            );
                            alternateAddressIn.Merge(alternateAddressOut);
                            verizonResponse = _ebondedCarrierRepository.VerizonReponse();
                            verizonResponse = VerizonResponseMapper(
                                result,
                                requestId,
                                quoteRequestLocationProductId,
                                alternateAddressIn,
                                out alternateAddressOut
                            );
                        }
                    }

                    //Save Verizon Response
                    if (
                        await _ebondedCarrierRepository.SaveVerizonReponse(
                            verizonResponse,
                            alternateAddressOut
                        )
                    )
                    {
                        dto = new();
                        //dto.QuoteRequestId = requestId;
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = apiResult;
                        dto.Status = "success";
                    }
                    else
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.Status = "failed";
                        dto.PrequalResponse = apiResult;
                        return dto;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (bbc397db-55f4-4a21-8ed2-269afe2ffa17) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Verizon"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (eb97ba59-d7e5-4e4f-8a53-55b3496ed5a6) Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Verizon"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            finally
            {
                APM.endSpan(childSpan);
                _verizonPool.Release();
            }
            return dto;
        }

        /// <summary>
        /// Queries Verizon V2 POQ API for a given location and quote request location product ID.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID associated with the prequalification request.</param>
        /// <param name="standardizedAddress">The Melissa Data Standardized Address</param>
        /// <param name="isCallFromController">Optional Param for DEVs to Skip certin DB Saves</param>
        /// <returns>A task representing the asynchronous operation, with a result containing the EbondedCarrierResponse object.</returns>
        public async Task<EbondedCarrierResponse> QueryVerizonV2Prequal(
            int quoteRequestLocationProductId,
            StandardizedAddress standardizedAddress,
            bool isCallFromController = false
        )
        {
            EbondedCarrierResponse dto = null;
            ISpan childSpan = APM.getChildSpan("VerizonV2", "EbondedCarrier");

            //Results tables
            DataTable alternateAddressIn = _ebondedCarrierRepository.AlternateAddress();
            DataTable alternateAddressOut = _ebondedCarrierRepository.AlternateAddress();

            _logger.LogInformation(
                "EbondedCarrierService:QueryVerizonV2Prequal - {0}",
                quoteRequestLocationProductId
            );

            try
            {
                //Update status: PendingDirectCarrier
                if (isCallFromController == false)
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteRequestLocationProductId,
                        QuoteDetailStatus.PendingDirectCarrier.ToString()
                    );
                }

                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.VerizonPrequal),
                    quoteRequestLocationProductId
                );

                string apiResult = string.Empty;
                var requestForLogging = string.Empty;
                bool isSuccess = false;
                VerizonV2Response result = null;
                string cachedVerizonV2Response = GetCarrierAPIResponse(
                    RedisEnums.Databases.VERIZONV2,
                    quoteRequestLocationProductId,
                    standardizedAddress
                );

                if (isCallFromController == false && !string.IsNullOrEmpty(cachedVerizonV2Response))
                {
                    apiResult = cachedVerizonV2Response;
                    isSuccess = true;
                    _logger.LogInformation(
                        $"VerizonV2 Cached Response exists for QuoteRequestLocationProductId's location - [{quoteRequestLocationProductId}]."
                    );
                }

                if (string.IsNullOrEmpty(cachedVerizonV2Response))
                {
                    if (_config.VerizonV2APIConfig.Enabled == false)
                    {
                        throw new Exception("API is disabled.");
                    }

                    await _verizonV2Pool.WaitAsync();
                    Verizon.V2PrequalRequest verizonPrequalRequest = new Verizon.V2PrequalRequest();
                    Verizon.V2AddressInput initialAddressRequest;

                    //map verizon request
                    (verizonPrequalRequest, initialAddressRequest) = await VerizonV2RequestMapper(
                        requestId,
                        quoteRequestLocationProductId,
                        standardizedAddress
                    );

                    X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                    store.Open(OpenFlags.ReadOnly);
                    X509Certificate2 cert = null;
                    X509Certificate2Collection certCollection = store.Certificates.Find(
                        X509FindType.FindBySubjectName,
                        _config.VerizonV2APIConfig.CertName,
                        true
                    );
                    store.Close();

                    if (certCollection.Count > 0)
                    {
                        cert = certCollection[0];
                    }
                    else
                    {
                        throw new Exception(
                            $"The Verizon V2 POQ Certificate was not found: {_config.VerizonV2APIConfig.CertName}"
                        );
                    }

                    var handler = new HttpClientHandler();
                    handler.ClientCertificates.Add(cert);

                    //Call Verizon API
                    var client = new HttpClient(handler);

                    ServicePointManager.Expect100Continue = true;
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    _logger.LogInformation(
                        $"Verizon V2 POQ Request: \n{JsonConvert.SerializeObject(verizonPrequalRequest)}"
                    );
                    var verizonRequest = new HttpRequestMessage
                    {
                        Method = HttpMethod.Post,
                        RequestUri = new Uri(_config.VerizonV2APIConfig.APIUrl),
                        Headers =
                        {
                            { "authType", _config.VerizonV2APIConfig.authType },
                            { "apiKey", _config.VerizonV2APIConfig.apiKey },
                        },
                        Content = new StringContent(
                            JsonConvert.SerializeObject(verizonPrequalRequest),
                            Encoding.UTF8,
                            "application/json"
                        ),
                    };

                    requestForLogging = JsonConvert.SerializeObject(verizonPrequalRequest);

                    verizonRequest.Content.Headers.ContentType = new MediaTypeHeaderValue(
                        "application/json"
                    );

                    HttpResponseMessage apiResponse;

                    int retryAttempt = 0;

                    while (!isSuccess && retryAttempt < 5)
                    {
                        retryAttempt++;
                        apiResponse = await client.SendAsync(verizonRequest);

                        _logger.LogInformation(
                            $"{LoggingUtils.GetCallerName()} V2 POQ API Response | Request ID: [{requestId}] | QLP ID: [{quoteRequestLocationProductId}]  | Status Code: [{apiResponse.StatusCode}]"
                        );

                        if (
                            apiResponse.StatusCode == HttpStatusCode.OK
                            || apiResponse.StatusCode == HttpStatusCode.BadRequest
                        )
                        {
                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()}: Verizon V2 POQ Request was Successful"
                            );
                            isSuccess = true;
                            apiResult = await apiResponse.Content.ReadAsStringAsync();
                            if (apiResponse.StatusCode == HttpStatusCode.OK)
                            {
                                requestForLogging = JsonConvert.SerializeObject(
                                    verizonPrequalRequest
                                );
                            }
                            break;
                        }
                        else
                        {
                            verizonRequest = new HttpRequestMessage
                            {
                                Method = HttpMethod.Post,
                                RequestUri = new Uri(_config.VerizonV2APIConfig.APIUrl),
                                Headers =
                                {
                                    { "authType", _config.VerizonV2APIConfig.authType },
                                    { "apiKey", _config.VerizonV2APIConfig.apiKey },
                                },
                                Content = new StringContent(
                                    JsonConvert.SerializeObject(verizonPrequalRequest),
                                    Encoding.UTF8,
                                    "application/json"
                                ),
                            };

                            verizonRequest.Content.Headers.ContentType = new MediaTypeHeaderValue(
                                "application/json"
                            );

                            requestForLogging = JsonConvert.SerializeObject(verizonPrequalRequest);

                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()}: Sleeping for {5000}ms to Query Verizon V2 POQ Again"
                            );

                            Thread.Sleep(5000);

                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()}: Verizon V2 POQ Retry Attempt #: {retryAttempt}"
                            );
                        }
                    }

                    if (isSuccess && HelperClass.IsValidJson(apiResult))
                    {
                        result = JsonConvert.DeserializeObject<VerizonV2Response>(apiResult);

                        var firstProductQualItem =
                            result.productOfferingQualificationItem.FirstOrDefault();

                        if (
                            StringHelper.CompareString(
                                result.qualificationResult,
                                "qualified",
                                StringHelper.ComparisonType.Equals
                            )
                            && firstProductQualItem != null
                            && StringHelper.CompareString(
                                firstProductQualItem.qualificationItemResult,
                                "qualified",
                                StringHelper.ComparisonType.Equals
                            )
                            && firstProductQualItem.product.productCharacteristic?.Count > 0
                        )
                        {
                            // Qualified Address on First Request
                        }
                        else
                        {
                            if (
                                firstProductQualItem != null
                                && firstProductQualItem?.eligibilityUnavailabilityReason != null
                            )
                            {
                                var unavailabilityReason =
                                    firstProductQualItem.eligibilityUnavailabilityReason.FirstOrDefault();

                                if (
                                    unavailabilityReason != null
                                    && (
                                        StringHelper.CompareString(
                                            unavailabilityReason.label,
                                            "Close Match Address Found",
                                            StringHelper.ComparisonType.Contains
                                        )
                                        || StringHelper.CompareString(
                                            unavailabilityReason.label,
                                            "Range Address Found",
                                            StringHelper.ComparisonType.Contains
                                        )
                                    )
                                    && firstProductQualItem.product.place?.Count > 0
                                )
                                {
                                    // Verizon API Bug: Filter only on installationAddress for now, to remove lecAddress. Verizon to fix this bug in the future.
                                    firstProductQualItem.product.place = firstProductQualItem
                                        .product.place.Where(place =>
                                            StringHelper.CompareString(
                                                place.role,
                                                "installationAddress",
                                                StringHelper.ComparisonType.Equals
                                            )
                                        )
                                        .ToList();

                                    if (
                                        firstProductQualItem.product.place.Count > 0
                                        && firstProductQualItem.product.place[0].geographicAddress
                                            != null
                                    )
                                    {
                                        VerizonV2AltAddressMapper(
                                            requestId,
                                            quoteRequestLocationProductId,
                                            firstProductQualItem.product.place[0].geographicAddress,
                                            out alternateAddressIn
                                        );
                                    }

                                    Verizon.V2PrequalRequest verizonRequestClosestMatch =
                                        new Verizon.V2PrequalRequest();
                                    Verizon.V2AddressInput secondAddressRequest;
                                    (verizonRequestClosestMatch, secondAddressRequest) =
                                        await VerizonV2RequestMapper(
                                            requestId,
                                            quoteRequestLocationProductId,
                                            standardizedAddress,
                                            true,
                                            firstProductQualItem.product.place[0],
                                            initialAddressRequest
                                        );

                                    isSuccess = false;
                                    retryAttempt = 0;
                                    _logger.LogInformation(
                                        $"Verizon V2 POQ Request Closest Match: \n{JsonConvert.SerializeObject(verizonRequestClosestMatch)}"
                                    );
                                    verizonRequest = new HttpRequestMessage
                                    {
                                        Method = HttpMethod.Post,
                                        RequestUri = new Uri(_config.VerizonV2APIConfig.APIUrl),
                                        Headers =
                                        {
                                            { "authType", _config.VerizonV2APIConfig.authType },
                                            { "apiKey", _config.VerizonV2APIConfig.apiKey },
                                        },
                                        Content = new StringContent(
                                            JsonConvert.SerializeObject(verizonRequestClosestMatch),
                                            Encoding.UTF8,
                                            "application/json"
                                        ),
                                    };

                                    requestForLogging = JsonConvert.SerializeObject(
                                        verizonRequestClosestMatch
                                    );

                                    verizonRequest.Content.Headers.ContentType =
                                        new MediaTypeHeaderValue("application/json");

                                    while (!isSuccess && retryAttempt < 5)
                                    {
                                        retryAttempt++;
                                        apiResponse = await client.SendAsync(verizonRequest);

                                        _logger.LogInformation(
                                            $"{LoggingUtils.GetCallerName()} V2 POQ API Response | Request ID: [{requestId}] | QLP ID: [{quoteRequestLocationProductId}]  | Status Code: [{apiResponse.StatusCode}]"
                                        );

                                        if (
                                            apiResponse.StatusCode == HttpStatusCode.OK
                                            || apiResponse.StatusCode == HttpStatusCode.BadRequest
                                        )
                                        {
                                            _logger.LogInformation(
                                                $"{LoggingUtils.GetCallerName()}: Verizon V2 POQ Request was Successful"
                                            );
                                            isSuccess = true;
                                            apiResult =
                                                await apiResponse.Content.ReadAsStringAsync();
                                            break;
                                        }
                                        else
                                        {
                                            verizonRequest = new HttpRequestMessage
                                            {
                                                Method = HttpMethod.Post,
                                                RequestUri = new Uri(
                                                    _config.VerizonV2APIConfig.APIUrl
                                                ),
                                                Headers =
                                                {
                                                    {
                                                        "authType",
                                                        _config.VerizonV2APIConfig.authType
                                                    },
                                                    { "apiKey", _config.VerizonV2APIConfig.apiKey },
                                                },
                                                Content = new StringContent(
                                                    JsonConvert.SerializeObject(
                                                        verizonRequestClosestMatch
                                                    ),
                                                    Encoding.UTF8,
                                                    "application/json"
                                                ),
                                            };

                                            verizonRequest.Content.Headers.ContentType =
                                                new MediaTypeHeaderValue("application/json");

                                            _logger.LogInformation(
                                                $"{LoggingUtils.GetCallerName()}: Sleeping for {5000}ms to Query Verizon V2 POQ Again"
                                            );

                                            Thread.Sleep(5000);

                                            _logger.LogInformation(
                                                $"{LoggingUtils.GetCallerName()}: Verizon V2 POQ Retry Attempt #: {retryAttempt}"
                                            );
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                _logger.LogInformation(
                    "EbondedCarrierService:QueryVerizonV2Prequal -  Response for QuoteRequestLocationProductId - "
                        + quoteRequestLocationProductId
                        + " recieved from "
                        + (
                            string.IsNullOrEmpty(cachedVerizonV2Response)
                                ? "API"
                                : "Cache(database)"
                        )
                        + " - "
                        + apiResult
                );

                DataTable verizonMappedDataTable = null;
                bool saveResponseToCache = false;

                if (isSuccess && HelperClass.IsValidJson(apiResult))
                {
                    result = JsonConvert.DeserializeObject<VerizonV2Response>(apiResult);
                    verizonMappedDataTable = VerizonV2ResponseMapper(
                        result,
                        requestId,
                        quoteRequestLocationProductId,
                        alternateAddressIn,
                        out alternateAddressOut,
                        out saveResponseToCache
                    );
                }

                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.RequestId = requestId;
                dto.PrequalResponse = result;

                //Save Verizon Response
                if (
                    isCallFromController == false
                    && isSuccess
                    && await _ebondedCarrierRepository.SaveVerizonReponse(
                        verizonMappedDataTable,
                        alternateAddressOut,
                        v2Api: true
                    )
                )
                {
                    dto.Status = "success";
                    if (string.IsNullOrEmpty(cachedVerizonV2Response) && saveResponseToCache)
                    {
                        _ebondedCarrierRepository.SaveApiResponseToCache(
                            quoteRequestLocationProductId,
                            requestForLogging,
                            apiResult,
                            "VerizonV2",
                            standardizedAddress
                        );
                    }
                }
                else
                {
                    dto.Status = "failed";
                    throw new Exception(message: "VerizonV2 API call failed.");
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (bf293fde-536c-4daa-8fdc-92b4256f6326) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Verizon"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (add19401-2ea5-4178-b9fe-c580efbd8bf8) Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Verizon"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            finally
            {
                APM.endSpan(childSpan);
                _verizonV2Pool.Release();
            }
            return dto;
        }

        #endregion
        #region AttPrequal

        /// <summary>
        /// Queries AT&amp;T prequalification status for a given ConnectedToFiberBroadbandEvent object.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The ConnectedToFiberBroadbandEvent object containing information about the location and product IDs for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification status, quote request location product ID, and any error messages if applicable.</returns>
        /// <exception cref="NullReferenceException">Thrown when a required property of the ConnectedToFiberBroadbandEvent object is null.</exception>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during the prequalification query.</exception>
        public async Task<EbondedCarrierResponse> QueryATTPrequal(
            ConnectedToFiberBroadbandEvent ebondedCarrierEvent
        )
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation(
                    "EbondedCarrierService:QueryATTPrequal {0}",
                    ebondedCarrierEvent
                );
                if (
                    ebondedCarrierEvent == null
                    || ebondedCarrierEvent.QuoteRequestLocationProductIds == null
                )
                {
                    _logger.LogInformation("EbondedCarrierService:QueryATTPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED"
                    );
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[
                    0
                ];

                dto = await QueryATTPrequal(
                    ebondedCarrierEvent.Locations,
                    quoteRequestLocationProductId
                );
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (b3acbbbd-aa70-4979-9280-f5ec6971ea28) Null Reference Exception: {ex.Message} | {ex.StackTrace}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (b78a0b4a-4b1f-498d-be37-5116d4c9d3ad) Exception: {ex.Message}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }

        /// <summary>
        /// Gets the ATT Token from the Memory Cache if it is cached, if not it will restrict 1 thread to get a new ATT Token and Cache the result
        /// </summary>
        /// <returns>Access Token</returns>
        public async Task<AccessToken> GetATTToken(bool clearCache = false)
        {
            AccessToken returnToken = new AccessToken();

            if (clearCache)
            {
                _memoryCache.Remove(TokenCacheKeys.ATT);
            }

            if (!_memoryCache.TryGetValue(TokenCacheKeys.ATT, out returnToken))
            {
                await _attTokenCachePool.WaitAsync();

                try
                {
                    _logger.LogInformation("Getting New ATT Token");

                    AccessToken access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(
                        _config.AttAPIConfig.TokenUrl,
                        _config.AttAPIConfig.ClientId,
                        _config.AttAPIConfig.ClientSecret,
                        _config.AttAPIConfig.Scope,
                        _config.AttAPIConfig.GrantType
                    );

                    if (!string.IsNullOrEmpty(access_token.token))
                    {
                        returnToken = access_token;
                        _logger.LogInformation("Got Valid ATT Token");

                        if (
                            !string.IsNullOrEmpty(access_token.expires_in)
                            && int.TryParse(access_token.expires_in, out int expiresInSeconds)
                        )
                        {
                            _logger.LogInformation(
                                $"ATT Token Expires in Seconds: {expiresInSeconds}"
                            );
                            if (expiresInSeconds > 1)
                            {
                                var cacheOptions =
                                    new MemoryCacheEntryOptions().SetSlidingExpiration(
                                        TimeSpan.FromSeconds(expiresInSeconds - 1)
                                    );

                                _memoryCache.Set(TokenCacheKeys.ATT, returnToken, cacheOptions);
                                _logger.LogInformation("ATT Token Cached");
                            }
                        }
                    }
                    else
                    {
                        _logger.LogInformation("Empty ATT Access Token");
                    }
                }
                finally
                {
                    _attTokenCachePool.Release();
                }
            }
            else
            {
                _logger.LogInformation("Got ATT Token from Cache");
            }

            return returnToken;
        }

        /// <summary>
        /// Gets the Lumen Token from the Memory Cache if it is cached, if not it will restrict 1 thread to get a new Lumen Token and Cache the result
        /// </summary>
        /// <returns>Access Token</returns>
        public async Task<AccessToken> GetLumenToken(bool clearCache = false)
        {
            AccessToken returnToken = new AccessToken();

            if (clearCache)
            {
                _memoryCache.Remove(TokenCacheKeys.Lumen);
            }

            if (!_memoryCache.TryGetValue(TokenCacheKeys.Lumen, out returnToken))
            {
                await _lumenTokenCachePool.WaitAsync();

                try
                {
                    _logger.LogInformation("Getting New Lumen Token");

                    AccessToken access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(
                        _config.LumenAPIConfig.TokenUrl,
                        _config.LumenAPIConfig.ClientId,
                        _config.LumenAPIConfig.ClientSecret,
                        "",
                        _config.LumenAPIConfig.GrantType
                    );

                    if (!string.IsNullOrEmpty(access_token.token))
                    {
                        returnToken = access_token;
                        _logger.LogInformation("Got Valid Lumen Token");

                        if (
                            !string.IsNullOrEmpty(access_token.expires_in)
                            && int.TryParse(access_token.expires_in, out int expiresInSeconds)
                        )
                        {
                            _logger.LogInformation(
                                $"Lumen Token Expires in Seconds: {expiresInSeconds}"
                            );
                            if (expiresInSeconds > 1)
                            {
                                var cacheOptions =
                                    new MemoryCacheEntryOptions().SetSlidingExpiration(
                                        TimeSpan.FromSeconds(expiresInSeconds - 1)
                                    );

                                _memoryCache.Set(TokenCacheKeys.Lumen, returnToken, cacheOptions);
                                _logger.LogInformation("Lumen Token Cached");
                            }
                        }
                    }
                    else
                    {
                        _logger.LogInformation("Empty Lumen Access Token");
                    }
                }
                finally
                {
                    _lumenTokenCachePool.Release();
                }
            }
            else
            {
                _logger.LogInformation("Got Lumen Token from Cache");
            }

            return returnToken;
        }

        /// <summary>
        /// Queries AT&amp;T Prequal API for a given location and quote request location product ID.
        /// </summary>
        /// <param name="location">The location object containing address information.</param>
        /// <param name="quoteRequestLocationProductId">The unique identifier for the quote request location product.</param>
        /// <returns>
        /// An EbondedCarrierResponse object containing the following properties:
        /// - QuoteRequestLocationProductId: The unique identifier for the quote request location product.
        /// - RequestId: The unique identifier for the query request.
        /// - PrequalResponse: A boolean indicating if the prequalification was successful or not.
        /// - Status: A string representing the status of the query ("success" or "failed").
        /// </returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Updates the quote detail status to PendingDirectCarrier.
        /// 2. Saves the query request in the database.
        /// 3. Generates an OAuth2 token for AT&amp;T API.
        /// 4. Creates an AT&amp;T Prequal request object.
        /// 5. Sends the request to the AT&amp;T API and processes the response.
        /// 6. Maps the AT&amp;T response to a DataTable object.
        /// 7. Saves the AT&amp;T response in the database.
        /// 8. Updates the quote detail status based on the result of the query.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during processing.</exception>
        /// <exception cref="Exception">Thrown when an unexpected exception occurs during processing.</exception>
        public async Task<EbondedCarrierResponse> QueryATTPrequal(
            Location location,
            int quoteRequestLocationProductId
        )
        {
            EbondedCarrierResponse dto = null;
            ISpan childSpan = APM.getChildSpan("ATT", "EbondedCarrier");

            _logger.LogInformation(
                "EbondedCarrierService:QueryATTPrequal - " + quoteRequestLocationProductId
            );

            try
            {
                await _attPool.WaitAsync();

                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.PendingDirectCarrier.ToString()
                );

                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.AttPrequal),
                    quoteRequestLocationProductId
                );

                AccessToken access_token = await GetATTToken();

                if (!string.IsNullOrEmpty(access_token.token))
                {
                    //create Att Request
                    EbondedCarrierRequest.Att.AttPrequal prequalRequest = GetAttQualrequest(
                        location,
                        quoteRequestLocationProductId
                    );

                    string requestUrl = _config.AttAPIConfig.APIUrl;
                    var client = new HttpClient();
                    client.DefaultRequestHeaders.Accept.Clear();
                    var httpRequestMessage = new HttpRequestMessage
                    {
                        Method = HttpMethod.Post,
                        RequestUri = new Uri(requestUrl),
                        Headers =
                        {
                            {
                                HttpRequestHeader.Authorization.ToString(),
                                "Bearer " + access_token.token
                            },
                            { "authType", "OAUTH" },
                        },
                        Content = new StringContent(
                            JsonConvert.SerializeObject(
                                prequalRequest,
                                new JsonSerializerSettings
                                {
                                    NullValueHandling = NullValueHandling.Ignore,
                                }
                            ),
                            Encoding.UTF8,
                            "application/x-www-form-urlencoded"
                        ),
                    };

                    httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue(
                        "application/json"
                    );

                    ServicePointManager.Expect100Continue = true;
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    HttpResponseMessage responseObject = null;
                    HttpResponseHeaders headers = null;
                    string responseAtt = string.Empty;

                    // Initial Request Error Loop
                    // Sometimes, ATT closes the connection under load and an exception of: Error while copying content to a stream. is thrown
                    // Handling on the initial request, all other retry logic falls into the generic retry.
                    for (var x = 0; x < 3; x++)
                    {
                        try
                        {
                            responseObject = await client.SendAsync(
                                httpRequestMessage,
                                HttpCompletionOption.ResponseHeadersRead
                            );
                            headers = responseObject.Headers;

                            _logger.LogInformation(
                                $"ATT Response [{quoteRequestLocationProductId}] | Status: ({responseObject.StatusCode})"
                            );

                            if (
                                responseObject.StatusCode == HttpStatusCode.OK
                                || responseObject.StatusCode == HttpStatusCode.BadRequest
                                || responseObject.StatusCode == HttpStatusCode.Ambiguous
                            )
                            {
                                responseAtt = await responseObject.Content.ReadAsStringAsync();

                                _logger.LogInformation(
                                    $"ATT Response Body [{quoteRequestLocationProductId}]: {responseAtt}"
                                );
                            }

                            break;
                        }
                        catch (Exception ex)
                        {
                            if (
                                StringHelper.CompareString(
                                    ex.Message,
                                    "copying content to a stream",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                            {
                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()} ATT Closed the Connection for [{quoteRequestLocationProductId}] | Retry Attempt #: {x + 1}"
                                );

                                access_token = await GetATTToken();

                                httpRequestMessage = new HttpRequestMessage
                                {
                                    Method = HttpMethod.Post,
                                    RequestUri = new Uri(requestUrl),
                                    Headers =
                                    {
                                        {
                                            HttpRequestHeader.Authorization.ToString(),
                                            "Bearer " + access_token.token
                                        },
                                        { "authType", "OAUTH" },
                                    },
                                    Content = new StringContent(
                                        JsonConvert.SerializeObject(
                                            prequalRequest,
                                            new JsonSerializerSettings
                                            {
                                                NullValueHandling = NullValueHandling.Ignore,
                                            }
                                        ),
                                        Encoding.UTF8,
                                        "application/x-www-form-urlencoded"
                                    ),
                                };

                                httpRequestMessage.Content.Headers.ContentType =
                                    new MediaTypeHeaderValue("application/json");

                                continue;
                            }
                            else
                            {
                                throw;
                            }
                        }
                    }

                    AttReponse.attAltAddress altAddress = new AttReponse.attAltAddress();
                    AttReponse.AttQualResponse attReponse = new AttReponse.AttQualResponse();

                    if (
                        responseObject != null
                        && (
                            responseObject.StatusCode == HttpStatusCode.ServiceUnavailable
                            || (
                                responseObject.StatusCode != HttpStatusCode.OK
                                && responseObject.StatusCode != HttpStatusCode.BadRequest
                                && responseObject.StatusCode != HttpStatusCode.Ambiguous
                            )
                            || StringHelper.CompareString(
                                responseAtt,
                                "ApsException: Service not available",
                                StringHelper.ComparisonType.Contains
                            )
                            || StringHelper.CompareString(
                                responseAtt,
                                "Rate Limit Exceeded",
                                StringHelper.ComparisonType.Contains
                            )
                        )
                    )
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            int delayInMs = 10000;

                            if (
                                StringHelper.CompareString(
                                    responseAtt,
                                    "Rate Limit Exceeded",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                            {
                                IEnumerable<string> retryAfterHeader;
                                int retryAfterSeconds;
                                DateTime retryAfterDate;

                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()}: ATT Rate Limit Exceeded"
                                );

                                if (
                                    headers != null
                                    && headers.TryGetValues("Retry-After", out retryAfterHeader)
                                )
                                {
                                    var firstRetryHeader = retryAfterHeader.FirstOrDefault();

                                    _logger.LogInformation(
                                        $"{LoggingUtils.GetCallerName()}: Received ATT Retry-After Header"
                                    );

                                    if (int.TryParse(firstRetryHeader, out retryAfterSeconds))
                                    {
                                        if (retryAfterSeconds > 0)
                                        {
                                            delayInMs = retryAfterSeconds * 1000;
                                        }
                                    }
                                    else if (
                                        DateTime.TryParse(firstRetryHeader, out retryAfterDate)
                                    )
                                    {
                                        DateTime currentDateTime = DateTime.Now;

                                        retryAfterSeconds = (int)
                                            (retryAfterDate - currentDateTime).TotalSeconds;

                                        if (retryAfterSeconds > 0)
                                        {
                                            delayInMs = retryAfterSeconds * 1000;
                                        }
                                    }
                                }
                            }

                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()}: [{quoteRequestLocationProductId}] Waiting for {delayInMs}ms to Query ATT | Retry Attempt #: {(i + 1)}"
                            );
                            Thread.Sleep(delayInMs);

                            // Getting Token again incase it expired
                            access_token = await GetATTToken(
                                responseObject.StatusCode == HttpStatusCode.Unauthorized
                            );

                            httpRequestMessage = new HttpRequestMessage
                            {
                                Method = HttpMethod.Post,
                                RequestUri = new Uri(requestUrl),
                                Headers =
                                {
                                    {
                                        HttpRequestHeader.Authorization.ToString(),
                                        "Bearer " + access_token.token
                                    },
                                    { "authType", "OAUTH" },
                                },
                                Content = new StringContent(
                                    JsonConvert.SerializeObject(
                                        prequalRequest,
                                        new JsonSerializerSettings
                                        {
                                            NullValueHandling = NullValueHandling.Ignore,
                                        }
                                    ),
                                    Encoding.UTF8,
                                    "application/x-www-form-urlencoded"
                                ),
                            };
                            httpRequestMessage.Content.Headers.ContentType =
                                new MediaTypeHeaderValue("application/json");

                            ServicePointManager.Expect100Continue = true;
                            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                            try
                            {
                                responseObject = await client.SendAsync(
                                    httpRequestMessage,
                                    HttpCompletionOption.ResponseHeadersRead
                                );
                                headers = responseObject.Headers;

                                _logger.LogInformation(
                                    $"ATT Response [{quoteRequestLocationProductId}] | Status: ({responseObject.StatusCode})"
                                );

                                if (
                                    responseObject.StatusCode == HttpStatusCode.OK
                                    || responseObject.StatusCode == HttpStatusCode.BadRequest
                                    || responseObject.StatusCode == HttpStatusCode.Ambiguous
                                )
                                {
                                    responseAtt = await responseObject.Content.ReadAsStringAsync();

                                    if (
                                        !string.IsNullOrEmpty(responseAtt)
                                        && (
                                            !StringHelper.CompareString(
                                                responseAtt,
                                                "ApsException: Service not available",
                                                StringHelper.ComparisonType.Contains
                                            )
                                            || !StringHelper.CompareString(
                                                responseAtt,
                                                "Rate Limit Exceeded",
                                                StringHelper.ComparisonType.Contains
                                            )
                                        )
                                    )
                                    {
                                        _logger.LogInformation(
                                            $"ATT Response Body [{quoteRequestLocationProductId}]: {responseAtt}"
                                        );

                                        break;
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                if (
                                    StringHelper.CompareString(
                                        ex.Message,
                                        "copying content to a stream",
                                        StringHelper.ComparisonType.Contains
                                    )
                                )
                                {
                                    _logger.LogInformation(
                                        $"{LoggingUtils.GetCallerName()} ATT Closed the Connection for [{quoteRequestLocationProductId}]"
                                    );

                                    continue;
                                }
                                else
                                {
                                    throw;
                                }
                            }
                        }
                    }

                    if (
                        responseObject.StatusCode == HttpStatusCode.ServiceUnavailable
                        || StringHelper.CompareString(
                            responseAtt,
                            "upstream request timeout",
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }

                    if (HelperClass.IsValidJson(responseAtt))
                    {
                        if (responseAtt.Contains("alternateAddresses"))
                        {
                            altAddress = JsonConvert.DeserializeObject<AttReponse.attAltAddress>(
                                responseAtt
                            );
                        }
                        else
                        {
                            attReponse = JsonConvert.DeserializeObject<AttReponse.AttQualResponse>(
                                responseAtt
                            );
                        }
                    }

                    //att response mapping
                    DataTable attresponse = _ebondedCarrierRepository.AttReponse();
                    DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                    attresponse = AttResponseMapper(
                        attReponse,
                        location,
                        altAddress,
                        requestId,
                        quoteRequestLocationProductId,
                        out alternateAddress
                    );

                    //Save Att Response
                    if (
                        await _ebondedCarrierRepository.SaveAttRepsonse(
                            attresponse,
                            alternateAddress,
                            isATTV2: false
                        )
                    )
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = JsonConvert.SerializeObject(responseAtt);
                        dto.Status = "success";
                    }
                    else
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }
                else
                {
                    _logger.LogError(
                        $"{LoggingUtils.GetCallerName()} (777b6377-3a42-40b0-aad3-3e7b9709e63c) Failed: No Token Received"
                    );
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a4129405-370f-4730-933a-2e18f54fd223) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "ATT"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (4a9ce180-05c8-4db1-ab67-c844e5eda285) Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "ATT"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            finally
            {
                _attPool.Release();

                APM.endSpan(childSpan);
            }
            return dto;
        }
        #endregion
        #region SpectrumPrequal

        /// <summary>
        /// Queries the Spectrum Prequal service using the provided ConnectedToFiberBroadbandEvent object and returns an EbondedCarrierResponse.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The ConnectedToFiberBroadbandEvent object containing the location and quote request location product ID for the Spectrum Prequal query.</param>
        /// <returns>
        /// A Task containing an EbondedCarrierResponse object with the QuoteRequestLocationProductId, PrequalResponse, and Status.
        /// In case of successful query, the PrequalResponse will be true and Status will be "success". In case of a failed query,
        /// the PrequalResponse will be false and Status will be "failed".
        /// </returns>
        /// <exception cref="NullReferenceException">Thrown when the provided ConnectedToFiberBroadbandEvent object or its properties are null.</exception>
        /// <exception cref="Exception">Thrown when an unspecified exception occurs during the Spectrum Prequal query.</exception>
        public async Task<EbondedCarrierResponse> QuerySpectrumPrequal(
            ConnectedToFiberBroadbandEvent ebondedCarrierEvent
        )
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation(
                    "EbondedCarrierService:QuerySpectrumPrequal {0}",
                    ebondedCarrierEvent
                );
                if (
                    ebondedCarrierEvent == null
                    || ebondedCarrierEvent.QuoteRequestLocationProductIds == null
                )
                {
                    _logger.LogInformation("EbondedCarrierService:QuerySpectrumPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED"
                    );
                    return dto;
                }

                StandardizedAddress standardizedAddress =
                    await _quoteRepository.GetStandardizedAddress(
                        ebondedCarrierEvent.QuoteRequestLocationProductIds.FirstOrDefault()
                    );

                dto = await QuerySpectrumPrequal(
                    ebondedCarrierEvent.Locations,
                    standardizedAddress,
                    quoteRequestLocationProductId
                );
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (9007755d-6f52-4ab5-8152-7582560f207a) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (bd9beb7e-2a88-418b-9eee-0bd0e7019777) Exception: {ex.Message}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }

        /// <summary>
        /// Queries the Spectrum Prequal service for a given location and quote request location product ID and returns an EbondedCarrierResponse.
        /// </summary>
        /// <param name="location">The location for which the Spectrum Prequal service is to be queried.</param>
        /// <param name="standardizedAddress">The Melissa Data Standardized Address</param>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID associated with the location.</param>
        /// <returns>
        /// A Task containing an EbondedCarrierResponse object with the QuoteRequestLocationProductId, RequestId, PrequalResponse, and Status.
        /// In case of successful query, the PrequalResponse will be true and Status will be "success". In case of a failed query,
        /// the PrequalResponse will be false and Status will be "failed".
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when the provided location is null.</exception>
        /// <exception cref="NullReferenceException">Thrown when the result of the PartnerCoaxCheckAsync call is null.</exception>
        /// <exception cref="Exception">Thrown when all retry attempts fail for the PartnerCoaxCheckAsync call due to timeout or communication issues.</exception>
        public async Task<EbondedCarrierResponse> QuerySpectrumPrequal(
            Location location,
            StandardizedAddress standardizedAddress,
            int quoteRequestLocationProductId
        )
        {
            EbondedCarrierResponse dto = null;
            ISpan childSpan = APM.getChildSpan("Spectrum", "EbondedCarrier");

            _logger.LogInformation(
                "EbondedCarrierService:QuerySpectrumPrequal - {0}",
                quoteRequestLocationProductId
            );

            try
            {
                // Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.PendingDirectCarrier.ToString()
                );

                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.SpectrumPrequal),
                    quoteRequestLocationProductId
                );

                channelPartnerCoaxCheckRequest SpectrumRequest =
                    new channelPartnerCoaxCheckRequest();
                if (location == null)
                {
                    throw new ArgumentNullException(nameof(location));
                }

                string cachedSpectrumResponse = GetCarrierAPIResponse(
                    RedisEnums.Databases.SPECTRUM,
                    quoteRequestLocationProductId,
                    standardizedAddress
                );                

                channelPartnerCoaxCheckResponse result = null;
                var soapInspector = new SoapInspectorBehavior();

                if (!string.IsNullOrEmpty(cachedSpectrumResponse))
                {
                    result = DeserializeChannelPartnerCoaxCheckResponse(cachedSpectrumResponse);
                    _logger.LogInformation(
                        $"Spectrum Cached Response exists for QuoteRequestLocationProductId's location - [{quoteRequestLocationProductId}]."
                    );
                }

                if (string.IsNullOrEmpty(cachedSpectrumResponse))
                {
                    if (_config.SpectrumAPIConfig.Enabled == false)
                    {
                        throw new Exception("API is disabled.");
                    }

                    await _spectrumPool.WaitAsync();
                    SpectrumRequest = SpectrumRequestMapper(location);

                    var binding = new BasicHttpsBinding();
                    binding.ReceiveTimeout = TimeSpan.FromSeconds(60); // Increase timeout if needed
                    binding.SendTimeout = TimeSpan.FromSeconds(60); // Increase timeout if needed
                    var endpoint = new EndpointAddress(new Uri(_config.SpectrumAPIConfig.APIUrl));
                    dynamic channelFactory = new ChannelFactory<channelpartnerapiChannel>(
                        binding,
                        endpoint
                    );
                    channelFactory.Endpoint.EndpointBehaviors.Add(soapInspector);
                    var serviceClient = channelFactory.CreateChannel();

                    // Implement retry logic
                    int maxRetries = 5;
                    int retryCount = 0;
                    bool success = false;

                    while (!success && retryCount < maxRetries)
                    {
                        try
                        {
                            using (new OperationContextScope((IClientChannel)serviceClient))
                            {
                                var BearerToken =
                                    _EbondedCarrierHandlers.GenerateOAuth2TokenSpectrum(
                                        _config.SpectrumAPIConfig.TokenUrl,
                                        _config.SpectrumAPIConfig.TokenClientId,
                                        _config.SpectrumAPIConfig.TokenClientPwd,
                                        _config.SpectrumAPIConfig.Scope,
                                        _config.SpectrumAPIConfig.GrantType,
                                        _config.SpectrumAPIConfig.TokenValidityInSeconds,
                                        retryCount > 1
                                    );

                                if (BearerToken != null && BearerToken != "")
                                {
                                    var requestMessage = new HttpRequestMessageProperty();
                                    requestMessage.Headers["Authorization"] = string.Format(
                                        "Bearer {0}",
                                        BearerToken
                                    );
                                    requestMessage.Headers["Content-Type"] =
                                        "text/xml; charset=utf-8";
                                    OperationContext.Current.OutgoingMessageProperties[
                                        HttpRequestMessageProperty.Name
                                    ] = requestMessage;
                                    result = await serviceClient.channelPartnerCoaxCheckAsync(
                                        SpectrumRequest
                                    );
                                    if (
                                        result == null
                                        || result.channelPartnerCoaxCheckResponseElement.partnerresponseOut.coaxstatusmsg.Contains(
                                            "Not authorized to use this service",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    )
                                    {
                                        success = false;
                                        retryCount++;
                                    }
                                    else
                                    {
                                        success = true;
                                    }
                                }
                                else
                                {
                                    success = false;
                                    retryCount++;
                                }
                            }
                        }
                        catch (Exception ex)
                            when (ex is TimeoutException || ex is CommunicationException)
                        {
                            _logger.LogWarning(
                                $"{LoggingUtils.GetCallerName()}: Retry attempt for quoteRequestLocationProductId {quoteRequestLocationProductId}, count: {retryCount + 1}: {ex.Message}"
                            );
                            retryCount++;
                            if (retryCount >= maxRetries)
                            {
                                throw new Exception(
                                    $"All {maxRetries} retry attempts failed for quoteRequestLocationProductId {quoteRequestLocationProductId}. Last exception message: {ex.Message}"
                                );
                            }
                        }
                    }
                }

                if (result == null)
                {
                    throw new NullReferenceException(nameof(result));
                }

                _logger.LogInformation(
                    "EbondedCarrierService:QuerySpectrumPrequal -  Response for QuoteRequestLocationProductId - "
                        + quoteRequestLocationProductId
                        + " recieved from "
                        + (string.IsNullOrEmpty(cachedSpectrumResponse) ? "API" : "Cache(database)")
                        + " - "
                        + Serializer
                            .SerializeToXmlString(result)
                            ?.ToString()
                            ?.Replace(_config.SpectrumAPIConfig.ClientId, "XXX")
                            ?.Replace(_config.SpectrumAPIConfig.ClientPwd, "XXX")
                            ?.Replace("<?xml version=\"1.0\" encoding=\"utf-16\"?>", "")
                );

                // Save Spectrum Response
                if (
                    await _ebondedCarrierRepository.SaveSpetrumRepsonse(
                        SpectrumResponseMapper(
                            result,
                            requestId,
                            quoteRequestLocationProductId,
                            out bool saveResponseToCache
                        )
                    )
                )
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = true;
                    dto.Status = "success";

                    if (string.IsNullOrEmpty(cachedSpectrumResponse) && saveResponseToCache)
                    {
                        _ebondedCarrierRepository.SaveApiResponseToCache(
                            quoteRequestLocationProductId,
                            soapInspector
                                .soapRequestForCache.Replace(
                                    _config.SpectrumAPIConfig.ClientId,
                                    "XXX"
                                )
                                .Replace(_config.SpectrumAPIConfig.ClientPwd, "XXX"),
                            soapInspector
                                .rawSoapResponseXml.Replace(
                                    _config.SpectrumAPIConfig.ClientId,
                                    "XXX"
                                )
                                .Replace(_config.SpectrumAPIConfig.ClientPwd, "XXX")
                                .Replace("<?xml version=\"1.0\" encoding=\"utf-16\"?>", ""),
                            "Spectrum",
                            standardizedAddress
                        );
                    }
                }
                else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }

                channelPartnerCoaxCheckResponse DeserializeChannelPartnerCoaxCheckResponse(
                    string xml
                )
                {
                    if (string.IsNullOrWhiteSpace(xml))
                        throw new ArgumentNullException(nameof(xml));

                    XNamespace ns = "http://com/chartercom/gis/Channelpartnerapi.wsdl/types/";
                    var elt = XDocument
                        .Parse(xml)
                        .Descendants(ns + "channelPartnerCoaxCheckResponseElement")
                        .FirstOrDefault();

                    var res = new channelPartnerCoaxCheckResponse();
                    if (elt != null)
                        using (var rdr = elt.CreateReader())
                            res.channelPartnerCoaxCheckResponseElement =
                                (ChannelpartnerapiUser_channelPartnerCoaxCheck_Out)
                                    new XmlSerializer(
                                        typeof(ChannelpartnerapiUser_channelPartnerCoaxCheck_Out),
                                        new XmlRootAttribute(
                                            "channelPartnerCoaxCheckResponseElement"
                                        )
                                        {
                                            Namespace = ns.NamespaceName,
                                            IsNullable = true,
                                        }
                                    ).Deserialize(rdr);

                    return res;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (245e8c20-8948-4912-a169-18b005eedbca) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Spectrum - Time Warner/Spectrum - Charter"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (b685d0c3-f543-4ccd-ae1a-377aab1debd1) Exception: {ex.Message}"
                );

                // Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Spectrum - Time Warner/Spectrum - Charter"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            finally
            {
                _spectrumPool.Release();
                APM.endSpan(childSpan);
            }

            return dto;
        }
        #endregion
        #region BrightspeedPrequal

        /// <summary>
        /// Queries the Brightspeed Prequal service for a given ConnectedToFiberBroadbandEvent and returns an EbondedCarrierResponse.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The ConnectedToFiberBroadbandEvent containing the necessary information to query the Brightspeed Prequal service.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse with the results of the Brightspeed Prequal query.</returns>
        /// <exception cref="NullReferenceException">Thrown when a required property of the ConnectedToFiberBroadbandEvent is null.</exception>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Validates the input ConnectedToFiberBroadbandEvent for required properties.
        /// 2. Calls the QueryBrightspeedPrequal method with the appropriate parameters.
        /// 3. Handles any exceptions that may occur during the process and logs them.
        /// 4. Returns the EbondedCarrierResponse with the results of the Brightspeed Prequal query.
        /// </remarks>
        public async Task<EbondedCarrierResponse> QueryBrightspeedPrequal(
            ConnectedToFiberBroadbandEvent ebondedCarrierEvent
        )
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation(
                    "EbondedCarrierService:QueryBrightspeedPrequal {0}",
                    ebondedCarrierEvent
                );
                if (
                    ebondedCarrierEvent == null
                    || ebondedCarrierEvent.QuoteRequestLocationProductIds == null
                )
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QueryBrightspeedPrequal - IS NULL"
                    );
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QuoteRequestLocationProductIds - a quoteRequestLocationProductId IS REQUIRED"
                    );
                    return dto;
                }

                StandardizedAddress standardizedAddress =
                    await _quoteRepository.GetStandardizedAddress(
                        ebondedCarrierEvent.QuoteRequestLocationProductIds.FirstOrDefault()
                    );
                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[
                    0
                ];

                dto = await QueryBrightspeedPrequal(
                    ebondedCarrierEvent.Locations,
                    standardizedAddress,
                    quoteRequestLocationProductId
                );
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (63694327-73b8-4e72-b5b0-08909a0e58a4) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (16d27461-53af-4f1d-9f23-78095f7956f8) Exception: {ex.Message}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }

        /// <summary>
        /// Queries the Brightspeed Prequal service for a given location and quote request location product ID.
        /// </summary>
        /// <param name="location">The location object containing the address information for the query.</param>
        /// <param name="quoteRequestLocationProductId">The unique identifier for the quote request location product.</param>
        /// <returns>
        /// An EbondedCarrierResponse object containing the following properties:
        /// - QuoteRequestLocationProductId: The unique identifier for the quote request location product.
        /// - RequestId: The unique identifier for the query request.
        /// - PrequalResponse: The serialized XML string of the Brightspeed response.
        /// - Status: A string indicating the status of the query ("success" or "failed").
        /// </returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Updates the quote detail status to "PendingDirectCarrier".
        /// 2. Saves the query request and retrieves the request ID.
        /// 3. Generates an OAuth2 access token for the Lumen API.
        /// 4. Creates a Lumen request object and sets the necessary headers.
        /// 5. Sends the request to the Lumen API and retrieves the Brightspeed response.
        /// 6. If the response contains address validation data, maps it to an alternate address DataTable.
        /// 7. Saves the Lumen response and updates the EbondedCarrierResponse object with the relevant data.
        /// 8. If any exceptions occur, logs the error and updates the quote detail status to "FootprintFailed".
        /// </remarks>
        public async Task<EbondedCarrierResponse> QueryBrightspeedPrequal(
            Location location,
            StandardizedAddress standardizedAddress,
            int quoteRequestLocationProductId
        )
        {
            EbondedCarrierResponse dto = null;
            ISpan childSpan = APM.getChildSpan("Brightspeed", "EbondedCarrier");

            _logger.LogInformation(
                "EbondedCarrierService:QueryBrightspeedPrequal - {0}",
                quoteRequestLocationProductId
            );

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.PendingDirectCarrier.ToString()
                );

                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.LumenPrequal),
                    quoteRequestLocationProductId
                );

                string cachedBrightspeedResponse = GetCarrierAPIResponse(
                    RedisEnums.Databases.BRIGHTSPEED,
                    quoteRequestLocationProductId,
                    standardizedAddress
                );

                string result = String.Empty;
                var soapInspector = new SoapInspectorBehavior();
                LSR_PO_RESP BrightspeedResponse = new LSR_PO_RESP();

                if (!string.IsNullOrEmpty(cachedBrightspeedResponse))
                {
                    result = cachedBrightspeedResponse;
                    _logger.LogInformation(
                        $"Lumen Cached Response exists for QuoteRequestLocationProductId's location - [{quoteRequestLocationProductId}]."
                    );
                }

                if (string.IsNullOrEmpty(cachedBrightspeedResponse))
                {
                    if (_config.LumenAPIConfig.Enabled == false)
                    {
                        throw new Exception("API is disabled.");
                    }

                    await _lumenBrightspeedPool.WaitAsync();
                    //get Access Token
                    AccessToken access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(
                        _config.LumenAPIConfig.TokenUrl,
                        _config.LumenAPIConfig.ClientId,
                        _config.LumenAPIConfig.ClientSecret,
                        "",
                        _config.LumenAPIConfig.GrantType
                    );

                    if (!string.IsNullOrEmpty(access_token.token))
                    {
                        LSR_PO_REQ clRequest = new LSR_PO_REQ();
                        clRequest = await LumenRequestMapper(
                            location,
                            standardizedAddress,
                            quoteRequestLocationProductId
                        );
                        ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader _tmlHeader =
                            LumenHeaderMapper();

                        var binding = new BasicHttpsBinding();
                        var endpoint = new EndpointAddress(new Uri(_config.LumenAPIConfig.APIUrl));
                        dynamic channelFactory = new ChannelFactory<CenturyLinkService.lsrport>(
                            binding,
                            endpoint
                        );
                        channelFactory.Endpoint.EndpointBehaviors.Add(soapInspector);
                        var serviceClient = channelFactory.CreateChannel();

                        using (new OperationContextScope((IClientChannel)serviceClient))
                        {
                            HttpRequestMessageProperty request = new HttpRequestMessageProperty();

                            MessageHeader tmlHeader = MessageHeader.CreateHeader(
                                "tMLHeader",
                                "http://tml.t1m1.org/tML.Transport.xsd",
                                _tmlHeader
                            );
                            OperationContext.Current.OutgoingMessageHeaders.Add(tmlHeader);
                            request.Headers["Authorization"] = string.Format(
                                "Bearer {0}",
                                access_token.token
                            );

                            OperationContext.Current.OutgoingMessageProperties[
                                HttpRequestMessageProperty.Name
                            ] = request;

                            //var test = Serializer.SerializeToXmlString(clRequest);

                            result = await serviceClient.processSyncRequestAsync(
                                Serializer.SerializeToXmlString(clRequest)
                            );
                        }
                    }
                    else
                    {
                        _logger.LogInformation("EbondedCarrierService Brightspeed Token failed");
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }

                _logger.LogInformation(
                    "EbondedCarrierService:QueryBrightspeedPrequal -  Response for QuoteRequestLocationProductId - "
                        + quoteRequestLocationProductId
                        + " recieved from "
                        + (
                            string.IsNullOrEmpty(cachedBrightspeedResponse)
                                ? "API"
                                : "Cache(database)"
                        )
                        + " - "
                        + result
                );

                BrightspeedResponse = Serializer.DeserializeFromXmlString<LSR_PO_RESP>(result);

                if (
                    BrightspeedResponse?.ADDR_VAL_RESP != null
                    && BrightspeedResponse?.ADDR_VAL_RESP?.SVC_ADDR_INFO?.SVC_ADDR_RANGE?.Length > 0
                )
                {
                    DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                    alternateAddress = LumenAltAddressMapper(
                        BrightspeedResponse.ADDR_VAL_RESP.SVC_ADDR_INFO.SVC_ADDR_RANGE
                    );
                }

                //Save Brightspeed Response
                if (
                    await _ebondedCarrierRepository.SaveBrightspeedResponse(
                        BrightspeedResponseMapper(
                            BrightspeedResponse,
                            requestId,
                            quoteRequestLocationProductId,
                            out bool saveResponseToCache
                        )
                    )
                )
                {
                    dto = new();
                    //dto.QuoteRequestId = requestId;
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = Serializer.SerializeToXmlString(BrightspeedResponse);
                    dto.Status = "success";

                    if (string.IsNullOrEmpty(cachedBrightspeedResponse) && saveResponseToCache)
                    {
                        _ebondedCarrierRepository.SaveApiResponseToCache(
                            quoteRequestLocationProductId,
                            soapInspector.soapRequestForCache.ToString(),
                            result.ToString(),
                            "Brightspeed",
                            standardizedAddress
                        );
                    }
                }
                else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1e80e8da-61e9-46f8-8a81-8c2f98ba6c5b) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.FootprintFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Brightspeed"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (ac9945f7-96ac-4204-b3e8-166b1d4e663b) quoteRequestLocationProductId: {quoteRequestLocationProductId} Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.FootprintFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Brightspeed"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            finally
            {
                _lumenBrightspeedPool.Release();
                APM.endSpan(childSpan);
            }

            return dto;
        }
        #endregion
        #region LumenPrequal

        /// <summary>
        /// Queries Lumen prequalification for a given ConnectedToFiberBroadbandEvent.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The ConnectedToFiberBroadbandEvent containing the necessary information for the Lumen prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse with the prequalification result, status, and QuoteRequestLocationProductId.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Validates the input ConnectedToFiberBroadbandEvent.
        /// 2. If the input is valid, calls the QueryLumenPrequal method with the event's Locations and the first QuoteRequestLocationProductId.
        /// 3. Handles NullReferenceException and other exceptions, logging the errors and returning a failed EbondedCarrierResponse.
        /// </remarks>
        public async Task<EbondedCarrierResponse> QueryLumenPrequal(
            ConnectedToFiberBroadbandEvent ebondedCarrierEvent
        )
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation(
                    "EbondedCarrierService:QuerySpectrumPrequal {0}",
                    ebondedCarrierEvent
                );
                if (
                    ebondedCarrierEvent == null
                    || ebondedCarrierEvent.QuoteRequestLocationProductIds == null
                )
                {
                    _logger.LogInformation("EbondedCarrierService:QuerySpectrumPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED"
                    );
                    return dto;
                }

                StandardizedAddress standardizedAddress =
                    await _quoteRepository.GetStandardizedAddress(
                        ebondedCarrierEvent.QuoteRequestLocationProductIds.FirstOrDefault()
                    );
                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[
                    0
                ];

                dto = await QueryLumenPrequal(
                    ebondedCarrierEvent.Locations,
                    standardizedAddress,
                    quoteRequestLocationProductId
                );
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a663d41e-efd4-4b6a-b462-7372c119b203) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (06465fb2-2d5c-4864-ae9c-42187b82c71a) Exception: {ex.Message}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }

        /// <summary>
        /// Queries Lumen Prequal for a given location and quote request location product ID.
        /// </summary>
        /// <param name="location">The location object containing address information.</param>
        /// <param name="standardizedAddress">The Melissa Data Standardized Address</param>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID.</param>
        /// <returns>
        /// An EbondedCarrierResponse object containing the status of the query, the request ID, the quote request location product ID, and the prequal response.
        /// </returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Updates the quote detail status to PendingDirectCarrier.
        /// 2. Saves the query request with the LumenPrequal service request type.
        /// 3. Generates an OAuth2 access token for the Lumen API.
        /// 4. Creates a Lumen request and header.
        /// 5. Sends the request to the Lumen API and processes the response.
        /// 6. Maps the Lumen response to an alternate address DataTable if applicable.
        /// 7. Saves the Lumen response to the database.
        /// 8. Updates the quote detail status to FootprintFailed if any exceptions occur.
        /// </remarks>
        public async Task<EbondedCarrierResponse> QueryLumenPrequal(
            Location location,
            StandardizedAddress standardizedAddress,
            int quoteRequestLocationProductId
        )
        {
            EbondedCarrierResponse dto = null;
            ISpan childSpan = APM.getChildSpan("Lumen", "EbondedCarrier");

            _logger.LogInformation(
                $"{LoggingUtils.GetCallerName()}: {quoteRequestLocationProductId}"
            );

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.PendingDirectCarrier.ToString()
                );

                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.LumenPrequal),
                    quoteRequestLocationProductId
                );

                string cachedLumenResponse = GetCarrierAPIResponse(
                    RedisEnums.Databases.LUMEN,
                    quoteRequestLocationProductId,
                    standardizedAddress
                );

                bool isSuccess = false;
                string result = string.Empty;
                LSR_PO_RESP LumenResponse = new LSR_PO_RESP();
                var soapInspector = new SoapInspectorBehavior();

                if (!string.IsNullOrEmpty(cachedLumenResponse))
                {
                    result = SoapInspectorBehavior.ExtractResponseTagValue(cachedLumenResponse);
                    _logger.LogInformation(
                        $"Lumen Cached Response exists for QuoteRequestLocationProductId's location - [{quoteRequestLocationProductId}]."
                    );
                    isSuccess = true;
                }        

                if (string.IsNullOrEmpty(cachedLumenResponse))
                {
                    if (_config.LumenAPIConfig.Enabled == false)
                    {
                        throw new Exception("API is disabled.");
                    }

                    await _lumenBrightspeedPool.WaitAsync();
                    AccessToken access_token = await GetLumenToken();

                    if (!string.IsNullOrEmpty(access_token.token))
                    {
                        LSR_PO_REQ clRequest = new LSR_PO_REQ();
                        clRequest = await LumenRequestMapper(
                            location,
                            standardizedAddress,
                            quoteRequestLocationProductId
                        );
                        ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader _tmlHeader =
                            LumenHeaderMapper();

                        var binding = new BasicHttpsBinding();
                        var endpoint = new EndpointAddress(new Uri(_config.LumenAPIConfig.APIUrl));
                        var channelFactory = new ChannelFactory<CenturyLinkService.lsrport>(
                            binding,
                            endpoint
                        );
                        channelFactory.Endpoint.EndpointBehaviors.Add(soapInspector);
                        var serviceClient = channelFactory.CreateChannel();

                        isSuccess = false;
                        int retryCount = 0;
                        result = string.Empty;

                        while (!isSuccess && retryCount < 5)
                        {
                            try
                            {
                                using (new OperationContextScope((IClientChannel)serviceClient))
                                {
                                    HttpRequestMessageProperty request =
                                        new HttpRequestMessageProperty();

                                    MessageHeader tmlHeader = MessageHeader.CreateHeader(
                                        "tMLHeader",
                                        "http://tml.t1m1.org/tML.Transport.xsd",
                                        _tmlHeader
                                    );

                                    OperationContext.Current.OutgoingMessageHeaders.Add(tmlHeader);
                                    request.Headers["Authorization"] = string.Format(
                                        "Bearer {0}",
                                        access_token.token
                                    );

                                    OperationContext.Current.OutgoingMessageProperties[
                                        HttpRequestMessageProperty.Name
                                    ] = request;

                                    result = await serviceClient.processSyncRequestAsync(
                                        Serializer.SerializeToXmlString(clRequest)
                                    );

                                    if (!string.IsNullOrEmpty(result))
                                    {
                                        isSuccess = true;
                                        break;
                                    }
                                    else
                                    {
                                        retryCount++;
                                    }
                                }
                            }
                            catch (Exception ex)
                                when (ex is TimeoutException || ex is CommunicationException)
                            {
                                if (
                                    StringHelper.CompareString(
                                        ex.Message,
                                        "unauthorized",
                                        StringHelper.ComparisonType.Contains
                                    )
                                )
                                {
                                    _logger.LogInformation(
                                        $"{LoggingUtils.GetCallerName()}: {quoteRequestLocationProductId} | Got Un-Authorized from Lumen Error: {ex.Message}"
                                    );

                                    access_token = await GetLumenToken(true);
                                }
                                else
                                {
                                    _logger.LogInformation(
                                        $"{LoggingUtils.GetCallerName()}: {quoteRequestLocationProductId} | Got Error from Lumen: {ex.Message} | Waiting for 5s before Querying again"
                                    );

                                    Thread.Sleep(5000);
                                }

                                retryCount++;

                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()}: {quoteRequestLocationProductId} | Retry Attempt #: {retryCount}"
                                );
                            }
                        }

                        channelFactory.Close();
                    }
                    else
                    {
                        _logger.LogInformation("EbondedCarrierService Lumen Token failed");
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }

                if (isSuccess)
                {
                    LumenResponse = Serializer.DeserializeFromXmlString<LSR_PO_RESP>(result);
                }

                _logger.LogInformation(
                    "EbondedCarrierService:QueryLumenPrequal -  Response for QuoteRequestLocationProductId - "
                        + quoteRequestLocationProductId
                        + " recieved from "
                        + (string.IsNullOrEmpty(cachedLumenResponse) ? "API" : "Cache(database)")
                        + " - "
                        + result
                );

                if (
                    isSuccess
                    && LumenResponse?.ADDR_VAL_RESP != null
                    && LumenResponse?.ADDR_VAL_RESP?.SVC_ADDR_INFO?.SVC_ADDR_RANGE?.Length > 0
                )
                {
                    DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                    alternateAddress = LumenAltAddressMapper(
                        LumenResponse.ADDR_VAL_RESP.SVC_ADDR_INFO.SVC_ADDR_RANGE
                    );
                }

                //Save Lumen Response
                if (
                    isSuccess
                    && await _ebondedCarrierRepository.SaveLumenRepsonse(
                        LumenResponseMapper(
                            LumenResponse,
                            requestId,
                            quoteRequestLocationProductId,
                            out bool saveResponseToCache
                        )
                    )
                )
                {
                    dto = new();
                    //dto.QuoteRequestId = requestId;
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = Serializer.SerializeToXmlString(LumenResponse);
                    dto.Status = "success";

                    if (string.IsNullOrEmpty(cachedLumenResponse) && saveResponseToCache)
                    {
                        _ebondedCarrierRepository.SaveApiResponseToCache(
                            quoteRequestLocationProductId,
                            soapInspector.soapRequestForCache,
                            soapInspector.rawSoapResponseXml,
                            "Lumen",
                            standardizedAddress
                        );
                    }
                }
                else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    throw new Exception(message: "Lumen API call failed.");
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (4fdf3496-5108-47f4-9d9b-7446e3c24cd6) {quoteRequestLocationProductId} | Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.FootprintFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "CenturyLink - Century Tel/CenturyLink - QWest/CenturyLink - Sprint"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (690b5c43-68c4-4f7d-bcae-b49a924af144) {quoteRequestLocationProductId} | Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.FootprintFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "CenturyLink - Century Tel/CenturyLink - QWest/CenturyLink - Sprint"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            finally
            {
                _lumenBrightspeedPool.Release();
                APM.endSpan(childSpan);
            }
            return dto;
        }
        #endregion
        #region FrontierPrequal

        /// <summary>
        /// Queries Frontier Prequal for a given ConnectedToFiberBroadbandEvent and returns an EbondedCarrierResponse.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The ConnectedToFiberBroadbandEvent containing the necessary information for the query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse with the query results.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Validates the input ConnectedToFiberBroadbandEvent.
        /// 2. If the input is valid, calls the QueryFrontierPrequal method with the appropriate parameters.
        /// 3. Handles NullReferenceException and other exceptions, logging the error and returning a failed EbondedCarrierResponse.
        /// </remarks>
        public async Task<EbondedCarrierResponse> QueryFrontierPrequal(
            ConnectedToFiberBroadbandEvent ebondedCarrierEvent
        )
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation(
                    "EbondedCarrierService:QueryFrontierPrequal {0}",
                    ebondedCarrierEvent
                );
                if (
                    ebondedCarrierEvent == null
                    || ebondedCarrierEvent.QuoteRequestLocationProductIds == null
                )
                {
                    _logger.LogInformation("EbondedCarrierService:QueryFrontierPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED"
                    );
                    return dto;
                }

                StandardizedAddress standardizedAddress =
                    await _quoteRepository.GetStandardizedAddress(
                        ebondedCarrierEvent.QuoteRequestLocationProductIds.FirstOrDefault()
                    );
                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[
                    0
                ];

                dto = await QueryFrontierPrequal(
                    standardizedAddress,
                    quoteRequestLocationProductId
                );
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (1458437c-8b38-4a8e-8a25-14ee467e3367) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (f7d6f057-f9f6-4e37-9de8-6c65532db1a7) Exception: {ex.Message}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }

        /// <summary>
        /// Queries the Frontier Prequal service for a given location and quote request location product ID.
        /// </summary>
        /// <param name="standardizedAddress">The location object containing the address information to be queried.</param>
        /// <param name="quoteRequestLocationProductId">The unique identifier for the quote request location product.</param>
        /// <returns>
        /// An EbondedCarrierResponse object containing the following properties:
        /// - QuoteRequestLocationProductId: The unique identifier for the quote request location product.
        /// - RequestId: The unique identifier for the request.
        /// - PrequalResponse: The serialized XML string of the Frontier Prequal response.
        /// - Status: A string indicating the status of the query, either "success" or "failed".
        /// </returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Updates the quote detail status to PendingDirectCarrier.
        /// 2. Saves the query request in the database.
        /// 3. Maps the request to a Frontier request object.
        /// 4. Sets up the necessary security and headers for the Frontier API call.
        /// 5. Sends the request to the Frontier API and processes the response.
        /// 6. Maps the Frontier response to an EbondedCarrierResponse object.
        /// 7. Updates the quote detail status based on the success or failure of the query.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during processing.</exception>
        /// <exception cref="Exception">Thrown when an unexpected exception occurs during processing.</exception>
        public async Task<EbondedCarrierResponse> QueryFrontierPrequal(
            StandardizedAddress standardizedAddress,
            int quoteRequestLocationProductId
        )
        {
            EbondedCarrierResponse dto = null;
            ISpan childSpan = APM.getChildSpan("Frontier", "EbondedCarrier");

            _logger.LogInformation(
                $"{LoggingUtils.GetCallerName()} - {quoteRequestLocationProductId}"
            );

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.PendingDirectCarrier.ToString()
                );

                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.FrontierPrequal),
                    quoteRequestLocationProductId
                );

                string cachedFrontierResponse = GetCarrierAPIResponse(
                    RedisEnums.Databases.FRONTIER,
                    quoteRequestLocationProductId,
                    standardizedAddress
                );                

                var soapInspector = new SoapInspectorBehavior();
                string result = string.Empty;
                localserviceporesponse FrontierResponse = new localserviceporesponse();
                FrontierSoapHeader.SecurityHeader securityHeader = securityHeader =
                    FrontierHeaderSecurity();
                bool isSuccess = false;
                string formattedResponseXml = "";

                if (!string.IsNullOrEmpty(cachedFrontierResponse))
                {
                    result = SoapInspectorBehavior.ExtractResponseTagValue(cachedFrontierResponse);
                    _logger.LogInformation(
                        $"Frontier Cached Response exists for QuoteRequestLocationProductId's location - [{quoteRequestLocationProductId}]."
                    );
                    isSuccess = true;
                }            

                if (string.IsNullOrEmpty(cachedFrontierResponse))
                {
                    if (_config.FrontierAPIConfig.Enabled == false)
                    {
                        throw new Exception("API is disabled");
                    }

                    await _frontierPool.WaitAsync();
                    //Map request
                    localserviceporequestLoopqualificationdsl frontierRequest =
                        new localserviceporequestLoopqualificationdsl();
                    frontierRequest = await frontierRequestMapper(
                        standardizedAddress,
                        quoteRequestLocationProductId
                    );
                    localserviceporequest lsr = new localserviceporequest()
                    {
                        Item = frontierRequest,
                    };
                    ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader tmlHeader =
                        FrontierHeaderTml();

                    string formattedRequestXml = FormatXmlForLogging(
                        Serializer.SerializeToXmlString(lsr)
                    );

                    _logger.LogInformation(
                        $"{LoggingUtils.GetCallerName()} - Request for QuoteRequestLocationProductId - {quoteRequestLocationProductId} - {formattedRequestXml}"
                    );

                    X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                    store.Open(OpenFlags.ReadOnly);

                    var binding = new BasicHttpsBinding();
                    var endpoint = new EndpointAddress(new Uri(_config.FrontierAPIConfig.APIUrl));
                    var channelFactory = new ChannelFactory<FrontierRequest.lsrport>(
                        binding,
                        endpoint
                    );
                    channelFactory.Endpoint.EndpointBehaviors.Add(soapInspector);

                    var cert = store.Certificates.Find(
                        X509FindType.FindBySubjectName,
                        _config.FrontierAPIConfig.CertName,
                        true
                    );

                    if (cert.Count > 0 || 1==1)
                    {
                        //channelFactory.Credentials.ClientCertificate.Certificate = cert[0];

                        var serviceClient = channelFactory.CreateChannel();
                        binding.Security.Transport.ClientCredentialType =
                            HttpClientCredentialType.Certificate;

                        int retryCount = 0;
                        while (!isSuccess && retryCount < 5)
                        {
                            try
                            {
                                using (new OperationContextScope((IClientChannel)serviceClient))
                                {
                                    MessageHeader SecurityHeader = MessageHeader.CreateHeader(
                                        "Security",
                                        "http://schemas.xmlsoap.org/ws/2002/07/secext",
                                        securityHeader
                                    );
                                    OperationContext.Current.OutgoingMessageHeaders.Add(
                                        SecurityHeader
                                    );

                                    MessageHeader _tmlHeader = MessageHeader.CreateHeader(
                                        "tMLHeader",
                                        "http://tml.t1m1.org/tML.Transport.xsd",
                                        tmlHeader
                                    );
                                    OperationContext.Current.OutgoingMessageHeaders.Add(_tmlHeader);
                                    result = await serviceClient.processSyncRequestAsync(
                                        Serializer.SerializeToXmlString(lsr)
                                    );

                                    if (
                                        OperationContext.Current.IncomingMessageProperties.TryGetValue(
                                            "httpResponse",
                                            out var responseObject
                                        )
                                    )
                                    {
                                        var getType = responseObject.GetType();
                                        if (getType?.Name == "HttpResponseMessageProperty")
                                        {
                                            HttpResponseMessageProperty responseMessageProperty =
                                                (HttpResponseMessageProperty)responseObject;

                                            if (
                                                responseMessageProperty.StatusCode
                                                == HttpStatusCode.OK
                                            )
                                            {
                                                isSuccess = true;
                                                break;
                                            }
                                        }
                                    }

                                    if (!string.IsNullOrEmpty(result))
                                    {
                                        isSuccess = true;
                                        break;
                                    }
                                    else
                                    {
                                        retryCount++;

                                        _logger.LogInformation(
                                            $"{LoggingUtils.GetCallerName()}: ({quoteRequestLocationProductId}) Got Empty Response from Frontier | Sleeping for 5s before Querying Frontier again"
                                        );

                                        Thread.Sleep(5000);
                                        retryCount++;

                                        _logger.LogInformation(
                                            $"{LoggingUtils.GetCallerName()}: ({quoteRequestLocationProductId}) Retry Attempt #: {retryCount}"
                                        );
                                    }
                                }
                            }
                            catch (Exception ex)
                                when (ex is TimeoutException || ex is CommunicationException)
                            {
                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()}: ({quoteRequestLocationProductId}) Got Error from Frontier: {ex.Message} | Sleeping for 5s before Querying Frontier again"
                                );

                                Thread.Sleep(5000);
                                retryCount++;

                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()}: ({quoteRequestLocationProductId}) Retry Attempt #: {retryCount}"
                                );
                            }
                        }
                    }
                    else
                    {
                        _logger.LogInformation(
                            $"{LoggingUtils.GetCallerName()} ({quoteRequestLocationProductId}) Failed: No Certificate Found {_config.FrontierAPIConfig.CertName}"
                        );
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        throw new Exception("Frontier API call failed.");
                    }
                }

                if (isSuccess)
                {
                    formattedResponseXml = FormatXmlForLogging(result);

                    _logger.LogInformation(
                        "EbondedCarrierService:QueryFrontierPrequal -  Response for QuoteRequestLocationProductId - "
                            + quoteRequestLocationProductId
                            + " recieved from "
                            + (
                                string.IsNullOrEmpty(cachedFrontierResponse)
                                    ? "API"
                                    : "Cache(database)"
                            )
                            + " - "
                            + result
                    );
                }

                localserviceporesponseLoopqualificationdslresponse objResponseItem = null;

                if (isSuccess)
                {
                    FrontierResponse = Serializer.DeserializeFromXmlString<localserviceporesponse>(
                        result
                    );
                    objResponseItem = (localserviceporesponseLoopqualificationdslresponse)
                        FrontierResponse.Item;
                }

                //frontier alt address
                DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                if (objResponseItem?.location?.Length > 1)
                {
                    alternateAddress = MapFrontierAltAddress(objResponseItem.location);
                }

                //Save frontier Response
                if (
                    isSuccess
                    && await _ebondedCarrierRepository.SaveFrontierResponse(
                        FrontierResponseMapper(
                            objResponseItem,
                            requestId,
                            quoteRequestLocationProductId,
                            out bool saveResponseToCache
                        )
                    )
                )
                {
                    dto = new();
                    //dto.QuoteRequestId = requestId;
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = Serializer.SerializeToXmlString(FrontierResponse);
                    dto.Status = "success";

                    if (string.IsNullOrEmpty(cachedFrontierResponse) && saveResponseToCache)
                    {
                        _ebondedCarrierRepository.SaveApiResponseToCache(
                            quoteRequestLocationProductId,
                            soapInspector
                                .rawSoapRequestXml.Replace(
                                    securityHeader.UsernameToken.Username,
                                    "XXX"
                                )
                                .Replace(securityHeader.UsernameToken.Password, "XXX"),
                            soapInspector.rawSoapResponseXml,
                            "Frontier",
                            standardizedAddress
                        );
                    }
                }
                else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    throw new Exception("Frontier API call failed");                    
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (ded181d8-ff4e-46c3-89e1-78fb976bb68d) ({quoteRequestLocationProductId}) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "FRONTIER/FRONTIER EAST/FRONTIER WEST"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (094e4236-fd75-4e62-a30e-c0f8c37d28ce) ({quoteRequestLocationProductId}) Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "FRONTIER/FRONTIER EAST/FRONTIER WEST"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            finally
            {
                APM.endSpan(childSpan);
                _frontierPool.Release();
            }

            return dto;
        }

        public static string FormatXmlForLogging(string xml)
        {
            var xmlDoc = new XmlDocument();
            xmlDoc.LoadXml(xml);

            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "    ",
                NewLineOnAttributes = false,
            };

            using (var stringWriter = new System.IO.StringWriter())
            {
                using (var xmlWriter = XmlWriter.Create(stringWriter, settings))
                {
                    xmlDoc.Save(xmlWriter);
                }

                return stringWriter.ToString();
            }
        }

        #endregion
        #region WindstreamPrequal

        /// <summary>
        /// Queries the Windstream Prequal service for the given ConnectedToFiberBroadbandEvent and returns an EbondedCarrierResponse.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The ConnectedToFiberBroadbandEvent containing the necessary information for the Windstream Prequal query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing the EbondedCarrierResponse with the Prequal query result.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Validates the input ConnectedToFiberBroadbandEvent.
        /// 2. If the input is valid, calls the QueryWindstreamPrequal method with the appropriate parameters.
        /// 3. Handles NullReferenceException and other exceptions, logging the error and returning a failed EbondedCarrierResponse.
        /// </remarks>
        public async Task<EbondedCarrierResponse> QueryWindstreamPrequal(
            ConnectedToFiberBroadbandEvent ebondedCarrierEvent,
            StandardizedAddress standardizedAddress
        )
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation(
                    "EbondedCarrierService:QueryWindstream Prequal {0}",
                    ebondedCarrierEvent
                );
                if (
                    ebondedCarrierEvent == null
                    || ebondedCarrierEvent.QuoteRequestLocationProductIds == null
                )
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QueryWindstream Prequal - IS NULL"
                    );
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation(
                        "EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED"
                    );
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[
                    0
                ];

                dto = await QueryWindstreamPrequal(
                    ebondedCarrierEvent.Locations,
                    standardizedAddress,
                    quoteRequestLocationProductId
                );
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (ad5c450a-c36f-41b9-86b8-1dbafc93a1a0) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (d66b51b8-0d84-44ee-9f9a-c2711e3c5682) Exception: {ex.Message}"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }

        /// <summary>
        /// Queries Windstream Prequal for a given location and quote request location product ID.
        /// </summary>
        /// <param name="location">The location object containing the address information to be queried.</param>
        /// <param name="standardizedAddress">The Melissa Data Standardized Address</param>
        /// <param name="quoteRequestLocationProductId">The unique identifier for the quote request location product.</param>
        /// <returns>
        /// A task that represents the asynchronous operation.
        /// The task result contains an EbondedCarrierResponse object with the status and prequal response information.
        /// </returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the start of the method execution.
        /// 2. Updates the quote detail status to PendingDirectCarrier.
        /// 3. Saves the query request in the database.
        /// 4. Creates a WindstreamRequest object and serializes it to JSON.
        /// 5. Sends the serialized JSON request to the Windstream API.
        /// 6. Deserializes the API response and checks for errors.
        /// 7. Saves the Windstream response in the database.
        /// 8. Updates the EbondedCarrierResponse object with the appropriate status and prequal response information.
        /// 9. Handles NullReferenceException and other exceptions, logging the error and updating the quote detail status to EbondedCarrierFailed.
        /// </remarks>
        public async Task<EbondedCarrierResponse> QueryWindstreamPrequal(
            Location location,
            StandardizedAddress standardizedAddress,
            int quoteRequestLocationProductId
        )
        {
            EbondedCarrierResponse dto = null;
            ISpan childSpan = APM.getChildSpan("Windstream", "EbondedCarrier");

            _logger.LogInformation(
                "EbondedCarrierService:QueryWindstreamPrequal - " + quoteRequestLocationProductId
            );

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.PendingDirectCarrier.ToString()
                );

                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.NationalAccountPrequal),
                    quoteRequestLocationProductId
                );

                string responseWS = string.Empty;
                string windstreamRequestForLogging = string.Empty;
                WindstreamResponse.SuccessWindstreamResponse windstreamResponse =
                    new WindstreamResponse.SuccessWindstreamResponse();
                bool isSuccess = false;

                string cachedWindstreamResponse = GetCarrierAPIResponse(
                    RedisEnums.Databases.WINDSTREAM,
                    quoteRequestLocationProductId,
                    standardizedAddress
                );

                if (!string.IsNullOrEmpty(cachedWindstreamResponse))
                {
                    responseWS = cachedWindstreamResponse;
                    _logger.LogInformation(
                        $"Windstream Cached Response exists for QuoteRequestLocationProductId's location - [{quoteRequestLocationProductId}]."
                    );
                    isSuccess = true;
                }            

                if (string.IsNullOrEmpty(cachedWindstreamResponse))
                {
                    if (_config.WindstreamAPIConfig.Enabled == false)
                    {
                        throw new Exception("API is disabled.");
                    }

                    await _windstreamPool.WaitAsync();
                    int retryCount = 0;
                    EbondedCarrierRequest.Windstream.WindstreamRequest WSRequest =
                        WindstreamRequestMapper(location);
                    responseWS = string.Empty;

                    while (!isSuccess && retryCount < 5)
                    {
                        string jsonRequest = JsonConvert.SerializeObject(
                            WSRequest,
                            new JsonSerializerSettings
                            {
                                NullValueHandling = NullValueHandling.Ignore,
                            }
                        );

                        windstreamRequestForLogging = jsonRequest;

                        windstreamRequestForLogging = windstreamRequestForLogging
                            .Replace(WSRequest.UserInfo.Username, "XXX")
                            .Replace(WSRequest.UserInfo.Password, "XXX");

                        //used for debugging
                        _logger.LogInformation(
                            "EbondedCarrierService:QueryWindstreamPrequal - Request for QuoteRequestLocationProductId - "
                                + quoteRequestLocationProductId
                                + " - "
                                + windstreamRequestForLogging
                        );

                        using (var httpClient = new HttpClient())
                        {
                            httpClient.DefaultRequestHeaders.Accept.Clear();

                            ServicePointManager.Expect100Continue = true;
                            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                            var content = new StringContent(
                                jsonRequest,
                                Encoding.UTF8,
                                "application/json"
                            );
                            var responseObj = await httpClient.PostAsync(
                                _config.WindstreamAPIConfig.APIUrl,
                                content
                            );

                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()}: ({quoteRequestLocationProductId}) Windstream Response Status: {responseObj.StatusCode}"
                            );

                            if (responseObj.StatusCode == HttpStatusCode.OK)
                            {
                                responseWS = await responseObj.Content.ReadAsStringAsync();

                                if (
                                    StringHelper.CompareString(
                                        responseWS,
                                        "502 Bad Gateway",
                                        StringHelper.ComparisonType.Contains
                                    )
                                )
                                {
                                    isSuccess = false;
                                    _logger.LogInformation(
                                        $"{LoggingUtils.GetCallerName()}: ({quoteRequestLocationProductId}) - API returned - 502 Bad Gateway. Sleeping for 5s before Querying Windstream again."
                                    );

                                    Thread.Sleep(5000);
                                    retryCount++;

                                    _logger.LogInformation(
                                        $"{LoggingUtils.GetCallerName()}: ({quoteRequestLocationProductId}) Retry Attempt #: {retryCount}"
                                    );
                                }
                                else
                                {
                                    isSuccess = true;
                                    break;
                                }
                            }
                            else
                            {
                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()}: ({quoteRequestLocationProductId}) Sleeping for 5s before Querying Windstream again"
                                );

                                Thread.Sleep(5000);
                                retryCount++;

                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()}: ({quoteRequestLocationProductId}) Retry Attempt #: {retryCount}"
                                );
                            }
                        }
                    }
                }

                _logger.LogInformation(
                    "EbondedCarrierService:QueryWindstreamPrequal -  Response for QuoteRequestLocationProductId - "
                        + quoteRequestLocationProductId
                        + " recieved from "
                        + (
                            string.IsNullOrEmpty(cachedWindstreamResponse)
                                ? "API"
                                : "Cache(database)"
                        )
                        + " - "
                        + responseWS
                );

                if (isSuccess && HelperClass.IsValidJson(responseWS))
                {
                    var verifyResponse = JsonConvert.DeserializeObject<WindstreamResponse.BaseWindstreamResponse>(responseWS);
                    if (StringHelper.CompareString(verifyResponse.Status, "SUCCESS", StringHelper.ComparisonType.Equals))
                    {
                        windstreamResponse =
                            JsonConvert.DeserializeObject<WindstreamResponse.SuccessWindstreamResponse>(
                                responseWS
                            );
                    }
                    else
                    {
                        responseWS = responseWS
                            .Replace("[]", "{}")
                            .Replace("\"addressInfo\":{}", "\"addressInfo\":[]");
                        windstreamResponse =
                            JsonConvert.DeserializeObject<WindstreamResponse.SuccessWindstreamResponse>(
                                responseWS
                            );
                    }
                }

                bool saveResponseToCache = false;
                //Save windstream Response
                if (isSuccess &&
                    await _ebondedCarrierRepository.SaveWindstreamResponse(
                        WindstreamResponseMapper(
                            windstreamResponse,
                            requestId,
                            quoteRequestLocationProductId,
                            out saveResponseToCache
                        )
                    )
                )
                {
                    dto = new();
                    //dto.QuoteRequestId = requestId;
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = responseWS;
                    dto.Status = "success";

                    if (string.IsNullOrEmpty(cachedWindstreamResponse) && saveResponseToCache)
                    {
                        _ebondedCarrierRepository.SaveApiResponseToCache(
                            quoteRequestLocationProductId,
                            windstreamRequestForLogging.ToString(),
                            responseWS.ToString(),
                            "Windstream",
                            standardizedAddress
                        );
                    }
                }
                else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    throw new Exception("Windstream API called failed.");                    
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (3a90cb8a-e029-42f7-9713-9c0f46b8dd04) ({quoteRequestLocationProductId}) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Windstream"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (e3f9225b-c687-4746-870e-3f1583f3b230) ({quoteRequestLocationProductId}) Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Windstream"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            finally
            {
                _windstreamPool.Release();
                APM.endSpan(childSpan);
            }

            return dto;
        }
        #endregion

        #region Telus Prequal
        /// <summary>
        /// Queries the Telus prequalification service for broadband availability at a specific location.
        /// </summary>
        /// <param name="location">The location for which the service availability needs to be checked.</param>
        /// <param name="quoteRequestLocationProductId">The identifier for the quote request location product.</param>
        /// <returns>
        /// An asynchronous task that, when completed, returns an <see cref="EbondedCarrierResponse"/> object containing the prequalification results.
        /// </returns>
        /// <remarks>
        /// This method performs a series of operations to determine if Telus broadband services are available at the given location.
        /// It starts by updating the quote detail status to 'PendingDirectCarrier' and saving the query request. It then retrieves
        /// the necessary certificate for the Telus API call and constructs the HTTP client with the appropriate headers.
        ///
        /// The method proceeds to build the address validation query and sends a GET request to the Telus API. If the address is successfully
        /// validated, it then sends a POST request to check service qualification. Depending on the responses received, it constructs
        /// and returns an <see cref="EbondedCarrierResponse"/> with the appropriate status and prequalification result.
        ///
        /// If any exceptions are caught during the process, the quote detail status is updated to 'EbondedCarrierFailed', and a failed
        /// response is returned.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the process.</exception>
        /// <exception cref="Exception">Thrown when an unexpected error occurs during the process.</exception>
        public async Task<EbondedCarrierResponse> QueryTelusPrequal(
            Location location,
            int quoteRequestLocationProductId
        )
        {
            EbondedCarrierResponse dto = null;
            TelusResponse.AddressResponse addressResponse = null;
            TelusResponse.ServiceQualificationResponse serviceQualificationResponse = null;

            _logger.LogInformation(
                "EbondedCarrierService:QueryTelusPrequal - " + quoteRequestLocationProductId
            );
            ISpan childSpan = APM.getChildSpan("Telus", "EbondedCarrier");

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.PendingDirectCarrier.ToString()
                );

                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.NationalAccountPrequal),
                    quoteRequestLocationProductId
                );

                X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                X509Certificate2 cert = null;
                store.Open(OpenFlags.ReadOnly);

                var certs = store.Certificates.Find(
                    X509FindType.FindBySubjectName,
                    _config.TelusAPIConfig.CertName,
                    true
                );
                if (certs.Count > 0)
                {
                    cert = certs[0];

                    if (!cert.HasPrivateKey)
                    {
                        throw new Exception($"The Telus Certificate Private Key was not found.");
                    }
                }
                else
                {
                    throw new Exception(
                        $"The Telus Certificate was not found: {_config.TelusAPIConfig.CertName}"
                    );
                }

                HttpClientHandler handler = new HttpClientHandler();
                handler.ClientCertificates.Add(cert);

                HttpClient client = new HttpClient(handler);

                // Add the developer key to the request header
                client.DefaultRequestHeaders.Add(
                    "X-TELUS-SDF-Developer-Key",
                    _config.TelusAPIConfig.APIKey
                );

                // Construct the base URI from configuration
                UriBuilder baseUri = new UriBuilder(_config.TelusAPIConfig.AddressValidationUrl);

                // Create a collection to hold query parameters
                var query = HttpUtility.ParseQueryString(baseUri.Query);

                // Add query parameters
                query["a"] = "query";
                query["maxResults"] = "1";
                query["src"] = "t";
                query["searchType"] = "smart_match";

                // Build single line address
                // Address Line 1 Address Line 2, Town, State/Province Zip/Postal, Country Name
                var addressText = location.Street;
                if (!string.IsNullOrEmpty(location.Street2))
                {
                    addressText += " " + location.Street2;
                }
                addressText +=
                    ", " + location.City + ", " + location.Zip + ", " + location.CountryName;
                query["text"] = addressText;

                baseUri.Query = query.ToString();
                HttpResponseMessage addressResponseMessage = await client.GetAsync(baseUri.Uri);

                // Process the response
                string addressResponseBody =
                    await addressResponseMessage.Content.ReadAsStringAsync();
                addressResponse = JsonConvert.DeserializeObject<TelusResponse.AddressResponse>(
                    addressResponseBody
                );

                if (
                    !string.IsNullOrEmpty(addressResponse.response)
                    && addressResponse.response.Equals(
                        "SUCCESS",
                        StringComparison.InvariantCultureIgnoreCase
                    )
                    && addressResponse.responseData.hit.Count() > 0
                )
                {
                    // Grab the address ID and query the service qualification
                    var addressId = addressResponse.responseData.hit[0].payload.id;

                    // Create the request body
                    var serviceQualificationRequestBody = new
                    {
                        serviceQualificationItem = new[] { new { id = addressId } },
                    };

                    // Serialize the request body to JSON
                    var jsonContent = JsonConvert.SerializeObject(serviceQualificationRequestBody);
                    var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                    HttpResponseMessage serviceQualificationResponseMessage =
                        await client.PostAsync(
                            _config.TelusAPIConfig.ServiceQualificationUrl,
                            content
                        );
                    string serviceQualificationResponseBody =
                        await serviceQualificationResponseMessage.Content.ReadAsStringAsync();

                    serviceQualificationResponse =
                        JsonConvert.DeserializeObject<TelusResponse.ServiceQualificationResponse>(
                            serviceQualificationResponseBody
                        );

                    if (
                        string.IsNullOrEmpty(serviceQualificationResponse.QualificationResult)
                        || serviceQualificationResponse.QualificationResult.Equals(
                            "not-qualified",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                    {
                        // No serviceQualificationResponse from Telus or no Services Qualified
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }
                else
                {
                    // Address not in Telus API/Coverage
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }

                //Save Telus Response
                if (
                    await _ebondedCarrierRepository.SaveTelusResponse(
                        TelusResponseMapper(
                            addressResponse,
                            serviceQualificationResponse,
                            requestId,
                            quoteRequestLocationProductId
                        )
                    )
                )
                {
                    dto = new();
                    //dto.QuoteRequestId = requestId;
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = serviceQualificationResponse.ToString();
                    dto.Status = "success";
                }
                else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (eba8480b-1353-4ccd-b251-cd44420030ba) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Telus"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (5b3e1ee2-34b5-433c-8ecf-2f74ca03b569) Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "Telus"
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);

                return dto;
            }
            finally
            {
                APM.endSpan(childSpan);
            }

            return dto;
        }
        #endregion

        #region MobilityGateway

        /// <summary>
        /// Queries Mobility Gateway Prequal for a given location and quote request location product ID.
        /// </summary>
        /// <param name="location"></param>
        /// <param name="quoteRequestLocationProductId"></param>
        /// <param name="_carrierKey">The 3-5 Digit Carrier Key</param>
        /// <returns></returns>
        public async Task<MobilityEbondedResponse> QueryMobilityGateway(
            Location location,
            int quoteRequestLocationProductId,
            string _carrierKey
        )
        {
            MobilityEbondedResponse dto = null;
            _logger.LogInformation(
                "EbondedCarrierService:QueryMobilityGateway - " + quoteRequestLocationProductId
            );

            try
            {
                //get Access Token
                var access_token = await _EbondedCarrierHandlers.GenerateTokenAsync(
                    _config.MobilityGatewayConfig.TokenUrl,
                    _config.MobilityGatewayConfig.Email,
                    _config.MobilityGatewayConfig.Password
                );

                if (access_token != null)
                {
                    using (var client = new HttpClient())
                    {
                        var request = new HttpRequestMessage(
                            HttpMethod.Post,
                            _config.MobilityGatewayConfig.APIUrl
                        );
                        request.Headers.Add("Authorization", access_token);

                        var zipSplit = location.Zip.Split("-", StringSplitOptions.TrimEntries);
                        string zip = "";
                        string zipLast4 = "";
                        if (zipSplit.Length >= 1)
                        {
                            zip = zipSplit[0];

                            if (zipSplit.Length == 2)
                            {
                                zipLast4 = zipSplit[1];
                            }
                        }

                        var body = new
                        {
                            header = new
                            {
                                carrierKey = _carrierKey,
                                callbackRequired = _carrierKey == "VZW",
                            },
                            requestDetail = new[]
                            {
                                new
                                {
                                    locationType = "address",
                                    requestType = "FWA",
                                    address = new
                                    {
                                        addressLine1 = location.Street,
                                        addressLine2 = !string.IsNullOrEmpty(location.Street2)
                                            ? location.Street2
                                            : null,
                                        city = location.City,
                                        state = location.State,
                                        zipCode = zip,
                                        zipCodeLast4Digits = zipLast4,
                                    },
                                    networkTypes = new[] { new { networkType = "LTE" } },
                                },
                            },
                        };

                        var bodyStr = JsonConvert.SerializeObject(body);

                        var content = new StringContent(bodyStr, null, "application/json");

                        request.Content = content;

                        var response = await client.SendAsync(request);
                        var result = await response.Content.ReadAsStringAsync();
                        _logger.LogInformation($"Response: {result} | {response.StatusCode}");

                        response.EnsureSuccessStatusCode();

                        MobilityGatewayResponse mobilityResponse =
                            JsonConvert.DeserializeObject<MobilityGatewayResponse>(result);

                        if (
                            !string.IsNullOrEmpty(mobilityResponse.result.status)
                            && mobilityResponse.result.status.Equals(
                                "success",
                                StringComparison.InvariantCultureIgnoreCase
                            )
                            && mobilityResponse.responseDetail != null
                            && mobilityResponse.responseDetail.bands != null
                        )
                        {
                            if (
                                mobilityResponse.responseDetail.bands.bandL600.Equals("Great")
                                || mobilityResponse.responseDetail.bands.bandL600.Equals(
                                    "Excellent"
                                )
                                || mobilityResponse.responseDetail.bands.lteband2Signal.Equals(
                                    "Great"
                                )
                                || mobilityResponse.responseDetail.bands.lteband2Signal.Equals(
                                    "Excellent"
                                )
                                || mobilityResponse.responseDetail.bands.lteband4Signal.Equals(
                                    "Great"
                                )
                                || mobilityResponse.responseDetail.bands.lteband4Signal.Equals(
                                    "Excellent"
                                )
                                || mobilityResponse.responseDetail.bands.lteband12Signal.Equals(
                                    "Great"
                                )
                                || mobilityResponse.responseDetail.bands.lteband12Signal.Equals(
                                    "Excellent"
                                )
                            )
                            {
                                mobilityResponse.responseDetail.status.status4G = "Yes";
                            }
                            else
                            {
                                mobilityResponse.responseDetail.status.status4G = "No";
                            }

                            if (
                                mobilityResponse.responseDetail.bands.bandN600_5Gsa.Equals("Great")
                                || mobilityResponse.responseDetail.bands.bandN600_5Gsa.Equals(
                                    "Excellent"
                                )
                                || mobilityResponse.responseDetail.bands.bandN2500_5Gsa.Equals(
                                    "Great"
                                )
                                || mobilityResponse.responseDetail.bands.bandN2500_5Gsa.Equals(
                                    "Excellent"
                                )
                                || (
                                    (
                                        mobilityResponse.responseDetail.bands.bandL600.Equals(
                                            "Great"
                                        )
                                        || mobilityResponse.responseDetail.bands.bandL600.Equals(
                                            "Excellent"
                                        )
                                    )
                                    && (
                                        mobilityResponse.responseDetail.bands.bandN600_5Gnsa.Equals(
                                            "Great"
                                        )
                                        || mobilityResponse.responseDetail.bands.bandN600_5Gnsa.Equals(
                                            "Excellent"
                                        )
                                    )
                                )
                            )
                            {
                                mobilityResponse.responseDetail.status.status5G = "Yes";
                            }
                            else
                            {
                                mobilityResponse.responseDetail.status.status5G = "No";
                            }
                        }

                        dto = new();
                        dto.PrequalResponse = mobilityResponse;
                        dto.Status = "success";
                        dto.Message = "Mobility Gateway API Success";
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.IsSuccessful = true;
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "EbondedCarrierService Mobility Gateway API Token failed"
                    );
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.PrequalResponse = null;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (87b06e17-ea91-4d7e-88f1-f7b5e6cc5abc) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                //await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.FootprintFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = null;
                dto.Status = "failed";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (f73762c9-63f0-4bd0-bb19-625150b71a46) Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                //await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.FootprintFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = null;
                dto.Status = "failed";
                dto.Message = ex.Message;
            }

            return dto;
        }

        /// <summary>
        /// Interacts with the Verizon FWA API for Wireless Broadband Prequal Check. The Verizon API returns 4g or 5g qualified and at what respective speeds.
        /// </summary>
        /// <param name="quoteRequestLocationProductId"></param>
        /// <returns>The Serialized Results Wrapper for the Verizon FWA response with a Prequal Response containg the Verizon Response</returns>
        public async Task<VerizonFWAEbondedResponse> QueryVerizonFWA(
            int quoteRequestLocationProductId
        )
        {
            VerizonFWAEbondedResponse dto = null;
            _logger.LogInformation(
                "EbondedCarrierService:QueryMobilityGateway - " + quoteRequestLocationProductId
            );

            try
            {
                int requestId = await _quoteRepository.SaveQueryRequest(
                    Convert.ToInt32(Domain.Model.ServiceRequestType.VerizonFWA),
                    quoteRequestLocationProductId
                );

                Verizon.FWAPrequalRequest verizonPrequalRequest = new Verizon.FWAPrequalRequest();

                //map verizon request
                verizonPrequalRequest = await VerizonFWARequestMapper(
                    quoteRequestLocationProductId
                );

                X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadOnly);
                X509Certificate2 cert = null;
                X509Certificate2Collection certCollection = store.Certificates.Find(
                    X509FindType.FindBySubjectName,
                    _config.VerizonFWAAPIConfig.CertName,
                    true
                );
                store.Close();

                if (certCollection.Count > 0)
                {
                    cert = certCollection[0];
                }
                else
                {
                    throw new Exception(
                        $"The Verizon FWA Certificate was not found: {_config.VerizonFWAAPIConfig.CertName}"
                    );
                }

                var handler = new HttpClientHandler();
                handler.ClientCertificates.Add(cert);
                string apiResult = "";

                //Call Verizon API
                using (var client = new HttpClient(handler))
                {
                    ServicePointManager.Expect100Continue = true;
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    var verizonRequest = new HttpRequestMessage
                    {
                        Method = HttpMethod.Post,
                        RequestUri = new Uri(_config.VerizonFWAAPIConfig.APIUrl),
                        Headers =
                        {
                            { "authType", _config.VerizonFWAAPIConfig.authType },
                            { "apiKey", _config.VerizonFWAAPIConfig.apiKey },
                        },
                        Content = new StringContent(
                            JsonConvert.SerializeObject(verizonPrequalRequest),
                            Encoding.UTF8,
                            "application/json"
                        ),
                    };

                    verizonRequest.Content.Headers.ContentType = new MediaTypeHeaderValue(
                        "application/json"
                    );

                    apiResult = client
                        .SendAsync(verizonRequest)
                        .Result.Content.ReadAsStringAsync()
                        .Result;

                    VerizonFWAResponse verizonFWAResponse =
                        JsonConvert.DeserializeObject<VerizonFWAResponse>(apiResult);

                    dto = new();
                    dto.RequestId = requestId;
                    dto.APIResult = apiResult;
                    dto.PrequalResponse = verizonFWAResponse;
                    dto.Status = "success";
                    dto.Message = "Verizon FWA API Success";
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.IsSuccessful = true;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (DEE5570B-8FAA-4367-8174-800AC8FA21CE) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.FootprintFailed.ToString()
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = null;
                dto.Status = "failed";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (4F0B3FB5-9E20-4269-9211-4D78B11216E7) Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteRequestLocationProductId,
                    QuoteDetailStatus.FootprintFailed.ToString()
                );
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = null;
                dto.Status = "failed";
                dto.Message = ex.Message;
            }

            return dto;
        }
        #endregion

        #region mappers

        #region Telus
        /// <summary>
        /// Maps the Telus API responses for address and service qualification to a DataTable suitable for further processing or storage.
        /// </summary>
        /// <param name="addressResponse">The response from the Telus API containing address validation information.</param>
        /// <param name="serviceQualificationResponse">The response from the Telus API containing service qualification information.</param>
        /// <param name="RequestID">The unique identifier for the request.</param>
        /// <param name="QuoteLocationProductID">The identifier for the quote location product.</param>
        /// <returns>
        /// A <see cref="DataTable"/> populated with the mapped data from the Telus API responses.
        /// </returns>
        /// <remarks>
        /// This method creates a new DataTable with the structure expected by the EbondedCarrierRepository's TelusTable.
        /// It then populates a DataRow with the relevant data extracted from the Telus API responses, including address
        /// components and service qualification results. The DataRow is added to the DataTable, which is then returned.
        ///
        /// If the service qualification indicates that the address is qualified for GPON service, the DataRow is populated
        /// with the corresponding product type and status. If not, the DataRow indicates a failure and includes an error message.
        /// Additional product-related information is also included in the DataRow, such as product family, type, description,
        /// and vendor.
        /// </remarks>
        public DataTable TelusResponseMapper(
            TelusResponse.AddressResponse addressResponse,
            TelusResponse.ServiceQualificationResponse serviceQualificationResponse,
            int RequestID,
            int QuoteLocationProductID
        )
        {
            DataTable dt = _ebondedCarrierRepository.TelusTable();
            DataRow dr = dt.NewRow();

            dr["RequestID"] = RequestID;
            dr["QuoteLocationProductID"] = QuoteLocationProductID;
            dr["Address"] = addressResponse.responseData?.hit[0]?.address;
            dr["StreetPrefix"] = addressResponse.responseData?.hit[0].payload.dirPrefix;
            dr["StreetNumber"] = addressResponse.responseData?.hit[0].payload.streetNumber;
            dr["StreetName"] = addressResponse.responseData?.hit[0].payload.streetName;
            dr["StreetType"] =
                addressResponse.responseData?.hit[0].payload.streetTypePrefix
                + " "
                + addressResponse.responseData?.hit[0].payload.streetTypeSuffix;
            dr["StreetSuffix"] = addressResponse.responseData?.hit[0].payload.dirSuffix;
            dr["City"] = addressResponse.responseData?.hit[0].payload.city;
            dr["State"] = addressResponse.responseData?.hit[0].payload.province;
            dr["ZipCode"] = addressResponse.responseData?.hit[0].payload.postalCode;

            dr["ProductName"] = "Fiber";

            var gponService = serviceQualificationResponse.ServiceQualificationItem.Find(x =>
                x.ServiceSpecification.Name.Equals(
                    "GPON",
                    StringComparison.InvariantCultureIgnoreCase
                )
            );
            if (gponService != null)
            {
                dr["ProductType"] = gponService.ServiceSpecification.Name.ToUpper();
                dr["PrequalStatus"] = gponService.QualificationResult.Equals(
                    "qualified",
                    StringComparison.InvariantCultureIgnoreCase
                )
                    ? "Passed"
                    : "Failed";

                var dropStatus = gponService.Service.Characteristic.Find(x =>
                    x.Name.Equals("dropStatus", StringComparison.InvariantCultureIgnoreCase)
                );

                if (dropStatus != null)
                {
                    dr["DropStatus"] = dropStatus.Value;
                }
                else
                {
                    dr["DropStatus"] = "";
                }

                dr["ErrorMessage"] = "";
            }
            else
            {
                dr["ProductType"] = "";
                dr["PrequalStatus"] = "Failed";
                dr["DropStatus"] = "";
                dr["ErrorMessage"] = "Address in Telus but not Qualified for any Granite Product";
            }

            dr["GraniteProductFamily"] = "Broadband";
            dr["GraniteProductType"] = "";
            dr["GraniteProductDescription"] = "INTERNET ACCESS";
            dr["GraniteProductGroup"] = "Fiber";
            dr["GraniteProductDetail1"] = "";
            dr["GraniteProductDetail2"] = "";
            dr["GraniteProductDetail3"] = "";
            dr["GraniteAccessType"] = "Dry Loop";
            dr["GraniteVendor"] = "Telus";

            dt.Rows.Add(dr);

            return dt;
        }
        #endregion
        #region Comcast

        /// <summary>
        /// Maps the Comcast response to a DataTable with the necessary columns and values.
        /// </summary>
        /// <param name="comcastResponse">The Comcast response object of type PrequalifyOrderResponseType.</param>
        /// <param name="RequestID">The unique identifier for the request.</param>
        /// <param name="QuoteLocationProductID">The unique identifier for the quote location product.</param>
        /// <param name="sourceType">Source Type for determing product.</param>
        /// <returns>A DataTable containing the mapped Comcast response data.</returns>
        /// <remarks>
        /// This function takes a Comcast response object, a request ID, and a quote location product ID as input parameters.
        /// It then creates a new DataTable with the necessary columns and populates it with the data from the Comcast response object.
        /// The function also sets some default values for certain columns in the DataTable.
        /// Finally, it returns the populated DataTable.
        /// </remarks>
        public DataTable ComcastResponseMapper(
            PrequalifyOrderResponseType comcastResponse,
            int RequestID,
            int QuoteLocationProductID,
            string sourceType
        )
        {
            DataTable dt = _ebondedCarrierRepository.ComcastTable();
            DataRow dr = dt.NewRow();

            dr["RequestID"] = RequestID;
            dr["QuoteLocationProductID"] = QuoteLocationProductID;
            dr["ErrorMessage"] = comcastResponse.orderDetails.message;
            dr["ServiceabilityId"] = comcastResponse.orderDetails.serviceabilityId;
            dr["Address1"] = comcastResponse.orderDetails.siteDetails.address1;
            dr["Address2"] = comcastResponse.orderDetails.siteDetails.address2;
            dr["City"] = comcastResponse.orderDetails.siteDetails.city;
            dr["State"] = comcastResponse.orderDetails.siteDetails.state;
            dr["ZipCode"] = comcastResponse.orderDetails.siteDetails.zipCode;
            dr["ProductName"] = "Coax/HFC";
            dr["ProductType"] = "Broadband";
            dr["LocationServiceStatus"] = comcastMappedLocationServiceStatus(comcastResponse.orderDetails.siteDetails.prequalResults); // Add column. Logic to be added

            dr["PrequalResults"] = comcastResponse.orderDetails.siteDetails.prequalResults;
            dr["PrequalMappedStatus"] = comcastMappedStatus(
                comcastResponse.orderDetails.siteDetails.prequalResults,
                sourceType
            );           

            dr["GraniteProductFamily"] = "Broadband";
            dr["GraniteProductType"] = "";
            dr["GraniteProductDescription"] = "INTERNET ACCESS";
            dr["GraniteProductGroup"] = "COAX";
            dr["GraniteProductDetail1"] = "";
            dr["GraniteProductDetail2"] = "";
            dr["GraniteProductDetail3"] = comcastResponse.orderDetails.siteDetails.networkType ?? "";
            dr["GraniteAccessType"] = "CABLE";
            dr["GraniteVendor"] = "Comcast";
            dr["GraniteSpeed"] = comcastResponse.orderDetails.productDetails.downloadSpeed;
            if (comcastResponse.orderDetails.productDetails.downloadSpeed != null)
                dr["GraniteSpeedUnit"] =
                    comcastResponse.orderDetails.productDetails.downloadSpeed.ToString()[
                        (comcastResponse.orderDetails.productDetails.downloadSpeed.Length - 3)..
                    ];

            dt.Rows.Add(dr);

            return dt;
        }

        /// <summary>
        /// Maps the given requalResponse to a corresponding status, either "Passed" or "Failed".
        /// </summary>
        /// <param name="requalResponse">A string representing the requalification response.</param>
        /// <param name="sourceType">sourceType to identify the Product and return response accordingly.</param>
        /// <returns>A string representing the mapped status, either "Passed" or "Failed".</returns>
        /// <remarks>
        /// The function uses a switch expression to map the requalResponse to the appropriate status.
        /// The following requalResponses will result in a "Passed" status:
        /// - "System Error"
        /// - "Existing Comcast Network at Address"
        /// - "Comcast Network in Close Proximity"
        /// - "Comcast Service Nearby"
        /// - "Comcast Services Identified at address"
        /// - "In Comcast Territory"
        /// - "Invalid Address - Zip Code in Comcast Territory"
        ///
        /// The following requalResponses will result in a "Failed" status:
        /// - "Invalid Address - Zip Code not in Comcast Territory"
        /// - "Not in Comcast Territory"
        ///
        /// Any other requalResponse will also result in a "Failed" status.
        /// </remarks>
        public string comcastMappedStatus(string requalResponse, string sourceType)
        {
            if (StringHelper.CompareString(sourceType, "EPIK", StringHelper.ComparisonType.Equals))
            {
                return requalResponse switch
                {
                    "System Error" => "Passed",
                    "Existing Comcast Network at Address" => "Passed",
                    "Comcast Network in Close Proximity" => "Failed",
                    "Comcast Service Nearby" => "Failed",
                    "Comcast Services Identified at address" => "Passed",
                    "In Comcast Territory" => "Failed",
                    "Invalid Address - Zip Code in Comcast Territory" => "Failed",
                    "Invalid Address - Zip Code not in Comcast Territory" => "Failed",
                    "Not in Comcast Territory" => "Failed",
                    _ => "Failed",
                };
            }
            else
            {
                return requalResponse switch
                {
                    "System Error" => "Passed",
                    "Existing Comcast Network at Address" => "Passed",
                    "Comcast Network in Close Proximity" => "Passed",
                    "Comcast Service Nearby" => "Passed",
                    "Comcast Services Identified at address" => "Passed",
                    "In Comcast Territory" => "Passed",
                    "Invalid Address - Zip Code in Comcast Territory" => "Passed",
                    "Invalid Address - Zip Code not in Comcast Territory" => "Failed",
                    "Not in Comcast Territory" => "Failed",
                    _ => "Failed",
                };
            }
        }

        /// <summary>
        /// Maps the given prequalResponse to a corresponding status, either "On Net" or "Off Net".
        /// </summary>
        /// <param name="prequalResponse">A string representing the requalification response.</param>
        /// <returns>A string representing the mapped status, either "On Net" or "Off Net".</returns>
        /// <remarks>  
        /// Any other requalResponse will also result in a "N/A" status.
        /// </remarks>
        public string comcastMappedLocationServiceStatus(string prequalResponse)
        {     
                return prequalResponse switch
                {
                    "Existing Comcast Network at Address" => "On Net",
                    "Comcast Network in Close Proximity" => "Near Net",
                    "Comcast Service Nearby" => "Near Net",
                    "Comcast Services Identified at address" => "On Net",
                    "In Comcast Territory" => "Near Net",
                    "Invalid Address - Zip Code in Comcast Territory" => "Off Net",
                    "Invalid Address - Zip Code not in Comcast Territory" => "Off Net",
                    "Not In Comcast Territory" => "Off Net",
                    "Invalid Address - ZIP code in Comcast Territory" => "N/A",
                    _ => "N/A",
                };            
        }

        #endregion
        #region Verzion

        /// <summary>
        /// Maps a given Location object and quote-related IDs to a Verizon PrequalRequest object.
        /// </summary>
        /// <param name="standardizedAddress">A Location object containing address information.</param>
        /// <param name="quoteID">An integer representing the quote ID.</param>
        /// <param name="quotelocationID">An integer representing the quote location ID.</param>
        /// <returns>A Verizon PrequalRequest object with the mapped information from the input parameters.</returns>
        public async Task<EbondedCarrierRequest.Verizon.PrequalRequest> VerizonRequestMapper(
            StandardizedAddress standardizedAddress,
            int quotelocationID
        )
        {
            EbondedCarrierRequest.Verizon.PrequalRequest VerizonRequestMapped =
                new EbondedCarrierRequest.Verizon.PrequalRequest();

            VerizonRequestMapped.messageId = "GRT" + quotelocationID;
            VerizonRequestMapped.interactionDate = DateTime.Now.ToString();
            VerizonRequestMapped.companyCode = "GIM";
            VerizonRequestMapped.stateOrProvince = standardizedAddress.State;
            VerizonRequestMapped.workingTelephoneNumber = null;
            var vzAddr = await NewVerizonAddressMapper(standardizedAddress);
            VerizonRequestMapped.address = vzAddr;

            return VerizonRequestMapped;
        }

        /// <summary>
        /// Request mapper for Verizon V2 POQ API. Creates base request and address for initial and subsequent requests using the auto address mapper
        /// </summary>
        /// <param name="requestID">ID of the Request</param>
        /// <param name="quotelocationID">The ID of the Quote Location Product</param>
        /// <param name="autoAddressMapper">Optional flag to use the Auto Address Mapper for subsequent requests</param>
        /// <param name="verizonPlace">The Verizon place for the Auto Address Mapper</param>
        /// <param name="initialRequest">Initial Request Address for Auto Address Mapper Comparison</param>
        /// <returns>The Verizon V2 POQ API Request and Address Requested</returns>
        public async Task<(
            Verizon.V2PrequalRequest,
            Verizon.V2AddressInput
        )> VerizonV2RequestMapper(
            int requestID,
            int quotelocationID,
            StandardizedAddress standardizedAddress,
            bool autoAddressMapper = false,
            VerizonV2Response.BBProductOfferingQualificationItem.BBProduct.BBPlace verizonPlace =
                null,
            Verizon.V2AddressInput initialRequest = null
        )
        {
            Verizon.V2PrequalRequest verizonRequestMapped = new Verizon.V2PrequalRequest();

            verizonRequestMapped.messageId = "GRT" + requestID;
            if (autoAddressMapper)
            {
                verizonRequestMapped.messageId = verizonRequestMapped.messageId + "-2";
            }
            verizonRequestMapped.originIndicator = "B2B";
            verizonRequestMapped.externalId = "GRT" + quotelocationID;
            verizonRequestMapped.productOfferingQualificationDate = DateTime.Now.ToString();
            verizonRequestMapped.description = "ProductOfferingQualification for FTTI";

            Verizon.V2ProductOfferingQualificationItem v2ProductOfferingQualificationItem =
                new Verizon.V2ProductOfferingQualificationItem();
            v2ProductOfferingQualificationItem.id = quotelocationID.ToString();

            Verizon.V2Product v2Product = new Verizon.V2Product();
            v2Product.id = "PR_BRO_SER";
            v2Product.name = "Broadband Services";
            v2Product.place = new List<Verizon.V2Place>();

            Verizon.V2Place v2Place = new Verizon.V2Place();
            v2Place.role = "installationAddress";

            if (!autoAddressMapper)
            {
                v2Place.geographicAddress = await VerizonV2AddressMapper(
                    quotelocationID,
                    standardizedAddress
                );
            }
            else
            {
                v2Place.geographicAddress = VerizonV2AutoAddressMapper(
                    verizonPlace,
                    requestID,
                    quotelocationID,
                    initialRequest
                );
            }

            string zipCode = v2Place.geographicAddress.zipCode;
            v2Product.place.Add(v2Place);

            Verizon.V2ProductOffering v2ProductOfferring = new Verizon.V2ProductOffering();
            v2ProductOfferring.id = "PRO_BRO_FTTI";
            v2ProductOfferring.name = "Fiber to the Internet (FTTI)";

            v2ProductOfferingQualificationItem.product = v2Product;
            v2ProductOfferingQualificationItem.productOffering = v2ProductOfferring;

            verizonRequestMapped.productOfferingQualificationItem =
                new List<Verizon.V2ProductOfferingQualificationItem>
                {
                    v2ProductOfferingQualificationItem,
                };

            Verizon.RelatedParty relatedParty = new Verizon.RelatedParty();
            relatedParty.id = "GIM";
            relatedParty.name = "Granite";
            relatedParty.role = "ACNA";

            verizonRequestMapped.relatedParty = new List<Verizon.RelatedParty> { relatedParty };

            return (verizonRequestMapped, v2Place.geographicAddress);
        }

        /// <summary>
        /// Maps the Location information onto the Verizon FWA Prequal Request Object to be sent to the Verizon FWA API
        /// </summary>
        /// <param name="quoteRequestLocationProductId"></param>
        /// <returns>The mapped version of the FWA Prequal Request</returns>
        public async Task<Verizon.FWAPrequalRequest> VerizonFWARequestMapper(
            int quoteRequestLocationProductId
        )
        {
            StandardizedAddress location = await _quoteRepository.GetStandardizedAddress(
                quoteRequestLocationProductId
            );

            if (location == null)
            {
                throw new NullReferenceException(
                    $"Standardized address for Quote Location Product ID {quoteRequestLocationProductId} was null. Could not map the Verizon FWA Request."
                );
            }

            string throughFare = "";
            var zipList = location.ZipCode.Split("-", StringSplitOptions.TrimEntries);
            string zip = location.ZipCode;

            if (!string.IsNullOrEmpty(location.StreetSuffix))
            {
                throughFare = location.StreetSuffix;
            }
            else if (!string.IsNullOrEmpty(location.PostDirection))
            {
                throughFare = location.PostDirection;
            }

            if (zipList != null && zipList.Count() > 0)
            {
                zip = zipList.FirstOrDefault();
            }

            Verizon.FWAPrequalRequest fwaRequest = new Verizon.FWAPrequalRequest
            {
                messageId = "JSBTSTGIMFWA" + quoteRequestLocationProductId.ToString("D5"),
                externalId = quoteRequestLocationProductId.ToString(),
                productOfferingQualificationDateTime = DateTime.Now.ToString("yyyyMMddHHmmssfff"),
                description = "Qualification for WIRELESSACCESS Product Offering",
                provideUnavailabilityReason = true,
                productOfferingQualificationItem =
                    new Verizon.FWAPrequalRequest.ProductOfferingQualificationItem
                    {
                        productOffering =
                            new Verizon.FWAPrequalRequest.ProductOfferingQualificationItem.ProductOffering
                            {
                                name = "FWA",
                                place =
                                    new List<Verizon.FWAPrequalRequest.ProductOfferingQualificationItem.ProductOffering.Place>
                                    {
                                        new Verizon.FWAPrequalRequest.ProductOfferingQualificationItem.ProductOffering.Place
                                        {
                                            role = "installationAddress",
                                            geographicAddress =
                                                new Verizon.FWAPrequalRequest.ProductOfferingQualificationItem.ProductOffering.Place.GeographicAddress
                                                {
                                                    newAddress = "N",
                                                    houseNumber = location.HouseNumber,
                                                    thoroughfare = throughFare,
                                                    streetName = location.StreetName,
                                                    geographicSubAddress =
                                                        new List<Verizon.FWAPrequalRequest.ProductOfferingQualificationItem.ProductOffering.Place.GeographicAddress.GeographicSubAddress>
                                                        {
                                                            new Verizon.FWAPrequalRequest.ProductOfferingQualificationItem.ProductOffering.Place.GeographicAddress.GeographicSubAddress
                                                            {
                                                                addressId = "",
                                                                subUnitType = "",
                                                                subUnitValue = "",
                                                                levelType = "",
                                                                levelNumber = "",
                                                                structureType = "",
                                                                structureValue = "",
                                                            },
                                                        },
                                                    city = location.City,
                                                    stateOrProvince = location.State,
                                                    zipCode = zip,
                                                    country = location.Country,
                                                },
                                            uspsAddress = location.Address1,
                                        },
                                    },
                            },
                    },
                relatedParty = new List<Verizon.RelatedParty>
                {
                    new Verizon.RelatedParty
                    {
                        id = "GIM",
                        name = "Granite",
                        role = "Company",
                    },
                    new Verizon.RelatedParty
                    {
                        id = "GIM",
                        name = "Granite",
                        role = "Acna",
                    },
                },
                originIndicator = "B2B",
                product = new Verizon.FWAPrequalRequest.Product { id = "FWA", name = "FWA" },
            };

            return fwaRequest;
        }

        /// <summary>
        /// New Verizon Address Mapper that uses Melissa Data Standardized Address and Sub Location Unit Parsing.
        /// </summary>
        /// <param name="standardizedAddress">The Address</param>
        /// <returns>Address formatted for Verizon Request</returns>
        public async Task<Verizon.AddressInput> NewVerizonAddressMapper(
            StandardizedAddress standardizedAddress
        )
        {
            Verizon.AddressInput address = new Verizon.AddressInput();

            var verizonThoroughfare = _ebondedCarrierRepository.VerizonThoroughfare();

            var houseNumSplit = standardizedAddress.HouseNumber.Split(
                " ",
                StringSplitOptions.TrimEntries
            );

            if (houseNumSplit.Length > 0)
            {
                address.houseNumber = houseNumSplit[0];

                if (houseNumSplit.Length > 1 && !string.IsNullOrEmpty(houseNumSplit[1]))
                {
                    address.houseNumberSuffix = houseNumSplit[1];
                }
            }

            address.streetPrefix = standardizedAddress.PreDirection ?? "";
            address.streetName = standardizedAddress.StreetName;

            var streetNameThoroughfare = verizonThoroughfare
                .Where(val =>
                    StringHelper.CompareString(
                        standardizedAddress.StreetName,
                        val.Key,
                        StringHelper.ComparisonType.Contains
                    )
                    || StringHelper.CompareString(
                        standardizedAddress.StreetName,
                        val.Value,
                        StringHelper.ComparisonType.Contains
                    )
                )
                .FirstOrDefault();

            var streetSuffixThoroughfare = verizonThoroughfare
                .Where(val =>
                    StringHelper.CompareString(
                        standardizedAddress.StreetSuffix,
                        val.Key,
                        StringHelper.ComparisonType.Contains
                    )
                    || StringHelper.CompareString(
                        standardizedAddress.StreetSuffix,
                        val.Value,
                        StringHelper.ComparisonType.Contains
                    )
                )
                .FirstOrDefault();

            if (streetSuffixThoroughfare.Value != null)
            {
                address.thoroughfare = streetSuffixThoroughfare.Value;
            }
            else if (streetNameThoroughfare.Value != null)
            {
                address.thoroughfare = streetNameThoroughfare.Value;
                address.streetSuffix = standardizedAddress.StreetSuffix ?? "";
            }

            address.city = standardizedAddress.City;

            if (
                !string.IsNullOrEmpty(standardizedAddress.ZipCode)
                && standardizedAddress.ZipCode.Contains("-")
            )
            {
                var splitZip = standardizedAddress.ZipCode.Split(
                    "-",
                    StringSplitOptions.TrimEntries
                );

                if (splitZip.Length > 0)
                {
                    address.zipCode = splitZip[0];
                }
            }
            else if (
                !string.IsNullOrEmpty(standardizedAddress.ZipCode)
                && !standardizedAddress.ZipCode.Contains("-")
            )
            {
                address.zipCode = standardizedAddress.ZipCode;
            }

            // Sub Location
            SubLocation subLocations = new SubLocation(
                standardizedAddress.SuiteName,
                standardizedAddress.SuiteNumber,
                standardizedAddress.AddressExtras
            );
            SubLocationUnit firstUnit = subLocations.Units.FirstOrDefault();

            address.structureType = subLocations.StructureType ?? "";
            address.structureValue = subLocations.StructureValue ?? "";

            address.elevationType = subLocations.LevelType ?? "";
            address.elevationValue = subLocations.LevelValue ?? "";

            if (
                firstUnit != null
                && !string.IsNullOrEmpty(firstUnit.UnitType)
                && !string.IsNullOrEmpty(firstUnit.UnitValue)
            )
            {
                address.unitType = firstUnit.UnitType;
                address.unitValue = firstUnit.UnitValue;
            }

            return address;
        }

        /// <summary>
        /// New Verizon Address Mapper that uses Melissa Data Standardized Address and Sub Location Unit Parsing.
        /// </summary>
        /// <param name="quoteLocationProductID">The Quote Location Product ID</param>
        /// <param name="standardizedAddress">The Address for the request</param>
        /// <returns>Address formatted for Verizon Request</returns>
        public async Task<Verizon.V2AddressInput> VerizonV2AddressMapper(
            int quoteLocationProductID,
            StandardizedAddress standardizedAddress
        )
        {
            Verizon.V2AddressInput address = new Verizon.V2AddressInput();

            var verizonThoroughfare = _ebondedCarrierRepository.VerizonThoroughfare();
            var verizonStructures = _ebondedCarrierRepository.VerizonStructureValues();
            var verizonLevels = _ebondedCarrierRepository.VerizonElevationValues();
            var verizonUnits = _ebondedCarrierRepository.VerizonUnitValues();

            var houseNumSplit = standardizedAddress.HouseNumber.Split(
                " ",
                StringSplitOptions.TrimEntries
            );

            if (houseNumSplit.Length > 0)
            {
                address.houseNumber = houseNumSplit[0];

                if (houseNumSplit.Length > 1 && !string.IsNullOrEmpty(houseNumSplit[1]))
                {
                    address.houseNumberSuffix = houseNumSplit[1];
                }
            }

            address.streetPrefix = standardizedAddress.PreDirection ?? "";
            address.streetName = standardizedAddress.StreetName;

            var foundStreetNameThoroughfare = verizonThoroughfare
                .Where(val =>
                    StringHelper.CompareString(
                        standardizedAddress.StreetName,
                        val.Key,
                        StringHelper.ComparisonType.Contains
                    )
                    || StringHelper.CompareString(
                        standardizedAddress.StreetName,
                        val.Value,
                        StringHelper.ComparisonType.Contains
                    )
                )
                .FirstOrDefault();

            var foundStreetSuffixThoroughfare = verizonThoroughfare
                .Where(val =>
                    StringHelper.CompareString(
                        standardizedAddress.StreetSuffix,
                        val.Key,
                        StringHelper.ComparisonType.Contains
                    )
                    || StringHelper.CompareString(
                        standardizedAddress.StreetSuffix,
                        val.Value,
                        StringHelper.ComparisonType.Contains
                    )
                )
                .FirstOrDefault();

            if (foundStreetSuffixThoroughfare.Value != null)
            {
                address.thoroughfare = foundStreetSuffixThoroughfare.Value;
            }
            else if (foundStreetNameThoroughfare.Value != null)
            {
                address.thoroughfare = foundStreetNameThoroughfare.Value;
                address.streetSuffix = standardizedAddress.StreetSuffix ?? "";
            }

            address.city = standardizedAddress.City;

            if (
                !string.IsNullOrEmpty(standardizedAddress.ZipCode)
                && standardizedAddress.ZipCode.Contains("-")
            )
            {
                var splitZip = standardizedAddress.ZipCode.Split(
                    "-",
                    StringSplitOptions.TrimEntries
                );

                if (splitZip.Length > 0)
                {
                    address.zipCode = splitZip[0];
                }
            }
            else if (
                !string.IsNullOrEmpty(standardizedAddress.ZipCode)
                && !standardizedAddress.ZipCode.Contains("-")
            )
            {
                address.zipCode = standardizedAddress.ZipCode;
            }
            #region Sub Location Parsing

            // Sub Location
            SubLocation subLocations = new SubLocation(
                standardizedAddress.SuiteName,
                standardizedAddress.SuiteNumber,
                standardizedAddress.AddressExtras
            );
            SubLocationUnit firstUnit = subLocations.Units.FirstOrDefault();
            Verizon.V2AddressInput.GeographicSubLocationAddress v2AddressInputSubLoc =
                new Verizon.V2AddressInput.GeographicSubLocationAddress();

            if (
                !string.IsNullOrEmpty(subLocations.StructureType)
                && !string.IsNullOrEmpty(subLocations.StructureValue)
            )
            {
                var foundStructure = verizonStructures
                    .Where(vzStruct =>
                        StringHelper.CompareString(
                            subLocations.StructureType,
                            vzStruct.Key,
                            StringHelper.ComparisonType.Contains
                        )
                        || StringHelper.CompareString(
                            subLocations.StructureType,
                            vzStruct.Value,
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    .FirstOrDefault();

                if (foundStructure.Value != null)
                {
                    v2AddressInputSubLoc.structureType = foundStructure.Value;
                    v2AddressInputSubLoc.structureValue = subLocations.StructureValue;
                }
            }

            if (
                !string.IsNullOrEmpty(subLocations.LevelType)
                && !string.IsNullOrEmpty(subLocations.LevelValue)
            )
            {
                var foundLevel = verizonLevels
                    .Where(vzLevel =>
                        StringHelper.CompareString(
                            subLocations.LevelType,
                            vzLevel.Key,
                            StringHelper.ComparisonType.Contains
                        )
                        || StringHelper.CompareString(
                            subLocations.LevelType,
                            vzLevel.Value,
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    .FirstOrDefault();

                if (foundLevel.Value != null)
                {
                    v2AddressInputSubLoc.levelType = foundLevel.Value;
                    v2AddressInputSubLoc.levelNumber = subLocations.LevelValue;
                }
            }

            if (
                firstUnit != null
                && !string.IsNullOrEmpty(firstUnit.UnitType)
                && !string.IsNullOrEmpty(firstUnit.UnitValue)
            )
            {
                var foundUnit = verizonUnits
                    .Where(vzUnit =>
                        StringHelper.CompareString(
                            firstUnit.UnitType,
                            vzUnit.Key,
                            StringHelper.ComparisonType.Contains
                        )
                        || StringHelper.CompareString(
                            firstUnit.UnitType,
                            vzUnit.Value,
                            StringHelper.ComparisonType.Contains
                        )
                    )
                    .FirstOrDefault();

                if (foundUnit.Value != null)
                {
                    v2AddressInputSubLoc.subUnitType = foundUnit.Value;
                    v2AddressInputSubLoc.subUnitValue = firstUnit.UnitValue;
                }
                else if (string.IsNullOrEmpty(foundUnit.Value) && subLocations.Units.Count > 1)
                {
                    subLocations.Units.RemoveAt(0);

                    var nextUnit = subLocations.Units.FirstOrDefault();

                    if (
                        nextUnit != null
                        && !string.IsNullOrEmpty(nextUnit.UnitType)
                        && !string.IsNullOrEmpty(nextUnit.UnitValue)
                    )
                    {
                        var nextFoundUnit = verizonUnits
                            .Where(vzUnit =>
                                StringHelper.CompareString(
                                    nextUnit.UnitType,
                                    vzUnit.Key,
                                    StringHelper.ComparisonType.Contains
                                )
                                || StringHelper.CompareString(
                                    nextUnit.UnitType,
                                    vzUnit.Value,
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                            .FirstOrDefault();

                        if (nextFoundUnit.Value != null)
                        {
                            v2AddressInputSubLoc.subUnitType = nextFoundUnit.Value;
                            v2AddressInputSubLoc.subUnitValue = nextUnit.UnitValue;
                        }
                    }
                }
            }

            address.geographicSubAddress =
                new List<Verizon.V2AddressInput.GeographicSubLocationAddress>();
            address.geographicSubAddress.Add(v2AddressInputSubLoc);

            if (
                StringHelper.CompareString(
                    standardizedAddress.Country,
                    "US",
                    StringHelper.ComparisonType.Contains
                )
            )
            {
                address.country = "USA";
            }

            address.stateOrProvince = standardizedAddress.State;

            #endregion

            return address;
        }

        /// <summary>
        /// Maps a given prequalLocation object to a VerizonAddressMapper object by parsing and processing the address components.
        /// </summary>
        /// <param name="prequalLocation">A Location object containing the address information to be mapped.</param>
        /// <returns>An EbondedCarrierRequest.Verizon.AddressInput object containing the mapped address components.</returns>
        /// <remarks>
        /// This function processes the input address by splitting it into its constituent parts, such as house number, street name, street type, etc.
        /// It also handles cases where the address is provided in multiple lines or contains sub-location information.
        /// The function uses various data structures and repositories to identify and map the address components correctly.
        /// </remarks>
        public EbondedCarrierRequest.Verizon.AddressInput VerizonAddressMapper(
            Location prequalLocation
        )
        {
            EbondedCarrierRequest.Verizon.AddressInput address =
                new EbondedCarrierRequest.Verizon.AddressInput();

            string[] sAddrParts = null; //Used to split the address into its constituent parts
            string[] sAddrLines = new string[2]; //Used to split addresses if provided with multiple lines
            string[] sSubLocParts = null; //Used to split address sub locations
            string sCurSubLocType = string.Empty;
            string sCurSubLocVal = string.Empty;
            List<string> StreetTypeList = null;
            StringCollection StreetDirectionals = null;
            Dictionary<string, string> sStreetIdentifiers = null;
            string StreetAddress_Line1 = "";
            string StreetAddress_Line2 = "";
            string streetShort = "";
            Regex rgx = new Regex("[^a-zA-Z0-9 -]");

            try
            {
                //Load Verizon Mapping References
                StreetTypeList = _ebondedCarrierRepository.GetCommonStreetTypeList();
                StreetDirectionals = _ebondedCarrierRepository.LoadStreetDirectional();
                sStreetIdentifiers = _ebondedCarrierRepository.VerizonThoroughfare();

                prequalLocation.Street = rgx.Replace(prequalLocation.Street, "");
                prequalLocation.Street = prequalLocation.Street.ToUpper();

                if (
                    (
                        !string.IsNullOrEmpty(prequalLocation.Street)
                        && prequalLocation.Street.Contains(" ")
                    )
                )
                // || (!string.IsNullOrEmpty(StreetAddress_Line2) && StreetAddress_Line2.Contains(" ")))
                {
                    //Make sure the address wasn't submitted as multiple lines in 1 string
                    if (
                        !string.IsNullOrEmpty(prequalLocation.Street)
                        && prequalLocation.Street.Contains(Environment.NewLine)
                    )
                    {
                        //If no value was provided for line 2 of the address, use that to store the remaining line values
                        if (string.IsNullOrEmpty(StreetAddress_Line2))
                        {
                            prequalLocation.Street = sAddrLines[0];

                            for (int iAddLines = 1; iAddLines < sAddrLines.Length; iAddLines++)
                            {
                                if (!string.IsNullOrEmpty(StreetAddress_Line2))
                                    StreetAddress_Line2 += " ";

                                StreetAddress_Line2 += sAddrLines[iAddLines];
                            }
                        }
                        else //Line 2 was used for something else, so just merge the lines into a 1 line string separated by commas
                            prequalLocation.Street = string.Join(", ", sAddrLines);

                        //Clean up
                        if (sAddrLines != null)
                        {
                            Array.Clear(sAddrLines, 0, sAddrLines.Length);
                            Array.Resize(ref sAddrLines, 0);
                            sAddrLines = null;
                        }
                    }

                    if (
                        !string.IsNullOrEmpty(prequalLocation.Street)
                        && prequalLocation.Street.Contains(" ")
                    )
                    {
                        sAddrLines = prequalLocation.Street.Split(
                            new char[] { ' ' },
                            StringSplitOptions.RemoveEmptyEntries
                        );
                        int intStreetType = -1;
                        int prevStreetType = -1;
                        foreach (string str in sAddrLines)
                        {
                            if (Array.IndexOf(StreetTypeList.ToArray(), str.ToUpper()) != -1)
                                intStreetType = Array.IndexOf(
                                    StreetTypeList.ToArray(),
                                    str.ToUpper()
                                );

                            if (intStreetType == -1 || prevStreetType != intStreetType)
                            {
                                StreetAddress_Line1 += str + " ";
                                if (intStreetType != -1 && prevStreetType == -1)
                                    prevStreetType = intStreetType;
                            }
                        }

                        if (intStreetType != -1)
                        {
                            sAddrLines = prequalLocation.Street.Split(
                                StreetTypeList[intStreetType].ToString(),
                                StringSplitOptions.RemoveEmptyEntries
                            );
                            if (prevStreetType == -1)
                            {
                                sAddrLines[0] =
                                    StreetAddress_Line1
                                    + char.ToUpper(StreetTypeList[intStreetType].ToString().First())
                                    + (
                                        StreetTypeList[intStreetType]
                                            .ToString()
                                            .Substring(1)
                                            .ToLower()
                                    );
                            }
                            else if (
                                prevStreetType == intStreetType
                                || prevStreetType != intStreetType
                            )
                            {
                                sAddrLines[0] = StreetAddress_Line1;
                            }
                            else
                            {
                                sAddrLines[0] = StreetAddress_Line1
                                    .Split(StreetTypeList[intStreetType].ToString())[0]
                                    .ToString();
                            }
                        }
                        else
                        {
                            sAddrLines[0] = StreetAddress_Line1;
                        }

                        if (!string.IsNullOrEmpty(prequalLocation.Street2))
                        {
                            StreetAddress_Line2 = prequalLocation.Street2.TrimStart(' ');
                        }

                        sAddrParts = sAddrLines[0]
                            .Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                        //The first piece will always be the street number
                        //if(sAddrParts[0].IsNumeric())
                        address.houseNumber = sAddrParts[0];
                        bool IsExists = false;
                        bool stTypefound = false;

                        //Evaluate the remaining parts and determine what they mean
                        for (int iAddParts = sAddrParts.Length - 1; iAddParts >= 1; iAddParts--)
                        {
                            bool isNumber = false;
                            int Number;

                            //isNumber = int.TryParse(sAddrParts[iAddParts].Trim(), out Number);
                            //if (isNumber && !firstnumCheck)
                            //{
                            //    if (!string.IsNullOrEmpty(address.houseNumber))
                            //        address.houseNumber = prequalLocation.Street.Replace(sAddrParts[0], "");

                            //    else
                            //        address.houseNumber = prequalLocation.Street;

                            //    break; // stop further checking of street type
                            //}
                            //if street type found please stop checking further for street type
                            //already checked for first number

                            if (!stTypefound)
                                IsExists = StreetTypeList.Contains(
                                    sAddrParts[iAddParts].Trim().ToUpper()
                                );
                            //Consider it a street number until a non-numeric value is found
                            if (IsExists && !stTypefound)
                            {
                                address.thoroughfare += sAddrParts[iAddParts];
                                stTypefound = true;
                            }
                            else if (
                                string.IsNullOrEmpty(address.streetName)
                                && string.IsNullOrEmpty(address.streetPrefix)
                                && isNumber
                            )
                                address.houseNumber += (" " + sAddrParts[iAddParts]);
                            //Check the list of known street types if the street's name has already been found
                            else if (
                                (iAddParts == (sAddrParts.Length - 1))
                                || (
                                    !string.IsNullOrEmpty(address.streetName)
                                    && sStreetIdentifiers.TryGetValue(
                                        sAddrParts[iAddParts],
                                        out streetShort
                                    )
                                )
                            )
                            {
                                //Account for addresses like '123 Main Street SW' where 'Street' would be the StreetType and 'SW' the suffix
                                if (
                                    !string.IsNullOrEmpty(address.thoroughfare)
                                    || StreetDirectionals.Contains(sAddrParts[iAddParts])
                                )
                                {
                                    if (StreetDirectionals.Contains(sAddrParts[iAddParts]))
                                    {
                                        if (!string.IsNullOrEmpty(address.streetSuffix))
                                            address.streetSuffix += ", ";

                                        address.streetSuffix = sAddrParts[iAddParts];
                                        //Check if after directinal numric entry then stop checking for street type further
                                        if (int.TryParse(sAddrParts[iAddParts - 1], out Number))
                                        {
                                            address.streetName = prequalLocation.Street.Remove(
                                                prequalLocation.Street.LastIndexOf(
                                                    address.streetSuffix
                                                )
                                            );
                                            if (!string.IsNullOrEmpty(address.houseNumber))
                                                address.streetName = address.streetName.Replace(
                                                    address.houseNumber,
                                                    ""
                                                );
                                            //stop checking further for street type
                                            break;
                                        }
                                    }
                                    else if (IsExists && !stTypefound)
                                    {
                                        address.thoroughfare += " ";
                                        address.thoroughfare += sAddrParts[iAddParts];
                                    }
                                    else
                                    {
                                        address.streetName =
                                            sAddrParts[iAddParts] + address.streetName;
                                    }
                                }
                                else if (IsExists && !stTypefound)
                                    address.thoroughfare += sAddrParts[iAddParts];
                                else
                                {
                                    // add string in same order as it was before since iterating in reverse order
                                    if (!string.IsNullOrEmpty(address.streetName))
                                        address.streetName = string.Concat(" ", address.streetName);
                                    string temp = sAddrParts[iAddParts];
                                    address.streetName = address.streetName + temp;
                                }
                            }
                            else
                            {
                                //If the StreetName and StreetPrefix hasn't been identified yet, look in the list of known prefixes
                                if (
                                    string.IsNullOrEmpty(address.streetName)
                                    && string.IsNullOrEmpty(address.streetPrefix)
                                    && StreetDirectionals.Contains(sAddrParts[iAddParts])
                                )
                                    address.streetPrefix = sAddrParts[iAddParts];
                                //Check if street name identified and directinal prefix exists
                                else if (
                                    !string.IsNullOrEmpty(address.streetName)
                                    && string.IsNullOrEmpty(address.streetPrefix)
                                    && StreetDirectionals.Contains(sAddrParts[iAddParts])
                                )
                                    address.streetPrefix = sAddrParts[iAddParts];
                                else
                                {
                                    string name = string.Empty;
                                    //The only other piece this value can be is the StreetName
                                    if (!string.IsNullOrEmpty(address.streetName))
                                        address.streetName = string.Concat(" ", address.streetName);
                                    name = sAddrParts[iAddParts];
                                    //Add string in the left to keep street name same order as iterating in reverse order to check for number ending street name first.
                                    address.streetName = name + "" + address.streetName;
                                }
                            }
                        }
                    }
                }
                else
                    address.streetName = prequalLocation.Street; //No way to determine the address components so use StreetName as the default value holder

                if (!string.IsNullOrEmpty(StreetAddress_Line2))
                {
                    if (StreetAddress_Line2.Contains(","))
                    {
                        //The sub-location type contains multiple identifiers; for each identifier, use the 1st word as the type and the remaining as the value
                        sAddrLines = StreetAddress_Line2.Split(
                            new char[] { ',' },
                            StringSplitOptions.RemoveEmptyEntries
                        );

                        for (
                            int iLocTypeParts = 0;
                            iLocTypeParts < sAddrLines.Length;
                            iLocTypeParts++
                        )
                        {
                            sCurSubLocType = string.Empty;
                            sCurSubLocVal = string.Empty;

                            if (sAddrLines[iLocTypeParts].Contains(" "))
                                sSubLocParts = sAddrLines[iLocTypeParts]
                                    .Split(
                                        new char[] { ' ' },
                                        StringSplitOptions.RemoveEmptyEntries
                                    );
                            else
                            {
                                sSubLocParts = new string[] { };

                                Array.Resize(ref sSubLocParts, 1);
                                sSubLocParts[0] = sAddrLines[iLocTypeParts].Trim();
                            }

                            //Break the sublocation into it's constituent parts
                            sCurSubLocType = sSubLocParts[0].Trim();

                            if (sSubLocParts.Length > 1)
                            {
                                for (
                                    int iSubLocParts = 1;
                                    iSubLocParts < sSubLocParts.Length;
                                    iSubLocParts++
                                )
                                {
                                    if (!string.IsNullOrEmpty(sCurSubLocVal))
                                        sCurSubLocVal += " ";

                                    sCurSubLocVal += sSubLocParts[iSubLocParts].Trim();
                                }
                            }

                            //Store the sub location values into the appropriate fields
                            switch (iLocTypeParts)
                            {
                                case 0:
                                    address.unitType = sCurSubLocType;
                                    address.unitValue = sCurSubLocVal;

                                    break;

                                case 1:
                                    address.elevationType = sCurSubLocType;
                                    address.elevationValue = sCurSubLocVal;

                                    break;

                                default:
                                    if (string.IsNullOrEmpty(address.structureType))
                                    {
                                        address.structureType = sCurSubLocType;
                                        address.structureValue = sCurSubLocVal;
                                    }
                                    else //If there's anything left after the 3rd sub location, put it all into the SubLocation3Value
                                    {
                                        address.structureType += ", " + sCurSubLocType;

                                        if (!string.IsNullOrEmpty(sCurSubLocVal))
                                            address.structureValue += " " + sCurSubLocVal;
                                    }
                                    break;
                            }
                        }

                        //Clean up
                        if (sAddrLines != null)
                        {
                            Array.Clear(sAddrLines, 0, sAddrLines.Length);
                            Array.Resize(ref sAddrLines, 0);
                            sAddrLines = null;
                        }
                    }
                    else if (StreetAddress_Line2.Contains(" "))
                    {
                        //The first part of the 2nd line is the type, the remaining is the value (e.g. Apartment 700)
                        address.unitType = StreetAddress_Line2
                            .Substring(
                                0,
                                StreetAddress_Line2.IndexOf(" ", StringComparison.OrdinalIgnoreCase)
                            )
                            .Trim();
                        address.unitValue = StreetAddress_Line2
                            .Substring(
                                StreetAddress_Line2.IndexOf(" ", StringComparison.OrdinalIgnoreCase)
                            )
                            .Trim();
                    }
                    else
                        address.unitType = StreetAddress_Line2;
                }

                //Populate the remaining fields
                address.city =
                    (!string.IsNullOrEmpty(prequalLocation.City))
                        ? prequalLocation.City.Trim()
                        : string.Empty;
                address.zipCode =
                    (!string.IsNullOrEmpty(prequalLocation.Zip))
                        ? prequalLocation.Zip.Trim()
                        : string.Empty;
                //ret_paAddress.StateOrProvince = (!string.IsNullOrEmpty(StateOrProv)) ? StateOrProv.Trim() : string.Empty;
                //address = (!string.IsNullOrEmpty(CountryName)) ? CountryName.Trim() : string.Empty;

                //Clean up the return values
                // ret_paAddress = AddressParser_LeftOver(ret_paAddress, _sStreetDirectionals);

                address.streetName =
                    (!string.IsNullOrEmpty(address.streetName))
                        ? address.streetName.Trim()
                        : string.Empty;
                address.houseNumber =
                    (!string.IsNullOrEmpty(address.houseNumber))
                        ? address.houseNumber.Trim()
                        : string.Empty;
                address.streetPrefix =
                    (!string.IsNullOrEmpty(address.streetPrefix))
                        ? address.streetPrefix.Trim()
                        : string.Empty;
                address.thoroughfare =
                    (!string.IsNullOrEmpty(address.thoroughfare))
                        ? address.thoroughfare.Trim()
                        : string.Empty;
                address.streetSuffix =
                    (!string.IsNullOrEmpty(address.streetSuffix))
                        ? address.streetSuffix.Trim()
                        : string.Empty;

                //ret_paAddress.SubLocationType = (!string.IsNullOrEmpty(ret_paAddress.SubLocationType)) ? ret_paAddress.SubLocationType.Trim() : string.Empty;
                //ret_paAddress.SubLocationValue = (!string.IsNullOrEmpty(ret_paAddress.SubLocationValue)) ? ret_paAddress.SubLocationValue.Trim() : string.Empty;
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (2381e9cb-c433-4322-bee3-4746387199b6) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (501cbb6a-f31d-4d22-8b56-4a207ed71cd2) Exception: {ex.Message}"
                );
            }
            finally
            {
                //Clean up
                if (sSubLocParts != null)
                {
                    Array.Clear(sSubLocParts, 0, sSubLocParts.Length);
                    Array.Resize(ref sSubLocParts, 0);
                    sSubLocParts = null;
                }

                if (sAddrParts != null)
                {
                    Array.Clear(sAddrParts, 0, sAddrParts.Length);
                    Array.Resize(ref sAddrParts, 0);
                    sAddrParts = null;
                }

                if (sAddrLines != null)
                {
                    Array.Clear(sAddrLines, 0, sAddrLines.Length);
                    Array.Resize(ref sAddrLines, 0);
                    sAddrLines = null;
                }
            }

            return address;
        }

        /// <summary>
        /// Automatically attempts to select a closest match address from the Verizon V2 POQ API
        /// </summary>
        /// <param name="verizonPlace">The Verizon place with base + sub address info</param>
        /// <param name="requestID">ID of the Request</param>
        /// <param name="quoteLocationProductID">The ID of the Quote Location Product</param>
        /// <param name="initialRequest">Initial Address requested for comparison to the Response Addresses</param>
        /// <returns>The closest match Verizon V2 POQ Address if found</returns>
        public Verizon.V2AddressInput VerizonV2AutoAddressMapper(
            VerizonV2Response.BBProductOfferingQualificationItem.BBProduct.BBPlace verizonPlace,
            int requestID,
            int quoteLocationProductID,
            Verizon.V2AddressInput initialRequest
        )
        {
            Verizon.V2AddressInput v2ClosestAddess = new Verizon.V2AddressInput();

            // Find base address id and when no sub location id first, just base address no sub loc
            if (
                StringHelper.CompareString(
                    verizonPlace.geographicAddress.zipCode,
                    initialRequest.zipCode,
                    StringHelper.ComparisonType.Equals
                )
            )
            {
                //var firstVerizonSubLoc = verizonPlace.geographicAddress.geographicSubAddress.FirstOrDefault();
                var firstRequestSubLoc = initialRequest.geographicSubAddress.FirstOrDefault();

                v2ClosestAddess.addressId = verizonPlace.geographicAddress.addressId;
                v2ClosestAddess.houseNumber = verizonPlace.geographicAddress.houseNumber;
                v2ClosestAddess.houseNumberSuffix = verizonPlace
                    .geographicAddress
                    .houseNumberSuffix;
                v2ClosestAddess.streetPrefix = verizonPlace.geographicAddress.streetPrefix;
                v2ClosestAddess.streetName = verizonPlace.geographicAddress.streetName;
                v2ClosestAddess.streetSuffix = verizonPlace.geographicAddress.streetSuffix;
                v2ClosestAddess.thoroughfare = verizonPlace.geographicAddress.thoroughfare;
                v2ClosestAddess.city = verizonPlace.geographicAddress.city;
                v2ClosestAddess.stateOrProvince = verizonPlace.geographicAddress.stateOrProvince;
                v2ClosestAddess.zipCode = verizonPlace.geographicAddress.zipCode;
                v2ClosestAddess.country = verizonPlace.geographicAddress.country;

                if (
                    string.IsNullOrEmpty(firstRequestSubLoc.subUnitType)
                    && string.IsNullOrEmpty(firstRequestSubLoc.subUnitValue)
                    && string.IsNullOrEmpty(firstRequestSubLoc.levelType)
                    && string.IsNullOrEmpty(firstRequestSubLoc.levelNumber)
                    && string.IsNullOrEmpty(firstRequestSubLoc.structureType)
                    && string.IsNullOrEmpty(firstRequestSubLoc.structureValue)
                )
                {
                    // No Sub Loc
                    v2ClosestAddess.geographicSubAddress =
                        new List<Verizon.V2AddressInput.GeographicSubLocationAddress>
                        {
                            new Verizon.V2AddressInput.GeographicSubLocationAddress(),
                        };
                }
                else
                {
                    // Sub Loc involved
                    var foundVerizonSubLoc = verizonPlace
                        .geographicAddress.geographicSubAddress.Where(subLoc =>
                            (
                                StringHelper.CompareString(
                                    subLoc.subUnitType,
                                    firstRequestSubLoc.subUnitType,
                                    StringHelper.ComparisonType.Equals
                                )
                                && StringHelper.CompareString(
                                    subLoc.subUnitValue,
                                    firstRequestSubLoc.subUnitValue,
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                            || (
                                StringHelper.CompareString(
                                    subLoc.subUnitValue,
                                    firstRequestSubLoc.levelType,
                                    StringHelper.ComparisonType.Equals
                                )
                                && StringHelper.CompareString(
                                    subLoc.subUnitValue,
                                    firstRequestSubLoc.levelNumber,
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                            || (
                                StringHelper.CompareString(
                                    subLoc.subUnitValue,
                                    firstRequestSubLoc.structureType,
                                    StringHelper.ComparisonType.Equals
                                )
                                && StringHelper.CompareString(
                                    subLoc.subUnitValue,
                                    firstRequestSubLoc.structureValue,
                                    StringHelper.ComparisonType.Equals
                                )
                            )
                        )
                        .FirstOrDefault();

                    if (foundVerizonSubLoc != null)
                    {
                        v2ClosestAddess.geographicSubAddress =
                            new List<Verizon.V2AddressInput.GeographicSubLocationAddress>
                            {
                                new Verizon.V2AddressInput.GeographicSubLocationAddress
                                {
                                    addressId = foundVerizonSubLoc.addressId,
                                    subUnitType = foundVerizonSubLoc.subUnitType,
                                    subUnitValue = foundVerizonSubLoc.subUnitValue,
                                    levelType = foundVerizonSubLoc.levelType,
                                    levelNumber = foundVerizonSubLoc.levelNumber,
                                    structureValue = foundVerizonSubLoc.structureValue,
                                    structureType = foundVerizonSubLoc.structureType,
                                },
                            };

                        v2ClosestAddess.addressId = "";
                    }
                    else
                    {
                        // Check if Verizon converted SUIT -> UNIT
                        if (
                            StringHelper.CompareString(
                                firstRequestSubLoc.subUnitType,
                                "SUIT",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        {
                            foundVerizonSubLoc = verizonPlace
                                .geographicAddress.geographicSubAddress.Where(subLoc =>
                                    (
                                        StringHelper.CompareString(
                                            subLoc.subUnitType,
                                            "UNIT",
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            subLoc.subUnitValue,
                                            firstRequestSubLoc.subUnitValue,
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                    || (
                                        StringHelper.CompareString(
                                            subLoc.subUnitValue,
                                            firstRequestSubLoc.levelType,
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            subLoc.subUnitValue,
                                            firstRequestSubLoc.levelNumber,
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                    || (
                                        StringHelper.CompareString(
                                            subLoc.subUnitValue,
                                            firstRequestSubLoc.structureType,
                                            StringHelper.ComparisonType.Equals
                                        )
                                        && StringHelper.CompareString(
                                            subLoc.subUnitValue,
                                            firstRequestSubLoc.structureValue,
                                            StringHelper.ComparisonType.Equals
                                        )
                                    )
                                )
                                .FirstOrDefault();

                            if (foundVerizonSubLoc != null)
                            {
                                // TODO: If we selected a UNIT when SUIT was requested - need some alert on the response to showcase in A3.
                                v2ClosestAddess.geographicSubAddress =
                                    new List<Verizon.V2AddressInput.GeographicSubLocationAddress>
                                    {
                                        new Verizon.V2AddressInput.GeographicSubLocationAddress
                                        {
                                            addressId = foundVerizonSubLoc.addressId,
                                            subUnitType = foundVerizonSubLoc.subUnitType,
                                            subUnitValue = foundVerizonSubLoc.subUnitValue,
                                            levelType = foundVerizonSubLoc.levelType,
                                            levelNumber = foundVerizonSubLoc.levelNumber,
                                            structureValue = foundVerizonSubLoc.structureValue,
                                            structureType = foundVerizonSubLoc.structureType,
                                        },
                                    };

                                v2ClosestAddess.addressId = "";
                            }
                            else
                            {
                                v2ClosestAddess.geographicSubAddress =
                                    new List<Verizon.V2AddressInput.GeographicSubLocationAddress>
                                    {
                                        new Verizon.V2AddressInput.GeographicSubLocationAddress(),
                                    };
                            }
                        }
                        else
                        {
                            v2ClosestAddess.geographicSubAddress =
                                new List<Verizon.V2AddressInput.GeographicSubLocationAddress>
                                {
                                    new Verizon.V2AddressInput.GeographicSubLocationAddress(),
                                };
                        }
                    }
                }
            }

            return v2ClosestAddess;
        }

        /// <summary>
        /// Maps a VerizonResponse.ResponseObject to an EbondedCarrierRequest.Verizon.PrequalRequest object.
        /// </summary>
        /// <param name="verizonMappedResponse">The VerizonResponse.ResponseObject containing the address information to be mapped.</param>
        /// <param name="quoteRequestLocationProductId">The Quote Request Location Product ID to be used for generating the messageId in the PrequalRequest object.</param>
        /// <param name="location">The Location object containing the state and zip code information to be used in the PrequalRequest object.</param>
        /// <returns>An EbondedCarrierRequest.Verizon.PrequalRequest object with the mapped address information from the VerizonResponse.ResponseObject.</returns>
        /// <remarks>
        /// This function takes a VerizonResponse.ResponseObject and maps its address information to an EbondedCarrierRequest.Verizon.PrequalRequest object.
        /// It also sets the messageId, interactDate, companyCode, stateOrProvince, and workingTelephoneNumber properties of the PrequalRequest object.
        /// If the exactMatchAddressIndicator property of the VerizonResponse.ResponseObject is "No", the function will attempt to find the best matching address
        /// based on house number, street name, city, and zip code. If a matching address is found, it will be used to populate the address properties of the
        /// PrequalRequest object. If no matching address is found, the function will return a PrequalRequest object with an empty address.
        /// </remarks>
        public EbondedCarrierRequest.Verizon.PrequalRequest VerizonAutoAddressMapper(
            VerizonResponse.ResponseObject verizonMappedResponse,
            int quoteRequestLocationProductId,
            StandardizedAddress location
        )
        {
            EbondedCarrierRequest.Verizon.PrequalRequest prequalRequest =
                new EbondedCarrierRequest.Verizon.PrequalRequest();

            prequalRequest.messageId = "GRT" + quoteRequestLocationProductId;
            prequalRequest.interactionDate = DateTime.Now.ToString();
            prequalRequest.companyCode = "GIM";
            prequalRequest.stateOrProvince = location.State;
            prequalRequest.workingTelephoneNumber = "";
            var zipSplit = location.ZipCode.Split("-", StringSplitOptions.TrimEntries);
            string zip = zipSplit.FirstOrDefault();

            if (verizonMappedResponse.exactMatchAddressIndicator == "No")
            {
                List<VerizonResponse.AddressOutput> addressOutputs = verizonMappedResponse.address;
                if (addressOutputs != null)
                {
                    int TotalRows = addressOutputs.Count;

                    int houseNumber = addressOutputs
                        .Where(x =>
                            x.houseNumber.Contains(addressOutputs[0].houseNumber.ToString())
                        )
                        .Count();
                    int streetName = addressOutputs
                        .Where(x => x.streetName.Contains(addressOutputs[0].streetName.ToString()))
                        .Count();
                    int city = addressOutputs
                        .Where(x => x.city.Contains(addressOutputs[0].city.ToString()))
                        .Count();
                    int zipCode = addressOutputs
                        .Where(x => x.zipCode.Contains(addressOutputs[0].zipCode.ToString()))
                        .Count();
                    VerizonResponse.AddressOutput firstUnit = addressOutputs
                        .Where(x => x.unitValue.Contains("100"))
                        .FirstOrDefault();

                    if (TotalRows == houseNumber && TotalRows == streetName && TotalRows == zipCode)
                    {
                        int i = addressOutputs.Count == 1 ? 0 : 1;
                        if (firstUnit == null && addressOutputs[i].zipCode == zip)
                        {
                            prequalRequest.address =
                                new EbondedCarrierRequest.Verizon.AddressInput();
                            prequalRequest.address.addressId = addressOutputs[i].addressId;
                            prequalRequest.address.city = addressOutputs[i].city;
                            prequalRequest.address.elevationType = addressOutputs[i].elevationType;
                            prequalRequest.address.elevationValue = addressOutputs[
                                i
                            ].elevationValue;
                            prequalRequest.address.houseNumber = addressOutputs[i].houseNumber;
                            prequalRequest.address.houseNumberSuffix = addressOutputs[
                                i
                            ].houseNumberSuffix;
                            prequalRequest.address.streetName = addressOutputs[i].streetName;
                            prequalRequest.address.streetPrefix = addressOutputs[i].streetPrefix;
                            prequalRequest.address.streetSuffix = addressOutputs[i].streetSuffix;
                            prequalRequest.address.structureType = addressOutputs[i].structureType;
                            prequalRequest.address.structureValue = addressOutputs[
                                i
                            ].structureValue;
                            prequalRequest.address.thoroughfare = addressOutputs[i].thoroughfare;
                            prequalRequest.address.unitType = addressOutputs[i].unitType;
                            prequalRequest.address.unitValue = addressOutputs[i].unitValue;
                            prequalRequest.address.zipCode = addressOutputs[i].zipCode;
                        }
                        else if (firstUnit != null && firstUnit?.zipCode == zip)
                        {
                            prequalRequest.address =
                                new EbondedCarrierRequest.Verizon.AddressInput();
                            prequalRequest.address.addressId = firstUnit.addressId;
                            prequalRequest.address.city = firstUnit.city;
                            prequalRequest.address.elevationType = firstUnit.elevationType;
                            prequalRequest.address.elevationValue = firstUnit.elevationValue;
                            prequalRequest.address.houseNumber = firstUnit.houseNumber;
                            prequalRequest.address.houseNumberSuffix = firstUnit.houseNumberSuffix;
                            prequalRequest.address.streetName = firstUnit.streetName;
                            prequalRequest.address.streetPrefix = firstUnit.streetPrefix;
                            prequalRequest.address.streetSuffix = firstUnit.streetSuffix;
                            prequalRequest.address.structureType = firstUnit.structureType;
                            prequalRequest.address.structureValue = firstUnit.structureValue;
                            prequalRequest.address.thoroughfare = firstUnit.thoroughfare;
                            prequalRequest.address.unitType = firstUnit.unitType;
                            prequalRequest.address.unitValue = firstUnit.unitValue;
                            prequalRequest.address.zipCode = firstUnit.zipCode;
                        }
                    }
                    else if (
                        TotalRows == houseNumber
                        && TotalRows == streetName
                        && TotalRows == city
                    )
                    {
                        int i = addressOutputs.Count - 1;
                        if (addressOutputs[i].zipCode == zip)
                        {
                            prequalRequest.address =
                                new EbondedCarrierRequest.Verizon.AddressInput();
                            prequalRequest.address.addressId = addressOutputs[i].addressId;
                            prequalRequest.address.city = addressOutputs[i].city;
                            prequalRequest.address.elevationType = addressOutputs[i].elevationType;
                            prequalRequest.address.elevationValue = addressOutputs[
                                i
                            ].elevationValue;
                            prequalRequest.address.houseNumber = addressOutputs[i].houseNumber;
                            prequalRequest.address.houseNumberSuffix = addressOutputs[
                                i
                            ].houseNumberSuffix;
                            prequalRequest.address.streetName = addressOutputs[i].streetName;
                            prequalRequest.address.streetPrefix = addressOutputs[i].streetPrefix;
                            prequalRequest.address.streetSuffix = addressOutputs[i].streetSuffix;
                            prequalRequest.address.structureType = addressOutputs[i].structureType;
                            prequalRequest.address.structureValue = addressOutputs[
                                i
                            ].structureValue;
                            prequalRequest.address.thoroughfare = addressOutputs[i].thoroughfare;
                            prequalRequest.address.unitType = addressOutputs[i].unitType;
                            prequalRequest.address.unitValue = addressOutputs[i].unitValue;
                            prequalRequest.address.zipCode = addressOutputs[i].zipCode;
                        }
                    }
                }
                else { }
            }
            return prequalRequest;
        }

        /// <summary>
        /// Maps the Verizon response to a DataTable and handles alternate addresses.
        /// </summary>
        /// <param name="verizonResponse">The Verizon response object to be mapped.</param>
        /// <param name="RequestID">The request ID associated with the Verizon response.</param>
        /// <param name="QuoteLocationProductID">The quote location product ID associated with the Verizon response.</param>
        /// <param name="altAddressIn">The input DataTable containing alternate addresses.</param>
        /// <param name="altAddressOut">The output DataTable containing alternate addresses after processing.</param>
        /// <returns>A DataTable containing the mapped Verizon response data.</returns>
        /// <remarks>
        /// This function processes the Verizon response object, maps its data to a DataTable, and handles alternate addresses.
        /// It also updates the input DataTable with the processed alternate addresses and returns the mapped Verizon response data.
        /// </remarks>
        public DataTable VerizonResponseMapper(
            VerizonResponse.ResponseObject verizonResponse,
            int RequestID,
            int QuoteLocationProductID,
            DataTable altAddressIn,
            out DataTable altAddressOut
        )
        {
            altAddressOut = _ebondedCarrierRepository.AlternateAddress();
            DataTable verizonResponseTable = _ebondedCarrierRepository.VerizonReponse();
            VerizonResponse.ResponseObject verizonMappedResponse = verizonResponse;
            DataRow responseRow = verizonResponseTable.NewRow();
            altAddressOut.Merge(altAddressIn);
            try
            {
                if (verizonResponse.errors == null)
                {
                    if (verizonMappedResponse.broadBandQualifiedProducts != null)
                    {
                        for (
                            int i = 0;
                            i <= verizonMappedResponse.broadBandQualifiedProducts.Count - 1;
                            i++
                        )
                        {
                            int productCount = 0;
                            if (
                                verizonMappedResponse.broadBandQualifiedProducts[i].dsl != null
                                && verizonMappedResponse.broadBandQualifiedProducts[i].dsl.business
                                    != null
                            )
                                productCount = 1;

                            for (int n = 0; n < productCount; n++)
                            {
                                responseRow.Table.PrimaryKey = null;
                                responseRow = verizonResponseTable.NewRow();
                                responseRow["RequestID"] = RequestID;
                                responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                                responseRow["ErrorMessage"] = verizonMappedResponse.errors;

                                if (verizonMappedResponse.rangeAddress != null)
                                {
                                    responseRow["rangeStartNumber"] = Convert.ToString(
                                        verizonMappedResponse.rangeAddress[0].rangeStartNumber
                                    );
                                    responseRow["rangeEndNumber"] = Convert.ToString(
                                        verizonMappedResponse.rangeAddress[0].rangeEndNumber
                                    );
                                    responseRow["rangeSideType"] = Convert.ToString(
                                        verizonMappedResponse.rangeAddress[0].rangeSideType
                                    );
                                }
                                else
                                {
                                    responseRow["rangeStartNumber"] = "";
                                    responseRow["rangeEndNumber"] = "";
                                    responseRow["rangeSideType"] = "";
                                }
                                responseRow["InteractionDate"] = DateTime.Now;
                                responseRow["CompanyCode"] = verizonMappedResponse.companyCode;
                                responseRow["ExactMatchAddressIndicator"] =
                                    verizonMappedResponse.exactMatchAddressIndicator != "No";
                                responseRow["RangeAddressIndicator"] =
                                    verizonMappedResponse.rangeAddressIndicator != "No";
                                responseRow["ExistingFIOSCustomerIndicator"] =
                                    verizonMappedResponse.existingFIOSCustomerIndicator != "No";
                                responseRow["FttiCapableIndicator"] = false;
                                responseRow["DslCapableIndicator"] =
                                    verizonMappedResponse.dslCapableIndicator != "No";
                                responseRow["AddressBuildIndicator"] =
                                    verizonMappedResponse.addressBuildIndicator != "No";
                                responseRow["EstimatedBuildPlanInfo"] = false;
                                responseRow["broadbandQualifiedProduct"] = "";
                                responseRow["maximumDownloadSpeed"] = "";
                                responseRow["maximumUploadSpeed"] = "";
                                responseRow["GraniteProductFamily"] = "";
                                responseRow["GraniteProductType"] = "";
                                responseRow["GraniteProductDescription"] = "";
                                responseRow["GraniteProductGroup"] = "Copper";
                                responseRow["GraniteAccessType"] = "Dry Loop";

                                //Map to granite product
                                if (verizonMappedResponse.dslCapableIndicator != "No")
                                {
                                    if (verizonMappedResponse.broadBandQualifiedProducts != null)
                                    {
                                        if (
                                            verizonMappedResponse
                                                .broadBandQualifiedProducts[i]
                                                .dsl
                                                .business != null
                                        )
                                        {
                                            responseRow["broadbandQualifiedProduct"] =
                                                "DSL - Business";
                                            responseRow["maximumDownloadSpeed"] = Convert.ToString(
                                                verizonMappedResponse
                                                    .broadBandQualifiedProducts[i]
                                                    .dsl
                                                    .business
                                                    .maximumDownloadSpeed
                                            );
                                            responseRow["maximumUploadSpeed"] = Convert.ToString(
                                                verizonMappedResponse
                                                    .broadBandQualifiedProducts[i]
                                                    .dsl
                                                    .business
                                                    .maximumUploadSpeed
                                            );
                                            //verizonMappedResponse.broadBandQualifiedProducts[i].dsl.business = null;
                                            verizonMappedResponse.dslCapableIndicator = "No";
                                        }
                                    }
                                }

                                responseRow["GraniteProductDetail1"] = "";
                                responseRow["GraniteProductDetail2"] = "";
                                responseRow["GraniteProductDetail3"] = "";
                                responseRow["GraniteVendor"] = "Verizon";
                                responseRow["GraniteSpeed"] = "";
                                responseRow["GraniteSpeedUnit"] = "";

                                if (verizonMappedResponse.address != null)
                                {
                                    //map alt adress
                                    if (verizonMappedResponse.address.Count > 1)
                                    {
                                        foreach (
                                            VerizonResponse.AddressOutput address in verizonMappedResponse.address
                                        )
                                        {
                                            DataRow addressRow = altAddressOut.NewRow();

                                            addressRow["RequestID"] = RequestID;
                                            addressRow["QuoteLocationProductID"] =
                                                QuoteLocationProductID;
                                            addressRow["Address"] = address.addressId;
                                            addressRow["houseNumber"] = Convert.ToString(
                                                address.houseNumber
                                            );
                                            addressRow["houseNumberSuffix"] = Convert.ToString(
                                                address.houseNumberSuffix
                                            );
                                            addressRow["streetPrefix"] = Convert.ToString(
                                                address.streetPrefix
                                            );
                                            addressRow["streetName"] = Convert.ToString(
                                                address.streetName
                                            );
                                            addressRow["streetSuffix"] = Convert.ToString(
                                                address.streetSuffix
                                            );
                                            addressRow["Thoroughfare"] = Convert.ToString(
                                                address.thoroughfare
                                            );
                                            addressRow["unitType"] = Convert.ToString(
                                                address.unitType
                                            );
                                            addressRow["unitValue"] = Convert.ToString(
                                                address.unitValue
                                            );
                                            addressRow["elevationType"] = Convert.ToString(
                                                address.elevationType
                                            );
                                            addressRow["elevationValue"] = Convert.ToString(
                                                address.elevationValue
                                            );
                                            addressRow["structureType"] = Convert.ToString(
                                                address.structureType
                                            );
                                            addressRow["structureValue"] = Convert.ToString(
                                                address.structureValue
                                            );
                                            if (verizonMappedResponse.rangeAddress != null)
                                            {
                                                addressRow["rangeStartNumber"] = Convert.ToString(
                                                    verizonMappedResponse
                                                        .rangeAddress[0]
                                                        .rangeStartNumber
                                                );
                                                addressRow["rangeEndNumber"] = Convert.ToString(
                                                    verizonMappedResponse
                                                        .rangeAddress[0]
                                                        .rangeEndNumber
                                                );
                                                addressRow["rangeSideType"] = Convert.ToString(
                                                    verizonMappedResponse
                                                        .rangeAddress[0]
                                                        .rangeSideType
                                                );
                                            }
                                            addressRow["City"] = address.city;
                                            addressRow["ZipCode"] = address.zipCode;
                                            altAddressOut.Rows.Add(addressRow);
                                        }
                                    }
                                    else
                                    {
                                        responseRow["Address"] =
                                            verizonMappedResponse.address[0].houseNumber
                                            + " "
                                            + Convert.ToString(
                                                verizonMappedResponse.address[0].streetName
                                            )
                                            + " "
                                            + Convert.ToString(
                                                verizonMappedResponse.address[0].thoroughfare
                                            );
                                        responseRow["houseNumber"] = verizonMappedResponse
                                            .address[0]
                                            .houseNumber;
                                        responseRow["houseNumberSuffix"] = Convert.ToString(
                                            verizonMappedResponse.address[0].houseNumberSuffix
                                        );
                                        responseRow["streetPrefix"] = Convert.ToString(
                                            verizonMappedResponse.address[0].streetPrefix
                                        );
                                        responseRow["streetName"] = Convert.ToString(
                                            verizonMappedResponse.address[0].streetName
                                        );
                                        responseRow["streetSuffix"] = Convert.ToString(
                                            verizonMappedResponse.address[0].streetSuffix
                                        );
                                        responseRow["Thoroughfare"] = Convert.ToString(
                                            verizonMappedResponse.address[0].thoroughfare
                                        );
                                        responseRow["unitType"] = Convert.ToString(
                                            verizonMappedResponse.address[0].unitType
                                        );
                                        responseRow["unitValue"] = Convert.ToString(
                                            verizonMappedResponse.address[0].unitValue
                                        );
                                        responseRow["elevationType"] = Convert.ToString(
                                            verizonMappedResponse.address[0].elevationType
                                        );
                                        responseRow["elevationValue"] = Convert.ToString(
                                            verizonMappedResponse.address[0].elevationValue
                                        );
                                        responseRow["structureType"] = Convert.ToString(
                                            verizonMappedResponse.address[0].structureType
                                        );
                                        responseRow["structureValue"] = Convert.ToString(
                                            verizonMappedResponse.address[0].structureValue
                                        );
                                        responseRow["City"] = verizonMappedResponse.address[0].city;
                                        responseRow["ZipCode"] = verizonMappedResponse
                                            .address[0]
                                            .zipCode;
                                    }
                                }

                                //Map range Addresses
                                if (
                                    verizonMappedResponse.rangeAddress != null
                                    && verizonMappedResponse.rangeAddress.Count > 1
                                )
                                {
                                    foreach (
                                        VerizonResponse.RangeAddress address in verizonMappedResponse.rangeAddress
                                    )
                                    {
                                        DataRow addressRow = altAddressOut.NewRow();

                                        addressRow["RequestID"] = RequestID;
                                        addressRow["QuoteLocationProductID"] =
                                            QuoteLocationProductID;
                                        addressRow["Address"] = address.rangeSideType;
                                        addressRow["houseNumber"] = "";
                                        addressRow["houseNumberSuffix"] = "";
                                        addressRow["streetPrefix"] = Convert.ToString(
                                            address.streetPrefix
                                        );
                                        addressRow["streetName"] = Convert.ToString(
                                            address.streetName
                                        );
                                        addressRow["streetSuffix"] = Convert.ToString(
                                            address.streetSuffix
                                        );
                                        addressRow["Thoroughfare"] = Convert.ToString(
                                            address.thoroughfare
                                        );
                                        addressRow["unitType"] = "";
                                        addressRow["unitValue"] = "";
                                        addressRow["elevationType"] = "";
                                        addressRow["elevationValue"] = "";
                                        addressRow["structureType"] = "";
                                        addressRow["structureValue"] = "";
                                        addressRow["rangeStartNumber"] = Convert.ToString(
                                            address.rangeStartNumber
                                        );
                                        addressRow["rangeEndNumber"] = Convert.ToString(
                                            address.rangeEndNumber
                                        );
                                        addressRow["rangeSideType"] = Convert.ToString(
                                            address.rangeSideType
                                        );
                                        addressRow["City"] = address.city;
                                        addressRow["ZipCode"] = address.zipCode;
                                        altAddressOut.Rows.Add(addressRow);
                                    }
                                }
                                verizonResponseTable.Rows.Add(responseRow);
                            }
                        }
                    }
                    else
                    {
                        responseRow["RequestID"] = RequestID;
                        responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                        responseRow["ErrorMessage"] = verizonMappedResponse.errors;
                        responseRow["rangeStartNumber"] = "";
                        responseRow["rangeEndNumber"] = "";
                        responseRow["rangeSideType"] = "";
                        responseRow["InteractionDate"] = DateTime.Now;
                        responseRow["CompanyCode"] = verizonMappedResponse.companyCode;
                        responseRow["ExactMatchAddressIndicator"] =
                            verizonMappedResponse.exactMatchAddressIndicator != "No";
                        responseRow["RangeAddressIndicator"] =
                            verizonMappedResponse.rangeAddressIndicator != "No";
                        responseRow["ExistingFIOSCustomerIndicator"] =
                            verizonMappedResponse.existingFIOSCustomerIndicator != "No";
                        responseRow["FttiCapableIndicator"] = false;
                        responseRow["DslCapableIndicator"] =
                            verizonMappedResponse.dslCapableIndicator != "No";
                        responseRow["AddressBuildIndicator"] =
                            verizonMappedResponse.addressBuildIndicator != "No";
                        responseRow["EstimatedBuildPlanInfo"] = false;
                        responseRow["maximumDownloadSpeed"] = "";
                        responseRow["maximumUploadSpeed"] = "";
                        responseRow["GraniteProductFamily"] = "Verizon";
                        responseRow["GraniteProductType"] = "";
                        responseRow["GraniteProductDescription"] = "";
                        responseRow["GraniteProductDetail1"] = "";
                        responseRow["GraniteProductDetail2"] = "";
                        responseRow["GraniteProductDetail3"] = "";
                        responseRow["GraniteVendor"] = "Verizon";
                        responseRow["GraniteSpeed"] = "";
                        responseRow["GraniteSpeedUnit"] = "";
                        responseRow["GraniteProductGroup"] = "Copper";
                        responseRow["GraniteAccessType"] = "Dry Loop";

                        //Map to granite product
                        if (verizonMappedResponse.dslCapableIndicator != "No")
                        {
                            responseRow["broadbandQualifiedProduct"] = "DSL - Business";
                        }
                        else
                        {
                            responseRow["broadbandQualifiedProduct"] = "";
                        }

                        if (verizonMappedResponse.address != null)
                        {
                            //map alt adress
                            if (verizonMappedResponse.address.Count > 1)
                            {
                                foreach (
                                    VerizonResponse.AddressOutput address in verizonMappedResponse.address
                                )
                                {
                                    DataRow addressRow = altAddressOut.NewRow();

                                    addressRow["RequestID"] = RequestID;
                                    addressRow["QuoteLocationProductID"] = QuoteLocationProductID;
                                    addressRow["Address"] = address.addressId;
                                    addressRow["houseNumber"] = Convert.ToString(
                                        address.houseNumber
                                    );
                                    addressRow["houseNumberSuffix"] = Convert.ToString(
                                        address.houseNumberSuffix
                                    );
                                    addressRow["streetPrefix"] = Convert.ToString(
                                        address.streetPrefix
                                    );
                                    addressRow["streetName"] = Convert.ToString(address.streetName);
                                    addressRow["streetSuffix"] = Convert.ToString(
                                        address.streetSuffix
                                    );
                                    addressRow["Thoroughfare"] = Convert.ToString(
                                        address.thoroughfare
                                    );
                                    addressRow["unitType"] = Convert.ToString(address.unitType);
                                    addressRow["unitValue"] = Convert.ToString(address.unitValue);
                                    addressRow["elevationType"] = Convert.ToString(
                                        address.elevationType
                                    );
                                    addressRow["elevationValue"] = Convert.ToString(
                                        address.elevationValue
                                    );
                                    addressRow["structureType"] = Convert.ToString(
                                        address.structureType
                                    );
                                    addressRow["structureValue"] = Convert.ToString(
                                        address.structureValue
                                    );
                                    if (verizonMappedResponse.rangeAddress != null)
                                    {
                                        addressRow["rangeStartNumber"] = Convert.ToString(
                                            verizonMappedResponse.rangeAddress[0].rangeStartNumber
                                        );
                                        addressRow["rangeEndNumber"] = Convert.ToString(
                                            verizonMappedResponse.rangeAddress[0].rangeEndNumber
                                        );
                                        addressRow["rangeSideType"] = Convert.ToString(
                                            verizonMappedResponse.rangeAddress[0].rangeSideType
                                        );
                                    }
                                    addressRow["City"] = address.city;
                                    addressRow["ZipCode"] = address.zipCode;
                                    altAddressOut.Rows.Add(addressRow);
                                }
                            }
                            else
                            {
                                responseRow["Address"] =
                                    verizonMappedResponse.address[0].houseNumber
                                    + " "
                                    + Convert.ToString(verizonMappedResponse.address[0].streetName)
                                    + " "
                                    + Convert.ToString(
                                        verizonMappedResponse.address[0].thoroughfare
                                    );
                                responseRow["houseNumber"] = verizonMappedResponse
                                    .address[0]
                                    .houseNumber;
                                responseRow["houseNumberSuffix"] = Convert.ToString(
                                    verizonMappedResponse.address[0].houseNumberSuffix
                                );
                                responseRow["streetPrefix"] = Convert.ToString(
                                    verizonMappedResponse.address[0].streetPrefix
                                );
                                responseRow["streetName"] = Convert.ToString(
                                    verizonMappedResponse.address[0].streetName
                                );
                                responseRow["streetSuffix"] = Convert.ToString(
                                    verizonMappedResponse.address[0].streetSuffix
                                );
                                responseRow["Thoroughfare"] = Convert.ToString(
                                    verizonMappedResponse.address[0].thoroughfare
                                );
                                responseRow["unitType"] = Convert.ToString(
                                    verizonMappedResponse.address[0].unitType
                                );
                                responseRow["unitValue"] = Convert.ToString(
                                    verizonMappedResponse.address[0].unitValue
                                );
                                responseRow["elevationType"] = Convert.ToString(
                                    verizonMappedResponse.address[0].elevationType
                                );
                                responseRow["elevationValue"] = Convert.ToString(
                                    verizonMappedResponse.address[0].elevationValue
                                );
                                responseRow["structureType"] = Convert.ToString(
                                    verizonMappedResponse.address[0].structureType
                                );
                                responseRow["structureValue"] = Convert.ToString(
                                    verizonMappedResponse.address[0].structureValue
                                );
                                responseRow["City"] = verizonMappedResponse.address[0].city;
                                responseRow["ZipCode"] = verizonMappedResponse.address[0].zipCode;
                            }
                        }

                        //Map range Addresses
                        if (
                            verizonMappedResponse.rangeAddress != null
                            && verizonMappedResponse.rangeAddress.Count > 1
                        )
                        {
                            foreach (
                                VerizonResponse.RangeAddress address in verizonMappedResponse.rangeAddress
                            )
                            {
                                DataRow addressRow = altAddressOut.NewRow();

                                addressRow["RequestID"] = RequestID;
                                addressRow["QuoteLocationProductID"] = QuoteLocationProductID;
                                addressRow["Address"] = address.rangeSideType;
                                addressRow["houseNumber"] = "";
                                addressRow["houseNumberSuffix"] = "";
                                addressRow["streetPrefix"] = Convert.ToString(address.streetPrefix);
                                addressRow["streetName"] = Convert.ToString(address.streetName);
                                addressRow["streetSuffix"] = Convert.ToString(address.streetSuffix);
                                addressRow["Thoroughfare"] = Convert.ToString(address.thoroughfare);
                                addressRow["unitType"] = "";
                                addressRow["unitValue"] = "";
                                addressRow["elevationType"] = "";
                                addressRow["elevationValue"] = "";
                                addressRow["structureType"] = "";
                                addressRow["structureValue"] = "";
                                addressRow["rangeStartNumber"] = Convert.ToString(
                                    address.rangeStartNumber
                                );
                                addressRow["rangeEndNumber"] = Convert.ToString(
                                    address.rangeEndNumber
                                );
                                addressRow["rangeSideType"] = Convert.ToString(
                                    address.rangeSideType
                                );
                                addressRow["City"] = address.city;
                                addressRow["ZipCode"] = address.zipCode;
                                altAddressOut.Rows.Add(addressRow);
                            }
                        }
                        verizonResponseTable.Rows.Add(responseRow);
                    }
                }
                else
                {
                    responseRow["RequestID"] = RequestID;
                    responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                    responseRow["ErrorMessage"] = verizonMappedResponse.errors;
                    responseRow["InteractionDate"] = DateTime.Now;
                    responseRow["broadbandQualifiedProduct"] = "";
                    responseRow["maximumDownloadSpeed"] = "";
                    responseRow["maximumUploadSpeed"] = "";
                    responseRow["GraniteProductFamily"] = "";
                    responseRow["GraniteProductType"] = "";
                    responseRow["GraniteProductDescription"] = "";

                    verizonResponseTable.Rows.Add(responseRow);
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (f729a8d4-23e7-45e8-8b46-8a05791826d2) Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (f729a8d4-23e7-45e8-8b46-8a05791826d2) Exception: {ex.Message}"
                );
            }

            return verizonResponseTable;
        }

        /// <summary>
        /// Maps Alternate addresses from the first Verizon V2 POQ API if required
        /// </summary>
        /// <param name="RequestID">The ID of the Request</param>
        /// <param name="QuoteLocationProductID">ID of the Quote Location Product</param>
        /// <param name="verizonAddress">Verizon V2 POQ Addresses</param>
        /// <param name="altAddressIn">Table to send data out in</param>
        public void VerizonV2AltAddressMapper(
            int RequestID,
            int QuoteLocationProductID,
            VerizonV2Response.BBProductOfferingQualificationItem.BBProduct.BBPlace.BBGeographicAddress verizonAddress,
            out DataTable altAddressIn
        )
        {
            altAddressIn = _ebondedCarrierRepository.AlternateAddress();

            foreach (var subLoc in verizonAddress.geographicSubAddress)
            {
                DataRow altAddressRow = altAddressIn.NewRow();

                altAddressRow["RequestID"] = RequestID;
                altAddressRow["QuoteLocationProductID"] = QuoteLocationProductID;

                string addressId = verizonAddress.addressId;

                if (!string.IsNullOrEmpty(subLoc.addressId))
                {
                    addressId += $":{subLoc.addressId}";
                }

                altAddressRow["Address"] = addressId;
                altAddressRow["houseNumber"] = verizonAddress.houseNumber;
                altAddressRow["houseNumberSuffix"] = verizonAddress.houseNumberSuffix;
                altAddressRow["streetPrefix"] = verizonAddress.streetPrefix;
                altAddressRow["streetName"] = verizonAddress.streetName;
                altAddressRow["streetSuffix"] = verizonAddress.streetSuffix;
                altAddressRow["Thoroughfare"] = verizonAddress.thoroughfare;

                altAddressRow["unitType"] = subLoc.subUnitType;
                altAddressRow["unitValue"] = subLoc.subUnitValue;
                altAddressRow["elevationType"] = subLoc.levelType;
                altAddressRow["elevationValue"] = subLoc.levelNumber;
                altAddressRow["structureType"] = subLoc.structureType;
                altAddressRow["structureValue"] = subLoc.structureValue;

                altAddressRow["rangeStartNumber"] = "";
                altAddressRow["rangeEndNumber"] = "";
                altAddressRow["rangeSideType"] = "";

                altAddressRow["City"] = verizonAddress.city;
                altAddressRow["State"] = verizonAddress.stateOrProvince;
                altAddressRow["ZipCode"] = verizonAddress.zipCode;

                altAddressIn.Rows.Add(altAddressRow);
            }
        }

        /// <summary>
        /// Creates Address Line 1 from Parts of Address 1, IE House Number, Street Name etc.
        /// </summary>
        /// <param name="houseNumber">The House Number</param>
        /// <param name="houseNumberSuffix">Suffix to the Houser Num</param>
        /// <param name="streetPrefix">Street Prefix, IE: NW</param>
        /// <param name="streetName">Name of the Street, IE: Main</param>
        /// <param name="streetSuffix">Similar to a post direction</param>
        /// <param name="thoroughfare">Generally used by Verizon, Road -> RD etc.</param>
        /// <returns></returns>
        public string AddressLine1FromParts(
            string houseNumber,
            string houseNumberSuffix,
            string streetPrefix,
            string streetName,
            string streetSuffix,
            string thoroughfare
        )
        {
            string addressLine1 = string.Empty;

            if (!string.IsNullOrEmpty(houseNumber))
            {
                addressLine1 = houseNumber;
            }

            void checkAndAdd(string toCheck, ref string addressLine)
            {
                if (!string.IsNullOrEmpty(toCheck))
                {
                    if (string.IsNullOrEmpty(addressLine1))
                    {
                        addressLine1 = toCheck;
                    }
                    else
                    {
                        addressLine1 += $" {toCheck}";
                    }
                }
            }

            checkAndAdd(houseNumberSuffix, ref addressLine1);
            checkAndAdd(streetPrefix, ref addressLine1);
            checkAndAdd(streetName, ref addressLine1);
            checkAndAdd(streetSuffix, ref addressLine1);
            checkAndAdd(thoroughfare, ref addressLine1);

            return addressLine1;
        }

        /// <summary>
        /// Maps the Address to the ATT Prequal Address Request
        /// </summary>
        /// <param name="quoteLocationProductId">Used to get the Address from the Database</param>
        /// <returns>Mapped ATT V2 Prequal Address Request</returns>
        public async Task<ATTV2WholesaleRequest.PrequalAddressRequest> ATTV2RequestMapper(
            int quoteLocationProductId,
            StandardizedAddress standardizedAddress
        )
        {
            ATTV2WholesaleRequest.PrequalAddressRequest addressRequest =
                new ATTV2WholesaleRequest.PrequalAddressRequest();
            DataTable responseTable = _ebondedCarrierRepository.ATTV2Reponse();

            if (standardizedAddress != null)
            {
                SubLocation mySubLoc = new SubLocation(
                    standardizedAddress.SuiteName,
                    standardizedAddress.SuiteNumber,
                    standardizedAddress.AddressExtras,
                    toAddressLine: true
                );

                addressRequest.addresssName =
                    $"{standardizedAddress.Address1}, {standardizedAddress.City}, {standardizedAddress.State}";
                addressRequest.address = standardizedAddress.Address1;

                if (!string.IsNullOrEmpty(mySubLoc.AddressLine()))
                {
                    addressRequest.address += $" {mySubLoc.AddressLine()}";
                }

                addressRequest.city = standardizedAddress.City;
                addressRequest.state = standardizedAddress.State;

                var zipSplit = standardizedAddress.ZipCode.Split(
                    "-",
                    StringSplitOptions.TrimEntries
                );

                if (zipSplit != null && zipSplit.Count() > 0)
                {
                    addressRequest.zip = zipSplit[0];
                }
                else
                {
                    addressRequest.zip = standardizedAddress.ZipCode;
                }

                addressRequest.order = 0;
            }

            return addressRequest;
        }

        /// <summary>
        /// Queries the new ATT V2 Prequal API for the given Quote Location Product ID
        /// </summary>
        /// <param name="quoteLocationProductId">Used to get the address and update the partner response table</param>
        /// <param name="standardizedAddress">The Melissa Data Standardized Address</param>
        /// <param name="isCallFromController">Disables the SQL Update Calls etc if from Controller for Dev testing - Defaults to False</param>
        /// <returns></returns>
        public async Task<EbondedCarrierResponse> QueryATTV2Prequal(
            int quoteLocationProductId,
            StandardizedAddress standardizedAddress,
            bool isCallFromController = false
        )
        {
            EbondedCarrierResponse dto = new EbondedCarrierResponse();
            dto.QuoteRequestLocationProductId = quoteLocationProductId;

            ISpan childSpan = APM.getChildSpan("ATTV2", "EbondedCarrier");

            _logger.LogInformation($"{LoggingUtils.GetCallerName()} - {quoteLocationProductId}");

            try
            {


                if (!isCallFromController)
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteLocationProductId,
                        QuoteDetailStatus.PendingDirectCarrier.ToString()
                    );
                }

                int requestId = 0;
                if (!isCallFromController)
                {
                    requestId = await _quoteRepository.SaveQueryRequest(
                        Convert.ToInt32(Domain.Model.ServiceRequestType.AttPrequal),
                        quoteLocationProductId
                    );
                }

                ATTV2WholesaleRequest.PrequalRequest prequalRequest =
                    new ATTV2WholesaleRequest.PrequalRequest();
                ATTV2.SuccessPrequalResponse attResponse = new ATTV2.SuccessPrequalResponse();
                string cachedAttV2Response = GetCarrierAPIResponse(
                    RedisEnums.Databases.ATTV2,
                    quoteLocationProductId,
                    standardizedAddress
                );

                if (!isCallFromController && !string.IsNullOrEmpty(cachedAttV2Response))
                {
                    attResponse = JsonConvert.DeserializeObject<ATTV2.SuccessPrequalResponse>(
                        cachedAttV2Response
                    );
                    dto.PrequalResponse = attResponse;
                    dto.Status = "success";
                    _logger.LogInformation(
                        $"AttV2 Cached Response exists for QuoteRequestLocationProductId's location - [{quoteLocationProductId}]."
                    );
                }

                if (string.IsNullOrEmpty(cachedAttV2Response) || isCallFromController)
                {
                    if (_config.ATTV2APIConfig.Enabled == false)
                    {
                        throw new Exception("API is disabled.");
                    }

                    await _attPool.WaitAsync();
                    var client = new HttpClient();
                    client.DefaultRequestHeaders.Accept.Clear();

                    var addressRequest = await ATTV2RequestMapper(
                        quoteLocationProductId,
                        standardizedAddress
                    );
                    prequalRequest.addresses.Add(addressRequest);

                    var requestContent = new StringContent(
                        JsonConvert.SerializeObject(prequalRequest),
                        Encoding.UTF8,
                        "application/json"
                    );

                    string traceId = string.Empty;
                    string transactionId = string.Empty;

                    for (int i = 0; i < 3; i++)
                    {
                        try
                        {
                            traceId = new UUID().ToString();
                            transactionId = new UUID().ToString();

                            _logger.LogInformation(
                                $"{LoggingUtils.GetCallerName()} Request - QLP ID: [{quoteLocationProductId}] | Trace ID: {traceId} | Transaction ID: {transactionId} | Request Body:\n{JsonConvert.SerializeObject(prequalRequest)}"
                            );
                            var httpRequestMessage = new HttpRequestMessage
                            {
                                Method = HttpMethod.Post,
                                RequestUri = new Uri(_config.ATTV2APIConfig.APIUrl),
                                Headers =
                                {
                                    { "client_id", _config.ATTV2APIConfig.ClientId },
                                    { "client_secret", _config.ATTV2APIConfig.ClientSecret },
                                    { "x-trace-id", traceId },
                                    { "x-transaction-id", transactionId },
                                    { "source", _config.ATTV2APIConfig.Source },
                                },
                                Content = requestContent,
                            };

                            httpRequestMessage.Content.Headers.ContentType =
                                new MediaTypeHeaderValue("application/json");

                            var responseObject = await client.SendAsync(
                                httpRequestMessage,
                                HttpCompletionOption.ResponseHeadersRead
                            );
                            var stringResponse = await responseObject.Content.ReadAsStringAsync();
                            string logResponseString =
                                $"{LoggingUtils.GetCallerName()} Response - Status Code: [{responseObject.StatusCode}] - QLP ID: [{quoteLocationProductId}] | Trace ID: {traceId} | Transaction ID: {transactionId}";

                            if (
                                responseObject.StatusCode == HttpStatusCode.RequestTimeout
                                || responseObject.StatusCode == HttpStatusCode.InternalServerError
                                || responseObject.StatusCode == HttpStatusCode.BadGateway
                                || responseObject.StatusCode == HttpStatusCode.ServiceUnavailable
                                || responseObject.StatusCode == HttpStatusCode.GatewayTimeout
                            )
                            {
                                logResponseString +=
                                    $" | Failure response:\n{JsonConvert.SerializeObject(stringResponse)}";
                                _logger.LogInformation(logResponseString);
                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()} - QLP ID: [{quoteLocationProductId}]  | Trace ID: {traceId} | Transaction ID: {transactionId} | Sleeping for 2500ms before Querying Again | Count: {i + 1}"
                                );
                                dto.PrequalResponse = stringResponse;
                                dto.Status = "failed";
                                Thread.Sleep(2500);

                                continue;
                            }
                            else
                            {
                                if (responseObject.StatusCode == HttpStatusCode.OK)
                                {
                                    attResponse =
                                        JsonConvert.DeserializeObject<ATTV2.SuccessPrequalResponse>(
                                            stringResponse
                                        );
                                    dto.PrequalResponse = attResponse;
                                    dto.Status = "success";
                                }
                                else
                                {
                                    dto.PrequalResponse = stringResponse;
                                    dto.Status = "failed";
                                    logResponseString +=
                                        $" | Failure response:\n{JsonConvert.SerializeObject(stringResponse)}";
                                }

                                _logger.LogInformation(logResponseString);
                                break;
                            }
                        }
                        catch (Exception ex)
                        {
                            APM.spanCaptureException(childSpan, ex);

                            if (
                                StringHelper.CompareString(
                                    ex.Message,
                                    "copying content to a stream",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                            {
                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()} Connection Closed Early - Error: {ex.Message} - QLP ID: [{quoteLocationProductId}] | Trace ID: {traceId} | Transaction ID: {transactionId}"
                                );
                                _logger.LogInformation(
                                    $"{LoggingUtils.GetCallerName()} - QLP ID: [{quoteLocationProductId}] | Sleeping for 2500ms before Querying Again | Count: {i + 1}"
                                );
                                dto.Status = "failed";
                                Thread.Sleep(2500);

                                continue;
                            }
                            else
                            {
                                throw;
                            }
                        }
                    }
                }

                _logger.LogInformation(
                    "EbondedCarrierService:QueryATTV2Prequal -  Response for QuoteRequestLocationProductId - "
                        + quoteLocationProductId
                        + " recieved from "
                        + (string.IsNullOrEmpty(cachedAttV2Response) ? "API" : "Cache(database)")
                        + " - "
                        + JsonConvert.SerializeObject(attResponse)
                );

                (DataTable mainResponse, DataTable alternateAddresses) = ATTV2ResponseMapper(
                    attResponse,
                    requestId,
                    quoteLocationProductId,
                    out bool saveResponseToCache
                );

                if (
                    !isCallFromController
                    && StringHelper.CompareString(
                        dto.Status,
                        "success",
                        StringHelper.ComparisonType.Equals
                    )
                )
                {
                    await _ebondedCarrierRepository.SaveAttRepsonse(
                        mainResponse,
                        alternateAddresses,
                        isATTV2: true
                    );

                    if (string.IsNullOrEmpty(cachedAttV2Response) && saveResponseToCache)
                    {
                        _ebondedCarrierRepository.SaveApiResponseToCache(
                            quoteLocationProductId,
                            JsonConvert.SerializeObject(prequalRequest),
                            JsonConvert.SerializeObject(attResponse),
                            "ATTV2",
                            standardizedAddress
                        );
                    }
                }
                else if (
                    !isCallFromController
                    && StringHelper.CompareString(
                        dto.Status,
                        "failed",
                        StringHelper.ComparisonType.Equals
                    )
                )
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        quoteLocationProductId,
                        QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                        ebondedCarrierFailed: true,
                        ebondedCarrierFailedVendorName: "ATT"
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (aef7f07d-f0c7-45c8-a85f-8cc9e1dc5452) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "ATT"
                );

                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (ef10d427-2916-4b40-a8cf-629c1e835a4e) Exception: {ex.Message}"
                );

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(
                    quoteLocationProductId,
                    QuoteDetailStatus.EbondedCarrierFailed.ToString(),
                    ebondedCarrierFailed: true,
                    ebondedCarrierFailedVendorName: "ATT"
                );

                dto.Status = "failed";

                APM.spanCaptureException(childSpan, ex);
            }
            finally
            {
                _attPool.Release();

                APM.endSpan(childSpan);
            }

            return dto;
        }

        /// <summary>
        /// Maps the newer Verizon V2 POQ API to a DataTable for saving to the Database.
        /// </summary>
        /// <param name="verizonResponse">The actual Verizon Response</param>
        /// <param name="RequestID">The Generated Request ID</param>
        /// <param name="QuoteLocationProductID">The Product Quote Location ID</param>
        /// <param name="altAddressIn">Alternate Addresses to add in</param>
        /// <param name="altAddressOut">Alternate addresses that returns the final alternate addresses to be saved to the database</param>
        /// <param name="saveResponseToCache">Variable to indicate whether to save the Request/Response for caching.</param>
        /// <returns>The VerizonV2Prequal DataTable</returns>
        public DataTable VerizonV2ResponseMapper(
            VerizonV2Response verizonResponse,
            int RequestID,
            int QuoteLocationProductID,
            DataTable altAddressIn,
            out DataTable altAddressOut,
            out bool saveResponseToCache
        )
        {
            saveResponseToCache = true;
            altAddressOut = _ebondedCarrierRepository.AlternateAddress();
            DataTable verizonResponseTable = _ebondedCarrierRepository.VerizonV2Reponse();
            DataRow responseRow = verizonResponseTable.NewRow();
            altAddressOut.Merge(altAddressIn);
            var firstProductOffering =
                verizonResponse.productOfferingQualificationItem.FirstOrDefault();

            responseRow["RequestID"] = RequestID;
            responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
            responseRow["MessageID"] = verizonResponse.messageId;
            responseRow["ErrorMessage"] = "";
            responseRow["GraniteProductGroup"] = "Fiber";
            responseRow["GraniteAccessType"] = "Dry Loop";
            responseRow["GraniteProductFamily"] = "Broadband";
            responseRow["CompanyCode"] = "GIM";
            responseRow["GraniteVendor"] = "Verizon";

            if (firstProductOffering != null)
            {
                if (
                    firstProductOffering?.product != null
                    && firstProductOffering?.product?.place != null
                    && firstProductOffering?.product?.place?.Count > 0
                )
                {
                    // Got an address - maybe qualified
                    var firstPlace = firstProductOffering.product.place.FirstOrDefault();
                    var firstSubLoc =
                        firstPlace.geographicAddress?.geographicSubAddress?.FirstOrDefault();
                    var verizonAddress = firstPlace?.geographicAddress;

                    if (firstPlace != null && verizonAddress != null)
                    {
                        string addressLine1 = AddressLine1FromParts(
                            verizonAddress.houseNumber,
                            verizonAddress.houseNumberSuffix,
                            verizonAddress.streetPrefix,
                            verizonAddress.streetName,
                            verizonAddress.streetSuffix,
                            verizonAddress.thoroughfare
                        );

                        responseRow["Address"] = addressLine1;
                        responseRow["houseNumber"] = verizonAddress.houseNumber;
                        responseRow["houseNumberSuffix"] = verizonAddress.houseNumberSuffix;
                        responseRow["streetPrefix"] = verizonAddress.streetPrefix;
                        responseRow["streetName"] = verizonAddress.streetName;
                        responseRow["streetSuffix"] = verizonAddress.streetSuffix;
                        responseRow["Thoroughfare"] = verizonAddress.thoroughfare;
                        responseRow["City"] = verizonAddress.city;
                        responseRow["State"] = verizonAddress.stateOrProvince;
                        responseRow["ZipCode"] = verizonAddress.zipCode;
                    }

                    if (
                        StringHelper.CompareString(
                            verizonResponse.qualificationResult,
                            "qualified",
                            StringHelper.ComparisonType.Equals
                        )
                        && StringHelper.CompareString(
                            firstProductOffering.qualificationItemResult,
                            "qualified",
                            StringHelper.ComparisonType.Equals
                        )
                    )
                    {
                        string strProdChars = string.Empty;
                        bool fttiCapable = false;
                        bool existingService = false;
                        string downloadSpeed = string.Empty;
                        string uploadSpeed = string.Empty;

                        if (firstProductOffering.product.productCharacteristic != null)
                        {
                            foreach (
                                var character in firstProductOffering.product.productCharacteristic
                            )
                            {
                                if (
                                    StringHelper.CompareString(
                                        character.name,
                                        "fttiCapable",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && StringHelper.CompareString(
                                        character.value,
                                        "Yes",
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                {
                                    fttiCapable = true;
                                }

                                if (
                                    StringHelper.CompareString(
                                        character.name,
                                        "existingDataService",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && StringHelper.CompareString(
                                        character.value,
                                        "Yes",
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                {
                                    existingService = true;
                                }

                                if (
                                    StringHelper.CompareString(
                                        character.name,
                                        "businessMaximumDownloadSpeed",
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                {
                                    downloadSpeed = character.value;
                                }

                                if (
                                    StringHelper.CompareString(
                                        character.name,
                                        "businessMaximumUploadSpeed",
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                {
                                    uploadSpeed = character.value;
                                }

                                strProdChars += $"{character.name}: {character.value}, ";
                            }
                        }

                        responseRow["maximumDownloadSpeed"] = downloadSpeed;
                        responseRow["maximumUploadSpeed"] = uploadSpeed;
                        responseRow["FttiCapableIndicator"] = fttiCapable;
                        responseRow["ExistingFIOSCustomerIndicator"] = existingService;
                        responseRow["Notes"] = strProdChars;

                        if (fttiCapable)
                        {
                            responseRow["broadbandQualifiedProduct"] = "FTTI - Business";
                            responseRow["PrequalStatus"] = true;
                        }
                        else
                        {
                            responseRow["broadbandQualifiedProduct"] = "";
                            responseRow["PrequalStatus"] = false;
                        }

                        if (firstSubLoc != null)
                        {
                            responseRow["unitType"] = firstSubLoc.subUnitType;
                            responseRow["unitValue"] = firstSubLoc.subUnitValue;
                            responseRow["elevationType"] = firstSubLoc.levelType;
                            responseRow["elevationValue"] = firstSubLoc.levelNumber;
                            responseRow["structureType"] = firstSubLoc.structureType;
                            responseRow["structureValue"] = firstSubLoc.structureValue;

                            if (verizonAddress.geographicSubAddress.Count > 1)
                            {
                                // Loop mapping alternate addresses
                                verizonAddress.geographicSubAddress.RemoveAt(0);

                                foreach (var subLoc in verizonAddress.geographicSubAddress)
                                {
                                    DataRow altAddressRow = altAddressOut.NewRow();

                                    altAddressRow["RequestID"] = RequestID;
                                    altAddressRow["QuoteLocationProductID"] =
                                        QuoteLocationProductID;
                                    altAddressRow["Address"] = verizonAddress.addressId;
                                    altAddressRow["houseNumber"] = verizonAddress.houseNumber;
                                    altAddressRow["houseNumberSuffix"] =
                                        verizonAddress.houseNumberSuffix;
                                    altAddressRow["streetPrefix"] = verizonAddress.streetPrefix;
                                    altAddressRow["streetName"] = verizonAddress.streetName;
                                    altAddressRow["streetSuffix"] = verizonAddress.streetSuffix;
                                    altAddressRow["Thoroughfare"] = verizonAddress.thoroughfare;
                                    altAddressRow["City"] = verizonAddress.city;
                                    altAddressRow["State"] = verizonAddress.stateOrProvince;
                                    altAddressRow["ZipCode"] = verizonAddress.zipCode;

                                    altAddressRow["unitType"] = subLoc.subUnitType;
                                    altAddressRow["unitValue"] = subLoc.subUnitValue;
                                    altAddressRow["elevationType"] = subLoc.levelType;
                                    altAddressRow["elevationValue"] = subLoc.levelNumber;
                                    altAddressRow["structureType"] = subLoc.structureType;
                                    altAddressRow["structureValue"] = subLoc.structureValue;

                                    altAddressOut.Rows.Add(altAddressRow);
                                }
                            }
                        }

                        verizonResponseTable.Rows.Add(responseRow);
                    }
                    else
                    {
                        //Not Qualified
                        responseRow["maximumDownloadSpeed"] = "";
                        responseRow["maximumUploadSpeed"] = "";
                        responseRow["FttiCapableIndicator"] = false;
                        responseRow["ExistingFIOSCustomerIndicator"] = false;
                        responseRow["broadbandQualifiedProduct"] = "";
                        responseRow["PrequalStatus"] = false;
                        string unavailabilityReasons = string.Empty;

                        if (firstProductOffering?.eligibilityUnavailabilityReason != null)
                        {
                            foreach (
                                var reason in firstProductOffering.eligibilityUnavailabilityReason
                            )
                            {
                                unavailabilityReasons += $"{reason.code}: {reason.label}, ";
                            }
                        }
                        else if (
                            firstProductOffering?.product?.productCharacteristic != null
                            && firstProductOffering?.product?.productCharacteristic?.Count > 0
                        )
                        {
                            foreach (
                                var characteristic in firstProductOffering
                                    .product
                                    .productCharacteristic
                            )
                            {
                                unavailabilityReasons +=
                                    $"{characteristic.name}: {characteristic.value}, ";
                            }
                        }

                        responseRow["Notes"] = unavailabilityReasons;
                        verizonResponseTable.Rows.Add(responseRow);

                        //Mapping of Alt Address
                        if (verizonAddress.geographicSubAddress != null)
                        {
                            foreach (var subLoc in verizonAddress.geographicSubAddress)
                            {
                                DataRow altAddressRow = altAddressOut.NewRow();

                                altAddressRow["RequestID"] = RequestID;
                                altAddressRow["QuoteLocationProductID"] = QuoteLocationProductID;
                                altAddressRow["Address"] = verizonAddress.addressId;
                                altAddressRow["houseNumber"] = verizonAddress.houseNumber;
                                altAddressRow["houseNumberSuffix"] =
                                    verizonAddress.houseNumberSuffix;
                                altAddressRow["streetPrefix"] = verizonAddress.streetPrefix;
                                altAddressRow["streetName"] = verizonAddress.streetName;
                                altAddressRow["streetSuffix"] = verizonAddress.streetSuffix;
                                altAddressRow["Thoroughfare"] = verizonAddress.thoroughfare;
                                altAddressRow["City"] = verizonAddress.city;
                                altAddressRow["State"] = verizonAddress.stateOrProvince;
                                altAddressRow["ZipCode"] = verizonAddress.zipCode;

                                altAddressRow["unitType"] = subLoc.subUnitType;
                                altAddressRow["unitValue"] = subLoc.subUnitValue;
                                altAddressRow["elevationType"] = subLoc.levelType;
                                altAddressRow["elevationValue"] = subLoc.levelNumber;
                                altAddressRow["structureType"] = subLoc.structureType;
                                altAddressRow["structureValue"] = subLoc.structureValue;

                                altAddressOut.Rows.Add(altAddressRow);
                            }
                        }
                    }
                }
                else
                {
                    //Not Qualified
                    responseRow["maximumDownloadSpeed"] = "";
                    responseRow["maximumUploadSpeed"] = "";
                    responseRow["FttiCapableIndicator"] = false;
                    responseRow["ExistingFIOSCustomerIndicator"] = false;
                    responseRow["broadbandQualifiedProduct"] = "";
                    responseRow["PrequalStatus"] = false;
                    string unavailabilityReasons = string.Empty;

                    if (firstProductOffering?.eligibilityUnavailabilityReason != null)
                    {
                        foreach (var reason in firstProductOffering.eligibilityUnavailabilityReason)
                        {
                            unavailabilityReasons += $"{reason.code}: {reason.label}, ";
                        }
                    }
                    else if (
                        firstProductOffering?.product?.productCharacteristic != null
                        && firstProductOffering?.product?.productCharacteristic?.Count > 0
                    )
                    {
                        foreach (
                            var characteristic in firstProductOffering.product.productCharacteristic
                        )
                        {
                            unavailabilityReasons +=
                                $"{characteristic.name}: {characteristic.value}, ";
                        }
                    }

                    responseRow["Notes"] = unavailabilityReasons;
                    verizonResponseTable.Rows.Add(responseRow);
                }
            }
            else
            {
                //Not Qualified
                responseRow["maximumDownloadSpeed"] = "";
                responseRow["maximumUploadSpeed"] = "";
                responseRow["FttiCapableIndicator"] = false;
                responseRow["ExistingFIOSCustomerIndicator"] = false;
                responseRow["broadbandQualifiedProduct"] = "";
                responseRow["PrequalStatus"] = false;
                responseRow["Notes"] = "";
                verizonResponseTable.Rows.Add(responseRow);
            }

            if (verizonResponseTable?.Rows?.Count > 0)
            {
                if (
                    verizonResponseTable
                        .AsEnumerable()
                        .Any(row => row.Field<bool>("PrequalStatus") == false)
                )
                {
                    saveResponseToCache = false;
                }
            }
            else
            {
                saveResponseToCache = false;
            }
            return verizonResponseTable;
        }

        /// <summary>
        /// Maps the Verizon FWA response onto the Data Table for the Database User Defined Table type. This is where it sets if
        /// the location qualified for 4g or 5g and at what speeds it qualified for.
        /// </summary>
        /// <param name="verizonFWAResponse"></param>
        /// <param name="RequestID"></param>
        /// <param name="QuoteLocationProductID"></param>
        /// <returns>The Data Table containing the mapped Verizon FWA Response</returns>
        public (DataTable verizonTable, bool qualified) VerizonFWAResponseMapper(
            VerizonFWAResponse verizonFWAResponse,
            int RequestID,
            int QuoteLocationProductID
        )
        {
            bool isQualified = false;
            DataTable dt = _ebondedCarrierRepository.VerizonFWATable();
            var defaultProductOffQual =
                verizonFWAResponse.productOfferingQualificationItem.FirstOrDefault();

            if (
                StringHelper.CompareString(
                    verizonFWAResponse.qualificationResult,
                    "qualified",
                    StringHelper.ComparisonType.Equals
                )
                && verizonFWAResponse.productOfferingQualificationItem.Count > 0
                && defaultProductOffQual != null
                && StringHelper.CompareString(
                    defaultProductOffQual?.qualificationItemResult,
                    "qualified",
                    StringHelper.ComparisonType.Equals
                )
            )
            {
                foreach (var productOffer in verizonFWAResponse.productOfferingQualificationItem)
                {
                    var defaultPlace = productOffer.product.place.FirstOrDefault();

                    if (
                        defaultPlace != null
                        && StringHelper.CompareString(
                            productOffer.qualificationItemResult,
                            "qualified",
                            StringHelper.ComparisonType.Equals
                        )
                    )
                    {
                        var address =
                            defaultPlace.geographicAddress.houseNumber
                            + " "
                            + (
                                string.IsNullOrEmpty(
                                    defaultPlace.geographicAddress.houseNumberSuffix
                                )
                                    ? null
                                    : defaultPlace.geographicAddress.houseNumberSuffix + " "
                            )
                            + (
                                string.IsNullOrEmpty(defaultPlace.geographicAddress.streetPrefix)
                                    ? null
                                    : defaultPlace.geographicAddress.streetPrefix + " "
                            )
                            + defaultPlace.geographicAddress.streetName
                            + (
                                string.IsNullOrEmpty(defaultPlace.geographicAddress.streetSuffix)
                                    ? null
                                    : defaultPlace.geographicAddress.streetSuffix + " "
                            );

                        foreach (var productConfig in productOffer.product.prodConfiguration)
                        {
                            if (productConfig._4GAvailableSpeeds != null)
                            {
                                foreach (var fourGSpeed in productConfig._4GAvailableSpeeds)
                                {
                                    DataRow dr = dt.NewRow();

                                    dr["RequestID"] = RequestID;
                                    dr["QuoteLocationProductID"] = QuoteLocationProductID;
                                    dr["Address"] = address;
                                    dr["StreetPrefix"] = defaultPlace
                                        .geographicAddress
                                        .streetPrefix;
                                    dr["StreetNumber"] = defaultPlace.geographicAddress.houseNumber;
                                    dr["StreetName"] = defaultPlace.geographicAddress.streetName;
                                    dr["StreetType"] =
                                        defaultPlace.geographicAddress.streetPrefix
                                        + " "
                                        + defaultPlace.geographicAddress.streetSuffix;
                                    dr["StreetSuffix"] = defaultPlace
                                        .geographicAddress
                                        .streetSuffix;
                                    dr["City"] = defaultPlace.geographicAddress.city;
                                    dr["State"] = defaultPlace.geographicAddress.stateOrProvince;
                                    dr["ZipCode"] = defaultPlace.geographicAddress.zipCode;
                                    dr["ProductName"] = "Wireless Mobility";
                                    dr["PrequalStatus"] = "Pass";
                                    dr["ProductType"] = "4G";
                                    dr["GraniteProductFamily"] = "Wireless Mobility";
                                    dr["GraniteProductType"] = "Service";
                                    dr["GraniteProductDescription"] = "WIRELESS BROADBAND";
                                    dr["GraniteProductGroup"] = "N/A";
                                    dr["GraniteProductDetail1"] = "INDIVIDUAL CONNECTION";
                                    dr["GraniteProductDetail2"] = "MONTHLY SERVICE";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "M2M/Iot";
                                    dr["GraniteVendor"] = "VPP";

                                    var speedSplit = fourGSpeed.value.Split(
                                        " ",
                                        StringSplitOptions.TrimEntries
                                    );

                                    if (speedSplit.Length == 2)
                                    {
                                        dr["GraniteSpeed"] = speedSplit[0];
                                        dr["GraniteSpeedUnit"] = speedSplit[1];
                                    }
                                    else
                                    {
                                        dr["GraniteSpeed"] = "";
                                        dr["GraniteSpeedUnit"] = "";
                                    }

                                    isQualified = true;
                                    dt.Rows.Add(dr);
                                }
                            }

                            if (productConfig._5GCbandAvailableSpeeds != null)
                            {
                                foreach (var fiveGSpeed in productConfig._5GCbandAvailableSpeeds)
                                {
                                    DataRow dr = dt.NewRow();

                                    dr["RequestID"] = RequestID;
                                    dr["QuoteLocationProductID"] = QuoteLocationProductID;
                                    dr["Address"] = address;
                                    dr["StreetPrefix"] = defaultPlace
                                        .geographicAddress
                                        .streetPrefix;
                                    dr["StreetNumber"] = defaultPlace.geographicAddress.houseNumber;
                                    dr["StreetName"] = defaultPlace.geographicAddress.streetName;
                                    dr["StreetType"] =
                                        defaultPlace.geographicAddress.streetPrefix
                                        + " "
                                        + defaultPlace.geographicAddress.streetSuffix;
                                    dr["StreetSuffix"] = defaultPlace
                                        .geographicAddress
                                        .streetSuffix;
                                    dr["City"] = defaultPlace.geographicAddress.city;
                                    dr["State"] = defaultPlace.geographicAddress.stateOrProvince;
                                    dr["ZipCode"] = defaultPlace.geographicAddress.zipCode;
                                    dr["ProductName"] = "Wireless Mobility";
                                    dr["PrequalStatus"] = "Pass";
                                    dr["ProductType"] = "5G";
                                    dr["GraniteProductFamily"] = "Wireless Mobility";
                                    dr["GraniteProductType"] = "Service";
                                    dr["GraniteProductDescription"] = "WIRELESS BROADBAND";
                                    dr["GraniteProductGroup"] = "N/A";
                                    dr["GraniteProductDetail1"] = "INDIVIDUAL CONNECTION";
                                    dr["GraniteProductDetail2"] = "MONTHLY SERVICE";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "M2M/Iot";
                                    dr["GraniteVendor"] = "VPP";

                                    var speedSplit = fiveGSpeed.value.Split(
                                        " ",
                                        StringSplitOptions.TrimEntries
                                    );

                                    if (speedSplit.Length == 2)
                                    {
                                        dr["GraniteSpeed"] = speedSplit[0];
                                        dr["GraniteSpeedUnit"] = speedSplit[1];
                                    }
                                    else
                                    {
                                        dr["GraniteSpeed"] = "";
                                        dr["GraniteSpeedUnit"] = "";
                                    }

                                    isQualified = true;
                                    dt.Rows.Add(dr);
                                }
                            }

                            if (
                                productConfig._4GAvailableSpeeds == null
                                && productConfig._5GCbandAvailableSpeeds == null
                            )
                            {
                                // No 4g or 5g
                                DataRow dr = dt.NewRow();

                                dr["RequestID"] = RequestID;
                                dr["QuoteLocationProductID"] = QuoteLocationProductID;
                                dr["Address"] = address;
                                dr["StreetPrefix"] = defaultPlace.geographicAddress.streetPrefix;
                                dr["StreetNumber"] = defaultPlace.geographicAddress.houseNumber;
                                dr["StreetName"] = defaultPlace.geographicAddress.streetName;
                                dr["StreetType"] =
                                    defaultPlace.geographicAddress.streetPrefix
                                    + " "
                                    + defaultPlace.geographicAddress.streetSuffix;
                                dr["StreetSuffix"] = defaultPlace.geographicAddress.streetSuffix;
                                dr["City"] = defaultPlace.geographicAddress.city;
                                dr["State"] = defaultPlace.geographicAddress.stateOrProvince;
                                dr["ZipCode"] = defaultPlace.geographicAddress.zipCode;
                                dr["ProductName"] = "Wireless Mobility";
                                dr["PrequalStatus"] = "Fail";
                                dr["ProductType"] = "";
                                dr["GraniteProductFamily"] = "Wireless Mobility";
                                dr["GraniteProductType"] = "Service";
                                dr["GraniteProductDescription"] = "WIRELESS BROADBAND";
                                dr["GraniteProductGroup"] = "N/A";
                                dr["GraniteProductDetail1"] = "INDIVIDUAL CONNECTION";
                                dr["GraniteProductDetail2"] = "MONTHLY SERVICE";
                                dr["GraniteProductDetail3"] = "";
                                dr["GraniteAccessType"] = "M2M/Iot";
                                dr["GraniteVendor"] = "VPP";
                                dr["GraniteSpeed"] = "";
                                dr["GraniteSpeedUnit"] = "";

                                isQualified = false;
                                dt.Rows.Add(dr);
                            }
                        }
                    }
                    else
                    {
                        DataRow dr = dt.NewRow();

                        dr["RequestID"] = RequestID;
                        dr["QuoteLocationProductID"] = QuoteLocationProductID;
                        dr["Address"] = "";
                        dr["StreetPrefix"] = "";
                        dr["StreetNumber"] = "";
                        dr["StreetName"] = "";
                        dr["StreetType"] = "";
                        dr["StreetSuffix"] = "";
                        dr["City"] = "";
                        dr["State"] = "";
                        dr["ZipCode"] = "";
                        dr["ProductName"] = "Wireless Mobility";
                        dr["PrequalStatus"] = "Fail";
                        dr["ProductType"] = "";
                        dr["GraniteProductFamily"] = "Wireless Mobility";
                        dr["GraniteProductType"] = "Service";
                        dr["GraniteProductDescription"] = "WIRELESS BROADBAND";
                        dr["GraniteProductGroup"] = "N/A";
                        dr["GraniteProductDetail1"] = "INDIVIDUAL CONNECTION";
                        dr["GraniteProductDetail2"] = "MONTHLY SERVICE";
                        dr["GraniteProductDetail3"] = "";
                        dr["GraniteAccessType"] = "M2M/Iot";
                        dr["GraniteVendor"] = "VPP";
                        dr["GraniteSpeed"] = "";
                        dr["GraniteSpeedUnit"] = "";

                        isQualified = false;
                        dt.Rows.Add(dr);
                    }
                }
            }
            else
            {
                //Not qualified
                DataRow dr = dt.NewRow();

                dr["RequestID"] = RequestID;
                dr["QuoteLocationProductID"] = QuoteLocationProductID;
                dr["Address"] = "";
                dr["StreetPrefix"] = "";
                dr["StreetNumber"] = "";
                dr["StreetName"] = "";
                dr["StreetType"] = "";
                dr["StreetSuffix"] = "";
                dr["City"] = "";
                dr["State"] = "";
                dr["ZipCode"] = "";
                dr["ProductName"] = "Wireless Mobility";
                dr["PrequalStatus"] = "Fail";
                dr["ProductType"] = "";
                dr["GraniteProductFamily"] = "Wireless Mobility";
                dr["GraniteProductType"] = "Service";
                dr["GraniteProductDescription"] = "WIRELESS BROADBAND";
                dr["GraniteProductGroup"] = "N/A";
                dr["GraniteProductDetail1"] = "INDIVIDUAL CONNECTION";
                dr["GraniteProductDetail2"] = "MONTHLY SERVICE";
                dr["GraniteProductDetail3"] = "";
                dr["GraniteAccessType"] = "M2M/Iot";
                dr["GraniteVendor"] = "VPP";
                dr["GraniteSpeed"] = "";
                dr["GraniteSpeedUnit"] = "";

                isQualified = false;
                dt.Rows.Add(dr);
            }

            return (dt, isQualified);
        }
        #endregion
        #region Att

        /// <summary>
        /// Generates an AT&amp;T prequalification request object based on the provided location and quote request location product ID.
        /// </summary>
        /// <param name="location">A Location object containing the address information for the prequalification request.</param>
        /// <param name="quoteRequestLocationProductId">An integer representing the quote request location product ID.</param>
        /// <returns>An EbondedCarrierRequest.Att.AttPrequal object containing the AT&amp;T prequalification request data.</returns>
        /// <remarks>
        /// This function creates an AT&amp;T prequalification request object by initializing and populating its properties with the provided location and quote request location product ID.
        /// The function also creates and populates related objects such as Site, Place, and Service, which are required for the prequalification request.
        /// </remarks>
        public EbondedCarrierRequest.Att.AttPrequal GetAttQualrequest(
            Location location,
            int quoteRequestLocationProductId
        )
        {
            EbondedCarrierRequest.Att.AttPrequal attrequest =
                new EbondedCarrierRequest.Att.AttPrequal();
            attrequest.externalId = "GRT:" + quoteRequestLocationProductId.ToString();
            attrequest.site = new List<EbondedCarrierRequest.Att.Site>();
            EbondedCarrierRequest.Att.Site SiteDetails = new EbondedCarrierRequest.Att.Site();
            EbondedCarrierRequest.Att.Place place = new EbondedCarrierRequest.Att.Place();
            place.Location = new EbondedCarrierRequest.Att.Location();
            place.Location.LocationOptions = new EbondedCarrierRequest.Att.LocationOptions();
            place.Location.LocationOptions.UnfieldedAddress =
                new EbondedCarrierRequest.Att.UnfieldedAddress();
            place.Location.LocationOptions.UnfieldedAddress = attAdressMapper(location);
            SiteDetails.place = place;
            SiteDetails.id = quoteRequestLocationProductId.ToString();
            EbondedCarrierRequest.Att.Service service = new EbondedCarrierRequest.Att.Service();
            SiteDetails.service = new List<EbondedCarrierRequest.Att.Service>();
            service.id = "IPBB";
            SiteDetails.service.Add(service);
            attrequest.site.Add(SiteDetails);

            return attrequest;
        }

        /// <summary>
        /// Maps a Location object to an EbondedCarrierRequest.Att.UnfieldedAddress object.
        /// </summary>
        /// <param name="location">The Location object containing the address information to be mapped.</param>
        /// <returns>An EbondedCarrierRequest.Att.UnfieldedAddress object with the mapped address information from the Location object.</returns>
        /// <remarks>
        /// This function takes a Location object as input and creates a new EbondedCarrierRequest.Att.UnfieldedAddress object.
        /// It then maps the properties of the Location object (City, State, Zip, and Street) to the corresponding properties of the
        /// EbondedCarrierRequest.Att.UnfieldedAddress object (city, state, postalCode, and addressLine).
        /// The city property is converted to uppercase before being assigned to the mappedLocation object.
        /// </remarks>
        public EbondedCarrierRequest.Att.UnfieldedAddress attAdressMapper(Location location)
        {
            EbondedCarrierRequest.Att.UnfieldedAddress mappedLocation =
                new EbondedCarrierRequest.Att.UnfieldedAddress();
            mappedLocation.city = location.City.ToUpper();
            mappedLocation.state = location.State;
            mappedLocation.postalCode = location.Zip;
            mappedLocation.addressLine =
                location.Street
                + (string.IsNullOrEmpty(location.Street2) ? "" : " " + location.Street2);

            return mappedLocation;
        }

        /// <summary>
        /// Maps the AT&amp;T response to a DataTable and returns it. Also maps alternate addresses to an output DataTable.
        /// </summary>
        /// <param name="attResponse">The AT&amp;T response object containing site and service availability information.</param>
        /// <param name="location">The location object containing address information.</param>
        /// <param name="attAltAddresses">The AT&amp;T alternate addresses object containing alternate address information.</param>
        /// <param name="RequestID">The unique identifier for the request.</param>
        /// <param name="QuoteLocationProductID">The unique identifier for the quote location product.</param>
        /// <param name="altAddress">The output DataTable containing alternate address information.</param>
        /// <returns>A DataTable containing the mapped AT&amp;T response information.</returns>
        public DataTable AttResponseMapper(
            AttReponse.AttQualResponse attResponse,
            Location location,
            AttReponse.attAltAddress attAltAddresses,
            int RequestID,
            int QuoteLocationProductID,
            out DataTable altAddress
        )
        {
            altAddress = _ebondedCarrierRepository.AlternateAddress();
            DataTable response = _ebondedCarrierRepository.AttReponse();

            //map response to datatable
            DataRow responseRow = response.NewRow();

            EbondedCarrierRequest.Verizon.AddressInput addressParsed = VerizonAddressMapper(
                location
            );

            bool FTTBAdded = false;
            bool DryloopAdded = false;

            if (attResponse.site != null)
            {
                int count = attResponse
                    .site[0]
                    .serviceAvailability.service[0]
                    .serviceSpecification.Count();

                for (int i = 0; i <= count - 1; i++)
                {
                    responseRow = response.NewRow();
                    responseRow["RequestID"] = RequestID;
                    responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                    responseRow["ErrorMessage"] = "";
                    if (attResponse.site[0].place != null)
                    {
                        responseRow["AddressMatchStatus"] =
                            attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS"
                                ? true
                                : false;
                        responseRow["Address"] =
                            location.Street
                            + (
                                string.IsNullOrEmpty(location.Street2) ? "" : " " + location.Street2
                            );
                        responseRow["houseNumberLow"] = addressParsed.houseNumber;
                        responseRow["houseNumberHigh"] = addressParsed.houseNumber;
                        responseRow["streetName"] = addressParsed.streetName;
                        responseRow["StreetThoroughfare"] = addressParsed.thoroughfare;
                        responseRow["unitValue"] = addressParsed.unitValue;
                        responseRow["levelValue"] = addressParsed.elevationValue;
                        responseRow["structureValue"] = addressParsed.structureValue;
                        responseRow["City"] = location.City;
                        responseRow["State"] = location.State;
                        responseRow["ZipCode"] = location.Zip;
                        responseRow["qualTimestamp"] = DateTime.UtcNow;
                        responseRow["addressValid"] =
                            attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS"
                                ? true
                                : false;
                        responseRow["siteQualified"] =
                            attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS"
                                ? true
                                : false;
                        responseRow["siteInvalidityReason"] = "";
                        responseRow["globalLocationId"] = attResponse.site[0].place.id;
                        responseRow["taxGeoCode"] = attResponse.site[0].place.href;
                        if (
                            attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "LIGHT GREEN STATUS"
                                ) != null
                        )
                        {
                            responseRow["LocationServiceStatus"] = attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "LIGHT GREEN STATUS"
                                )
                                .value;
                        }
                    }

                    if (
                        (
                            attResponse
                                .site[0]
                                .serviceAvailability.service[0]
                                .serviceSpecification[i]
                                .name.Contains("ABF")
                            || attResponse
                                .site[0]
                                .serviceAvailability.service[0]
                                .serviceSpecification[i]
                                .name.Contains("GPON")
                            || attResponse
                                .site[0]
                                .serviceAvailability.service[0]
                                .serviceSpecification[i]
                                .name.Contains("Symmetric")
                        ) && !FTTBAdded
                    )
                    {
                        var speedlist = attResponse
                            .site[0]
                            .serviceAvailability.service[0]
                            .serviceSpecification.Where(x =>
                                x.name.Contains("ABF")
                                || x.name.Contains("GPON")
                                || x.name.Contains("Symmetric")
                            )
                            .ToList();
                        decimal downloadSpeed = 0;
                        decimal uploadSpeed = 0;
                        string download = "";
                        string upload = "";
                        foreach (AttReponse.ServiceSpecification service in speedlist)
                        {
                            #region US # 146239 - ATT API: Handling updated responses.

                            var namestrs = service.name.Split(' ');

                            string extractedNumber = Regex
                                .Match(
                                    service
                                        .characteristic.Where(x => x.name.Contains("downloadSpeed"))
                                        .FirstOrDefault()
                                        .value,
                                    @"(\d+(\.\d+)?)"
                                )
                                .Value;

                            var extractedDownloadSpeed = (
                                decimal.TryParse(
                                    new string(extractedNumber),
                                    out decimal dowloadSpeedResult
                                )
                                    ? dowloadSpeedResult
                                    : 0
                            );

                            if (downloadSpeed <= extractedDownloadSpeed)
                            {
                                if (service.name.Contains("Symmetric"))
                                {
                                    download = namestrs[1].ToString();
                                }
                                else
                                {
                                    download = namestrs[0].ToString();
                                }
                            }

                            extractedNumber = "";

                            extractedNumber = Regex
                                .Match(
                                    service
                                        .characteristic.Where(x => x.name.Contains("uploadSpeed"))
                                        .FirstOrDefault()
                                        .value,
                                    @"(\d+(\.\d+)?)"
                                )
                                .Value;

                            var extractedUploadSpeed = (
                                decimal.TryParse(
                                    new string(extractedNumber),
                                    out decimal uploadSpeedResult
                                )
                                    ? uploadSpeedResult
                                    : 0
                            );

                            if (uploadSpeed <= extractedUploadSpeed)
                            {
                                if (service.name.Contains("Symmetric"))
                                {
                                    upload = namestrs[4].ToString();
                                }
                                else
                                {
                                    upload = namestrs[3].ToString();
                                }
                            }

                            #endregion
                        }

                        responseRow["ServiceType"] = attResponse
                            .site[0]
                            .serviceAvailability.service[0]
                            .serviceSpecification[i]
                            .characteristic.Where(x => x.name.Contains("serviceCode"))
                            .FirstOrDefault()
                            .value;
                        responseRow["TransportType"] = attResponse
                            .site[0]
                            .serviceAvailability.service[0]
                            .serviceSpecification[i]
                            .characteristic.Where(x => x.name.Contains("accessType"))
                            .FirstOrDefault()
                            .value;
                        responseRow["DownloadSpeed"] = download;
                        responseRow["UploadSpeed"] = upload;
                        responseRow["GraniteProductFamily"] = "";
                        responseRow["GraniteProductType"] = "";
                        responseRow["GraniteProductDescription"] = "";
                        responseRow["GraniteProductGroup"] = "Fiber";
                        responseRow["GraniteAccessType"] = "Dry Loop";
                        responseRow["GraniteProductDetail1"] = "";
                        responseRow["GraniteProductDetail2"] = "";
                        responseRow["GraniteProductDetail3"] = "";
                        responseRow["GraniteVendor"] = "ATT";
                        responseRow["GraniteSpeed"] = "";
                        responseRow["GraniteSpeedUnit"] = "";
                        responseRow["GraniteProductAlias"] = "FTTB";
                        if (
                            attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "BUILDINGFIBERSTAUS/COLOR"
                                ) != null
                        )
                        {
                            responseRow["AbfQualificationStatus"] = attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "BUILDINGFIBERSTAUS/COLOR"
                                )
                                .value;
                        }
                        if (
                            attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "BUILDINGFIBERSTAUS/CODE"
                                ) != null
                        )
                        {
                            responseRow["AbfIntervalType"] = attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "BUILDINGFIBERSTATUS/CODE"
                                )
                                .value;
                        }
                        if (
                            attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "FIBERSTATUS"
                                ) != null
                        )
                        {
                            responseRow["AbfIntervalTypeDescription"] = attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "FIBERSTATUS"
                                )
                                .value;
                        }
                        if (
                            attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "FIBERDASTQUALINDICATOR"
                                ) != null
                        )
                        {
                            responseRow["AbfInterval"] = attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "FIBERDASTQUALINDICATOR"
                                )
                                .value;
                        }
                        if (
                            attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "QUALIFICATIONTIER"
                                ) != null
                        )
                        {
                            responseRow["insideWireRecommendedCode"] = attResponse
                                .site[0]
                                .place.characteristic.FirstOrDefault(item =>
                                    item.name.ToUpper() == "QUALIFICATIONTIER"
                                )
                                .value;
                        }
                        response.Rows.Add(responseRow);
                        FTTBAdded = true;
                    }
                    else if (
                        !DryloopAdded
                        && (
                            attResponse
                                .site[0]
                                .serviceAvailability.service[0]
                                .serviceSpecification[i]
                                .name.Contains("VDSL")
                            || attResponse
                                .site[0]
                                .serviceAvailability.service[0]
                                .serviceSpecification[i]
                                .name.Contains("IPDSL")
                        )
                    )
                    {
                        var speedlist = attResponse
                            .site[0]
                            .serviceAvailability.service[0]
                            .serviceSpecification.Where(x => x.name.Contains("VDSL"))
                            .ToList();
                        speedlist.AddRange(
                            attResponse
                                .site[0]
                                .serviceAvailability.service[0]
                                .serviceSpecification.Where(x => x.name.Contains("IPDSL"))
                                .ToList()
                        );
                        decimal downloadSpeed = 0;
                        decimal uploadSpeed = 0;
                        string download = "";
                        string upload = "";
                        foreach (AttReponse.ServiceSpecification service in speedlist)
                        {
                            var namestrs = service.name.Split(' ');
                            if (
                                downloadSpeed
                                <= Convert.ToDecimal(
                                    service
                                        .characteristic.Where(x => x.name.Contains("downloadSpeed"))
                                        .FirstOrDefault()
                                        .value
                                )
                            )
                            {
                                downloadSpeed = Convert.ToDecimal(
                                    service
                                        .characteristic.Where(x => x.name.Contains("downloadSpeed"))
                                        .FirstOrDefault()
                                        .value
                                );
                                download = namestrs[0].ToString();
                            }
                            if (
                                uploadSpeed
                                <= Convert.ToDecimal(
                                    service
                                        .characteristic.Where(x => x.name.Contains("uploadSpeed"))
                                        .FirstOrDefault()
                                        .value
                                )
                            )
                            {
                                uploadSpeed = Convert.ToDecimal(
                                    service
                                        .characteristic.Where(x => x.name.Contains("uploadSpeed"))
                                        .FirstOrDefault()
                                        .value
                                );
                                upload = namestrs[3].ToString();
                            }
                        }

                        responseRow["ServiceType"] = attResponse
                            .site[0]
                            .serviceAvailability.service[0]
                            .serviceSpecification[i]
                            .characteristic.Where(x => x.name.Contains("serviceCode"))
                            .FirstOrDefault()
                            .value;
                        responseRow["TransportType"] = attResponse
                            .site[0]
                            .serviceAvailability.service[0]
                            .serviceSpecification[i]
                            .characteristic.Where(x => x.name.Contains("accessType"))
                            .FirstOrDefault()
                            .value;
                        responseRow["DownloadSpeed"] = download;
                        responseRow["UploadSpeed"] = upload;
                        responseRow["GraniteProductFamily"] = "";
                        responseRow["GraniteProductType"] = "";
                        responseRow["GraniteProductDescription"] = "";
                        responseRow["GraniteProductGroup"] = "Fiber";
                        responseRow["GraniteAccessType"] = "Dry Loop";
                        responseRow["GraniteProductDetail1"] = "";
                        responseRow["GraniteProductDetail2"] = "";
                        responseRow["GraniteProductDetail3"] = "";
                        responseRow["GraniteVendor"] = "ATT";
                        responseRow["GraniteSpeed"] = "";
                        responseRow["GraniteSpeedUnit"] = "";
                        responseRow["GraniteProductAlias"] = "";
                        response.Rows.Add(responseRow);
                        DryloopAdded = true;
                    }
                }
            }
            else
            {
                responseRow = response.NewRow();
                responseRow["RequestID"] = RequestID;
                responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                responseRow["ErrorMessage"] = "";
                responseRow["qualTimestamp"] = DateTime.UtcNow;
                responseRow["addressValid"] = "";

                if (attResponse.site?[0].place != null)
                {
                    responseRow["qualTimestamp"] = DateTime.UtcNow;
                    responseRow["addressValid"] =
                        attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS" ? true : false;
                    responseRow["siteQualified"] =
                        attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS" ? true : false;
                    responseRow["siteInvalidityReason"] = "";
                    responseRow["globalLocationId"] = attResponse.site[0].place.id;
                    responseRow["taxGeoCode"] = attResponse.site[0].place.href;
                    responseRow["Address"] =
                        location.Street
                        + (string.IsNullOrEmpty(location.Street2) ? "" : " " + location.Street2);
                    responseRow["houseNumberLow"] = addressParsed.houseNumber;
                    responseRow["houseNumberHigh"] = addressParsed.houseNumber;
                    responseRow["streetName"] = addressParsed.streetName;
                    responseRow["StreetThoroughfare"] = addressParsed.thoroughfare;
                    responseRow["unitValue"] = addressParsed.unitValue;
                    responseRow["levelValue"] = addressParsed.elevationValue;
                    responseRow["structureValue"] = addressParsed.structureValue;
                    responseRow["City"] = location.City;
                    responseRow["State"] = location.State;
                    responseRow["ZipCode"] = location.Zip;
                }

                responseRow["siteQualified"] = "";
                responseRow["siteInvalidityReason"] = "";
                responseRow["globalLocationId"] = "";
                responseRow["taxGeoCode"] = "";
                responseRow["ServiceType"] = "";
                responseRow["TransportType"] = "";
                responseRow["DownloadSpeed"] = "";
                responseRow["UploadSpeed"] = "";
                responseRow["GraniteProductFamily"] = "";
                responseRow["GraniteProductType"] = "";
                responseRow["GraniteProductDescription"] = "";
                responseRow["GraniteProductGroup"] = "Fiber";
                responseRow["GraniteAccessType"] = "Dry Loop";
                responseRow["GraniteProductDetail1"] = "";
                responseRow["GraniteProductDetail2"] = "";
                responseRow["GraniteProductDetail3"] = "";
                responseRow["GraniteVendor"] = "ATT";
                responseRow["GraniteSpeed"] = "";
                responseRow["GraniteSpeedUnit"] = "";
                responseRow["GraniteProductAlias"] = "";

                //map alt adress
                if (attAltAddresses.alternateAddresses != null)
                {
                    foreach (
                        AttReponse.alternateAddresses address in attAltAddresses.alternateAddresses
                    )
                    {
                        DataRow addressRow = altAddress.NewRow();

                        addressRow["RequestID"] = RequestID;
                        addressRow["QuoteLocationProductID"] = QuoteLocationProductID;
                        addressRow["Address"] = address.addressLine;
                        addressRow["houseNumber"] = "";
                        addressRow["houseNumberSuffix"] = "";
                        addressRow["streetPrefix"] = "";
                        addressRow["streetName"] = "";
                        addressRow["streetSuffix"] = "";
                        addressRow["Thoroughfare"] = "";
                        addressRow["unitType"] = Convert.ToString(address.unitType);
                        addressRow["unitValue"] = Convert.ToString(address.unitValue);
                        addressRow["elevationType"] = "";
                        addressRow["elevationValue"] = "";
                        addressRow["structureType"] = "";
                        addressRow["structureValue"] = "";

                        addressRow["rangeStartNumber"] = "";
                        addressRow["rangeEndNumber"] = "";
                        addressRow["rangeSideType"] = "";

                        addressRow["City"] = address.city;
                        addressRow["State"] = address.state;
                        addressRow["ZipCode"] = address.postalCode;
                        altAddress.Rows.Add(addressRow);
                    }
                }

                response.Rows.Add(responseRow);
            }

            return response;
        }

        /// <summary>
        /// Maps the ATT V2 Response and Creates the appriopiate DataTables
        /// </summary>
        /// <param name="prequalResponse">ATT V2 Wholesale API Response</param>
        /// <param name="requestId">The Request ID</param>
        /// <param name="quoteLocationProductId">The id of the Quote Location Product</param>
        /// <param name="saveResponseToCache">Variable to indicate whether to save the Request/Response for caching.</param>
        /// <returns>2 DataTables for the Main Response and any Alternate Addresses</returns>
        public (DataTable, DataTable) ATTV2ResponseMapper(
            ATTV2.SuccessPrequalResponse prequalResponse,
            int requestId,
            int quoteLocationProductId,
            out bool saveResponseToCache
        )
        {
            #region ATT Response Mapping
            saveResponseToCache = true;
            // Main Address fields
            string submittedStreetaddress = string.Empty;
            string houseNumber = string.Empty;
            string houseNumberLast = string.Empty;
            string streetName = string.Empty;
            string streetThoroughfare = string.Empty;
            string city = string.Empty;
            string state = string.Empty;
            string zipCode = string.Empty;

            string unitType = string.Empty;
            string unitValue = string.Empty;
            string levelType = string.Empty;
            string levelValue = string.Empty;
            string structureType = string.Empty;
            string structureValue = string.Empty;

            string createdAt = string.Empty;
            string lastUpdatedAt = string.Empty;
            string resultDescrips = string.Empty;
            List<AlternateAddressDB> alternateAddresses = new List<AlternateAddressDB> { };
            GraniteSpeedAndUnit fttbFastestDownload = new GraniteSpeedAndUnit(string.Empty);
            GraniteSpeedAndUnit fttbFastestUpload = new GraniteSpeedAndUnit(string.Empty);
            GraniteSpeedAndUnit dslFastestDownload = new GraniteSpeedAndUnit(string.Empty);
            GraniteSpeedAndUnit dslFastestUpload = new GraniteSpeedAndUnit(string.Empty);
            string fttbServiceType = string.Empty;
            string dslServiceType = string.Empty;
            string locationServiceStatus = string.Empty;
            bool addressMatch = false;

            if (prequalResponse?.createdAt != null)
            {
                createdAt = prequalResponse.createdAt;
            }

            if (prequalResponse?.lastUpdatedAt != null)
            {
                lastUpdatedAt = prequalResponse.lastUpdatedAt;
            }

            if (
                prequalResponse?.addressResponse != null
                && prequalResponse.addressResponse.Count() > 0
            )
            {
                var firstAddressResponse = prequalResponse.addressResponse[0];

                #region Address Match Process
                if (
                    firstAddressResponse?.place != null
                    && firstAddressResponse.place?.error?.Count() > 0
                    && firstAddressResponse.place?.validGeographicAddress == null
                    && firstAddressResponse.place.error.Any(err =>
                        StringHelper.CompareString(
                            err.message,
                            "Fail",
                            StringHelper.ComparisonType.Equals
                        )
                        && StringHelper.CompareString(
                            err.description,
                            "Address Not Found",
                            StringHelper.ComparisonType.Equals
                        )
                    )
                )
                {
                    addressMatch = false;

                    if (firstAddressResponse.place.submittedGeographicAddress != null)
                    {
                        submittedStreetaddress = firstAddressResponse
                            .place
                            .submittedGeographicAddress
                            .streetaddress;
                        city = firstAddressResponse.place.submittedGeographicAddress.city;
                        state = firstAddressResponse
                            .place
                            .submittedGeographicAddress
                            .stateOrProvince;
                        zipCode = firstAddressResponse.place.submittedGeographicAddress.postcode;
                    }
                }
                else
                {
                    addressMatch = true;

                    if (firstAddressResponse.place?.validGeographicAddress?.Count() > 0)
                    {
                        firstAddressResponse.place.validGeographicAddress = firstAddressResponse
                            .place.validGeographicAddress.OrderBy(x => x.type)
                            .ToList();
                        var firstValidAddress =
                            firstAddressResponse.place.validGeographicAddress.FirstOrDefault();

                        if (firstValidAddress != null)
                        {
                            // Non-Ranged Address
                            houseNumber = firstValidAddress.streetNr;
                            streetName = firstValidAddress.streetName;
                            streetThoroughfare = firstValidAddress.streetType;
                            city = firstValidAddress.city;
                            state = firstValidAddress.stateOrProvince;
                            zipCode = firstValidAddress.postcode;

                            // Ranged or Sublocation Mapping
                            if (
                                StringHelper.CompareString(
                                    firstValidAddress.type,
                                    "Ranged",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                            {
                                houseNumberLast = firstValidAddress.streetNrLast;
                            }
                            else if (firstValidAddress?.geographySubAddress != null)
                            {
                                unitType =
                                    firstValidAddress.geographySubAddress.subUnitType ?? null;
                                unitValue =
                                    firstValidAddress.geographySubAddress.subUnitNumber ?? null;

                                structureType =
                                    firstValidAddress.geographySubAddress.subStructureType ?? null;
                                structureValue =
                                    firstValidAddress.geographySubAddress.subStructureValue ?? null;
                            }

                            // Alternate Address Checking/Mapping
                            firstAddressResponse.place.validGeographicAddress.RemoveAt(0);

                            if (firstAddressResponse.place.validGeographicAddress.Count() > 0)
                            {
                                foreach (
                                    var validAddress in firstAddressResponse
                                        .place
                                        .validGeographicAddress
                                )
                                {
                                    if (
                                        StringHelper.CompareString(
                                            validAddress.type,
                                            "Ranged",
                                            StringHelper.ComparisonType.Contains
                                        )
                                    )
                                    {
                                        alternateAddresses.Add(
                                            new AlternateAddressDB
                                            {
                                                rangeStartNumber = validAddress.streetNr,
                                                rangeEndNumber = validAddress.streetNrLast,
                                                streetName = validAddress.streetName,
                                                Thoroughfare = validAddress.streetType,
                                                City = validAddress.city,
                                                State = validAddress.stateOrProvince,
                                                ZipCode = validAddress.postcode,
                                            }
                                        );
                                    }
                                    else
                                    {
                                        var addressToAdd = new AlternateAddressDB
                                        {
                                            houseNumber = validAddress.streetNr,
                                            streetName = validAddress.streetName,
                                            Thoroughfare = validAddress.streetType,
                                            City = validAddress.city,
                                            State = validAddress.stateOrProvince,
                                            ZipCode = validAddress.postcode,
                                        };

                                        if (validAddress?.geographySubAddress != null)
                                        {
                                            addressToAdd.unitType =
                                                validAddress.geographySubAddress.subUnitType
                                                ?? null;
                                            addressToAdd.unitValue =
                                                validAddress.geographySubAddress.subUnitNumber
                                                ?? null;

                                            addressToAdd.structureType =
                                                validAddress.geographySubAddress.subStructureType
                                                ?? null;
                                            addressToAdd.structureValue =
                                                validAddress.geographySubAddress.subStructureValue
                                                ?? null;
                                        }

                                        alternateAddresses.Add(addressToAdd);
                                    }
                                }
                            }
                        }
                    }
                }
                #endregion

                #region Prequalification Process
                if (
                    firstAddressResponse?.qualifiedProducts != null
                    && firstAddressResponse.qualifiedProducts.Count() > 0
                )
                {
                    if (
                        firstAddressResponse?.serviceQualificationItem != null
                        && firstAddressResponse.serviceQualificationItem.Count() > 0
                    )
                    {
                        #region Find Fast Speed - FTTB & DSL
                        var fttbServices = firstAddressResponse
                            .serviceQualificationItem.Where(val =>
                                firstAddressResponse.qualifiedProducts.Any(qual =>
                                    StringHelper.CompareString(
                                        qual,
                                        val.service?.name,
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                && (
                                    StringHelper.CompareString(
                                        val.service?.serviceSpecification?.name,
                                        "FTTB",
                                        StringHelper.ComparisonType.Contains
                                    )
                                    || StringHelper.CompareString(
                                        val.service?.serviceSpecification?.name,
                                        "ABF",
                                        StringHelper.ComparisonType.Contains
                                    )
                                    || StringHelper.CompareString(
                                        val.service?.serviceSpecification?.name,
                                        "GPON",
                                        StringHelper.ComparisonType.Contains
                                    )
                                )
                            )
                            .ToList();

                        var dslServices = firstAddressResponse
                            .serviceQualificationItem.Where(val =>
                                firstAddressResponse.qualifiedProducts.Any(qual =>
                                    StringHelper.CompareString(
                                        qual,
                                        val.service?.name,
                                        StringHelper.ComparisonType.Equals
                                    )
                                )
                                && !StringHelper.CompareString(
                                    val.service?.serviceSpecification?.name,
                                    "FTTB",
                                    StringHelper.ComparisonType.Contains
                                )
                                && !StringHelper.CompareString(
                                    val.service?.serviceSpecification?.name,
                                    "ABF",
                                    StringHelper.ComparisonType.Contains
                                )
                                && !StringHelper.CompareString(
                                    val.service?.serviceSpecification?.name,
                                    "GPON",
                                    StringHelper.ComparisonType.Contains
                                )
                            )
                            .ToList();

                        void findFastestSpeed(
                            List<ATTV2.ServiceQualificationItem> services,
                            ref GraniteSpeedAndUnit fastestDL,
                            ref GraniteSpeedAndUnit fastestUL,
                            ref string serviceTypeStr
                        )
                        {
                            foreach (var item in services)
                            {
                                if (
                                    StringHelper.CompareString(
                                        item.service.availability,
                                        "true",
                                        StringHelper.ComparisonType.Equals
                                    )
                                    && item.service.serviceCharacteristic != null
                                    && item.service.serviceCharacteristic.Count() > 0
                                )
                                {
                                    var downStreamSpeed = item
                                        .service.serviceCharacteristic.Where(d =>
                                            StringHelper.CompareString(
                                                d.name,
                                                "downStreamSpeed",
                                                StringHelper.ComparisonType.Equals
                                            ) && !string.IsNullOrEmpty(d.value)
                                        )
                                        .FirstOrDefault();
                                    var upStreamSpeed = item
                                        .service.serviceCharacteristic.Where(u =>
                                            StringHelper.CompareString(
                                                u.name,
                                                "upStreamSpeed",
                                                StringHelper.ComparisonType.Equals
                                            ) && !string.IsNullOrEmpty(u.value)
                                        )
                                        .FirstOrDefault();
                                    var serviceType = item
                                        .service.serviceCharacteristic.Where(p =>
                                            StringHelper.CompareString(
                                                p.name,
                                                "serviceType",
                                                StringHelper.ComparisonType.Equals
                                            ) && !string.IsNullOrEmpty(p.value)
                                        )
                                        .FirstOrDefault();

                                    if (downStreamSpeed != null)
                                    {
                                        GraniteSpeedAndUnit downGraniteSpeed =
                                            new GraniteSpeedAndUnit(downStreamSpeed.value);

                                        if (
                                            downGraniteSpeed.getSpeedInKbps()
                                            > fastestDL.getSpeedInKbps()
                                        )
                                        {
                                            fastestDL = downGraniteSpeed;

                                            if (
                                                serviceType != null
                                                && !string.IsNullOrEmpty(serviceType.value)
                                            )
                                            {
                                                serviceTypeStr = serviceType.value;
                                            }
                                        }
                                    }

                                    if (upStreamSpeed != null)
                                    {
                                        GraniteSpeedAndUnit upGraniteSpeed =
                                            new GraniteSpeedAndUnit(upStreamSpeed.value);

                                        if (
                                            upGraniteSpeed.getSpeedInKbps()
                                            > fastestUL.getSpeedInKbps()
                                        )
                                        {
                                            fastestUL = upGraniteSpeed;

                                            if (
                                                serviceType != null
                                                && !string.IsNullOrEmpty(serviceType.value)
                                            )
                                            {
                                                serviceTypeStr = serviceType.value;
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        findFastestSpeed(
                            fttbServices,
                            ref fttbFastestDownload,
                            ref fttbFastestUpload,
                            ref fttbServiceType
                        );
                        findFastestSpeed(
                            dslServices,
                            ref dslFastestDownload,
                            ref dslFastestUpload,
                            ref dslServiceType
                        );

                        #endregion
                    }
                }
                else
                {
                    if (
                        firstAddressResponse?.resultResponse != null
                        && firstAddressResponse?.resultResponse.Count() > 0
                    )
                    {
                        foreach (var resp in firstAddressResponse.resultResponse)
                        {
                            if (resp?.characteristic != null && resp?.characteristic.Count() > 0)
                            {
                                foreach (
                                    var chacter in resp.characteristic.Where(x =>
                                        StringHelper.CompareString(
                                            x.name,
                                            "description",
                                            StringHelper.ComparisonType.Contains
                                        )
                                    )
                                )
                                {
                                    if (!string.IsNullOrEmpty(chacter.value))
                                    {
                                        if (!string.IsNullOrEmpty(resultDescrips))
                                        {
                                            resultDescrips += ", ";
                                        }

                                        resultDescrips += $"{chacter.value}";
                                    }
                                }
                            }
                        }

                        if (!string.IsNullOrEmpty(resultDescrips) && resultDescrips.Length > 500)
                        {
                            // Limit to 500 chars
                            resultDescrips = resultDescrips.Substring(0, 500);
                        }
                    }
                }

                #region Location Service Status
                if (
                    firstAddressResponse != null
                    && firstAddressResponse?.serviceQualificationAdditionalProperties != null
                    && firstAddressResponse
                        ?.serviceQualificationAdditionalProperties
                        ?.characteristic != null
                )
                {
                    var qualStatus = firstAddressResponse
                        ?.serviceQualificationAdditionalProperties?.characteristic?.Where(item =>
                            StringHelper.CompareString(
                                item?.name,
                                "ABFIntervalDetails.abfQualificationStatus",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        .FirstOrDefault();

                    if (qualStatus != null)
                    {
                        if (
                            StringHelper.CompareString(
                                qualStatus?.value,
                                "G",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        {
                            locationServiceStatus = "Green";
                        }
                        else if (
                            StringHelper.CompareString(
                                qualStatus?.value,
                                "LG",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                        {
                            locationServiceStatus = "Light Green";
                        }
                    }
                }

                #endregion
                #endregion
            }
            #endregion

            #region ATT DataTable Creationg
            DataTable responseTable = _ebondedCarrierRepository.ATTV2Reponse();
            DataTable alternateAddressTable = _ebondedCarrierRepository.AlternateAddress();

            string attV2AddressLine1(
                string houseNumber,
                string streetName,
                string thoroughfare,
                string rangeStartNumber,
                string rangeEndNumber
            )
            {
                string result = string.Empty;

                if (!string.IsNullOrEmpty(houseNumber))
                {
                    result = $"{houseNumber} {streetName} {thoroughfare}";
                }
                else if (
                    !string.IsNullOrEmpty(rangeStartNumber) && !string.IsNullOrEmpty(rangeEndNumber)
                )
                {
                    result = $"{rangeStartNumber}-{rangeEndNumber} {streetName} {thoroughfare}";
                }
                else
                {
                    result = $"{streetName} {thoroughfare}";
                }

                return result;
            }

            void loadBasicRowInfo(ref DataRow currentRow)
            {
                currentRow["RequestID"] = requestId;
                currentRow["QuoteLocationProductID"] = quoteLocationProductId;
                currentRow["ErrorMessage"] = "";
                currentRow["AddressMatchStatus"] = addressMatch ? "Match" : "Not Match";

                string addressLine1 = attV2AddressLine1(
                    houseNumber,
                    streetName,
                    streetThoroughfare,
                    houseNumber,
                    houseNumberLast
                );

                currentRow["Address"] = addressLine1;
                currentRow["houseNumber"] = houseNumber;
                currentRow["houseNumberLast"] = houseNumberLast;
                currentRow["streetName"] = streetName;
                currentRow["StreetThoroughfare"] = streetThoroughfare;
                currentRow["unitType"] = unitType;
                currentRow["unitValue"] = unitValue;
                currentRow["levelType"] = levelType;
                currentRow["levelValue"] = levelValue;
                currentRow["structureType"] = structureType;
                currentRow["structureValue"] = structureValue;
                currentRow["City"] = city;
                currentRow["State"] = state;
                currentRow["ZipCode"] = zipCode;

                string qualTimestamp = string.Empty;

                if (!string.IsNullOrEmpty(lastUpdatedAt))
                {
                    qualTimestamp = lastUpdatedAt;
                }
                else if (!string.IsNullOrEmpty(createdAt))
                {
                    qualTimestamp = createdAt;
                }
                else
                {
                    qualTimestamp = DateTime.Now.ToString();
                }

                currentRow["qualTimestamp"] = qualTimestamp;
                currentRow["GraniteProductFamily"] = "Broadband";
                currentRow["GraniteProductType"] = "Broadband";
                currentRow["GraniteProductGroup"] = "Fiber";
                currentRow["GraniteAccessType"] = "Dry Loop";
                currentRow["GraniteVendor"] = "ATT";
                currentRow["LocationServiceStatus"] = locationServiceStatus;
            }

            var dslRow = responseTable.NewRow();
            var fttbRow = responseTable.NewRow();

            loadBasicRowInfo(ref dslRow);
            loadBasicRowInfo(ref fttbRow);

            if (
                !string.IsNullOrEmpty(dslServiceType)
                && !string.IsNullOrEmpty(dslFastestDownload.input)
                && !string.IsNullOrEmpty(dslFastestUpload.input)
            )
            {
                dslRow["PrequalStatus"] = true;
                dslRow["PrequalResults"] =
                    $"MaxDownload:{dslFastestDownload.input} MaxUpload:{dslFastestUpload.input}";
                dslRow["DownloadSpeed"] = dslFastestDownload.input;
                dslRow["UploadSpeed"] = dslFastestUpload.input;
                dslRow["ServiceType"] = dslServiceType;
                dslRow["GraniteProductAlias"] = ""; // In PIM, ATT records with an empty GraniteProductAlias are treated as DSL speeds.
            }
            else
            {
                dslRow["PrequalStatus"] = false;
                dslRow["PrequalResults"] = $"MaxDownload: MaxUpload:";
                dslRow["DownloadSpeed"] = null;
                dslRow["UploadSpeed"] = null;
                dslRow["ServiceType"] = null;
                dslRow["GraniteProductAlias"] = ""; // In PIM, ATT records with an empty GraniteProductAlias are treated as DSL speeds.
            }

            if (
                !string.IsNullOrEmpty(fttbServiceType)
                && !string.IsNullOrEmpty(fttbFastestDownload.input)
                && !string.IsNullOrEmpty(fttbFastestUpload.input)
            )
            {
                fttbRow["PrequalStatus"] = true;
                fttbRow["PrequalResults"] =
                    $"MaxDownload:{fttbFastestDownload.input} MaxUpload:{fttbFastestUpload.input}";
                fttbRow["DownloadSpeed"] = fttbFastestDownload.input;
                fttbRow["UploadSpeed"] = fttbFastestUpload.input;
                fttbRow["ServiceType"] = fttbServiceType;
                fttbRow["GraniteProductAlias"] = "FTTB"; // In PIM, ATT records with FTTB GraniteProductAlias are treated as Fiber speeds.
            }
            else
            {
                fttbRow["PrequalStatus"] = false;
                fttbRow["PrequalResults"] = $"MaxDownload: MaxUpload:";
                fttbRow["DownloadSpeed"] = null;
                fttbRow["UploadSpeed"] = null;
                fttbRow["ServiceType"] = null;
                fttbRow["GraniteProductAlias"] = "FTTB"; // In PIM, ATT records with FTTB GraniteProductAlias are treated as Fiber speeds.
            }

            responseTable.Rows.Add(dslRow);
            responseTable.Rows.Add(fttbRow);

            // Loop through Alt
            foreach (var altAdd in alternateAddresses)
            {
                var altRow = alternateAddressTable.NewRow();

                altRow["RequestID"] = requestId;
                altRow["QuoteLocationProductID"] = quoteLocationProductId;

                string altAddressLine1 = attV2AddressLine1(
                    altAdd.houseNumber,
                    altAdd.streetName,
                    altAdd.Thoroughfare,
                    altAdd.rangeStartNumber,
                    altAdd.rangeEndNumber
                );

                altRow["Address"] = altAddressLine1;
                altRow["houseNumber"] = altAdd.houseNumber;
                altRow["houseNumberSuffix"] = altAdd.houseNumberSuffix;
                altRow["streetPrefix"] = altAdd.streetPrefix;
                altRow["streetName"] = altAdd.streetName;
                altRow["streetSuffix"] = altAdd.streetSuffix;
                altRow["Thoroughfare"] = altAdd.Thoroughfare;
                altRow["unitType"] = altAdd.unitType;
                altRow["unitValue"] = altAdd.unitValue;
                altRow["elevationType"] = altAdd.elevationType;
                altRow["elevationValue"] = altAdd.elevationValue;
                altRow["structureType"] = altAdd.structureType;
                altRow["structureValue"] = altAdd.structureValue;
                altRow["rangeStartNumber"] = altAdd.rangeStartNumber;
                altRow["rangeEndNumber"] = altAdd.rangeEndNumber;
                altRow["rangeSideType"] = altAdd.rangeSideType;
                altRow["City"] = altAdd.City;
                altRow["State"] = altAdd.State;
                altRow["ZipCode"] = altAdd.ZipCode;

                alternateAddressTable.Rows.Add(altRow);
            }

            // US # 156409 - Mapping for ATT Fiber FTTB, DSL responses:
            foreach (DataRow row in responseTable.Rows)
            {
                string status = row["LocationServiceStatus"]?.ToString();
                string productAlias = row["GraniteProductAlias"]?.ToString();
                bool prequalStatus = row.Field<bool>("PrequalStatus");
                if (prequalStatus)
                {
                    if (string.Equals(productAlias, "FTTB", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(status, "Green", StringComparison.OrdinalIgnoreCase))
                        {
                            row["LocationServiceStatus"] = "On Net";
                        }
                        else if (string.Equals(status, "Light Green", StringComparison.OrdinalIgnoreCase))
                        {
                            row["LocationServiceStatus"] = "Near Net";
                        }
                    }
                    else if (string.IsNullOrWhiteSpace(productAlias))
                    {
                        row["LocationServiceStatus"] = "On Net";
                    }
                }
            }

            #endregion

            if (responseTable?.Rows?.Count > 0)
            {
                if (
                    responseTable
                        .AsEnumerable()
                        .Any(row => row.Field<bool>("PrequalStatus") == false)
                )
                {
                    saveResponseToCache = false;
                }
            }
            else
            {
                saveResponseToCache = false;
            }
            return (responseTable, alternateAddressTable);
        }
        #endregion
        #region Spectrum

        /// <summary>
        /// Maps a Location object to a channelPartnerCoaxCheckRequest object for use with the Spectrum API.
        /// </summary>
        /// <param name="location">A Location object containing the address information to be mapped.</param>
        /// <returns>A channelPartnerCoaxCheckRequest object containing the mapped address information and necessary API credentials.</returns>
        /// <remarks>
        /// This function creates a new channelPartnerCoaxCheckRequest object and populates its properties with the necessary API credentials
        /// and address information from the provided Location object. The resulting channelPartnerCoaxCheckRequest object can then be used
        /// to make a request to the Spectrum API.
        /// </remarks>
        private channelPartnerCoaxCheckRequest SpectrumRequestMapper(Location location)
        {
            channelPartnerCoaxCheckRequest MapperSpectrumRequest =
                new channelPartnerCoaxCheckRequest();
            MapperSpectrumRequest.channelPartnerCoaxCheckElement = new GisapisearchUser();
            MapperSpectrumRequest.channelPartnerCoaxCheckElement.organizationname = "GIS";
            MapperSpectrumRequest.channelPartnerCoaxCheckElement.username = _config
                .SpectrumAPIConfig
                .ClientId;
            MapperSpectrumRequest.channelPartnerCoaxCheckElement.securitytoken = _config
                .SpectrumAPIConfig
                .ClientPwd;
            MapperSpectrumRequest.channelPartnerCoaxCheckElement.sourcedesc = "Channel Partner API";
            MapperSpectrumRequest.channelPartnerCoaxCheckElement.searchaddress =
                location.Street
                + (string.IsNullOrEmpty(location.Street2) ? "" : " " + location.Street2);
            MapperSpectrumRequest.channelPartnerCoaxCheckElement.searchcity = location.City;
            MapperSpectrumRequest.channelPartnerCoaxCheckElement.searchstate = location.State;
            MapperSpectrumRequest.channelPartnerCoaxCheckElement.searchzip5 = location.Zip;

            return MapperSpectrumRequest;
        }

        /// <summary>
        /// Maps the Spectrum prequalification response to a DataTable object.
        /// </summary>
        /// <param name="spectrumPrequalReponse">The channelPartnerCoaxCheckResponse object containing the Spectrum prequalification response.</param>
        /// <param name="RequestID">The unique identifier for the request.</param>
        /// <param name="QuoteLocationProductID">The unique identifier for the quote location product.</param>
        /// <param name="saveResponseToCache">Variable to indicate whether to save the Request/Response for caching.</param>
        /// <returns>A DataTable object containing the mapped Spectrum prequalification response data.</returns>
        /// <remarks>
        /// This function takes a Spectrum prequalification response and maps its data to a new DataTable object.
        /// The DataTable object is initialized with the SpectrumResponse schema from the _ebondedCarrierRepository.
        /// The function then populates the DataRow object with the relevant data from the Spectrum prequalification response.
        /// The DataRow object is then added to the DataTable, and the DataTable is returned.
        /// </remarks>
        private DataTable SpectrumResponseMapper(
            channelPartnerCoaxCheckResponse spectrumPrequalReponse,
            int RequestID,
            int QuoteLocationProductID,
            out bool saveResponseToCache
        )
        {
            saveResponseToCache = true;
            DataTable dt = _ebondedCarrierRepository.SpectrumResponse();
            DataRow dr = dt.NewRow();

            dr["RequestID"] = RequestID;
            dr["QuoteLocationProductID"] = QuoteLocationProductID;

            dr["ResponseCode"] =
                spectrumPrequalReponse.channelPartnerCoaxCheckResponseElement.partnerresponseOut.coaxstatusmsg.Contains(
                    "succeeded",
                    StringComparison.InvariantCultureIgnoreCase
                )
                    ? 1
                    : 0;
            dr["ResponseMessage"] = spectrumPrequalReponse
                .channelPartnerCoaxCheckResponseElement
                .partnerresponseOut
                .coaxstatusmsg;
            dr["AddressStatusCode"] =
                spectrumPrequalReponse
                    .channelPartnerCoaxCheckResponseElement
                    .partnerresponseOut
                    .coaxstatuscode != null
                    ? spectrumPrequalReponse
                        .channelPartnerCoaxCheckResponseElement
                        .partnerresponseOut
                        .coaxstatuscode
                    : string.Empty;
            dr["AddressStatusMessage"] = spectrumPrequalReponse
                .channelPartnerCoaxCheckResponseElement
                .partnerresponseOut
                .servreasontext;
            dr["Address1"] = spectrumPrequalReponse
                .channelPartnerCoaxCheckResponseElement
                .partnerresponseOut
                .gisstdaddr;
            dr["Address2"] = "";
            dr["City"] = spectrumPrequalReponse
                .channelPartnerCoaxCheckResponseElement
                .partnerresponseOut
                .gisstdcity;
            dr["State"] = spectrumPrequalReponse
                .channelPartnerCoaxCheckResponseElement
                .partnerresponseOut
                .gisstdstate;
            dr["ZipCode"] = spectrumPrequalReponse
                .channelPartnerCoaxCheckResponseElement
                .partnerresponseOut
                .gisstdzip5;
            dr["FiberStatus"] = spectrumPrequalReponse
                .channelPartnerCoaxCheckResponseElement
                .partnerresponseOut
                .servicesavailable;
            dr["CoaxServiceabilityColor"] = spectrumPrequalReponse
                .channelPartnerCoaxCheckResponseElement
                .partnerresponseOut
                .servindicator;
            dr["PrequalMappedStatus"] = spectrumMappedStatus(
                spectrumPrequalReponse
                    .channelPartnerCoaxCheckResponseElement
                    .partnerresponseOut
                    .servindicator,
                spectrumPrequalReponse
                    .channelPartnerCoaxCheckResponseElement
                    .partnerresponseOut
                    .locationdesc
            );
            // GREEN: on-net
            dr["PrequalResults"] =
                $"{spectrumPrequalReponse.channelPartnerCoaxCheckResponseElement.partnerresponseOut.servindicator}: {spectrumPrequalReponse.channelPartnerCoaxCheckResponseElement.partnerresponseOut.locationdesc}";

            dr["GraniteProductFamily"] = "Broadband";
            dr["GraniteProductType"] = "";
            dr["GraniteProductDescription"] = "INTERNET ACCESS";
            dr["GraniteProductGroup"] = "COAX";
            dr["GraniteProductDetail1"] = "";
            dr["GraniteProductDetail2"] = "Monthly Service";
            dr["GraniteProductDetail3"] = "";
            dr["GraniteAccessType"] = "CABLE";
            dr["Latitude"] = spectrumPrequalReponse.channelPartnerCoaxCheckResponseElement.partnerresponseOut?.gislatitude ?? "";
            dr["Longitude"] = spectrumPrequalReponse.channelPartnerCoaxCheckResponseElement.partnerresponseOut?.gislongitude ?? "";

            string graniteVendor = string.Empty;

            if(StringHelper.CompareString(spectrumPrequalReponse.channelPartnerCoaxCheckResponseElement.partnerresponseOut.cableprovider, "Charter", StringHelper.ComparisonType.Contains))
            {
                graniteVendor = "Spectrum - Charter";
            }
            else if(StringHelper.CompareString(spectrumPrequalReponse.channelPartnerCoaxCheckResponseElement.partnerresponseOut.cableprovider, "TIME WARNER", StringHelper.ComparisonType.Contains))
            {
                graniteVendor = "Spectrum - Time Warner";
            }
            else
            {
                graniteVendor = "Spectrum - Time Warner/Spectrum - Charter";
            }

            dr["GraniteVendor"] = graniteVendor;
            dr["GraniteSpeed"] = "";
            dr["GraniteSpeedUnit"] = "";
            dr["LocationServiceStatus"] = spectrumPrequalReponse.channelPartnerCoaxCheckResponseElement.partnerresponseOut.locationdesc ?? "";

            dt.Rows.Add(dr);

            if (dt?.Rows?.Count > 0)
            {
                if (
                    dt.AsEnumerable()
                        .Any(row =>
                            StringHelper.CompareString(
                                row.Field<string>("PrequalMappedStatus")?.ToLower(),
                                "Failed",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                )
                {
                    saveResponseToCache = false;
                }
            }
            else
            {
                saveResponseToCache = false;
            }

            return dt;
        }

        /// <summary>
        /// Determines the mapped status based on the given color and status.
        /// </summary>
        /// <param name="color">A string representing the color. The function accepts "GREEN", "YELLOW", and "ORANGE" (case-insensitive) as valid colors.</param>
        /// <param name="status">A string representing the current status. This parameter is not used in the function, but it is included for potential future use.</param>
        /// <returns>Returns "Pass" if the color is "GREEN", "YELLOW", or "ORANGE" (case-insensitive). Returns "Failed" for any other color.</returns>
        public string spectrumMappedStatus(string color, string status)
        {
            if (color.ToUpper() == "GREEN")
            {
                return "Pass";
            }
            else if (color.ToUpper() == "YELLOW")
            {
                return "Pass";
            }
            else if (color.ToUpper() == "ORANGE")
            {
                return "Pass";
            }
            else
            {
                return "Failed";
            }
            ;
        }
        #endregion
        #region Brightspeed

        /// <summary>
        /// Maps the Lumen prequal response to a DataTable with the necessary fields for Brightspeed.
        /// </summary>
        /// <param name="LumenPrequalReponse">The Lumen prequal response object containing the prequalification data.</param>
        /// <param name="RequestID">The unique identifier for the request.</param>
        /// <param name="QuoteLocationProductID">The unique identifier for the quote location product.</param>
        /// <param name="saveResponseToCache">Variable to indicate whether to save the Request/Response for caching.</param>
        /// <returns>A DataTable containing the mapped data from the Lumen prequal response for Brightspeed.</returns>
        /// <remarks>
        /// This function processes the Lumen prequal response and maps the relevant data to a DataTable with the necessary fields for Brightspeed.
        /// It iterates through the response data, checking for qualified products and their respective download/upload speeds, and adds the data to the DataTable.
        /// If no qualified products are found, the function adds a row to the DataTable with a "Failed" prequal status.
        /// </remarks>
        public DataTable BrightspeedResponseMapper(
            LSR_PO_RESP LumenPrequalReponse,
            int RequestID,
            int QuoteLocationProductID,
            out bool saveResponseToCache
        )
        {
            DataTable dt = _ebondedCarrierRepository.LumenResponse();
            DataRow dr = dt.NewRow();
            string prevproduct = "";
            string currProduct = "";
            string copperFastestDownload = "0";
            string currentDownload = "";
            saveResponseToCache = true;

            if (LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP != null)
            {
                int resultsCount = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP.Count();
                for (int j = 0; j < resultsCount; j++)
                {
                    bool test = dt.AsEnumerable()
                        .Any(row => currProduct == row.Field<string>("QualifiedProduct"));
                    currProduct = LumenPrequalReponse
                        .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                        .MAKEUP_SEGMENT[0]
                        .LOOPQUALMESG.Split(" ")[1];
                    if (prevproduct != currProduct && !test)
                    {
                        prevproduct = LumenPrequalReponse
                            .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                            .MAKEUP_SEGMENT[0]
                            .LOOPQUALMESG.Split(" ")[1];
                        dr = dt.NewRow();
                        dr["RequestID"] = RequestID;
                        dr["QuoteLocationProductID"] = QuoteLocationProductID;

                        dr["Address"] =
                            LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO
                            + " "
                            + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN
                            + " "
                            + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                        dr["streetPrefix"] =
                            LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASD != null
                                ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASD
                                : "";
                        dr["StreetNumber"] =
                            LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO.ToString();
                        dr["streetName"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN;
                        dr["streeType"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                        dr["streetSuffix"] =
                            LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS != null
                                ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS
                                : "";
                        dr["City"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.CITY;
                        dr["State"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.STATE;
                        dr["ZipCode"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.ZIP;
                        dr["MessageID"] =
                            LumenPrequalReponse.HDR.MESSAGE_ID != null
                                ? LumenPrequalReponse.HDR.MESSAGE_ID
                                : "";
                        dr["InteractionDate"] = DateTime.Now;
                        dr["CompanyCode"] = LumenPrequalReponse.HDR.CC;
                        dr["TXNUM"] = LumenPrequalReponse.HDR.TXNUM;
                        dr["TXTYP"] = LumenPrequalReponse.HDR.TXNUM;
                        if (LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP != null)
                            dr["ExactMatchAddressIndicator"] =
                                LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD
                                == "Exact Address Match Found"
                                    ? 1
                                    : 0;

                        if (
                            LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT
                            != null
                        )
                        {
                            dr["QualifiedProduct"] = prevproduct;

                            if (
                                LumenPrequalReponse
                                    .LOOP_QUAL_RESP
                                    .LOOP_QUAL_MAKEUP[j]
                                    .MAKEUP_SEGMENT[0]
                                    .LOOPQUALMESG != null
                            )
                                dr["QualMessage"] = LumenPrequalReponse
                                    .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                                    .MAKEUP_SEGMENT[0]
                                    .LOOPQUALMESG.Substring(
                                        0,
                                        Math.Min(
                                            499,
                                            LumenPrequalReponse
                                                .LOOP_QUAL_RESP
                                                .LOOP_QUAL_MAKEUP[j]
                                                .MAKEUP_SEGMENT[0]
                                                .LOOPQUALMESG
                                                .Length
                                        )
                                    );

                            string[] qualmsgParts = LumenPrequalReponse
                                .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                                .MAKEUP_SEGMENT[0]
                                .LOOPQUALMESG.Split(":");
                            int indexOfDownSpeed = Array.IndexOf(qualmsgParts, "Max Down to");

                            if (
                                (
                                    prevproduct == "VDSL2"
                                    || prevproduct == "ADSL2"
                                    || prevproduct == "ATM"
                                    || prevproduct == "ADSL2+"
                                )
                            )
                            {
                                currentDownload = qualmsgParts[indexOfDownSpeed + 1]
                                    .ToString()
                                    .Substring(0, qualmsgParts[indexOfDownSpeed + 1].IndexOf(","));
                                currentDownload = currentDownload.Substring(
                                    0,
                                    currentDownload.Length - 1
                                );

                                if (
                                    Convert.ToDecimal(currentDownload)
                                    > Convert.ToDecimal(copperFastestDownload)
                                )
                                {
                                    dr["maximumDownloadSpeed"] = qualmsgParts[indexOfDownSpeed + 1]
                                        .ToString()
                                        .Substring(
                                            0,
                                            qualmsgParts[indexOfDownSpeed + 1].IndexOf(",")
                                        );
                                    dr["maximumUploadSpeed"] = qualmsgParts[indexOfDownSpeed + 2]
                                        .Substring(
                                            0,
                                            qualmsgParts[indexOfDownSpeed + 2].IndexOf(";")
                                        );
                                    ;
                                    dr["PrequalStatus"] = "Passed";
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Dry Loop";
                                    dr["GraniteVendor"] = "Brightspeed";
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";
                                    copperFastestDownload = currentDownload;

                                    dt.Rows.Cast<DataRow>()
                                        .Where(r =>
                                            r.ItemArray[0].ToString() == "GraniteProductGroup"
                                        )
                                        .ToList()
                                        .ForEach(r => r.Delete());
                                    dt.Rows.Add(dr);
                                }
                            }
                            else
                            {
                                if (indexOfDownSpeed != -1)
                                {
                                    dr["maximumDownloadSpeed"] = qualmsgParts[indexOfDownSpeed + 1]
                                        .ToString()
                                        .Substring(
                                            0,
                                            qualmsgParts[indexOfDownSpeed + 1].IndexOf(",")
                                        );
                                    dr["maximumUploadSpeed"] = qualmsgParts[indexOfDownSpeed + 2]
                                        .ToString()
                                        .Substring(
                                            0,
                                            qualmsgParts[indexOfDownSpeed + 2].IndexOf(";")
                                        );
                                }
                                else
                                {
                                    dr["maximumDownloadSpeed"] = "";
                                    dr["maximumUploadSpeed"] = "";
                                }
                                dr["PrequalStatus"] = "Passed";
                                dr["GraniteProductFamily"] = "Broadband";
                                dr["GraniteProductType"] = "";
                                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                dr["GraniteProductGroup"] = "Fiber";
                                dr["GraniteProductDetail1"] = "";
                                dr["GraniteProductDetail2"] = "";
                                dr["GraniteProductDetail3"] = "";
                                dr["GraniteAccessType"] = "Dry Loop";
                                dr["GraniteVendor"] = "Brightspeed";
                                dr["GraniteSpeed"] = "";
                                dr["GraniteSpeedUnit"] = "";
                                dt.Rows.Add(dr);
                            }
                        }
                    }
                }
            }
            else
            {
                dr["RequestID"] = RequestID;
                dr["QuoteLocationProductID"] = QuoteLocationProductID;
                dr["Address"] =
                    LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO
                    + " "
                    + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN
                    + " "
                    + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                dr["StreetNumber"] =
                    LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO.ToString();
                dr["streetName"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN;
                dr["streeType"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                dr["streetSuffix"] =
                    LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS != null
                        ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS
                        : "";
                dr["City"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.CITY;
                dr["State"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.STATE;
                dr["ZipCode"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.ZIP;
                dr["MessageID"] =
                    LumenPrequalReponse.HDR.MESSAGE_ID != null
                        ? LumenPrequalReponse.HDR.MESSAGE_ID
                        : "";
                dr["InteractionDate"] = DateTime.Now;
                dr["CompanyCode"] = LumenPrequalReponse.HDR.CC;
                dr["TXNUM"] = LumenPrequalReponse.HDR.TXNUM;
                dr["TXTYP"] = LumenPrequalReponse.HDR.TXNUM;
                dr["ExactMatchAddressIndicator"] = 0;
                dr["QualifiedProduct"] = "";
                if (LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP != null)
                    dr["QualMessage"] = LumenPrequalReponse
                        .LOOP_QUAL_RESP.RESP_STATUS_GRP[0]
                        .PRESPD.Substring(
                            0,
                            Math.Min(
                                499,
                                LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD.Length
                            )
                        );
                dr["maximumDownloadSpeed"] = "";
                dr["maximumUploadSpeed"] = "";
                dr["PrequalStatus"] = "Failed";
                dr["GraniteProductFamily"] = "Broadband";
                dr["GraniteProductType"] = "";
                dr["GraniteProductDescription"] = "";
                dr["GraniteProductGroup"] = "";
                dr["GraniteProductDetail1"] = "";
                dr["GraniteProductDetail2"] = "";
                dr["GraniteProductDetail3"] = "";
                dr["GraniteAccessType"] = "";
                dr["GraniteVendor"] = "Brightspeed";
                dr["GraniteSpeed"] = "";
                dr["GraniteSpeedUnit"] = "";
                dt.Rows.Add(dr);
            }

            if (dt?.Rows?.Count > 0)
            {
                if (
                    dt.AsEnumerable()
                        .Any(row =>
                            StringHelper.CompareString(
                                row.Field<string>("PrequalStatus")?.ToLower(),
                                "Failed",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                )
                {
                    saveResponseToCache = false;
                }
            }
            else
            {
                saveResponseToCache = false;
            }

            return dt;
        }
        #endregion
        #region Lumen

        /// <summary>
        /// Generates a Lumen tMLHeader object with predefined values and a unique TransportID.
        /// </summary>
        /// <remarks>
        /// The LumenHeaderMapper function creates a tMLHeader object with the following properties:
        /// - ApplicationType: "LSRPO"
        /// - CorrelationID: A random integer value (in this case, always 1)
        /// - ApplicationVersion: "1.0"
        /// - TrackID: A random integer value (in this case, always 1)
        /// - TransportID: A unique string composed of "EMBQG09_GRANITE", the current date and time in ISO 8601 format, and a random integer value (in this case, always 2) padded to 3 digits with leading zeros
        /// - From: "G09_GRANITE"
        /// - To: "EMBQ"
        /// - SendTimestamp: The current date and time
        /// - RetryCount: "0"
        /// </remarks>
        /// <returns>A tMLHeader object with the specified properties.</returns>
        public ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader LumenHeaderMapper()
        {
            ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader tmlheader;

            const int iRandomValue = 1;

            //Set tml Header
            tmlheader = new ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader
            {
                ApplicationType = "LSRPO", //LSRPO
                CorrelationID = string.Format("{0}", iRandomValue),
                ApplicationVersion = "1.0",
                TrackID = string.Format("{0}", iRandomValue),
                TransportID =
                    "EMBQG09_GRANITE"
                    + DateTime.Now.ToString("o")
                    + (iRandomValue + 1).ToString(CultureInfo.InvariantCulture).PadLeft(3, '0'),
                From = "G09_GRANITE",
                To = "EMBQ",
                SendTimestamp = DateTime.Now,
                RetryCount = "0",
            };

            return tmlheader;
        }

        /// <summary>
        /// Maps a given Location object and quoteLocationProductID to a LSR_PO_REQ object.
        /// </summary>
        /// <param name="location">A Location object containing address information.</param>
        /// <param name="quoteLocationProductID">An integer representing the quote location product ID.</param>
        /// <returns>A LSR_PO_REQ object containing the mapped information from the input parameters.</returns>
        /// <remarks>
        /// This function creates a new LSR_PO_REQ object and maps the input Location object and quoteLocationProductID
        /// to its properties. It also creates and maps other related objects such as EbondedCarrierRequest.Verizon.AddressInput,
        /// LSR_INQUIRY_HDR_Type, LOOP_QUAL_REQ, and SVC_ADDR_GRP.
        /// </remarks>
        public async Task<LSR_PO_REQ> LumenRequestMapper(
            Location location,
            StandardizedAddress standardizedAddress,
            int quoteLocationProductID
        )
        {
            string standardizedZip = "";
            string standardizedThoroughfare = "";
            Dictionary<string, string> sStreetIdentifiers = null;
            sStreetIdentifiers = _ebondedCarrierRepository.VerizonThoroughfare();

            if (standardizedAddress == null)
            {
                throw new NullReferenceException(
                    $"Standardized address for Quote Location Product ID {quoteLocationProductID} was null. Could not map the Lumen Request."
                );
            }

            var zipList = standardizedAddress.ZipCode.Split("-", StringSplitOptions.TrimEntries);
            standardizedZip = standardizedAddress.ZipCode;

            if (zipList != null && zipList.Count() > 0)
            {
                standardizedZip = zipList.FirstOrDefault();
            }

            sStreetIdentifiers.TryGetValue(
                standardizedAddress.StreetSuffix.ToUpper(),
                out standardizedThoroughfare
            );

            standardizedThoroughfare = string.IsNullOrEmpty(standardizedThoroughfare)
                ? standardizedAddress.StreetSuffix.ToUpper()
                : standardizedThoroughfare;

            LSR_PO_REQ lpr = new LSR_PO_REQ();

            const int iRandomValue = 1;

            //set
            LSR_INQUIRY_HDR_Type HDR = new LSR_INQUIRY_HDR_Type
            {
                MESSAGE_ID = "GRNT" + quoteLocationProductID,
                CCNA = "GIM",
                TPID =
                    "GRNT"
                    + (iRandomValue + 1).ToString(CultureInfo.InvariantCulture).PadLeft(3, '0'),
                MSG_TIMESTAMP = DateTime.Now.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ss"),
                CC = "876B",
                TXNUM = quoteLocationProductID.ToString(),
                TXTYP = "H",
                STATE = location.State.ToString(),
                TXACT = "A",
                //LSOG_VER = "",
                //RVER = "",
            };

            LOOP_QUAL_REQ loop = new LOOP_QUAL_REQ { MS = "A" };

            SVC_ADDR_GRP addr = new SVC_ADDR_GRP
            {
                ZIP = standardizedZip,
                STATE = standardizedAddress.State,
                CITY = standardizedAddress.City,
                SANO = standardizedAddress.HouseNumber,
                SASN = standardizedAddress.StreetName,
                SATH = standardizedThoroughfare,
                SASD = standardizedAddress.PreDirection,
                SASS = standardizedAddress.PostDirection,
            };

            if (!string.IsNullOrEmpty(location.Street2))
            {
                addr.AAI = location.Street2.Trim();
            }

            loop.SVC_ADDR_GRP = new SVC_ADDR_GRP[1] { addr };

            lpr.HDR = HDR;
            lpr.LOOP_QUAL_REQ = loop;

            _logger.LogInformation(
                $"Lumen Request: {quoteLocationProductID} | {Serializer.SerializeToXmlString(lpr)}"
            );
            return lpr;
        }

        /// <summary>
        /// Maps the Lumen prequalification response to a DataTable.
        /// </summary>
        /// <param name="LumenPrequalReponse">The Lumen prequalification response object.</param>
        /// <param name="RequestID">The unique identifier for the request.</param>
        /// <param name="QuoteLocationProductID">The unique identifier for the quote location product.</param>
        /// <param name="saveResponseToCache">Variable to indicate whether to save the Request/Response for caching.</param>
        /// <returns>A DataTable containing the mapped Lumen prequalification response data.</returns>
        /// <remarks>
        /// This function processes the Lumen prequalification response and maps the relevant data to a DataTable.
        /// The DataTable includes information such as address, city, state, zip code, interaction date, company code,
        /// transaction number, exact match address indicator, qualified product, qualification message, maximum download
        /// and upload speeds, prequalification status, and various Granite product details.
        /// </remarks>
        public DataTable LumenResponseMapper(
            LSR_PO_RESP LumenPrequalReponse,
            int RequestID,
            int QuoteLocationProductID,
            out bool saveResponseToCache
        )
        {
            DataTable dt = _ebondedCarrierRepository.LumenResponse();
            DataRow dr = dt.NewRow();
            string prevproduct = "";
            string currProduct = "";
            string copperFastestDownload = "0";
            string currentDownload = "";
            saveResponseToCache = true;

            if (LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP != null)
            {
                int resultsCount = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP.Count();
                for (int j = 0; j < resultsCount; j++)
                {
                    bool test = dt.AsEnumerable()
                        .Any(row => currProduct == row.Field<string>("QualifiedProduct"));
                    currProduct = LumenPrequalReponse
                        .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                        .MAKEUP_SEGMENT[0]
                        .LOOPQUALMESG.Split(" ")[1];
                    if (prevproduct != currProduct && !test)
                    {
                        prevproduct = LumenPrequalReponse
                            .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                            .MAKEUP_SEGMENT[0]
                            .LOOPQUALMESG.Split(" ")[1];
                        dr = dt.NewRow();
                        dr["RequestID"] = RequestID;
                        dr["QuoteLocationProductID"] = QuoteLocationProductID;

                        dr["Address"] =
                            LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO
                            + " "
                            + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN
                            + " "
                            + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                        dr["streetPrefix"] =
                            LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASD != null
                                ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASD
                                : "";
                        dr["StreetNumber"] =
                            LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO.ToString();
                        dr["streetName"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN;
                        dr["streeType"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                        dr["streetSuffix"] =
                            LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS != null
                                ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS
                                : "";
                        dr["City"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.CITY;
                        dr["State"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.STATE;
                        dr["ZipCode"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.ZIP;
                        dr["MessageID"] =
                            LumenPrequalReponse.HDR.MESSAGE_ID != null
                                ? LumenPrequalReponse.HDR.MESSAGE_ID
                                : "";
                        dr["InteractionDate"] = DateTime.Now;
                        dr["CompanyCode"] = LumenPrequalReponse.HDR.CC;
                        dr["TXNUM"] = LumenPrequalReponse.HDR.TXNUM;
                        dr["TXTYP"] = LumenPrequalReponse.HDR.TXNUM;
                        if (LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP != null)
                            dr["ExactMatchAddressIndicator"] =
                                LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD
                                == "Exact Address Match Found"
                                    ? 1
                                    : 0;

                        if (
                            LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT
                            != null
                        )
                        {
                            dr["QualifiedProduct"] = prevproduct;

                            if (
                                LumenPrequalReponse
                                    .LOOP_QUAL_RESP
                                    .LOOP_QUAL_MAKEUP[j]
                                    .MAKEUP_SEGMENT[0]
                                    .LOOPQUALMESG
                                    .Length > 499
                            )
                                dr["QualMessage"] = LumenPrequalReponse
                                    .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                                    .MAKEUP_SEGMENT[0]
                                    .LOOPQUALMESG.Substring(0, 499);
                            else
                                dr["QualMessage"] = LumenPrequalReponse
                                    .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                                    .MAKEUP_SEGMENT[0]
                                    .LOOPQUALMESG.ToString();

                            string[] qualmsgParts = LumenPrequalReponse
                                .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                                .MAKEUP_SEGMENT[0]
                                .LOOPQUALMESG.Split(":");
                            int indexOfDownSpeed = Array.IndexOf(qualmsgParts, "Max Down to");

                            if (
                                (
                                    prevproduct == "VDSL2"
                                    || prevproduct == "ADSL2"
                                    || prevproduct == "ATM"
                                    || prevproduct == "ADSL2+"
                                )
                            )
                            {
                                currentDownload = qualmsgParts[indexOfDownSpeed + 1]
                                    .ToString()
                                    .Substring(0, qualmsgParts[indexOfDownSpeed + 1].IndexOf(","));
                                currentDownload = currentDownload.Substring(
                                    0,
                                    currentDownload.Length - 1
                                );

                                if (
                                    Convert.ToDecimal(currentDownload)
                                    > Convert.ToDecimal(copperFastestDownload)
                                )
                                {
                                    dr["maximumDownloadSpeed"] = qualmsgParts[indexOfDownSpeed + 1]
                                        .ToString()
                                        .Substring(
                                            0,
                                            qualmsgParts[indexOfDownSpeed + 1].IndexOf(",")
                                        );
                                    dr["maximumUploadSpeed"] = qualmsgParts[indexOfDownSpeed + 2]
                                        .Substring(
                                            0,
                                            qualmsgParts[indexOfDownSpeed + 2].IndexOf(";")
                                        );
                                    ;
                                    if (
                                        LumenPrequalReponse
                                            .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                                            .MAKEUP_SEGMENT[0]
                                            .LOOPQUALMESG.ToString()
                                            .Contains(
                                                "A broadband qualified loop is not available for the service address",
                                                StringComparison.InvariantCultureIgnoreCase
                                            )
                                        || LumenPrequalReponse
                                            .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                                            .MAKEUP_SEGMENT[0]
                                            .LOOPQUALMESG.ToString()
                                            .Contains("Service address not found")
                                    )
                                    {
                                        dr["PrequalStatus"] = "Failed";
                                    }
                                    else
                                    {
                                        dr["PrequalStatus"] = "Passed";
                                    }
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Dry Loop";
                                    dr["GraniteVendor"] =
                                        "CenturyLink - Century Tel/CenturyLink - QWest/CenturyLink - Sprint";
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";
                                    copperFastestDownload = currentDownload;

                                    dt.Rows.Cast<DataRow>()
                                        .Where(r =>
                                            r.ItemArray[0].ToString() == "GraniteProductGroup"
                                        )
                                        .ToList()
                                        .ForEach(r => r.Delete());
                                    dt.Rows.Add(dr);
                                }
                            }
                            else
                            {
                                if (indexOfDownSpeed != -1)
                                {
                                    dr["maximumDownloadSpeed"] = qualmsgParts[indexOfDownSpeed + 1]
                                        .ToString()
                                        .Substring(
                                            0,
                                            qualmsgParts[indexOfDownSpeed + 1].IndexOf(",")
                                        );
                                    dr["maximumUploadSpeed"] = qualmsgParts[indexOfDownSpeed + 2]
                                        .ToString()
                                        .Substring(
                                            0,
                                            qualmsgParts[indexOfDownSpeed + 2].IndexOf(";")
                                        );
                                }
                                else
                                {
                                    dr["maximumDownloadSpeed"] = "";
                                    dr["maximumUploadSpeed"] = "";
                                }
                                if (
                                    LumenPrequalReponse
                                        .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                                        .MAKEUP_SEGMENT[0]
                                        .LOOPQUALMESG.ToString()
                                        .Contains(
                                            "A broadband qualified loop is not available for the service address",
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    || LumenPrequalReponse
                                        .LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j]
                                        .MAKEUP_SEGMENT[0]
                                        .LOOPQUALMESG.ToString()
                                        .Contains("Service address not found")
                                )
                                {
                                    dr["PrequalStatus"] = "Failed";
                                }
                                else
                                {
                                    dr["PrequalStatus"] = "Passed";
                                }

                                dr["GraniteProductFamily"] = "Broadband";
                                dr["GraniteProductType"] = "";
                                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                dr["GraniteProductGroup"] = "Fiber";
                                dr["GraniteProductDetail1"] = "";
                                dr["GraniteProductDetail2"] = "";
                                dr["GraniteProductDetail3"] = "";
                                dr["GraniteAccessType"] = "Dry Loop";
                                dr["GraniteVendor"] =
                                    "CenturyLink - Century Tel/CenturyLink - QWest/CenturyLink - Sprint";
                                dr["GraniteSpeed"] = "";
                                dr["GraniteSpeedUnit"] = "";
                                dt.Rows.Add(dr);
                            }
                        }
                    }
                }
            }
            else
            {
                dr["RequestID"] = RequestID;
                dr["QuoteLocationProductID"] = QuoteLocationProductID;
                dr["Address"] =
                    LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO
                    + " "
                    + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN
                    + " "
                    + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                dr["StreetNumber"] =
                    LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO.ToString();
                dr["streetName"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN;
                dr["streeType"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                dr["streetSuffix"] =
                    LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS != null
                        ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS
                        : "";
                dr["City"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.CITY;
                dr["State"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.STATE;
                dr["ZipCode"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.ZIP;
                dr["MessageID"] =
                    LumenPrequalReponse.HDR.MESSAGE_ID != null
                        ? LumenPrequalReponse.HDR.MESSAGE_ID
                        : "";
                dr["InteractionDate"] = DateTime.Now;
                dr["CompanyCode"] = LumenPrequalReponse.HDR.CC;
                dr["TXNUM"] = LumenPrequalReponse.HDR.TXNUM;
                dr["TXTYP"] = LumenPrequalReponse.HDR.TXNUM;
                dr["ExactMatchAddressIndicator"] = 0;
                dr["QualifiedProduct"] = "";
                if (LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP != null)
                    dr["QualMessage"] = LumenPrequalReponse
                        .LOOP_QUAL_RESP.RESP_STATUS_GRP[0]
                        .PRESPD.Substring(
                            0,
                            LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD.Length
                            < 500
                                ? LumenPrequalReponse
                                    .LOOP_QUAL_RESP
                                    .RESP_STATUS_GRP[0]
                                    .PRESPD
                                    .Length
                                : 499
                        );
                dr["maximumDownloadSpeed"] = "";
                dr["maximumUploadSpeed"] = "";
                dr["PrequalStatus"] = "Failed";
                dr["GraniteProductFamily"] = "Broadband";
                dr["GraniteProductType"] = "";
                dr["GraniteProductDescription"] = "";
                dr["GraniteProductGroup"] = "";
                dr["GraniteProductDetail1"] = "";
                dr["GraniteProductDetail2"] = "";
                dr["GraniteProductDetail3"] = "";
                dr["GraniteAccessType"] = "";
                dr["GraniteVendor"] =
                    "CenturyLink - Century Tel/CenturyLink - QWest/CenturyLink - Sprint";
                dr["GraniteSpeed"] = "";
                dr["GraniteSpeedUnit"] = "";
                dt.Rows.Add(dr);
            }

            if (dt?.Rows?.Count > 0)
            {
                if (
                    dt.AsEnumerable()
                        .Any(row =>
                            StringHelper.CompareString(
                                row.Field<string>("PrequalStatus")?.ToLower(),
                                "Failed",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                )
                {
                    saveResponseToCache = false;
                }
            }
            else
            {
                saveResponseToCache = false;
            }

            return dt;
        }

        /// <summary>
        /// Maps Lumen alternate addresses to a DataTable.
        /// </summary>
        /// <param name="LumenAltAddress">An array of SVC_ADDR_RANGE objects representing Lumen alternate addresses.</param>
        /// <returns>A DataTable containing the mapped alternate addresses with columns for Address, houseNumber, houseNumberSuffix, streetPrefix, streetName, streetSuffix, Thoroughfare, unitType, unitValue, elevationType, elevationValue, structureType, structureValue, rangeStartNumber, rangeEndNumber, rangeSideType, City, State, and ZipCode.</returns>
        /// <remarks>
        /// This function iterates through the given LumenAltAddress array and creates a new DataRow for each address.
        /// It then populates the DataRow with the appropriate address information from the SVC_ADDR_RANGE object.
        /// The DataRow is added to the DataTable, which is returned at the end of the function.
        /// </remarks>
        public DataTable LumenAltAddressMapper(SVC_ADDR_RANGE[] LumenAltAddress)
        {
            DataTable altAddress = _ebondedCarrierRepository.AlternateAddress();

            foreach (SVC_ADDR_RANGE address in LumenAltAddress)
            {
                DataRow addressRow = altAddress.NewRow();

                addressRow["Address"] = address.SVC_ADDR_GRP[0].SANO.ToString();
                addressRow["houseNumber"] = address.SVC_ADDR_GRP[0].SANO.ToString();
                addressRow["houseNumberSuffix"] = "";
                addressRow["streetPrefix"] = "";
                addressRow["streetName"] = address.SVC_ADDR_GRP[0].SASN.ToString();
                addressRow["streetSuffix"] = "";
                addressRow["Thoroughfare"] = address.SVC_ADDR_GRP[0].SATH.ToString();
                addressRow["unitType"] = "";
                addressRow["unitValue"] = "";
                addressRow["elevationType"] = "";
                addressRow["elevationValue"] = "";
                addressRow["structureType"] = "";
                addressRow["structureValue"] = "";

                addressRow["rangeStartNumber"] = "";
                addressRow["rangeEndNumber"] = "";
                addressRow["rangeSideType"] = "";

                addressRow["City"] = address.SVC_ADDR_GRP[0].CITY.ToString();
                addressRow["State"] = address.SVC_ADDR_GRP[0].STATE.ToString();
                addressRow["ZipCode"] = address.SVC_ADDR_GRP[0].ZIP.ToString();
                altAddress.Rows.Add(addressRow);
            }

            return altAddress;
        }
        #endregion
        #region Frontier

        /// <summary>
        /// Generates a Frontier tMLHeader object with predefined values and current timestamp.
        /// </summary>
        /// <returns>
        /// A ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader object with the following properties:
        /// - ApplicationType: "TMLAPP"
        /// - CorrelationID: "1"
        /// - ApplicationVersion: "1.0"
        /// - TrackID: "1"
        /// - TransportID: A unique string composed of "FTRPOGTFTRP", current timestamp in ISO 8601 format, and a 3-digit padded number (iRandomValue + 1)
        /// - From: "GTFTRPO"
        /// - To: "FTRPO"
        /// - SendTimestamp: Current DateTime
        /// - RetryCount: "0"
        /// </returns>
        public ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader FrontierHeaderTml()
        {
            const int iRandomValue = 1;

            var _tmlHeader = new ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader
            {
                ApplicationType = "TMLAPP",
                CorrelationID = string.Format("{0}", 1),
                ApplicationVersion = "1.0",
                TrackID = string.Format("{0}", 1),
                TransportID =
                    "FTRPOGTFTRP"
                    + DateTime.Now.ToString("o")
                    + (iRandomValue + 1).ToString(CultureInfo.InvariantCulture).PadLeft(3, '0'),
                From = "GTFTRPO",
                To = "FTRPO",
                SendTimestamp = DateTime.Now,
                RetryCount = "0",
            };

            return _tmlHeader;
        }

        /// <summary>
        /// Creates and returns a FrontierSoapHeader.SecurityHeader object with pre-defined username and password.
        /// </summary>
        /// <returns>
        /// A FrontierSoapHeader.SecurityHeader object with the "grntuser" as the username and "grntpwd" as the password.
        /// </returns>
        public FrontierSoapHeader.SecurityHeader FrontierHeaderSecurity()
        {
            var securityHeader = new FrontierSoapHeader.SecurityHeader
            {
                UsernameToken = new FrontierSoapHeader.UsernameTokenHeader
                {
                    Username = "grntuser",
                    Password = "grntpwd",
                },
            };

            return securityHeader;
        }

        /// <summary>
        /// Maps a given location, request ID to a localserviceporequestLoopqualificationdsl object.
        /// </summary>
        /// <param name="location">A Location object containing address information.</param>
        /// <param name="RequestID">An integer representing the request ID.</param>
        /// <returns>A localserviceporequestLoopqualificationdsl object with mapped values from the input parameters.</returns>
        /// <remarks>
        /// This function takes a Location object, request ID as input and maps them to a new localserviceporequestLoopqualificationdsl object.
        /// The function also handles Frontier Fort Hill address exceptions and sets appropriate values for the mapped request object.
        /// </remarks>
        public async Task<localserviceporequestLoopqualificationdsl> frontierRequestMapper(
            StandardizedAddress standardizedAddress,
            int RequestID
        )
        {
            localserviceporequestLoopqualificationdsl mappedRequest =
                new localserviceporequestLoopqualificationdsl();

            string standardizedZip = "";
            string standardizedThoroughfare = "";
            Dictionary<string, string> sStreetIdentifiers = null;
            sStreetIdentifiers = _ebondedCarrierRepository.VerizonThoroughfare();

            if (standardizedAddress == null)
            {
                throw new NullReferenceException(
                    $"Standardized address for Quote Location Product ID {RequestID} was null. Could not map the Lumen Request."
                );
            }

            var zipList = standardizedAddress.ZipCode.Split("-", StringSplitOptions.TrimEntries);
            standardizedZip = standardizedAddress.ZipCode;

            if (zipList != null && zipList.Count() > 0)
            {
                standardizedZip = zipList.FirstOrDefault();
            }

            sStreetIdentifiers.TryGetValue(
                standardizedAddress.StreetSuffix.ToUpper(),
                out standardizedThoroughfare
            );

            standardizedThoroughfare = string.IsNullOrEmpty(standardizedThoroughfare)
                ? standardizedAddress.StreetSuffix.ToUpper()
                : standardizedThoroughfare;

            mappedRequest.ccna = new localserviceporequestLoopqualificationdslCcna();
            mappedRequest.ccna.Value = "GIM";
            mappedRequest.dtsent = new localserviceporequestLoopqualificationdslDtsent();
            mappedRequest.dtsent.Value = String
                .Concat(DateTime.Now.ToString("yyyyMMdd"), DateTime.Now.ToString("HHmmss"))
                .ToString();
            mappedRequest.txnum = new localserviceporequestLoopqualificationdslTxnum();
            mappedRequest.txnum.Value = "GRTY" + RequestID;
            mappedRequest.txtyp = new localserviceporequestLoopqualificationdslTxtyp();
            mappedRequest.txtyp.Value = TXTYP_VZE_Type.X;
            mappedRequest.txact = new localserviceporequestLoopqualificationdslTxact();
            mappedRequest.txact.Value = TXACT_VZE_Type.A;
            mappedRequest.cc = new localserviceporequestLoopqualificationdslCC();
            mappedRequest.cc.Value = "969B";

            localserviceporequestLoopqualificationdslLocation requestLocation =
                new localserviceporequestLoopqualificationdslLocation();
            requestLocation.state = new localserviceporequestLoopqualificationdslLocationState();
            requestLocation.aft = new localserviceporequestLoopqualificationdslLocationAft();
            requestLocation.state.Value = (STATE_VZE_Type)
                Enum.Parse(typeof(STATE_VZE_Type), standardizedAddress.State);
            requestLocation.aft.Value = AFT_VZE_PO_Type.N;

            requestLocation.zip = new localserviceporequestLoopqualificationdslLocationZip();
            requestLocation.city = new localserviceporequestLoopqualificationdslLocationCity();
            requestLocation.zip.Value = standardizedZip;
            requestLocation.city.Value = standardizedAddress.City;

            requestLocation.sano = new localserviceporequestLoopqualificationdslLocationSano();
            requestLocation.sano.Value = standardizedAddress.HouseNumber; //ServiceAdddressNumber
            requestLocation.sasn = new localserviceporequestLoopqualificationdslLocationSasn();
            requestLocation.sasn.Value = standardizedAddress.StreetName.ToUpper(); //ServiceAddressStreetName

            requestLocation.sath = new localserviceporequestLoopqualificationdslLocationSath();
            requestLocation.sath.Value = standardizedThoroughfare; //ServiceAddressStreetType

            //Frontier Fort Hill Weirdness
            if (
                standardizedThoroughfare.ToUpper() == "HILL"
                || standardizedThoroughfare.ToUpper() == "HL"
            )
            {
                requestLocation.sasn.Value += " " + standardizedThoroughfare;
                requestLocation.sath.Value = "";
            }

            if (standardizedAddress.PreDirection != "")
            {
                requestLocation.sasd = new localserviceporequestLoopqualificationdslLocationSasd();
                requestLocation.sasd.Value = (SASD_Type)
                    Enum.Parse(typeof(SASD_Type), standardizedAddress.PreDirection.ToUpper()); //ServiceAddressStreetDirectionalPrefix
            }
            if (standardizedAddress.PostDirection != "")
            {
                requestLocation.sass = new localserviceporequestLoopqualificationdslLocationSass();
                requestLocation.sass.Value = (SASS_Type)
                    Enum.Parse(typeof(SASS_Type), standardizedAddress.PostDirection.ToUpper()); //ServiceAddressNumberSuffix
            }

            if (!string.IsNullOrEmpty(standardizedAddress.Address2))
            {
                FrontierAdditionalAddressMapper(standardizedAddress.Address2, ref requestLocation);
            }

            mappedRequest.location = requestLocation;

            return mappedRequest;
        }

        public void FrontierAdditionalAddressMapper(
            string street2,
            ref localserviceporequestLoopqualificationdslLocation requestLocation
        )
        {
            var street2Split = street2.Trim().Split(" ");
            List<string> designators = new List<string>();
            List<string> values = new List<string>();

            for (int i = 0; i < street2Split.Length; i++)
            {
                if (i % 2 == 0)
                {
                    designators.Add(street2Split[i]);
                }
                else
                {
                    values.Add(street2Split[i]);
                }
            }

            for (var z = 0; z < designators.Count; z++)
            {
                if (
                    Enum.IsDefined(typeof(LD1_VZE_PO_Type), designators[z].ToUpper())
                    && values.Count > z
                )
                {
                    requestLocation.ld1 =
                        new localserviceporequestLoopqualificationdslLocationLd1();
                    requestLocation.ld1.Value = (LD1_VZE_PO_Type)
                        Enum.Parse(typeof(LD1_VZE_PO_Type), designators[z].ToUpper());
                    requestLocation.lv1 =
                        new localserviceporequestLoopqualificationdslLocationLv1();
                    requestLocation.lv1.Value = values[z];
                }
                else if (
                    Enum.IsDefined(typeof(LD3_VZE_PO_Type), designators[z].ToUpper())
                    && values.Count > z
                )
                {
                    requestLocation.ld3 =
                        new localserviceporequestLoopqualificationdslLocationLd3();
                    requestLocation.ld3.Value = (LD3_VZE_PO_Type)
                        Enum.Parse(typeof(LD3_VZE_PO_Type), designators[z].ToUpper());
                    requestLocation.lv3 =
                        new localserviceporequestLoopqualificationdslLocationLv3();
                    requestLocation.lv3.Value = values[z];
                }
                else if (values.Count > z)
                {
                    requestLocation.ld2 =
                        new localserviceporequestLoopqualificationdslLocationLd2();
                    requestLocation.ld2.Value = designators[z];
                    requestLocation.lv2 =
                        new localserviceporequestLoopqualificationdslLocationLv2();
                    requestLocation.lv2.Value = values[z];
                }
            }
        }

        /// <summary>
        /// Maps the Frontier prequalification response to a DataTable.
        /// </summary>
        /// <param name="FrontierPrequalReponse">The Frontier prequalification response object.</param>
        /// <param name="RequestID">The unique identifier for the request.</param>
        /// <param name="QuoteLocationProductID">The unique identifier for the quote location product.</param>
        /// <param name="saveResponseToCache">Variable to indicate whether to save the Request/Response for caching.</param>
        /// <returns>A DataTable containing the mapped Frontier prequalification response data.</returns>
        /// <remarks>
        /// This function takes a Frontier prequalification response object, a request ID, and a quote location product ID as input parameters.
        /// It then processes the response data and maps it to a DataTable with appropriate column names and values.
        /// The function handles different cases for the response data, such as when the response contains multiple products or when the prequalification status is "Failed".
        /// </remarks>
        public DataTable FrontierResponseMapper(
            localserviceporesponseLoopqualificationdslresponse FrontierPrequalReponse,
            int RequestID,
            int QuoteLocationProductID,
            out bool saveResponseToCache
        )
        {
            DataTable dt = _ebondedCarrierRepository.FrontierResponse();
            DataRow dr = dt.NewRow();
            saveResponseToCache = true;

            string Carrier = "FRONTIER/FRONTIER EAST/FRONTIER WEST";

            if (FrontierPrequalReponse?.loopdata[0] != null)
            {
                if (FrontierPrequalReponse.loopdata[0].lsa != null)
                {
                    string[] products = FrontierPrequalReponse
                        .loopdata[0]
                        .lsa.Value.ToString()
                        .Split('-');
                    int productCount = products.Where(x => x.ToString() != "").Count();
                    for (int i = 0; i <= productCount - 1; i++)
                    {
                        dr = dt.NewRow();
                        dr["RequestID"] = RequestID;
                        dr["QuoteLocationProductID"] = QuoteLocationProductID;

                        string thoroughfare =
                            FrontierPrequalReponse.location[0].sass != null
                                ? FrontierPrequalReponse.location[0].sass.Value.ToString()
                                : "";
                        dr["Address"] =
                            FrontierPrequalReponse.location[0].sano.Value.ToString()
                            + " "
                            + FrontierPrequalReponse.location[0].sasn.Value
                            + " "
                            + thoroughfare;
                        dr["streetPrefix"] =
                            FrontierPrequalReponse.location[0].sasd != null
                                ? FrontierPrequalReponse.location[0].sasd.Value
                                : "";
                        dr["StreetNumber"] = FrontierPrequalReponse.location[0].sano.Value;
                        dr["streetName"] = FrontierPrequalReponse.location[0].sasn.Value;
                        dr["streeType"] = thoroughfare;
                        dr["streetSuffix"] =
                            FrontierPrequalReponse.location[0].sass != null
                                ? FrontierPrequalReponse.location[0].sass.Value
                                : "";
                        dr["City"] = FrontierPrequalReponse.location[0].city.Value;
                        dr["State"] = FrontierPrequalReponse.location[0].state.Value;
                        dr["ZipCode"] = FrontierPrequalReponse.location[0].zip.Value;
                        dr["MessageID"] =
                            FrontierPrequalReponse.msgid != null
                                ? FrontierPrequalReponse.msgid.Value
                                : "";
                        dr["InteractionDate"] = DateTime.Now;
                        dr["CompanyCode"] = FrontierPrequalReponse.cc.Value;
                        dr["TXNUM"] = FrontierPrequalReponse.txnum.Value;
                        dr["TXTYP"] = FrontierPrequalReponse.txtyp.Value;
                        dr["TXACT"] = FrontierPrequalReponse.txact.Value;
                        dr["lst"] =
                            FrontierPrequalReponse.fci != null
                                ? FrontierPrequalReponse.fci.Value
                                : "";
                        dr["rtind"] = FrontierPrequalReponse.resid;
                        dr["lsa"] = FrontierPrequalReponse.loopdata[0].lsa.Value;

                        if (FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Contains("-"))
                        {
                            if (
                                GetPrequalLoopStatDescription(
                                    FrontierPrequalReponse.location[0].fe.Value.ToString()
                                ).Item1 == "Copper"
                            )
                            {
                                if (i == productCount - 1)
                                {
                                    dr["LoopStat"] = FrontierPrequalReponse
                                        .location[0]
                                        .fe.Value.ToString();
                                    dr["maximumDownloadSpeed"] = FrontierPrequalReponse
                                        .loopdata[0]
                                        .lsa.Value.ToString()
                                        .Split('-')[0]
                                        .ToString()
                                        .Split('/')[0]
                                        .ToString();
                                    dr["maximumUploadSpeed"] = FrontierPrequalReponse
                                        .loopdata[0]
                                        .lsa.Value.ToString()
                                        .Split('-')[0]
                                        .ToString()
                                        .Split('/')[1]
                                        .ToString();
                                    dr["PrequalStatus"] = "Passed";
                                    dr["LocationServiceStatus"] = "OnNet";
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";                                    
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Line Share";
                                    dr["GraniteVendor"] = Carrier;
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";                                    
                                }
                                else
                                {
                                    dr["LoopStat"] = FrontierPrequalReponse
                                        .location[0]
                                        .fe.Value.ToString();
                                    dr["maximumDownloadSpeed"] = FrontierPrequalReponse
                                        .loopdata[0]
                                        .lsa.Value.ToString()
                                        .Split('-')[0]
                                        .ToString()
                                        .Split('/')[0]
                                        .ToString();
                                    dr["maximumUploadSpeed"] = FrontierPrequalReponse
                                        .loopdata[0]
                                        .lsa.Value.ToString()
                                        .Split('-')[0]
                                        .ToString()
                                        .Split('/')[1]
                                        .ToString();
                                    dr["PrequalStatus"] = "Passed";
                                    dr["LocationServiceStatus"] = "OnNet";
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Dry Loop";
                                    dr["GraniteVendor"] = Carrier;
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";                                    
                                }
                            }
                            else
                            {
                                dr["LoopStat"] = FrontierPrequalReponse
                                    .location[0]
                                    .fe.Value.ToString();
                                dr["maximumDownloadSpeed"] = FrontierPrequalReponse
                                    .loopdata[0]
                                    .lsa.Value.ToString()
                                    .Split('-')[0]
                                    .ToString()
                                    .Split('/')[0]
                                    .ToString();
                                dr["maximumUploadSpeed"] = FrontierPrequalReponse
                                    .loopdata[0]
                                    .lsa.Value.ToString()
                                    .Split('-')[0]
                                    .ToString()
                                    .Split('/')[1]
                                    .ToString();
                                dr["PrequalStatus"] = "Passed";
                                dr["GraniteProductFamily"] = "Broadband";
                                dr["GraniteProductType"] = "";
                                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                dr["GraniteProductGroup"] = "Fiber";
                                dr["GraniteProductDetail1"] = "";
                                dr["GraniteProductDetail2"] = "";
                                dr["GraniteProductDetail3"] = "";
                                dr["GraniteAccessType"] = "Dry Loop";
                                dr["GraniteVendor"] = Carrier;
                                dr["GraniteSpeed"] = "";
                                dr["GraniteSpeedUnit"] = "";                                
                            }
                        }
                        else
                        {
                            dr["LoopStat"] = FrontierPrequalReponse.location[0].fe.Value.ToString();
                            dr["maximumDownloadSpeed"] = FrontierPrequalReponse
                                .loopdata[0]
                                .lsa.Value.ToString()
                                .Split('/')[0]
                                .ToString();
                            dr["maximumUploadSpeed"] = FrontierPrequalReponse
                                .loopdata[0]
                                .lsa.Value.ToString()
                                .Split('/')[1]
                                .ToString();
                            dr["PrequalStatus"] = "Passed";
                            dr["LocationServiceStatus"] = "OnNet";
                            dr["GraniteProductFamily"] = "Broadband";
                            dr["GraniteProductType"] = "";
                            dr["GraniteProductDescription"] = "INTERNET ACCESS";
                            dr["GraniteProductGroup"] = "Copper";
                            dr["GraniteProductDetail1"] = "";
                            dr["GraniteProductDetail2"] = "";
                            dr["GraniteProductDetail3"] = "";
                            dr["GraniteAccessType"] = "Dry Loop";
                            dr["GraniteVendor"] = Carrier;
                            dr["GraniteSpeed"] = "";
                            dr["GraniteSpeedUnit"] = "";                            
                        }
                        dt.Rows.Add(dr);
                    }
                }
                else
                {
                    dr = dt.NewRow();
                    dr["RequestID"] = RequestID;
                    dr["QuoteLocationProductID"] = QuoteLocationProductID;

                    string thoroughfare =
                        FrontierPrequalReponse.location[0].sass != null
                            ? FrontierPrequalReponse.location[0].sass.Value.ToString()
                            : "";

                    dr["Address"] =
                        FrontierPrequalReponse.location[0].sano.Value.ToString()
                        + " "
                        + FrontierPrequalReponse.location[0].sasn.Value
                        + " "
                        + thoroughfare;
                    dr["StreetNumber"] = FrontierPrequalReponse.location[0].sano.Value;
                    dr["streetName"] = FrontierPrequalReponse.location[0].sasn.Value;
                    dr["streeType"] =
                        FrontierPrequalReponse.location[0].sath != null
                            ? FrontierPrequalReponse.location[0].sath.Value
                            : "";
                    dr["streetSuffix"] =
                        FrontierPrequalReponse.location[0].sass != null
                            ? FrontierPrequalReponse.location[0].sass.Value
                            : "";
                    dr["City"] = FrontierPrequalReponse.location[0].city.Value;
                    dr["State"] = FrontierPrequalReponse.location[0].state.Value;
                    dr["ZipCode"] = FrontierPrequalReponse.location[0].zip.Value;
                    dr["MessageID"] =
                        FrontierPrequalReponse.msgid != null
                            ? FrontierPrequalReponse.msgid.Value
                            : "";
                    dr["InteractionDate"] = DateTime.Now;
                    dr["CompanyCode"] = FrontierPrequalReponse.cc.Value;
                    dr["TXNUM"] = FrontierPrequalReponse.txnum.Value;
                    dr["TXTYP"] = FrontierPrequalReponse.txtyp.Value;
                    dr["TXACT"] = FrontierPrequalReponse.txact.Value;
                    dr["lst"] =
                        FrontierPrequalReponse.fci != null ? FrontierPrequalReponse.fci.Value : "";
                    dr["LoopStat"] = FrontierPrequalReponse.loopdata[0].loopstat.Value;
                    dr["rtind"] = FrontierPrequalReponse.resid;
                    dr["lsa"] =
                        FrontierPrequalReponse.loopdata[0].lsa != null
                            ? FrontierPrequalReponse.loopdata[0].lsa.Value
                            : "";
                    dr["maximumDownloadSpeed"] = "";
                    dr["maximumUploadSpeed"] = "";
                    dr["PrequalStatus"] = "Failed";
                    dr["GraniteProductFamily"] = "Broadband";
                    dr["GraniteProductType"] = "";
                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                    dr["GraniteProductGroup"] = "Copper";
                    dr["GraniteProductDetail1"] = "";
                    dr["GraniteProductDetail2"] = "";
                    dr["GraniteProductDetail3"] = "";
                    dr["GraniteAccessType"] = "Dry Loop";
                    dr["GraniteVendor"] = Carrier;
                    dr["GraniteSpeed"] = "";
                    dr["GraniteSpeedUnit"] = "";

                    dt.Rows.Add(dr);
                }
            }

            if (dt?.Rows?.Count > 0)
            {
                if (
                    dt.AsEnumerable()
                        .Any(row =>
                            StringHelper.CompareString(
                                row.Field<string>("PrequalStatus")?.ToLower(),
                                "Failed",
                                StringHelper.ComparisonType.Equals
                            )
                        )
                )
                {
                    saveResponseToCache = false;
                }
            }
            else
            {
                saveResponseToCache = false;
            }

            return dt;
        }

        /// <summary>
        /// Maps the Frontier alternate address information from the given Locations array to a DataTable.
        /// </summary>
        /// <param name="Locations">An array of localserviceporesponseLoopqualificationdslresponseLocation objects containing address information.</param>
        /// <returns>A DataTable containing the mapped alternate address information for each location in the Locations array.</returns>
        /// <remarks>
        /// The returned DataTable will have the following columns:
        /// - Address: The full address as a string.
        /// - houseNumber: The house number as a string.
        /// - houseNumberSuffix: An empty string.
        /// - streetPrefix: The street prefix as a string.
        /// - streetName: The street name as a string.
        /// - streetSuffix: An empty string.
        /// - Thoroughfare: The thoroughfare as a string.
        /// - unitType: The unit type as a string.
        /// - unitValue: The unit value as a string.
        /// - elevationType: The elevation type as a string.
        /// - elevationValue: The elevation value as a string.
        /// - structureType: The structure type as a string.
        /// - structureValue: The structure value as a string.
        /// - rangeStartNumber: An empty string.
        /// - rangeEndNumber: An empty string.
        /// - rangeSideType: An empty string.
        /// - City: The city as a string.
        /// - State: The state as a string.
        /// - ZipCode: The zip code as a string.
        /// </remarks>
        public DataTable MapFrontierAltAddress(
            localserviceporesponseLoopqualificationdslresponseLocation[] Locations
        )
        {
            DataTable altAddress = _ebondedCarrierRepository.AlternateAddress();

            for (int i = 0; i <= Locations.Length - 1; i++)
            {
                DataRow addressRow = altAddress.NewRow();

                addressRow["Address"] =
                    Locations[i].sano.ToString()
                        + " "
                        + Locations[i].sasn.ToString()
                        + " "
                        + Convert.ToString(Locations[i].sath.Value)
                    != null
                        ? Convert.ToString(Locations[i].sath.Value)
                        : "";
                addressRow["houseNumber"] = Locations[i].sano.ToString();
                addressRow["houseNumberSuffix"] = "";
                addressRow["streetPrefix"] =
                    Convert.ToString(Locations[i].sasd.Value) != null
                        ? Convert.ToString(Locations[i].sasd.Value)
                        : "";
                addressRow["streetName"] = Locations[i].sasn.ToString();
                addressRow["streetSuffix"] = "";
                addressRow["Thoroughfare"] =
                    Convert.ToString(Locations[i].sath.Value) != null
                        ? Convert.ToString(Locations[i].sath.Value)
                        : "";
                addressRow["unitType"] =
                    Convert.ToString(Locations[i].ld1.Value) != null
                        ? Convert.ToString(Locations[i].ld1.Value)
                        : "";
                addressRow["unitValue"] =
                    Convert.ToString(Locations[i].lv1.Value) != null
                        ? Convert.ToString(Locations[i].lv1.Value)
                        : "";
                addressRow["elevationType"] =
                    Convert.ToString(Locations[i].ld2.Value) != null
                        ? Convert.ToString(Locations[i].ld2.Value)
                        : "";
                addressRow["elevationValue"] =
                    Convert.ToString(Locations[i].lv2.Value) != null
                        ? Convert.ToString(Locations[i].lv2.Value)
                        : "";
                addressRow["structureType"] =
                    Convert.ToString(Locations[i].ld3.Value) != null
                        ? Convert.ToString(Locations[i].ld3.Value)
                        : "";
                addressRow["structureValue"] =
                    Convert.ToString(Locations[i].lv3.Value) != null
                        ? Convert.ToString(Locations[i].lv3.Value)
                        : "";

                addressRow["rangeStartNumber"] = "";
                addressRow["rangeEndNumber"] = "";
                addressRow["rangeSideType"] = "";

                addressRow["City"] = Locations[i].city;
                addressRow["State"] = Locations[i].state;
                addressRow["ZipCode"] = Locations[i].zip;
                altAddress.Rows.Add(addressRow);
            }

            return altAddress;
        }

        /// <summary>
        /// GetPrequalLoopStatDescription is a function that takes an input string and returns a Tuple containing two strings: ret and loopStatus.
        /// The input string represents a code that corresponds to a specific description and loop status.
        /// </summary>
        /// <param name="input">A string representing a code that corresponds to a specific description and loop status.</param>
        /// <returns>A Tuple containing two strings: ret and loopStatus. ret represents the description of the input code, and loopStatus represents the loop status of the input code.</returns>
        /// <example>
        /// For example, if the input string is "A", the function will return a Tuple with ret = "Fiber to Premise" and loopStatus = "No Service Available".
        /// </example>
        public static Tuple<string, string> GetPrequalLoopStatDescription(string input)
        {
            string ret = string.Empty;
            string loopStatus = string.Empty;
            switch (input.ToUpper())
            {
                case "A":
                    ret = "Fiber to Premise";
                    loopStatus = "No Service Available"; // "Fios/Fiber only";
                    break;
                case "B":
                    ret = "Fiber to Premise and Copper";
                    break;
                case "C":
                    ret = "Copper";
                    break;
                case "D":
                    ret = "Provisioning is not available at the address";
                    loopStatus = "TN provided not serviceable for DSL";
                    break;
                case "E":
                    ret = "Facilities qualified, conditioning Required";
                    break;
                case "F":
                    ret = "Not Qualified due to Length";
                    loopStatus = "Loop Length";
                    break;
                case "H":
                    ret = "Not Qualified due to Digital Single Subscriber Carrier (DSCC)";
                    loopStatus = "No Service Available"; //"DSCC - not serviceable for DSL";
                    break;
                case "J":
                    ret = "Not Qualified due to disturber";
                    loopStatus = "No Service Available"; //"Line unable to support DSL";
                    break;
                case "K":
                    ret = "Work Order in progress";
                    loopStatus = "No Service Available"; // "Location currently unable to support DSL";
                    break;
                case "L":
                    ret = "Facilities qualified, no conditioning Required";
                    break;
                case "M":
                    ret = "Not Qualified due to DSL service not available";
                    loopStatus = "No Service Available";
                    break;
                case "N":
                    ret = "Data already exists on TN specified";
                    loopStatus = "Data Exists on TN";
                    break;
                case "P":
                    ret = "Temporarily not Qualified";
                    loopStatus = "No Service Available"; // "Location currently unable to support DSL";
                    break;
                case "12101":
                    ret =
                        "All searches unsuccessful, please try additional or new search criteria and try again";
                    loopStatus = "Invalid TN";
                    break;
                default:
                    break;
            }

            Tuple<string, string> t = new Tuple<string, string>(ret, loopStatus);

            return t;
        }
        #endregion
        #region WindStream
        /// <summary>
        /// Maps a Location object to a WindstreamRequest object.
        /// </summary>
        /// <param name="RequestLocation">A Location object containing the address and other relevant information.</param>
        /// <returns>A WindstreamRequest object with the mapped data from the Location object.</returns>
        /// <remarks>
        /// The WindstreamRequestMapper function creates a new WindstreamRequest object and populates its properties with data from the provided Location object.
        /// It sets the UserInfo properties (Username and Password) from the WindstreamAPIConfig configuration.
        /// The Address properties (AddressLine, City, State, and Zip) are set from the corresponding properties of the RequestLocation object.
        /// The Options properties (Modem_rental, Bandwidth_needed, and Static_ips) are set with default values or values from the RequestLocation object.
        /// </remarks>
        EbondedCarrierRequest.Windstream.WindstreamRequest WindstreamRequestMapper(
            Location RequestLocation
        )
        {
            EbondedCarrierRequest.Windstream.WindstreamRequest windstreamRequest =
                new EbondedCarrierRequest.Windstream.WindstreamRequest();

            windstreamRequest.UserInfo = new EbondedCarrierRequest.Windstream.UserInfo();
            windstreamRequest.UserInfo.Username = _config.WindstreamAPIConfig.ClientUN;
            windstreamRequest.UserInfo.Password = _config.WindstreamAPIConfig.ClientPwd;

            windstreamRequest.Address = new EbondedCarrierRequest.Windstream.Address();
            windstreamRequest.Address.AddressLine = RequestLocation.Street;
            windstreamRequest.Address.City = RequestLocation.City;
            windstreamRequest.Address.State = RequestLocation.State;
            windstreamRequest.Address.Zip = RequestLocation.Zip;

            windstreamRequest.options = new EbondedCarrierRequest.Windstream.Options();
            windstreamRequest.options.Modem_rental = "Y";
            windstreamRequest.options.Bandwidth_needed = "10 MB";
            string requestIpQty = "0";

            if (RequestLocation.IPQty != "0" && int.TryParse(RequestLocation.IPQty, out int intQty))
            {
                if (intQty > 0 && intQty <= 2)
                {
                    requestIpQty = "2";
                }
                else if (intQty > 2)
                {
                    requestIpQty = "6";
                }
            }

            windstreamRequest.options.Static_ips = requestIpQty;

            return windstreamRequest;
        }

        /// <summary>
        /// Maps the WindstreamPrequalResponse object to a DataTable with the necessary columns and values.
        /// </summary>
        /// <param name="Response">The WindstreamPrequalResponse object containing the response data from the Windstream API.</param>
        /// <param name="requestID">The unique identifier for the request.</param>
        /// <param name="locationProductID">The unique identifier for the location product.</param>
        /// <param name="saveResponseToCache">Variable to indicate whether to save the Request/Response for caching.</param>
        /// <returns>A DataTable containing the mapped response data with the necessary columns and values.</returns>
        /// <remarks>
        /// This function takes a WindstreamPrequalResponse object, requestID, and locationProductID as input parameters.
        /// It creates a new DataTable with the necessary columns and populates it with the data from the WindstreamPrequalResponse object.
        /// If the response status is "ERROR", the function sets the appropriate error values in the DataTable.
        /// If the response status is not "ERROR", the function sets the appropriate success values in the DataTable.
        /// The function returns the populated DataTable.
        /// </remarks>
        DataTable WindstreamResponseMapper(
            WindstreamResponse.SuccessWindstreamResponse Response,
            int requestID,
            int locationProductID,
            out bool saveResponseToCache
        )
        {
            DataTable dt = _ebondedCarrierRepository.WindstreamResponse();
            DataRow dr = dt.NewRow();
            saveResponseToCache = false;

            if (Response.Status == "ERROR" || Response.Status.ToUpper() == "FAIL")
            {
                dr["RequestID"] = requestID;
                dr["QuoteLocationProductID"] = locationProductID;
                dr["ResponseStatus"] = Response.Status;
                dr["Message"] = Response.Message.ToString();
                dr["IsQulaified"] = 0;
                dr["maximumDownloadSpeed"] = "";
                dr["maximumUploadSpeed"] = "";
                dr["Chipset"] = "";

                if (Response.AddressInfo.Length > 0)
                {
                    dr["Address"] =
                        Response.AddressInfo[0]?.Sano?.ToString()
                        + " "
                        + Response.AddressInfo[0]?.Sasn?.ToString()
                        + " "
                        + Response.AddressInfo[0]?.Sath?.ToString();
                    dr["streetPrefix"] =
                        Response.AddressInfo[0]?.Sasd != null
                            ? Response.AddressInfo[0].Sasd.ToString()
                            : "";
                    dr["StreetNumber"] = Response.AddressInfo[0]?.Sano;
                    dr["streetName"] = Response.AddressInfo[0]?.Sasn;
                    dr["streeType"] = Response.AddressInfo[0]?.Sath;
                    dr["streetSuffix"] =
                        Response.AddressInfo[0]?.Sass != null
                            ? Response.AddressInfo[0].Sass.ToString()
                            : "";
                    dr["City"] = Response.AddressInfo[0]?.City?.ToString();
                    dr["State"] = Response.AddressInfo[0]?.State?.ToString();
                    dr["ZipCode"] = Response.AddressInfo[0]?.Zip?.ToString();
                }
                dr["PriceDescription"] = "";
                dr["PriceTier"] = "";
                dr["MRC"] = 0;
                dr["NRC"] = 0;
                dr["PrequalStatus"] = "Failed";
                saveResponseToCache = false;
                dr["GraniteProductFamily"] = "Broadband";
                dr["GraniteProductType"] = "";
                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                dr["GraniteProductGroup"] = "Copper";
                dr["GraniteProductDetail1"] = "";
                dr["GraniteProductDetail2"] = "";
                dr["GraniteProductDetail3"] = "";
                dr["GraniteAccessType"] = "Dry Loop";
                dr["GraniteVendor"] = "Windstream";
                dr["GraniteSpeed"] = "";
                dr["GraniteSpeedUnit"] = "";

                dt.Rows.Add(dr);
            }
            else
            {
                dr["RequestID"] = requestID;
                dr["QuoteLocationProductID"] = locationProductID;
                dr["ResponseStatus"] = Response.Status;
                dr["Message"] = Response.Message.ToString();
                dr["IsQulaified"] = Response.Qualification.Qualified;
                dr["maximumDownloadSpeed"] = Response.Qualification.MaxBandwidth;
                dr["maximumUploadSpeed"] = Response.Qualification.MaxBandwidth;
                dr["Chipset"] = Response.Qualification.Chipset;

                if (Response.AddressInfo.Length > 0)
                {
                    dr["Address"] =
                        Response.AddressInfo[0]?.Sano?.ToString()
                        + " "
                        + Response.AddressInfo[0]?.Sasn?.ToString()
                        + " "
                        + Response.AddressInfo[0]?.Sath?.ToString();
                    dr["streetPrefix"] =
                        Response.AddressInfo[0]?.Sasd != null
                            ? Response.AddressInfo[0].Sasd.ToString()
                            : "";
                    dr["StreetNumber"] = Response.AddressInfo[0]?.Sano;
                    dr["streetName"] = Response.AddressInfo[0]?.Sasn;
                    dr["streeType"] = Response.AddressInfo[0]?.Sath;
                    dr["streetSuffix"] =
                        Response.AddressInfo[0]?.Sass != null
                            ? Response.AddressInfo[0].Sass.ToString()
                            : "";
                    dr["City"] = Response.AddressInfo[0]?.City?.ToString();
                    dr["State"] = Response.AddressInfo[0]?.State?.ToString();
                    dr["ZipCode"] = Response.AddressInfo[0]?.Zip?.ToString();
                }

                if (Response.Price != null)
                {
                    dr["PriceDescription"] = Response.Price.Description;
                    dr["PriceTier"] = Response.Price.Description.Contains("-")
                        ? Response.Price.Description.Split("-")[1].ToString().Replace(" ", "")
                        : "";
                    dr["MRC"] = Response.Price.Mrc;
                    dr["NRC"] = Response.Price.Nrc;
                }
                else
                {
                    dr["PriceDescription"] = "";
                    dr["MRC"] = 0;
                    dr["NRC"] = 0;
                }

                dr["PrequalStatus"] = "Passed";
                saveResponseToCache = true;
                dr["GraniteProductFamily"] = "Broadband";
                dr["GraniteProductType"] = "";
                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                if (Response.Qualification.Chipset != "FTTP")
                {
                    dr["GraniteProductGroup"] = "Copper";
                }
                else
                {
                    dr["GraniteProductGroup"] = "Fiber";
                }
                dr["GraniteProductDetail1"] = "";
                dr["GraniteProductDetail2"] = "";
                dr["GraniteProductDetail3"] = "";
                dr["GraniteAccessType"] = "Dry Loop";
                dr["GraniteVendor"] = "Windstream";
                dr["GraniteSpeed"] = "";
                dr["GraniteSpeedUnit"] = "";

                dt.Rows.Add(dr);
            }

            return dt;
        }
        #endregion
        #endregion

        #region Ebonded Carriers Manage - QEM UI 

        /// <summary>
        /// Fetches Ebonded Carrier Details currently set.
        /// </summary>      
        /// <returns>List of EbondedCarriersManage</returns>
        public List<EbondedCarriersManage> FetchCarrierDetails()
        {
            var carriersList = new List<EbondedCarriersManage>();

            try
            {
                var ATTV2 = new EbondedCarriersManage();
                ATTV2.EbondedCarrierMappingID = "1";
                ATTV2.CarrierName = "ATTV2";
                ATTV2.IsEnabled = _config.ATTV2APIConfig.Enabled;
                ATTV2.LastUpdate = _config.ATTV2APIConfig.LastUpdate;
                carriersList.Add(ATTV2);

                var Comcast = new EbondedCarriersManage();
                Comcast.EbondedCarrierMappingID = "2";
                Comcast.CarrierName = "COMCAST";
                Comcast.IsEnabled = _config.ComcastAPIConfig.Enabled;
                Comcast.LastUpdate = _config.ComcastAPIConfig.LastUpdate;
                carriersList.Add(Comcast);

                var Frontier = new EbondedCarriersManage();
                Frontier.EbondedCarrierMappingID = "3";
                Frontier.CarrierName = "FRONTIER";
                Frontier.IsEnabled = _config.FrontierAPIConfig.Enabled;
                Frontier.LastUpdate = _config.FrontierAPIConfig.LastUpdate;
                carriersList.Add(Frontier);

                var Lumen = new EbondedCarriersManage();
                Lumen.EbondedCarrierMappingID = "4";
                Lumen.CarrierName = "LUMEN";
                Lumen.IsEnabled = _config.LumenAPIConfig.Enabled;
                Lumen.LastUpdate = _config.LumenAPIConfig.LastUpdate;
                carriersList.Add(Lumen);

                var Spectrum = new EbondedCarriersManage();
                Spectrum.EbondedCarrierMappingID = "5";
                Spectrum.CarrierName = "SPECTRUM";
                Spectrum.IsEnabled = _config.SpectrumAPIConfig.Enabled;
                Spectrum.LastUpdate = _config.SpectrumAPIConfig.LastUpdate;
                carriersList.Add(Spectrum);

                var Verizon = new EbondedCarriersManage();
                Verizon.EbondedCarrierMappingID = "6";
                Verizon.CarrierName = "VERIZON";
                Verizon.IsEnabled = _config.VerizonAPIConfig.Enabled;
                Verizon.LastUpdate = _config.VerizonAPIConfig.LastUpdate;
                carriersList.Add(Verizon);

                var VerizonV2 = new EbondedCarriersManage();
                VerizonV2.EbondedCarrierMappingID = "7";
                VerizonV2.CarrierName = "VERIZONV2";
                VerizonV2.IsEnabled = _config.VerizonV2APIConfig.Enabled;
                VerizonV2.LastUpdate = _config.VerizonV2APIConfig.LastUpdate;
                carriersList.Add(VerizonV2);

                var Windstream = new EbondedCarriersManage();
                Windstream.EbondedCarrierMappingID = "8";
                Windstream.CarrierName = "WINDSTREAM";
                Windstream.IsEnabled = _config.WindstreamAPIConfig.Enabled;
                Windstream.LastUpdate = _config.WindstreamAPIConfig.LastUpdate;
                carriersList.Add(Windstream);

                return carriersList;
            }
            catch(Exception ex)
            {
                _logger.LogError(
                   $"{LoggingUtils.GetCallerName()} (3f8c1a2e-9d4b-4b6f-8c3a-2e7f9a1b6c5d) Exception occurred while fetching Carrier Details : {ex.Message}"
               );             

                return carriersList;
            }            
        }

        /// <summary>
        /// Saves Ebonded Carrier Details updated on UI.
        /// </summary>      
        /// <returns>Boolean</returns>
        public bool ApplyCarrierSettingsFromUI(List<EbondedCarriersManage> savedDetails)
        {
            if (savedDetails != null)
            {
                foreach (var update in savedDetails)
                {
                    var carrier = update?.CarrierName?.ToUpper();
                    var newValue = update.IsEnabled;

                    switch (carrier)
                    {
                        case "ATTV2":
                            if (_config.ATTV2APIConfig.Enabled != newValue)
                            {
                                _config.ATTV2APIConfig.Enabled = newValue;
                                _config.ATTV2APIConfig.LastUpdate = DateTime.Now;
                                LogChange(carrier, newValue);
                            }
                            break;

                        case "COMCAST":
                            if (_config.ComcastAPIConfig.Enabled != newValue)
                            {
                                _config.ComcastAPIConfig.Enabled = newValue;
                                _config.ComcastAPIConfig.LastUpdate = DateTime.Now;
                                LogChange(carrier, newValue);
                            }
                            break;

                        case "FRONTIER":
                            if (_config.FrontierAPIConfig.Enabled != newValue)
                            {
                                _config.FrontierAPIConfig.Enabled = newValue;
                                _config.FrontierAPIConfig.LastUpdate = DateTime.Now;
                                LogChange(carrier, newValue);
                            }
                            break;

                        case "LUMEN":
                            if (_config.LumenAPIConfig.Enabled != newValue)
                            {
                                _config.LumenAPIConfig.Enabled = newValue;
                                _config.LumenAPIConfig.LastUpdate = DateTime.Now;
                                LogChange(carrier, newValue);
                            }
                            break;

                        case "SPECTRUM":
                            if (_config.SpectrumAPIConfig.Enabled != newValue)
                            {
                                _config.SpectrumAPIConfig.Enabled = newValue;
                                _config.SpectrumAPIConfig.LastUpdate = DateTime.Now;
                                LogChange(carrier, newValue);
                            }
                            break;

                        case "VERIZON":
                            if (_config.VerizonAPIConfig.Enabled != newValue)
                            {
                                _config.VerizonAPIConfig.Enabled = newValue;
                                _config.VerizonAPIConfig.LastUpdate = DateTime.Now;
                                LogChange(carrier, newValue);
                            }
                            break;

                        case "VERIZONV2":
                            if (_config.VerizonV2APIConfig.Enabled != newValue)
                            {
                                _config.VerizonV2APIConfig.Enabled = newValue;
                                _config.VerizonV2APIConfig.LastUpdate = DateTime.Now;
                                LogChange(carrier, newValue);
                            }
                            break;

                        case "WINDSTREAM":
                            if (_config.WindstreamAPIConfig.Enabled != newValue)
                            {
                                _config.WindstreamAPIConfig.Enabled = newValue;
                                _config.WindstreamAPIConfig.LastUpdate = DateTime.Now;
                                LogChange(carrier, newValue);
                            }
                            break;

                        default:
                            break;
                    }
                }
                return true;
            }
            else
            {
                _logger.LogInformation("EbondedCarrierService: SaveCarrierDetails recieved null object.");
                return false;
            }

            void LogChange(string providerName, bool isEnabled)
            {
                _logger.LogInformation($"{providerName} API is now: {(isEnabled ? "Enabled" : "Disabled")}");
            }
        }


        #endregion
    }
}
