using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Timers;
using AutoMapper;
using Domain.Model;
using DomainQE.Configuration;
using DomainQE.Models;
using DomainQE.Repositories;
using Elastic.Apm.Api;
using Elastic.Apm.StackExchange.Redis;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using QuoteEngineAPI.Service;
using RestSharp;
using StackExchange.Redis;
using ITransaction = Elastic.Apm.Api.ITransaction;

namespace QuoteEngineAPI.Controllers
{
    /// <summary>
    /// The QuoteEngineController class is a part of the Quoting Engine API. It is responsible for handling requests related to quotes.
    /// </summary>
    [ApiController]
    [Route("qeapi/Quote")]
    public class QuoteEngineController : ControllerBase
    {
        #region Fields
        /// <summary>
        /// Logger for the QuoteEngineController class.
        /// </summary>
        private readonly ILogger<QuoteEngineController> _logger;

        /// <summary>
        /// Repository for managing quotes.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// Provider for sending endpoints.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// Configuration for the server.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Service for handling automatic responses to quotes.
        /// </summary>
        private readonly QuoteAutoResponseService _quoteAutoResponseService;

        /// <summary>
        /// Mapper for mapping one object to another.
        /// </summary>
        private readonly IMapper _mapper;

        /// <summary>
        /// Maximum count of quotes.
        /// </summary>
        private static int AddressMaximumRequests = 100;

        /// <summary>
        /// Stopwatch for timing operations.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// Timestamp of the last call.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// Dictionary for storing dependencies.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        /// <summary>
        /// Flag for logging headers.
        /// </summary>
        private static readonly bool logHeaders = false;

        /// <summary>
        /// The configuration to connect to Redis
        /// </summary>
        private ConfigurationOptions redisConfig;

        #endregion

        /// <summary>
        /// Constructor for the QuoteEngineController class.
        /// </summary>
        /// <param name="quoteRepository">Repository for managing quotes.</param>
        /// <param name="logger">Logger for the QuoteEngineController class.</param>
        /// <param name="sendEndpointProvider">Provider for sending endpoints.</param>
        /// <param name="config">Configuration for the server.</param>
        /// <param name="mapper">Mapper for mapping one object to another.</param>
        /// <param name="quoteAutoResponseService">Service for handling automatic responses to quotes.</param>
        /// <exception cref="ArgumentNullException">Thrown when sendEndpointProvider or mapper is null.</exception>
        public QuoteEngineController(
            QuoteRepository quoteRepository,
            ILogger<QuoteEngineController> logger,
            ISendEndpointProvider sendEndpointProvider,
            IOptionsMonitor<ServerConfiguration> config,
            IMapper mapper,
            QuoteAutoResponseService quoteAutoResponseService
        )
        {
            _logger = logger;
            _quoteRepository = quoteRepository;
            _quoteAutoResponseService = quoteAutoResponseService;
            _sendEndpointProvider =
                sendEndpointProvider
                ?? throw new ArgumentNullException(nameof(sendEndpointProvider));
            _config = config.CurrentValue;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));

            redisConfig = new ConfigurationOptions
            {
                AbortOnConnectFail = false,
                ConnectRetry = 30,
                ConnectTimeout = 1500,
                AsyncTimeout = 15500,
                SyncTimeout = 15500,
                EndPoints = { _config.RedisConfig.Url },
                User = _config.RedisConfig.User,
                Password = _config.RedisConfig.Password,
                Ssl = true,
            };

            Dependencies = new Dictionary<string, string>()
            {
                { "Address_Service", _config.AddressUrl },
                { "Service_Availability_Service", _config.ServiceAvailabilityUrl },
            };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// This method is an asynchronous operation that retrieves a list of quote details from the repository.
        /// </summary>
        /// <returns>
        /// An ActionResult that contains the list of quote details. If the operation is successful, it will return an HTTP 200 status code (Ok) along with the list of quote details.
        /// </returns>
        /// <remarks>
        /// This method uses the HTTP GET method. It does not require any parameters. It uses the _quoteRepository object to access the GetQuoteDetails method.
        /// </remarks>
        [HttpGet]
        public async Task<ActionResult> GetQuoteListDetail()
        {
            var details = await _quoteRepository.GetQuoteDetails();
            return Ok(details);
        }

