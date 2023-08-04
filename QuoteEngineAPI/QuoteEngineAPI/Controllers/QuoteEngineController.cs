using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MassTransit;
using AutoMapper;
using EventBus.Messages.Events;
using Microsoft.AspNetCore.Http;
using System.Text;
using DomainQE.Repositories;
using DomainQE.Configuration;
using Microsoft.Extensions.Options;
using RestSharp;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using QuoteEngineAPI.Service;
using DomainQE.Models;
using System.Text.Json;
using System.Timers;
using System.Diagnostics;
using EventBus.Messages.Core;

namespace QuoteEngineAPI.Controllers
{
    /// <summary>
    /// The QuoteEngineController class is a part of the Quoting Engine API. It is responsible for handling requests related to quotes.
    /// </summary>
    [ApiController]
    [Route("qeapi/Quote")]
    public class QuoteEngineController : ControllerBase
    {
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
        private static int MaxCount = 100;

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
        /// Constructor for the QuoteEngineController class.
        /// </summary>
        /// <param name="quoteRepository">Repository for managing quotes.</param>
        /// <param name="logger">Logger for the QuoteEngineController class.</param>
        /// <param name="sendEndpointProvider">Provider for sending endpoints.</param>
        /// <param name="config">Configuration for the server.</param>
        /// <param name="mapper">Mapper for mapping one object to another.</param>
        /// <param name="quoteAutoResponseService">Service for handling automatic responses to quotes.</param>
        /// <exception cref="ArgumentNullException">Thrown when sendEndpointProvider or mapper is null.</exception>
        public QuoteEngineController(QuoteRepository quoteRepository, ILogger<QuoteEngineController> logger
            , ISendEndpointProvider sendEndpointProvider, IOptionsMonitor<ServerConfiguration> config, IMapper mapper, QuoteAutoResponseService quoteAutoResponseService)
        {
            _logger = logger;
            _quoteRepository = quoteRepository;
            _quoteAutoResponseService = quoteAutoResponseService;
            _sendEndpointProvider = sendEndpointProvider ?? throw new ArgumentNullException(nameof(sendEndpointProvider));
            _config = config.CurrentValue;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            Dependencies = new Dictionary<string, string>(){
            { "Address_Service", _config.AddressUrl},
        { "Service_Availability_Service", _config.ServiceAvailabilityUrl}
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
        public async Task<ActionResult> GetList()
        {

            var details = await _quoteRepository.GetQuoteDetails();
            return Ok(details);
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
        public async Task<ActionResult> GetQuoteOutput(string companyID, int quoteId)
        {
            if (string.IsNullOrEmpty(companyID))
            {
                return BadRequest("CompanyID is NULL or Empty. CompanyID is REQUIRED.");
            }

            var details = await _quoteRepository.GetQuoteOutput(quoteId);
            ExternalOutput externalOutput = BuildExternalQuoteOutput(details, companyID);
            ExternalRecord firstRecord = externalOutput.records.FirstOrDefault();

            if (firstRecord == null)
            {
                return NotFound("Requested Quote was Not Found.");
            } 
            else
            {
                if (!firstRecord.CompanyID.Equals(companyID, StringComparison.InvariantCultureIgnoreCase))
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "The provided CompanyID is Invalid for the requested Quote.");
                } 
                else
                {
                    if (firstRecord.QuoteRequestStatus != QuoteLevelStatus.CompletedPricing.ToString())
                    {
                        var quoteDbContext = _quoteRepository.GetQuoteService(quoteId).Result.ToList();
                        bool IsAllPimCallDone = quoteDbContext.All(lp =>
                            lp.product.QuoteLocationProductStatus == QuoteDetailStatus.CompletedPIM.ToString() || 
                            lp.product.QuoteLocationProductStatus == QuoteDetailStatus.NoPIMProductFound.ToString() ||
                            lp.product.QuoteLocationProductStatus == QuoteDetailStatus.NoCMSCostFound.ToString()
                        );

                        bool IsAnyPending =
                            (
                            quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.Initiated.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.AddressStdPending.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.AddressStdSuccess.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingRFQ.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingGetQuoteDetails.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.ProductandPricingPending.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingNetworkIntelligence.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingBuildingSilver.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.NoProviderMappingFound.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingDirectCarrier.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.FootprintFailed.ToString()) //ebonded carriers
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.EbondedCarrierFailed.ToString())
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingNPANXX.ToString()) //POTS
                            || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.SaveInternalPOTSResponse.ToString())
                            );

                        if (IsAllPimCallDone && IsAnyPending == false)
                        {
                            await _quoteRepository.UpdateQuoteStatus(quoteId, QuoteLevelStatus.CompletedPricing.ToString());
                            
                            foreach (var record in externalOutput.records)
                            {
                                record.QuoteRequestStatus = QuoteLevelStatus.CompletedPricing.ToString();
                            }
                        }
                    }
                    
