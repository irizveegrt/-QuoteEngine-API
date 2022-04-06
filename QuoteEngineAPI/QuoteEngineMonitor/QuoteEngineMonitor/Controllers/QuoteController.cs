#region Using
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
		public QuoteController(ILogger<UserController> logger, EmployeeRepository employeeRepository): base(logger)
		{
			_employeeRepository = employeeRepository; 
		}

		[HttpPost("getquotes")]	
		public async Task<IEnumerable<QuoteDto>> GetQuotes( )
		{
			List<QuoteDto> dtos = new List<QuoteDto>();
			await Task.Run(() => 
			{
				for (int i = 1; i <= 10; i++) dtos.Add(new QuoteDto { Id = i, Name = "Quote (" + i + ")" });
			});

			return dtos;
		}

		#region Fields
		private readonly EmployeeRepository _employeeRepository;
		#endregion
	}
}
