#region Using
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuoteEngineMonitor.Model;
using QuoteEngineMonitor.Repository;
#endregion

namespace QuoteEngineMonitor.Controllers
{
    [Authorize, Route("api/quote")]
	public class QuoteController : BaseController
	{
		public QuoteController(ILogger<UserController> logger, IServiceProvider serviceProvider, QuoteRepository quoteRepository, IMemoryCache cache) : base(logger, serviceProvider, cache)
		{
			_quoteRepository = quoteRepository; 
		}

		[HttpPost("getquotes")]	
		public async Task<IEnumerable<QuoteRequestUI>> GetQuotes([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
		{
			return await _quoteRepository.GetQuoteDetails(startDate, endDate);
		}

		[HttpPost("getallquotestatuslist")]
		public async Task<IEnumerable<KeyValuePair<int, string>>> GetAllQuoteStatusList([FromQuery] string statusTypeFilter)
		{
			return await _quoteRepository.GetAllQuoteStatusList(string.IsNullOrWhiteSpace(statusTypeFilter)? statusTypeFilter: "Quote Request");
		}

		#region Fields
		private readonly QuoteRepository _quoteRepository;
		#endregion
	}
}
