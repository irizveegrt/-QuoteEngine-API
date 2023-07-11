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
    /// Controller for handling resumable quotes.
    /// </summary>
    [Route("qeapi/ResumableQuote")]
    [ApiController]
    public class ResumableQuoteController : ControllerBase
    {
        /// <summary>
        /// Logger for the Quote Engine Controller.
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
        /// Mapper for mapping objects.
        /// </summary>
        private readonly IMapper _mapper;

        /// <summary>
        /// Maximum count of quotes.
        /// </summary>
        private static int MaxCount = 100;

        /// <summary>
        /// Stopwatch for tracking time.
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
        /// Constructor for the ResumableQuoteController.
        /// </summary>
        /// <param name="quoteRepository">Repository for managing quotes.</param>
        /// <param name="logger">Logger for the Quote Engine Controller.</param>
        /// <param name="sendEndpointProvider">Provider for sending endpoints.</param>
        /// <param name="config">Configuration for the server.</param>
        /// <param name="mapper">Mapper for mapping objects.</param>
        /// <param name="quoteAutoResponseService">Service for handling automatic responses to quotes.</param>
        /// <exception cref="ArgumentNullException">Thrown when sendEndpointProvider or mapper is null.</exception>
        public ResumableQuoteController(QuoteRepository quoteRepository, ILogger<QuoteEngineController> logger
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
        /// This is an asynchronous method that processes a resumable quote request.
        /// </summary>
        /// <param name="resumableQuoteId">The ID of the resumable quote to be processed.</param>
        /// <returns>
        /// An IActionResult that represents the result of the resumable quote request.
        /// If the request is successful, it returns a status of "success".
        /// If the request fails, it returns a status of "error" along with an error message.
        /// </returns>
        /// <remarks>
        /// This method first logs the receipt of the quote request.
        /// It then checks if the resumableQuoteId is null. If it is, it logs an error and throws an exception.
        /// If the resumableQuoteId is not null, it attempts to get the quote request ID from the quote repository.
        /// If the quote request ID is found, it sends a request to process the address to RabbitMQ and returns a status of "success".
        /// If the quote request ID is not found, it returns a status of "error" and an error message stating that no quote request details were found.
        /// If any exceptions are thrown during the process, they are caught and handled appropriately, with the error message and status being returned in the IActionResult.
        /// </remarks>
        /// <exception cref="System.Exception">Thrown when the resumableQuoteId is null or when there is an error in getting the quote request ID from the quote repository.</exception>
        /// <exception cref="System.AggregateException">Thrown when one or more exceptions occur during the process of getting the quote request ID or sending the request to RabbitMQ.</exception>
        /// <exception cref="System.ComponentModel.DataAnnotations.ValidationException">Thrown when there is a validation error in the resumable quote request.</exception>     
        [HttpPost("{resumableQuoteId}")]
        async public Task<IActionResult> ResumableQuote(string resumableQuoteId)
        {
            var resultMessage = new QuoteRequestResult();
            try
            {
                try
                {
                    _logger.LogInformation("Quote Request Received {0}", System.Text.Json.JsonSerializer.Serialize(resumableQuoteId));
                    // int qId = -1;
                    if (resumableQuoteId == null)
                    {
                        _logger.LogError($"Error in Resumable Quote");
                        throw new Exception("Empty Resumable Quote Id");
                    }
                    //Queuing
                    try
                    {
                        var quoteId = await _quoteRepository.GetQuoteRequestId(Int32.Parse(resumableQuoteId));
                        if (!string.IsNullOrEmpty(quoteId))
                        {
                            // SEND a request to process address to rabbit mq
                            ResumableQuoteEventList _objPublish = new ResumableQuoteEventList()
                            {
                                eventlist = new List<ResumableQuoteEvent>()
                            };
                            ResumableQuoteEvent _obj = new ResumableQuoteEvent();
                            _obj.QuoteID = quoteId;

                            _objPublish.eventlist.Add(_obj);
                            // Todo: push into queue
                            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ResumableQueue));
                            await provider.Send<ResumableQuoteEventList>(_objPublish);

                            resultMessage.Status = "success";
                            return Ok(resultMessage);
                        }
                        else
                        {
                            resultMessage.Status = "error";
                            resultMessage.ErrorMessage = "No quote request details found";
                            return Ok(resultMessage);
                        }
                    }
                    catch (Exception ex)
                    {
                        resultMessage.Status = "error";
                        resultMessage.ErrorMessage = ex.Message;
                        return Ok(resultMessage);
                    }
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
                    return Ok(resultMessage);
                }
                catch (ValidationException vex)
                {
                    resultMessage.Status = "errorValidation";
                    resultMessage.ErrorMessage = vex.Message;
                    return Ok(resultMessage);
                }
                catch (Exception ex)
                {
                    resultMessage.ErrorMessage = ex.Message;
                    resultMessage.Status = "error";
                    return Ok(resultMessage);
                }
            }
            catch(Exception ex)
            {
                _logger.LogCritical("Unhandled Exception: . message:{0}", ex.Message);
                resultMessage.ErrorMessage = ex.Message;
                resultMessage.Status = "error";
                return Ok(resultMessage);
            }
        }
    }
}
