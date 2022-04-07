#region Using
using System;
using System.Security.Principal;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuoteEngineMonitor.Model;
using QuoteEngineMonitor.Repository;
#endregion

namespace QuoteEngineMonitor.Controllers
{
#pragma warning disable CA1416 // This call site is reachable on all platforms. 'WindowsIdentity.Name.get' is only supported on: 'windows'
	[ApiController]
    public class BaseController : ControllerBase
    {
		public BaseController(ILogger logger, IServiceProvider serviceProvider)
		{
			_logger = logger; _serviceProvider = serviceProvider;
		}

		private async Task<UserDto> GetUser( )
		{
			var employeeRepository = _serviceProvider.GetService(typeof(EmployeeRepository)) as EmployeeRepository;

			var employee = await employeeRepository.GetEmployeeByDomainId((User.Identity as WindowsIdentity)?.Name);

			return (_user =  UserDto.FromEmployee(employee));
		}


		protected UserDto ApplicationUser { get { return _user == null? _user = GetUser().Result : _user; } }

		#region Fields
		protected readonly ILogger _logger;
		protected readonly IServiceProvider _serviceProvider;
		static private UserDto _user;
		#endregion
	}
}
