using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Repositories;
using Core;

namespace QuoteEngineAPI.Controllers
{
    [ApiController]
    [Route("Quote")]
    public class QuoteEngineController : ControllerBase
    {
        private readonly ILogger<QuoteEngineController> _logger;
        private readonly QuoteRepository _quoteRepository;
        public QuoteEngineController(QuoteRepository quoteRepository, ILogger<QuoteEngineController> logger)
        {
            _logger = logger;
            _quoteRepository = quoteRepository;
        }

        [HttpPost]
        public Int32 Quote(QuoteRequest request)
        {
            _logger.LogInformation("request received", request);
            var qId = _quoteRepository.SaveQuoteRequest(request).Result;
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
