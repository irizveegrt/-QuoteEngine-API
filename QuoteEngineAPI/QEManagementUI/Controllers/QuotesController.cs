using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DomainQE.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace QEManagementUI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class QuotesController : ControllerBase
    {
        private readonly ILogger<QuotesController> _logger;
        private readonly QuoteRepository _quoteRepository;

        public QuotesController(ILoggerFactory loggerFactory, QuoteRepository quoteRepository)
        {
            _logger = loggerFactory.CreateLogger<QuotesController>();
            _quoteRepository = quoteRepository;
        }

        [HttpGet]
        public async Task<ActionResult> GetList()
        {

            var details = await _quoteRepository.GetQuoteDetails();
            return Ok(details);
        }

    }
}
