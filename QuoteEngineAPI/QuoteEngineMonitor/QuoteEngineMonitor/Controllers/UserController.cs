#region Using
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
    [Authorize, Route("api/User")]
	public class UserController : BaseController
	{
		public UserController(ILogger<UserController> logger, EmployeeRepository employeeRepository): base(logger)
		{
			_employeeRepository = employeeRepository; 
		}

		[HttpGet]	
		public async Task<EmployeeDto> GetUser()
		{ 
			await Task.Run(() => { });

			return new EmployeeDto();
		}

		#region Fields
		private readonly EmployeeRepository _employeeRepository;
		#endregion
	}
}
