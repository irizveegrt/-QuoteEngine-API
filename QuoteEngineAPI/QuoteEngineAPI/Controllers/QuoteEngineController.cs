using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QuoteEngineAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class QuoteEngineController : ControllerBase
    {
        private readonly ILogger<QuoteEngineController> _logger;

        public QuoteEngineController(ILogger<QuoteEngineController> logger)
        {
            _logger = logger;
        }

        [HttpPost]
        public Int32 Quote(QuoteRequest request)
        {
            _logger.LogInformation("request received", request);
            return 1;
        }
    }
}
