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

        public QuoteEngineController(QuoteRepository quoteRepository, ILogger<QuoteEngineController> logger
            , IPublishEndpoint publishEndpoint, IMapper mapper)
        {
            _logger = logger;
            _quoteRepository = quoteRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        [HttpPost]
        async public Task<Int32> Quote(QuoteRequest request)
        {
            _logger.LogInformation("request received", request);
            var qId = _quoteRepository.SaveQuoteRequest(request).Result;
            var count = 1;
            if (request != null && request.Locations != null && request.Locations.Count > 0)
            {
                foreach (var location in request.Locations)
                {
                    var addressRequest = new AddressEvent()
                    {
                        AddressLine1 = location.Address,
                        QuoteID = qId,
                        City = location.City,
                        State = location.State,
                        PostalCode = location.Zip,
                        TotalRecords = request.Locations.Count,
                        RecordID = count.ToString()
                };

                // SEND a request to process address to rabbit mq
                var eventMessage = _mapper.Map<AddressStandardizeEvent>(addressRequest);

                await _publishEndpoint.Publish<AddressStandardizeEvent>(eventMessage);
                count++;
                }

            }

            return qId;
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
