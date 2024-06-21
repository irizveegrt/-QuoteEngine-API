#region Using
using System;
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
    [Authorize, Route("api/User")]
	public class UserController : BaseController
	{
		public UserController(ILogger<UserController> logger, IServiceProvider serviceProvider, EmployeeRepository employeeRepository, IMemoryCache cache): base(logger, serviceProvider, cache)
		{
			_employeeRepository = employeeRepository; 
		}

		[HttpGet]	
		public async Task<EmployeeDto> GetUser()
		{
			return await Task.Run(( ) => ApplicationUser);
		}

		#region Fields
		private readonly EmployeeRepository _employeeRepository;
		#endregion
	}
}