        /// <summary>
        /// This is an asynchronous HTTP POST method named Quote. It is used to process a quote request and save it in the database.
        /// </summary>
        /// <param name="request">This is an object of type QuoteRequest which contains all the necessary information for a quote request.</param>
        /// <returns>
        /// This method returns a Task of IActionResult. The IActionResult represents the result of an action method.
        /// The result can be a view, a text message, a binary file, a redirect, or anything else that can be written to the HTTP response body.
        /// </returns>
        /// <remarks>
        /// This method first logs the received quote request. It then checks if the request is null or if the CustomerName or ContactName is empty, and throws an exception if any of these conditions are met.
        /// It also checks if the product type is "POTS" and if the quote telephone is empty, and throws an exception if these conditions are met.
        /// The method then saves the quote request in the database and checks the result. If the result indicates a duplicate request, it returns an error message.
        /// If the request is valid and has been saved successfully, the method wakes up downstream APIs if they are not already awake.
        /// The method then processes the locations in the request, standardizes the addresses, and sends them to a queue for further processing.
        /// If any exceptions occur during this process, the method catches them and returns an appropriate error message.
        /// </remarks>
        /// <exception cref="System.AggregateException">Thrown when one or more errors occur.</exception>
        /// <exception cref="System.Exception">Thrown when a general error occurs.</exception>
        /// <exception cref="System.ComponentModel.DataAnnotations.ValidationException">Thrown when a validation error occurs.</exception>
        [HttpPost]
        public async Task<IActionResult> SubmitQuote(QuoteRequest request)
        {
            var resultMessage = new QuoteRequestResult();
            ITransaction transaction = APM.getTransaction(
                "SaveQuoteRequest",
                ApiConstants.TypeRequest
            );

            try
            {
                _logger.LogInformation(
                    "Quote Request Received {0}",
                    System.Text.Json.JsonSerializer.Serialize(request)
                );

                // only in SIT.
                if (_config?.AddressUrl == "https://qeadsvsit.granitenet.com")
                {
                    if (logHeaders)
                    {
                        _logger.LogInformation("***Logging Headers*** SIT:{0}", _config.AddressUrl);
                        var headers = Request.Headers;
                        var headerData = string.Join(
                            ", ",
                            headers.Select(header => $"{header.Key}: {header.Value}")
                        );
                        _logger.LogInformation("Logging Headers Headers: {0}", headerData);
                    }
                    string environmentReferrer = Request.Headers["origin"];
                    if (!string.IsNullOrEmpty(environmentReferrer))
                    {
                        _logger.LogInformation("Origin: {0}", environmentReferrer);
                        request.Environment = environmentReferrer;
                    }
                    else
                    {
                        _logger.LogInformation("Empty orgin header");
                    }
                }

                int qId = -1;
                if (request == null)
                {
                    _logger.LogError($"Error in SaveQuoteRequest");
                    throw new Exception("Empty Quote");
                }
                else if (string.IsNullOrEmpty(request.CustomerName))
                {
                    throw new Exception("CustomerName is required");
                }
                else if (string.IsNullOrEmpty(request.ContactName))
                {
                    throw new Exception("ContactName is required");
                }

                // Condition for POTS when its only one location with one Product that is POTS
                if (request.quoteLocationProducts[0].graniteQuoteLocationProducts.Count == 1)
                {
                    if (
                        request.quoteLocationProducts[0].graniteQuoteLocationProducts[0].productType
                        == "POTS"
                    )
                    {
                        if (string.IsNullOrEmpty(request.quoteLocationProducts[0].quoteTelephone))
                        {
                            throw new Exception(
                                "Location Phonenumber Required when Product is only POTS"
                            );
                        }
                    }
                }

                if (!string.IsNullOrEmpty(request.CompanyID))
                {
                    resultMessage.CompanyID = request.CompanyID;

                    transaction.SetLabel(
                        "Company",
                        $"{(Shared.StringHelper.CompareString(resultMessage.CompanyID, "g360", Shared.StringHelper.ComparisonType.Contains) ? "G360" : resultMessage.CompanyID)}"
                    );
                }
                else
                {
                    transaction.SetLabel("Company", "A3");
                }

                // SaveQuote in DB
                var result = await _quoteRepository.SaveQuoteRequest(request);

                if (result.Item3 == 7)
                {
                    // duplicate request - skip it.
                    resultMessage.QuoteRequestId = result.Item1;
                    resultMessage.Status = "error";
                    resultMessage.ErrorMessage =
                        "You must wait at least 5 minutes between submissions. Please try again shortly.";
                    return Ok(resultMessage);
                }

                //check and wake up downstream APIs if not already awake.
                AwakeDownstreamAPIs(_logger);

                if (
                    request != null
                    && result.Item1 > 0
                    && result.Item2 != null
                    && result.Item2.Count > 0
                )
                {
                    qId = result.Item1;
                    var locations = result.Item2;
                    resultMessage.QuoteRequestId = qId;
                    transaction.SetLabel("QE-ID", qId);

                    //Queuing
                    try
                    {
                        var batch = new List<AddressStandardizeEvent>();

                        foreach (var location in locations)
                        {
                            batch.Add(
                                new AddressStandardizeEvent()
                                {
                                    RecordID = location.QuoteRequestLocationID.ToString(),
                                    AddressLine1 = location.LocationAddress,
                                    AddressLine2 = string.Concat(
                                        location.BuildingApt == null
                                            ? string.Empty
                                            : location.BuildingApt,
                                        location.FloorSuite == null
                                            ? string.Empty
                                            : location.FloorSuite
                                    ),
                                    City = location.City,
                                    State = location.State,
                                    PostalCode = location.ZipCode,
                                }
                            );

                            if (batch.Count == AddressMaximumRequests)
                            {
                                // SEND a request to process address to rabbit mq
                                AddressStandardizeEventList _objPublish =
                                    new AddressStandardizeEventList()
                                    {
                                        eventlist = new List<AddressStandardizeEvent>(),
                                        CompanyID = resultMessage.CompanyID,
                                        QuoteRequestID = qId,
                                    };

                                _objPublish.eventlist = batch;
                                var provider = await _sendEndpointProvider.GetSendEndpoint(
                                    new Uri("queue:" + EventBusConstants.AddressQueue)
                                );

                                await provider.Send<AddressStandardizeEventList>(_objPublish);
                                batch.Clear();
                            }
                        }

                        //Remaining batch
                        if (batch.Any())
                        {
                            // SEND a request to process address to rabbit mq
                            AddressStandardizeEventList _objPublish =
                                new AddressStandardizeEventList()
                                {
                                    eventlist = new List<AddressStandardizeEvent>(),
                                    CompanyID = resultMessage.CompanyID,
                                };

                            _objPublish.eventlist = batch;
                            var provider = await _sendEndpointProvider.GetSendEndpoint(
                                new Uri("queue:" + EventBusConstants.AddressQueue)
                            );

                            await provider.Send<AddressStandardizeEventList>(_objPublish);
                        }

                        await _quoteRepository.UpdateQuoteStatus(
                            qId,
                            QuoteLevelStatus.AddressStdPending.ToString()
                        );
                        resultMessage.Status = "success";
                        return Ok(resultMessage);
                    }
                    catch (ValidationException ex)
                    {
                        resultMessage.Status = "errorValidation";
                        resultMessage.ErrorMessage = ex.Message;
                        await _quoteRepository.UpdateQuoteStatus(
                            qId,
                            QuoteLevelStatus.InitiatedFailed.ToString()
                        );

                        return Ok(resultMessage);
                    }
                    catch (Exception ex)
                    {
                        resultMessage.Status = "error";
                        resultMessage.ErrorMessage = ex.Message;
                        await _quoteRepository.UpdateQuoteStatus(
                            qId,
                            QuoteLevelStatus.InitiatedFailed.ToString()
                        );

                        return Ok(resultMessage);
                    }
                }

                resultMessage.ErrorMessage = "Bad Request- Invalid Data";
                resultMessage.Status = "error";
                await _quoteRepository.UpdateQuoteStatus(
                    qId,
                    QuoteLevelStatus.PrequalificationComplete.ToString()
                );

                return Ok(resultMessage);
            }
            catch (AggregateException aex)
            {
                foreach (var inner in aex.InnerExceptions)
                {
                    if (inner is ValidationException)
                    {
                        resultMessage.Status = "errorValidation";
                        resultMessage.ErrorMessage = inner.Message;
                        return Ok(resultMessage);
                    }
                    resultMessage.Status = "error";
                    resultMessage.ErrorMessage = inner.Message;
                    return Ok(resultMessage);
                }
                resultMessage.Status = "error";
                resultMessage.ErrorMessage = aex.Message;

                APM.transactionCaptureException(transaction, aex);

                return Ok(resultMessage);
            }
            catch (ValidationException vex)
            {
                resultMessage.Status = "errorValidation";
                resultMessage.ErrorMessage = vex.Message;

                APM.transactionCaptureException(transaction, vex);

                return Ok(resultMessage);
            }
            catch (Exception ex)
            {
                resultMessage.ErrorMessage = ex.Message;
                resultMessage.Status = "error";

                APM.transactionCaptureException(transaction, ex);

                return Ok(resultMessage);
            }
            finally
            {
                APM.endTransaction(transaction);
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="update"></param>
        /// <returns></returns>
        [HttpPost("updateQuote")]
        public async Task<IActionResult> UpdateQuote(QuoteUpdate update)
        {
            var resultMessage = new QuoteRequestResult();
            try
            {
                _logger.LogInformation(
                    "Quote Update Received {0}",
                    System.Text.Json.JsonSerializer.Serialize(update)
                );

                // Validate update request by ensuring the IDs are present on all needed fields
                if (update == null)
                {
                    _logger.LogError($"Error in UpdateQuoteRequest");
                    throw new Exception("Empty Quote Update");
                }
                else if (string.IsNullOrEmpty(update.quoteRequestID))
                {
                    throw new Exception("QuoteRequestID is required");
                }
                else if (
                    update.quoteLocationProducts.Any(x => string.IsNullOrEmpty(x.quoteLocationID))
                )
                {
                    throw new Exception("QuoteLocationIDs are required");
                }
                else if (
                    update.quoteLocationProducts.Any(x =>
                        x.graniteQuoteLocationProducts.Any(z =>
                            string.IsNullOrEmpty(z.graniteQuoteLocationProductID)
                        )
                    )
                )
                {
                    throw new Exception("QuoteLocationProductIDs are required");
                }
                var isValid = await _quoteRepository.ValidateUpdateQuoteRequest(update);

                if (!isValid)
                {
                    resultMessage.Status = "Failed";
                    resultMessage.ErrorMessage =
                        "Could not validate Update Quote Request: The IDs present in the Update Quote are not Valid";
                    return Ok(resultMessage);
                }
                else
                {
                    var broadbandUpdateJob = new UpdateBroadbandEvent
                    {
                        QuoteRequestID = update.quoteRequestID,
                        QuoteRequestLocations = new List<UpdateBBLocationIDs>(),
                    };

                    var diaUpdateJob = new UpdateDIAEvent
                    {
                        QuoteRequestID = update.quoteRequestID,
                        QuoteRequestLocations = new List<UpdateDIALocationIDs>(),
                    };

                    foreach (var location in update.quoteLocationProducts)
                    {
                        foreach (var locationProduct in location.graniteQuoteLocationProducts)
                        {
                            #region Broadband Update Job
                            if (
                                (
                                    !string.IsNullOrEmpty(locationProduct.productType)
                                    && locationProduct.productType.Equals(
                                        "Broadband",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                                || (
                                    !string.IsNullOrEmpty(locationProduct.productFamily)
                                    && locationProduct.productFamily.Equals(
                                        "Broadband",
                                        StringComparison.InvariantCultureIgnoreCase
                                    )
                                )
                            )
                            {
                                var bbLocation = new UpdateBBLocationIDs
                                {
                                    QuoteLocationID = location.quoteLocationID,
                                    QuoteRequestLocationProducts =
                                        new List<UpdateBBLocationProducts>
                                        {
                                            new UpdateBBLocationProducts
                                            {
                                                QuoteLocationProductID =
                                                    locationProduct.graniteQuoteLocationProductID,
                                                Vendor = locationProduct.updatedVendor.vendor,
                                                DownloadSpeedInMbps = locationProduct
                                                    .updatedVendor
                                                    .downloadSpeed,
                                                UploadSpeedInMbps = locationProduct
                                                    .updatedVendor
                                                    .uploadSpeed,
                                            },
                                        },
                                };

                                broadbandUpdateJob.QuoteRequestLocations.Add(bbLocation);
                            }
                            #endregion

                            #region DIA Update Job
                            if (
                                locationProduct.productType.Equals(
                                    "DIA",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                || locationProduct.productType.Equals(
                                    "GSE",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                || locationProduct.productType.Equals(
                                    "PIP",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                            {
                                var diaLocation = new UpdateDIALocationIDs
                                {
                                    QuoteLocationID = location.quoteLocationID,
                                    QuoteRequestLocationProducts =
                                        new List<UpdateDIALocationProducts>
                                        {
                                            new UpdateDIALocationProducts
                                            {
                                                QuoteLocationProductID =
                                                    locationProduct.graniteQuoteLocationProductID,
                                                Vendor = locationProduct.updatedVendor.vendor,
                                                DownloadSpeedInMbps = locationProduct
                                                    .updatedVendor
                                                    .downloadSpeed,
                                                UploadSpeedInMbps = locationProduct
                                                    .updatedVendor
                                                    .uploadSpeed,
                                                ProductType = locationProduct.productType,
                                            },
                                        },
                                };

                                diaUpdateJob.QuoteRequestLocations.Add(diaLocation);
                            }
                            #endregion
                        }
                    }

                    if (broadbandUpdateJob.QuoteRequestLocations?.Count > 0)
                    {
                        var provider = await _sendEndpointProvider.GetSendEndpoint(
                            new Uri("queue:" + EventBusConstants.ServiceBBUpdateQueue)
                        );
                        await provider.Send<UpdateBroadbandEvent>(broadbandUpdateJob);
                    }

                    if (diaUpdateJob.QuoteRequestLocations?.Count > 0)
                    {
                        var provider = await _sendEndpointProvider.GetSendEndpoint(
                            new Uri("queue:" + EventBusConstants.ServiceDIAUpdateQueue)
                        );
                        await provider.Send<UpdateDIAEvent>(diaUpdateJob);
                    }

                    resultMessage.Status = "Success";
                    return Ok(resultMessage);
                }
            }
            catch (Exception ex)
            {
                resultMessage.ErrorMessage = ex.Message;
                resultMessage.Status = "error";
                return Ok(resultMessage);
            }
        }

        #region Related to A3 - Submit Response to A3 and Get Result and Call A3 link
        /// <summary>
        /// This is a HTTP POST method that retrieves A3 quote response result and also send to A3. This call is via _quoteAutoResponseService
        /// </summary>
        /// <param name="quoteId">An integer representing the ID of the quote to be retrieved.</param>
        /// <returns>
        /// Returns an object that contains the quote response if successful, otherwise returns an error object.
        /// </returns>
        /// <remarks>
        /// This method logs information about the quote request and any potential errors that occur during the process.
        /// </remarks>
        /// <exception cref="Exception">Thrown when there is an error in retrieving the quote response.</exception>
        //[HttpPost("{quoteId}")]
        [HttpPost("A3Output/quoteId/{quoteId}")]
        public Object Quote(Int32 quoteId)
        {
            _logger.LogInformation("QE- A3 Data Submission Requested quote ID: {0} ", quoteId);

            try
            {
                var result = _quoteAutoResponseService.GetQuoteA3Response(quoteId);
                return result.Result;
            }
            catch (Exception)
            {
                _logger.LogError("Error Submitting Request back quoteid: {0}" + quoteId);
            }

            return new { Error = "Requested Quote Response Failed", hasError = true };
        }

        /// <summary>
        /// This asynchronous method is used to get A3 output of a specific quote by its ID. - Request Payload to send to A3
        /// </summary>
        /// <param name="quoteId">An integer representing the unique identifier of the quote.</param>
        /// <returns>
        /// An ActionResult that contains the details of the quote output. If the operation is successful, it will return an HTTP 200 status code along with the quote details.
        /// </returns>
        /// <remarks>
        /// This method uses HTTP GET and is part of the QuoteController. It uses the _quoteRepository to fetch the quote output.
        /// Updated endpoint: /qeapi/company/{companyId}/quoteId/{quoteId}
        /// </remarks>
        [HttpGet("A3Output/quoteId/{quoteId}")]
        public async Task<ActionResult> GetA3QuoteOutput(int quoteId)
        {
            var details = await _quoteRepository.GetQuoteOutput(quoteId);

            A3Output a3Request = BuildA3QuoteOutput(details);
            var _a3RequestJson = JsonConvert.SerializeObject(a3Request);
            return Ok(_a3RequestJson);
        }

        #endregion

        #region Company

        /// <summary>
        /// Wrapper class for when a quote is still processing
        /// </summary>
        public class ProcessingReturn
        {
            /// <summary>
            /// Status: Processing
            /// </summary>
            public string status { get; set; }

            /// <summary>
            /// The Quote ID
            /// </summary>
            public int quoteId { get; set; }

            /// <summary>
            /// The Company ID associated to the Quote
            /// </summary>
            public string companyID { get; set; }
        }

        /// <summary>
        /// Gets the Quote Output for the specified Quote ID
        /// </summary>
        /// <param name="quoteId">Quote ID to retrieve from the Redis cache</param>
        /// <returns>JSON String of ExternalOutput</returns>
        protected string RedisGetQuoteOutput(int quoteId)
        {
            {
                string cacheResponse = string.Empty;

                if (_config.RedisConfig.Enabled)
                {
                    var connectingSpan = APM.getSpan("RedisConnecting", "Redis");

                    try
                    {
                        _logger.LogInformation(
                            $"Connecting to Redis to GET Quote Output: {quoteId}"
                        );
                        ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(redisConfig);
                        redis.UseElasticApm();

                        if (redis.IsConnected)
                        {
                            _logger.LogInformation(
                                $"Connected to Redis to GET Quote Output: {quoteId}"
                            );
                            APM.endSpan(connectingSpan);
                            var outputCache = redis.GetDatabase(15);
                            var redisValue = outputCache.StringGet(quoteId.ToString());

                            if (redisValue.HasValue)
                            {
                                _logger.LogInformation(
                                    $"Redis Found Value in Cache to GET: Quote Output: {quoteId}"
                                );
                                cacheResponse = redisValue.ToString();
                            }
                            else
                            {
                                _logger.LogInformation(
                                    $"Redis Failed to Find Value in Cache to GET Quote Output: {quoteId}"
                                );
                            }

                            redis.Close();
                        }
                        else
                        {
                            _logger.LogInformation(
                                $"Failed to Connect to Redis to GET Quote Output: {quoteId}"
                            );
                            APM.endSpan(connectingSpan);
                        }
                    }
                    catch (Exception ex)
                    {
                        APM.spanCaptureException(connectingSpan, ex);
                        cacheResponse = string.Empty;
                        _logger.LogError($"Error interacting with Redis ({quoteId}): {ex.Message}");
                        APM.endSpan(connectingSpan);
                    }
                }

                return cacheResponse;
            }
        }

        /// <summary>
        /// Saves the Quote ID Output to the Redis cache
        /// </summary>
        /// <param name="quoteId"></param>
        /// <param name="output"></param>
        protected void RedisSaveQuoteOutput(int quoteId, ExternalOutput output)
        {
            if (_config.RedisConfig.Enabled)
            {
                var connectingSpan = APM.getSpan("RedisConnecting", "Redis");

                try
                {
                    _logger.LogInformation($"Connecting to Redis to SAVE Quote Output: {quoteId}");
                    ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(redisConfig);
                    redis.UseElasticApm();

                    if (redis.IsConnected)
                    {
                        _logger.LogInformation(
                            $"Connected to Redis to SAVE Quote Output: {quoteId}"
                        );
                        APM.endSpan(connectingSpan);

                        var currentCache = redis.GetDatabase(15);
                        DateTime currentDateTime = DateTime.Now;
                        var expireTimeSpan = currentDateTime.AddMinutes(30) - currentDateTime;

                        currentCache.StringSet(
                            quoteId.ToString(),
                            JsonConvert.SerializeObject(output),
                            expireTimeSpan
                        );

                        redis.Close();
                    }
                    else
                    {
                        _logger.LogInformation(
                            $"Failed to Connect to Redis to SAVE Quote Output: {quoteId}"
                        );
                        APM.endSpan(connectingSpan);
                    }
                }
                catch (Exception ex)
                {
                    APM.spanCaptureException(connectingSpan, ex);
                    _logger.LogError($"Error interacting with Redis ({quoteId}): {ex.Message}");
                    APM.endSpan(connectingSpan);
                }
            }
        }

        /// <summary>
        /// This asynchronous method is used to get the output of a specific quote by its ID.
        /// </summary>
        /// <param name="companyID">A string representing the unique identifier of the company.</param>
        /// <param name="quoteId">An integer representing the unique identifier of the quote.</param>
        /// <returns>
        /// An ActionResult that contains the details of the quote output. If the operation is successful, it will return an HTTP 200 status code along with the quote details.
        /// </returns>
        /// <remarks>
        /// This method uses HTTP GET and is part of the QuoteController. It uses the _quoteRepository to fetch the quote output.
        /// Updated endpoint: /qeapi/company/{companyId}/quoteId/{quoteId}
        /// </remarks>
        [HttpGet("company/{companyID}/quoteId/{quoteId}")]
        [Produces("application/json")]
        public async Task<ActionResult> GetQuoteOutputByCompanyID(string companyID, int quoteId)
        {
            ITransaction transaction = APM.getTransaction(
                "GetQuoteOutput",
                ApiConstants.TypeRequest
            );

            try
            {
                if (string.IsNullOrEmpty(companyID))
                {
                    return BadRequest(
                        new { error = "CompanyID is NULL or Empty. CompanyID is REQUIRED." }
                    );
                }

                var quoteStatus = await _quoteRepository.GetQuoteStatus(quoteId);
                var firstStatus = quoteStatus.FirstOrDefault();

                if (firstStatus != null)
                {
                    if (
                        !Shared.StringHelper.CompareString(
                            firstStatus.CompanyID,
                            companyID,
                            Shared.StringHelper.ComparisonType.Equals
                        )
                    )
                    {
                        return StatusCode(
                            StatusCodes.Status403Forbidden,
                            new
                            {
                                error = "The provided CompanyID is Invalid for the requested Quote.",
                            }
                        );
                    }
                    else
                    {
                        if (
                            Shared.StringHelper.CompareString(
                                firstStatus.QuoteRequestStatus,
                                QuoteLevelStatus.CompletedPricing.ToString(),
                                Shared.StringHelper.ComparisonType.Equals
                            )
                            || Shared.StringHelper.CompareString(
                                firstStatus.QuoteRequestStatus,
                                QuoteLevelStatus.ManualReviewNeeded.ToString(),
                                Shared.StringHelper.ComparisonType.Equals
                            )
                        )
                        {
                            var cachedQuoteOutput = RedisGetQuoteOutput(quoteId);
                            ExternalOutput externalOutput;
                            if (!string.IsNullOrEmpty(cachedQuoteOutput))
                            {
                                externalOutput = JsonConvert.DeserializeObject<ExternalOutput>(
                                    cachedQuoteOutput
                                );
                            }
                            else
                            {
                                var details = await _quoteRepository.GetQuoteOutput(quoteId);
                                externalOutput = BuildExternalQuoteOutput(details, companyID);
                            }

                            ExternalRecord firstRecord = externalOutput.records.FirstOrDefault();

                            if (firstRecord == null)
                            {
                                return NotFound(new { error = "Requested Quote was Not Found." });
                            }
                            else
                            {
                                if (
                                    (
                                        firstRecord.CompanyID == null
                                        || !firstRecord.CompanyID.Equals(
                                            companyID,
                                            StringComparison.InvariantCultureIgnoreCase
                                        )
                                    ) || string.IsNullOrEmpty(firstRecord.CompanyID)
                                )
                                {
                                    return StatusCode(
                                        StatusCodes.Status403Forbidden,
                                        new
                                        {
                                            error = "The provided CompanyID is Invalid for the requested Quote.",
                                        }
                                    );
                                }
                                else
                                {
                                    if (string.IsNullOrEmpty(cachedQuoteOutput))
                                    {
                                        RedisSaveQuoteOutput(quoteId, externalOutput);
                                    }

                                    return new JsonResult(externalOutput);
                                }
                            }
                        }
                        else
                        {
                            return new JsonResult(
                                new ProcessingReturn
                                {
                                    quoteId = firstStatus.QuoteRequestID,
                                    status = "Processing",
                                    companyID = firstStatus.CompanyID,
                                }
                            );
                        }
                    }
                }
                else
                {
                    //Couldn't find quote
                    return StatusCode(
                        StatusCodes.Status404NotFound,
                        new { error = "Quote Not Found" }
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                APM.transactionCaptureException(transaction, ex);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (23588ba6-fb3f-46bc-b99f-e63ab54ce44f) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        error = "An Error Occured while attempting to retrieve the quote. Please contact your system administrator.",
                    }
                );
            }
            catch (Exception ex)
            {
                APM.transactionCaptureException(transaction, ex);
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (da9a12ed-f426-4d33-bf39-acc64842655c) Exception: {ex.Message}"
                );
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        error = "An Error Occured while attempting to retrieve the quote. Please contact your system administrator.",
                    }
                );
            }
            finally
            {
                APM.endTransaction(transaction);
            }
        }
        #endregion

        #region HealthCheck APIS call
        /// <summary>
        /// This method is used to awaken downstream APIs if they have been idle for more than 20 minutes.
        /// </summary>
        /// <param name="_logger">An instance of ILogger used for logging within the QuoteEngineController class.</param>
        /// <remarks>
        /// The method first checks if the lastCallTimeStamp is null, if it is, it sets the lastCallTimeStamp to the current time and calls the health check API.
        /// If the lastCallTimeStamp is not null, it checks if the elapsed time since the last call is greater than 20 minutes. If it is, it resets the lastCallTimeStamp to the current time, restarts the stopwatch and calls the health check API.
        /// </remarks>
        public static void AwakeDownstreamAPIs(ILogger<QuoteEngineController> _logger)
        {
            if (lastCallTimeStamp == null)
            {
                lastCallTimeStamp = DateTime.Now;
                callHealthCheckAPIS(_logger);
            }
            // great than 20 min  awaken APIs
            // _logger.LogInformation("Stop Watch Elapsed MS - " + stopWatch.ElapsedMilliseconds);
            // 60*1000 = 60000 ms = 1 min * 20 = 20 minutes.
            if (stopWatch.ElapsedMilliseconds > ((20) * (1000) * (60)))
            {
                lastCallTimeStamp = DateTime.Now;
                stopWatch.Restart();
                callHealthCheckAPIS(_logger);
            }
        }

        /// <summary>
        /// This method is used to call the health check APIs of all the dependencies of the application.
        /// It iterates through all the dependencies, logs the start of the call, makes a GET request to the health check endpoint,
        /// and logs the result of the call.
        /// </summary>
        /// <param name="_logger">An instance of ILogger used for logging information and errors.</param>
        /// <remarks>
        /// This method is used to ensure that all dependencies of the application are up and running.
        /// It does this by making a GET request to the health check endpoint of each dependency.
        /// If the status code of the response is OK, it logs a success message.
        /// If the status code is anything other than OK, it logs an error message.
        /// If an exception is thrown during the process, it logs a critical error message along with the exception message.
        /// </remarks>
        /// <exception cref="Exception">Thrown when there is an error making the GET request to the health check endpoint of a dependency.</exception>
        static void callHealthCheckAPIS(ILogger<QuoteEngineController> _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation(
                        "Starting call to awaken- " + key + " " + Dependencies[key]
                    );

                    var client = new RestClient(Dependencies[key]);
                    var restRequest = new RestRequest("hc", Method.Get);

                    var restResponse = client.ExecuteAsync(restRequest);
                    var restResult = restResponse.Result;

                    if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        //success waking worked
                        _logger.LogInformation("Success awaken - " + key + " " + Dependencies[key]);
                    }
                    else
                    {
                        _logger.LogInformation(
                            "error calling awaken - " + key + " " + Dependencies[key]
                        );
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogCritical("Error with awaken call ", e.Message.ToString());
            }
        }
        #endregion


        #region Helper Methods
        /// <summary>
        /// This method is used to build an A3Output object from a list of quotes. Each quote is transformed into an A3Record object and added to the A3Output.
        /// </summary>
        /// <param name="_quoteList">An IEnumerable collection of dynamic objects, each representing a quote with various properties.</param>
        /// <returns>An A3Output object containing an array of A3Record objects, each representing a quote from the input list.</returns>
        /// <remarks>
        /// The method iterates over the input quote list, for each quote it creates a new A3Record object and sets its properties based on the quote's properties.
        /// The A3Record objects are added to a list which is then converted to an array and set as the 'records' property of the A3Output object.
        /// The method uses the 'RandomString' function to generate a random string for the 'referenceId' property of the A3Attributes object.
        /// The method handles null values for certain properties by using the null-coalescing operator to provide a default value.
        /// </remarks>
        private A3Output BuildA3QuoteOutput(IEnumerable<dynamic> _quoteList)
        {
            A3Output a3Request = new A3Output();
            List<A3Record> _request = new List<A3Record>();

            foreach (dynamic o in _quoteList)
            {
                _request.Add(
                    new A3Record()
                    {
                        attributes = new A3Attributes()
                        {
                            type = "Quote_Request_Rates__c",
                            url =
                                "/services/data/v53.0/sobjects/Quote_Request_Rates__c/a9D0m0000004jC8EAI",
                            referenceId = RandomString(5),
                        },
                        QuoteLocationOption = o.graniteQuoteLocationProductID.ToString(),
                        QuoteOptionItem = o.QuoteOptionItem,
                        QuoteRequestID = o.QuoteRequestID.ToString(),
                        QuoteRequestStatus = o.QuoteRequestStatus,
                        ExternalQuoteID = o.ExternalQuoteID.ToString(),
                        AddressValidation = o.AddressValidation,
                        //AdditionalDataPlanQty = o.AdditionalDataPlanQty,
                        QuoteRequestLocationID = o.QuoteRequestLocationID.ToString(),
                        StandardizedAddress = o.StandardizedAddress,
                        StandardizedAddress2 = o.StandardizedAddress2,
                        StandardizedCity = o.StandardizedCity,
                        StandardizedState = o.StandardizedState,
                        StandardizedZip = o.StandardizedZip,
                        MelissaDataAddressKey = o.MelissaDataAddressKey,
                        GraniteQuoteLocationProductID = o.graniteQuoteLocationProductID.ToString(),
                        QuoteRequestLocationProductId = o.QuoteRequestLocationProductId.ToString(),
                        QuoteRecordStatus = o.QuoteRecordStatus,
                        RecordErrorInfo = o.RecordErrorInfo,
                        ReadFlag = (o.ReadFlag == "t" ? true : false),
                        CheapestProduct = (o.ReadFlag == "t" ? true : false),
                        FastestPreferredReadFlag = (o.FastestPreferredReadFlag == "t" ? true : false),
                        AccessPreferredReadFlag = (o.AccessPreferredReadFlag == "t" ? true : false),
                        RFQNumber = o.RFQNumber,
                        PimProductPricingID =
                            o.PimProductPricingID == null ? null : o.PimProductPricingID.ToString(),
                        CMSCostItemID = o.CMSCostItemID == null ? null : o.CMSCostItemID.ToString(),
                        ProductFamily = o.ProductFamily,
                        ProductType = o.ProductType,
                        AccessType = o.AccessType,
                        ProductDesc = o.ProductDesc,
                        ProductGroup = o.ProductGroup,
                        VendorName = o.VendorName,
                        Frequency = o.Frequency,

                        QECost = o.Cost == null ? null : o.Cost.ToString(),
                        Rate = o.Rate == null ? null : o.Rate.ToString(),

                        ProductDetail1 = o.ProductDetail1,
                        ProductDetail2 = o.ProductDetail2,
                        ProductDetail3 = o.ProductDetail3,
                        ProductRateType = o.ProductRateType,
                        ProductGrouping =
                            o.ProductGrouping == null ? null : o.ProductGrouping.ToString(),
                        DownloadSpeedInKbps =
                            o.DownloadSpeedInKbps == null || o.DownloadSpeedInKbps == "N/A"
                                ? null
                                : o.DownloadSpeedInKbps.ToString(),
                        UploadSpeedInKbps =
                            o.UploadSpeedInKbps == null || o.UploadSpeedInKbps == "N/A"
                                ? null
                                : o.UploadSpeedInKbps.ToString(),
                        IpQuantity = o.IpQuantity == null ? null : Convert.ToInt32(o.IpQuantity),
                        ContractTerm = o.ContractTerm,
                        Market = o.Market,
                        CMSVendorTerm = o.CMSVendorTerm,
                        CarrierAddress = o.CarrierAddress,
                        CarrierCity = o.CarrierCity,
                        CarrierState = o.CarrierState,
                        CarrierZip = o.CarrierZip,
                        BuildingStatus = o.BuildingStatus,
                        PrequalResults = o.PrequalResults,
                        PrequalStatus = o.PrequalStatus,
                        PrequalServiceAbilityID =
                            o.PrequalServiceAbilityID == null
                                ? null
                                : o.PrequalServiceAbilityID.ToString(),

                        HouseNumber = o.houseNumber,
                        HouseNumberSuffix = o.houseNumberSuffix,
                        StreetPrefix = o.streetPrefix,
                        StreetName = o.streetName__c,
                        StreetSuffix = o.streetSuffix,
                        ThoroughFare = o.Thoroughfare,
                        UnitType = o.unitType,
                        UnitValue = o.unitValue,
                        ElevationType = o.elevationType,
                        ElevationValue = o.elevationValue,
                        StructureType = o.structureType,
                        StructureValue = o.structureValue,
                        RangeStartNumber = o.rangeStartNumber,
                        RangeEndNumber = o.rangeEndNumber,
                        RangeSideType = o.rangeSideType,

                        AddressHouseNumber = o.AddressHouseNumber,
                        AddressStreetName = o.AddressStreetName,
                        AddressStreetSuffix = o.AddressStreetSuffix,
                        AddressSuiteName = o.AddressSuiteName,
                        AddressSuiteNumber = o.AddressSuiteNumber,
                        AddressPreDirection = o.AddressPreDirection,
                        AddressPostDirection = o.AddressPostDirection,
                        AddressExtras = o.AddressExtras,
                        ErrorCode = o.ErrorCode,

                        SurchargePercentage = o.SurchargePercentage,
                        SurchargeValue = o.SurchargeValue,
                        CarrierMaxDownloadSpeed = o.CarrierMaxDownloadSpeed,
                        CarrierMaxUploadSpeed = o.CarrierMaxUploadSpeed,
                        BuildingName = o.BuildingName,
                    }
                );
            }

            a3Request.records = _request.ToList();

            return a3Request;
        }

        private ExternalOutput BuildExternalQuoteOutput(
            IEnumerable<dynamic> _quoteList,
            string companyID
        )
        {
            ExternalOutput externalOutput = new ExternalOutput();
            List<ExternalRecord> _request = new List<ExternalRecord>();

            foreach (dynamic o in _quoteList)
            {
                _request.Add(
                    new ExternalRecord()
                    {
                        QuoteOptionItem = o.QuoteOptionItem,
                        QuoteRequestID = o.QuoteRequestID.ToString(),
                        QuoteRequestStatus = o.QuoteRequestStatus,
                        CompanyID = o.CompanyID,
                        ExternalQuoteID = o.ExternalQuoteID.ToString(),
                        QuoteRequestLocationID = o.QuoteRequestLocationID.ToString(),
                        StandardizedAddress = o.StandardizedAddress,
                        StandardizedAddress2 = o.StandardizedAddress2,
                        StandardizedCity = o.StandardizedCity,
                        StandardizedState = o.StandardizedState,
                        StandardizedZip = o.StandardizedZip,
                        MelissaDataAddressKey = o.MelissaDataAddressKey,
                        GraniteQuoteLocationProductID = o.graniteQuoteLocationProductID.ToString(),
                        QuoteRequestLocationProductId = o.QuoteRequestLocationProductId.ToString(),
                        QuoteRecordStatus = o.QuoteRecordStatus,
                        RecordErrorInfo = o.RecordErrorInfo,
                        ReadFlag = (o.ReadFlag == "t" ? true : false),
                        RFQNumber = o.RFQNumber,
                        PimProductPricingID =
                            o.PimProductPricingID == null ? null : o.PimProductPricingID.ToString(),
                        ProductFamily = o.ProductFamily,
                        ProductType = o.ProductType,
                        AccessType = o.AccessType,
                        ProductDesc = o.ProductDesc,
                        ProductGroup = o.ProductGroup,
                        VendorName = o.VendorName,
                        Frequency = o.Frequency,

                        Rate = o.Rate == null ? null : o.Rate.ToString(),
                        CurrencyType = o.CurrencyType,

                        ProductDetail1 = o.ProductDetail1,
                        ProductDetail2 = o.ProductDetail2,
                        ProductDetail3 = o.ProductDetail3,
                        ProductRateType = o.ProductRateType,
                        ProductGrouping =
                            o.ProductGrouping == null ? null : o.ProductGrouping.ToString(),
                        DownloadSpeedInKbps =
                            o.DownloadSpeedInKbps == null || o.DownloadSpeedInKbps == "N/A"
                                ? null
                                : o.DownloadSpeedInKbps.ToString(),
                        UploadSpeedInKbps =
                            o.UploadSpeedInKbps == null || o.UploadSpeedInKbps == "N/A"
                                ? null
                                : o.UploadSpeedInKbps.ToString(),
                        IpQuantity = o.IpQuantity == null ? null : Convert.ToInt32(o.IpQuantity),
                        ContractTerm = o.ContractTerm,
                        CarrierAddress = o.CarrierAddress,
                        CarrierCity = o.CarrierCity,
                        CarrierState = o.CarrierState,
                        CarrierZip = o.CarrierZip,
                        BuildingStatus = o.BuildingStatus,
                        PrequalResults = o.PrequalResults,
                        PrequalStatus = o.PrequalStatus,
                        PrequalServiceAbilityID =
                            o.PrequalServiceAbilityID == null
                                ? null
                                : o.PrequalServiceAbilityID.ToString(),

                        HouseNumber = o.houseNumber,
                        HouseNumberSuffix = o.houseNumberSuffix,
                        StreetPrefix = o.streetPrefix,
                        StreetName = o.streetName__c,
                        StreetSuffix = o.streetSuffix,
                        ThoroughFare = o.Thoroughfare,
                        UnitType = o.unitType,
                        UnitValue = o.unitValue,
                        ElevationType = o.elevationType,
                        ElevationValue = o.elevationValue,
                        StructureType = o.structureType,
                        StructureValue = o.structureValue,
                        RangeStartNumber = o.rangeStartNumber,
                        RangeEndNumber = o.rangeEndNumber,
                        RangeSideType = o.rangeSideType,

                        AddressHouseNumber = o.AddressHouseNumber,
                        AddressStreetName = o.AddressStreetName,
                        AddressStreetSuffix = o.AddressStreetSuffix,
                        AddressSuiteName = o.AddressSuiteName,
                        AddressSuiteNumber = o.AddressSuiteNumber,
                        AddressPreDirection = o.AddressPreDirection,
                        AddressPostDirection = o.AddressPostDirection,
                        AddressExtras = o.AddressExtras,
                        ErrorCode = o.ErrorCode,

                        SurchargePercentage = o.SurchargePercentage,
                        SurchargeValue = o.SurchargeValue,
                        CarrierMaxDownloadSpeed = o.CarrierMaxDownloadSpeed,
                        CarrierMaxUploadSpeed = o.CarrierMaxUploadSpeed,
                        BuildingName = o.BuildingName,
                    }
                );
            }

            externalOutput.records = _request.ToList();

            return externalOutput;
        }

        /// <summary>
        /// This method is used to get an A3 token from a remote server. It sends a POST request to the server with necessary parameters and retrieves the token.
        /// </summary>
        /// <returns>
        /// Returns a string that represents the A3 token. If the request fails or an exception occurs, it returns an empty string.
        /// </returns>
        /// <remarks>
        /// The method uses RestSharp library to send HTTP requests and Newtonsoft.Json library to parse the JSON response.
        /// The method also logs information about any exceptions that occur during the process.
        /// </remarks>
        /// <exception cref="System.Exception">
        /// Throws an exception if there is a problem with the connection or if the token retrieval fails.
        /// </exception>
        string GetA3Token()
        {
            try
            {
                var client = new RestClient(_config.BaseUrl);
                //"https://granitenet--partial21.my.salesforce.com/services/oauth2/token?grant_type=password&client_id=3MVG9S6qnsIUe5wCQNZbmIKOUPwWroo7989HWus7cKRRcZn.fJQeAY4i9t_iCqBVBWodJjkBbJt4K6nNyMgpG&client_secret=DBD44433924F6A949BA4DBECB869C6D68BBC36ADF0DF73F084B88FE825C6A048&username=qe_integration@granitenet.com.partial21&password=A3SFDC@2022LaUfzB8Q6atdZdNtBmmo1sbb");
                var restRequest = new RestRequest(_config.AuthRoute, Method.Post)
                    .AddParameter("grant_type", _config.GrantType)
                    .AddParameter("client_id", _config.ClientID)
                    .AddParameter("client_secret", _config.ClientSecret)
                    .AddParameter("username", _config.Username)
                    .AddParameter("password", _config.Password);

                var restResponse = client.ExecuteAsync(restRequest);
                var restResult = restResponse.Result;

                if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                {
                    var tokenResponse = JsonConvert.DeserializeObject<JObject>(
                        restResult.Content.ToString()
                    );
                    var token = tokenResponse["access_token"].ToString();
                    return token; // tokenResponse["access_token"].toString();
                }
            }
            catch (Exception e)
            {
                _logger.LogInformation(
                    "Bad Connection A3 token access failed ",
                    e.Message.ToString()
                );
            }
            return string.Empty;
        }

        #region Random Generate
        private static Random random = new Random((int)DateTime.Now.Ticks);

        /// <summary>
        /// Generates a random string of a specified length.
        /// </summary>
        /// <param name="size">The length of the string to be generated.</param>
        /// <returns>A random string of characters of the specified length.</returns>
        /// <remarks>
        /// The generated string consists of alphanumeric characters (both lowercase and uppercase).
        /// The characters are randomly selected from a pool of characters.
        /// </remarks>
        private string RandomString(int size)
        {
            const string pool = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var builder = new StringBuilder();

            for (var i = 0; i < size; i++)
            {
                var c = pool[random.Next(0, pool.Length)];
                builder.Append(c);
            }

            return builder.ToString();
        }
        #endregion

        #endregion //End Helper Methods
    }
}