                    return Ok(JsonConvert.SerializeObject(externalOutput));
                }
            }            
        }

        [HttpGet("A3Output/quoteId/{quoteId}")]
        public async Task<ActionResult> GetA3QuoteOutput(int quoteId)
        {

            var details = await _quoteRepository.GetQuoteOutput(quoteId);

            A3Output a3Request = BuildA3QuoteOutput(details);
            var _a3RequestJson = JsonConvert.SerializeObject(a3Request);
            return Ok(_a3RequestJson);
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
        async public Task<IActionResult> Quote(QuoteRequest request)
        {
            var resultMessage = new QuoteRequestResult();

            try
            {
                _logger.LogInformation("Quote Request Received {0}", System.Text.Json.JsonSerializer.Serialize(request));

                // only in SIT.
                if (_config?.AddressUrl == "https://qeadsvsit.granitenet.com")
                {
                    if (logHeaders)
                    {
                        _logger.LogInformation("***Logging Headers*** SIT:{0}", _config.AddressUrl);
                        var headers = Request.Headers;
                        var headerData = string.Join(", ", headers.Select(header => $"{header.Key}: {header.Value}"));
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
                    if (request.quoteLocationProducts[0].graniteQuoteLocationProducts[0].productType == "POTS")
                    {
                        if (string.IsNullOrEmpty(request.quoteLocationProducts[0].quoteTelephone))
                        {
                            throw new Exception("Location Phonenumber Required when Product is only POTS");
                        }
                    }

                }


                // SaveQuote in DB
                var result = _quoteRepository.SaveQuoteRequest(request).Result;

                if (result.Item3 == 7)
                {
                    // duplicate request - skip it.
                    resultMessage.QuoteRequestId = result.Item1;
                    resultMessage.Status = "error";
                    resultMessage.ErrorMessage = "You must wait at least 5 minutes between submissions. Please try again shortly.";
                    return Ok(resultMessage);
                }

                //check and wake up downstream APIs if not already awake.
                AwakeDownstreamAPIs(_logger);

                if (request != null && result.Item1 > 0 && result.Item2 != null && result.Item2.Count > 0)
                {

                    qId = result.Item1;
                    var locations = result.Item2;
                    resultMessage.QuoteRequestId = qId;
                   
                    //Queuing
                    try
                    {


                        var batch = new List<AddressStandardizeEvent>();

                        foreach (var location in locations)
                        {
                            batch.Add(new AddressStandardizeEvent()
                            {
                                RecordID = location.QuoteRequestLocationID.ToString(),
                                //QuoteID = qId,
                                AddressLine1 = location.LocationAddress,
                                AddressLine2 =string.Concat(
                                                location.BuildingApt == null?string.Empty:location.BuildingApt,
                                                location.FloorSuite == null ? string.Empty:location.FloorSuite),
                                City = location.City,
                                State = location.State,
                                PostalCode = location.ZipCode
                            });
                            await _quoteRepository.UpdateQuoteStatus(qId, QuoteLevelStatus.AddressStdPending.ToString());
                            if (batch.Count == MaxCount)
                            {

                                // SEND a request to process address to rabbit mq
                                AddressStandardizeEventList _objPublish = new AddressStandardizeEventList()
                                {
                                    eventlist = new List<AddressStandardizeEvent>()
                                };
                                _objPublish.eventlist = batch;
                                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.AddressQueue));
                                await provider.Send<AddressStandardizeEventList>(_objPublish);
                                //await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);
                                await _quoteRepository.UpdateQuoteStatus(qId, QuoteLevelStatus.AddressStdPending.ToString());
                                batch.Clear();
                            }
                        }

                        //Remaining batch
                        if (batch.Any())
                        {
                            // SEND a request to process address to rabbit mq
                            AddressStandardizeEventList _objPublish = new AddressStandardizeEventList()
                            {
                                eventlist = new List<AddressStandardizeEvent>()
                            };
                            _objPublish.eventlist = batch;
                            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.AddressQueue));
                            await provider.Send<AddressStandardizeEventList>(_objPublish);
                            //await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);
                            await _quoteRepository.UpdateQuoteStatus(qId, QuoteLevelStatus.AddressStdPending.ToString());
                        }

                        resultMessage.Status = "success";
                        return Ok(resultMessage);
                    }
                    catch (ValidationException ex)
                    {
                        resultMessage.Status = "errorValidation";
                        resultMessage.ErrorMessage = ex.Message;
                        await _quoteRepository.UpdateQuoteStatus(qId, QuoteLevelStatus.InitiatedFailed.ToString());
                        return Ok(resultMessage);
                        // return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

                    }
                    catch (Exception ex)
                    {
                        resultMessage.Status = "error";
                        resultMessage.ErrorMessage = ex.Message;
                        await _quoteRepository.UpdateQuoteStatus(qId, QuoteLevelStatus.InitiatedFailed.ToString());
                        return Ok(resultMessage);
                        // return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

                    }

                }

                resultMessage.ErrorMessage = "Bad Request- Invalid Data";
                resultMessage.Status = "error";
                await _quoteRepository.UpdateQuoteStatus(qId, QuoteLevelStatus.PrequalificationComplete.ToString());
                return Ok(resultMessage);
                //TODO Set error state
                // _quoteRepository.UpdateQuoteStatus(result.Item1, QE.Business.Entities.QuoteLevelStatus.)
                // return BadRequest();
            }
            catch (AggregateException aex)
            {
                foreach(var inner in aex.InnerExceptions)
                {
                    if( inner is ValidationException)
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
                return Ok(resultMessage);
                // return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

            }
            catch (ValidationException vex)
            {
                resultMessage.Status = "errorValidation";
                resultMessage.ErrorMessage = vex.Message;
                return Ok(resultMessage);
                // return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

            }
            catch (Exception ex)
            {
                resultMessage.ErrorMessage = ex.Message;
                resultMessage.Status = "error";
                return Ok(resultMessage);
                //return BadRequest(ex);
            }

        }

        /// <summary>
        /// This is a HTTP POST method that retrieves a quote response based on the provided quote ID.
        /// </summary>
        /// <param name="quoteId">An integer representing the ID of the quote to be retrieved.</param>
        /// <returns>
        /// Returns an object that contains the quote response if successful, otherwise returns an error object.
        /// </returns>
        /// <remarks>
        /// This method logs information about the quote request and any potential errors that occur during the process.
        /// </remarks>
        /// <exception cref="Exception">Thrown when there is an error in retrieving the quote response.</exception>
        [HttpPost("{quoteId}")]
        public Object Quote(Int32 quoteId)
        {
            _logger.LogInformation("QE- A3 Data Submission Requested quote ID: {0} ", quoteId);
            
            try
            {
                var result =  _quoteAutoResponseService.GetQuoteA3Response(quoteId);
                return result.Result;
            }
            catch (Exception )
            {
                _logger.LogError("Error Submitting Request back quoteid: {0}" + quoteId);
            }
           

            return new { Error ="Requested Quote Response Failed", hasError=true };
           
        }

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
            if(lastCallTimeStamp == null)
            {
                lastCallTimeStamp = DateTime.Now;
                callHealthCheckAPIS(_logger);
            }
            // great than 20 min  awaken APIs
            // _logger.LogInformation("Stop Watch Elapsed MS - " + stopWatch.ElapsedMilliseconds);
            // 60*1000 = 60000 ms = 1 min * 20 = 20 minutes.
            if (stopWatch.ElapsedMilliseconds > ((20) * (1000) *  (60)))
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
        static void callHealthCheckAPIS(ILogger<QuoteEngineController>  _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation("Starting call to awaken- " + key + " " + Dependencies[key]);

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
                        _logger.LogInformation("error calling awaken - " + key + " " + Dependencies[key]);
                    }
                }


            }
            catch (Exception e)
            {
               _logger.LogCritical("Error with awaken call ", e.Message.ToString());

            }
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
                    var tokenResponse = JsonConvert.DeserializeObject<JObject>(restResult.Content.ToString());
                    var token = tokenResponse["access_token"].ToString();
                    return token;// tokenResponse["access_token"].toString();

                }
            }
            catch (Exception e)
            {
                _logger.LogInformation("Bad Connection A3 token access failed ",e.Message.ToString());
                
            }
            return string.Empty;
        }

        /// <summary>
        /// This method is used to get an A3 token via a proxy. It sends a POST request to the specified proxy address with the necessary parameters to authenticate and receive an access token.
        /// </summary>
        /// <param name="proxyAddress">The address of the proxy server through which the request is to be sent.</param>
        /// <returns>
        /// Returns the access token as a string if the request is successful and the status code is OK. If the request fails or the status code is not OK, it returns an empty string.
        /// </returns>
        /// <remarks>
        /// The method uses RestSharp to create and send the request, and Newtonsoft.Json to deserialize the response. It also logs any exceptions that occur during the process.
        /// </remarks>
        /// <exception cref="Exception">Thrown when there is a problem with the connection or the request fails.</exception>
        string GetA3TokenviaProxy(string proxyAddress)
        {
            try
            {

                var client = new RestClient(proxyAddress);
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
                    var tokenResponse = JsonConvert.DeserializeObject<JObject>(restResult.Content.ToString());
                    var token = tokenResponse["access_token"].ToString();
                    return token;// tokenResponse["access_token"].toString();

                }
            }
            catch (Exception e)
            {
                _logger.LogInformation("Bad Connection A3 token access failed ", e.Message.ToString());

            }
            return string.Empty;
        }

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
        A3Output BuildA3QuoteOutput(IEnumerable<dynamic> _quoteList)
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
                            url = "/services/data/v53.0/sobjects/Quote_Request_Rates__c/a9D0m0000004jC8EAI",
                            referenceId = RandomString(5)
                        },
                        QuoteLocationOption = o.graniteQuoteLocationProductID.ToString(),
                        QuoteOptionItem = o.QuoteOptionItem,
                        QuoteRequestID = o.QuoteRequestID.ToString(),
                        QuoteRequestStatus = o.QuoteRequestStatus,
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
                        CheapestProduct = (o.ReadFlag == "t" ? true : false),
                        RFQNumber = o.RFQNumber,
                        PimProductPricingID = o.PimProductPricingID == null ? null : o.PimProductPricingID.ToString(),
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
                        ProductGrouping = o.ProductGrouping == null ? null : o.ProductGrouping.ToString(),
                        DownloadSpeedInKbps = o.DownloadSpeedInKbps == null || o.DownloadSpeedInKbps == "N/A" ? null : o.DownloadSpeedInKbps.ToString(),
                        UploadSpeedInKbps = o.UploadSpeedInKbps == null || o.UploadSpeedInKbps == "N/A" ? null : o.UploadSpeedInKbps.ToString(),
                        IpQuantity = o.IpQuantity == null ? null : Convert.ToInt32(o.IpQuantity),
                        ContractTerm = o.ContractTerm,
                        CMSVendorTerm = o.CMSVendorTerm,
                        CarrierAddress = o.CarrierAddress,
                        CarrierCity = o.CarrierCity,
                        CarrierState = o.CarrierState,
                        CarrierZip = o.CarrierZip,
                        BuildingStatus = o.BuildingStatus,
                        PrequalResults = o.PrequalResults,
                        PrequalStatus = o.PrequalStatus,
                        PrequalServiceAbilityID = o.PrequalServiceAbilityID == null ? null : o.PrequalServiceAbilityID.ToString(),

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
                        BuildingName = o.BuildingName
                    }
                );
            }

            a3Request.records = _request.ToList();



            return a3Request;

        }

        ExternalOutput BuildExternalQuoteOutput(IEnumerable<dynamic> _quoteList, string companyID)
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
                        PimProductPricingID = o.PimProductPricingID == null ? null : o.PimProductPricingID.ToString(),
                        ProductFamily = o.ProductFamily,
                        ProductType = o.ProductType,
                        AccessType = o.AccessType,
                        ProductDesc = o.ProductDesc,
                        ProductGroup = o.ProductGroup,
                        VendorName = o.VendorName,
                        Frequency = o.Frequency,

                        Rate = o.Rate == null ? null : o.Rate.ToString(),

                        ProductDetail1 = o.ProductDetail1,
                        ProductDetail2 = o.ProductDetail2,
                        ProductDetail3 = o.ProductDetail3,
                        ProductRateType = o.ProductRateType,
                        ProductGrouping = o.ProductGrouping == null ? null : o.ProductGrouping.ToString(),
                        DownloadSpeedInKbps = o.DownloadSpeedInKbps == null || o.DownloadSpeedInKbps == "N/A" ? null : o.DownloadSpeedInKbps.ToString(),
                        UploadSpeedInKbps = o.UploadSpeedInKbps == null || o.UploadSpeedInKbps == "N/A" ? null : o.UploadSpeedInKbps.ToString(),
                        IpQuantity = o.IpQuantity == null ? null : Convert.ToInt32(o.IpQuantity),
                        ContractTerm = o.ContractTerm,
                        CarrierAddress = o.CarrierAddress,
                        CarrierCity = o.CarrierCity,
                        CarrierState = o.CarrierState,
                        CarrierZip = o.CarrierZip,
                        BuildingStatus = o.BuildingStatus,
                        PrequalResults = o.PrequalResults,
                        PrequalStatus = o.PrequalStatus,
                        PrequalServiceAbilityID = o.PrequalServiceAbilityID == null ? null : o.PrequalServiceAbilityID.ToString(),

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
                        BuildingName = o.BuildingName
                    }
                );
            }

            externalOutput.records = _request.ToList();



            return externalOutput;

        }

        /// <summary>
        /// This method is used to get the status of a quote by its ID.
        /// </summary>
        /// <param name="quoteId">An integer representing the unique identifier of the quote.</param>
        /// <returns>
        /// A string message indicating the status of the quote. The message includes the quote ID and whether it exists in the system.
        /// </returns>
        /// <remarks>
        /// This method logs the status request and uses the QuoteEngineAPI to check if the quote has been added to the system.
        /// </remarks>
        [HttpGet("{quoteId}/status")]
        public String QuoteStatus(Int32 quoteId)
        {
            _logger.LogInformation("status request - received", quoteId);
            bool isAdded = QuoteEngineAPI.Service.tempQuote.AddQuote(quoteId);
            return "In progress -" + quoteId + " isexists: " + isAdded;

            // return "In progress -";
        }

        /// <summary>
        /// This is an asynchronous method that calls the A3 service via a proxy. It takes in a RequestTestA3 object as a parameter, which contains the details needed for the request.
        /// </summary>
        /// <param name="requestTestA3">An object of type RequestTestA3 that contains the details for the request to the A3 service.</param>
        /// <returns>
        /// This method returns an object which is the content of the response from the A3 service. If the access token is null or empty, the method will return null.
        /// </returns>
        /// <remarks>
        /// This method first creates a RestClientOptions object with the proxy URL and other options. It then gets an access token using the GetA3TokenviaProxy method. 
        /// If the access token is not null or empty, it serializes the A3Output object to JSON, creates a RestClient and a RestRequest, and sends a POST request to the A3 service. 
        /// The response from the A3 service is logged and returned. If the access token is null or empty, the method returns null.
        /// </remarks>
        [HttpPost]
        [Route("CallA3ViaProxy")]
        public async Task<object> CallA3ViaProxy([FromBody] RequestTestA3 requestTestA3)
        {
            //var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            var options = new RestClientOptions(requestTestA3.proxyUrl + "/api/rest")
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000
            };

            var access_token = GetA3TokenviaProxy(requestTestA3.proxyUrl);
            _logger.LogInformation("PROXY TEST token=" + access_token);

           var result = await _quoteRepository.GetQuoteOutput(requestTestA3.QuoteID);

            A3Output a3Request = BuildA3QuoteOutput(result);

            if (!string.IsNullOrEmpty(access_token))
            {
                var _a3RequestJson = JsonConvert.SerializeObject(a3Request);
                using JsonDocument _a3RequestJsonDoc = JsonDocument.Parse(_a3RequestJson);
                JsonElement _a3RequestBodyJsonElement = _a3RequestJsonDoc.RootElement;
                _logger.LogInformation("PROXY TEST json =" + _a3RequestJson);
                var client = new RestClient(requestTestA3.proxyUrl);
                var a3RestRequest = new RestRequest(_config.ServiceRoute, Method.Post)
                    .AddHeader("Authorization", "Bearer " + access_token)
                    .AddHeader("Content-Type", "application/json")
                    .AddJsonBody(_a3RequestBodyJsonElement);

               
                _logger.LogInformation("PROXY TEST QE- A3 Data Submission calling:{0} ", requestTestA3.proxyUrl+ "/" + _config.ServiceRoute);
                var a3Response = await client.PostAsync(a3RestRequest);
                _logger.LogInformation("PROXY TEST response =" + a3Response.Content.ToString());

                return a3Response.Content;
            }

            return null;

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
    }
}
