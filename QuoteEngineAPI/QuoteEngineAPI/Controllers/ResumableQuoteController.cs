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
    [Route("qeapi/ResumableQuote")]
    [ApiController]
    public class ResumableQuoteController : ControllerBase
    {
        private readonly ILogger<QuoteEngineController> _logger;
        private readonly QuoteRepository _quoteRepository;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly ServerConfiguration _config;
        private readonly QuoteAutoResponseService _quoteAutoResponseService;
        private readonly IMapper _mapper;
        private static int MaxCount = 100;
        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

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
