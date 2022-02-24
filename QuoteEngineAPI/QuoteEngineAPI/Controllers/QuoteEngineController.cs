using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Repositories;
using Core;
using MassTransit;
using AutoMapper;
using EventBus.Messages.Events;
using Microsoft.AspNetCore.Http;

namespace QuoteEngineAPI.Controllers
{
    [ApiController]
    [Route("Quote")]
    public class QuoteEngineController : ControllerBase
    {
        private readonly ILogger<QuoteEngineController> _logger;
        private readonly QuoteRepository _quoteRepository;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly IMapper _mapper;
        private static int MaxCount=100;
        public QuoteEngineController(QuoteRepository quoteRepository, ILogger<QuoteEngineController> logger
            , IPublishEndpoint publishEndpoint, IMapper mapper)
        {
            _logger = logger;
            _quoteRepository = quoteRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        [HttpPost]
        async public Task<IActionResult> Quote(QuoteRequest request)
        {
            _logger.LogInformation("request received", request);
            int qId = -1;

            //SaveQuote in DB
            var result = _quoteRepository.SaveQuoteRequest(request).Result;

            if (request != null && result.Item1 > 0 && result.Item2 != null && result.Item2.Count > 0)
            {

                qId = result.Item1;
                var locations = result.Item2;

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
                            AddressLine2 = string.Concat(location.BuildingApt, location.FloorSuite),
                            City = location.City,
                            State = location.State,
                            PostalCode = location.ZipCode
                        });

                        if (batch.Count == MaxCount)
                        {
                            // SEND a request to process address to rabbit mq
                            AddressStandardizeEventList _objPublish = new AddressStandardizeEventList()
                            {
                                eventlist = new List<AddressStandardizeEvent>()
                            };
                            _objPublish.eventlist = batch;
                            await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);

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
                        await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);
                    }


                    return Ok(qId);
                }
                catch (Exception ex)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

                }

            }


            return BadRequest();
        }


        [HttpGet("{quoteId}/status")]
        public String QuoteStatus(Int32 quoteId)
        {
            _logger.LogInformation("status request - received", quoteId);
            return "In progress";
        }

        [HttpGet("{quoteId}")]
        public QuoteResponse QuoteResponse(Int32 quoteId)
        {
            _logger.LogInformation("get quote request - received", quoteId);
            return new QuoteResponse();
        }
    }
}
