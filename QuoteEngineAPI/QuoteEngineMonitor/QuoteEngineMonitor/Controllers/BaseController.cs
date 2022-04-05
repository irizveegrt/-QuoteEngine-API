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
		public BaseController(ILogger logger)
		{
			_logger = logger; 
		}

		#region Fields
		protected readonly ILogger _logger;
		#endregion
	}
}
