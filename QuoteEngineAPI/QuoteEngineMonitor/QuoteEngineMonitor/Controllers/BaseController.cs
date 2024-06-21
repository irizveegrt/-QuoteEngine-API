#region Using
using System;
using System.Security.Principal;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuoteEngineMonitor.Model;
using QuoteEngineMonitor.Repository;
using Microsoft.Extensions.Caching.Memory;
#endregion

namespace QuoteEngineMonitor.Controllers
{
#pragma warning disable CA1416 // This call site is reachable on all platforms. 'WindowsIdentity.Name.get' is only supported on: 'windows'
	[ApiController]
    public class BaseController : ControllerBase
    {
        public BaseController(ILogger logger, IServiceProvider serviceProvider, IMemoryCache cache)
		{
			_logger = logger; _serviceProvider = serviceProvider; _cache = cache;
		}

        private async Task<UserDto> GetUser( )
		{
			var employeeRepository = _serviceProvider.GetService(typeof(EmployeeRepository)) as EmployeeRepository;

			var employee = await employeeRepository.GetEmployeeByDomainId((User.Identity as WindowsIdentity)?.Name);

			return (_user = UserDto.FromEmployee(employee));
		}

        protected UserDto ApplicationUser { get { return _user == null? _user = GetLoggedInUserAsync().Result : _user; } }

        protected async Task<UserDto> GetLoggedInUserAsync()
        {
         
                string cacheKey = (User.Identity as WindowsIdentity)?.Name;

                if (string.IsNullOrEmpty(cacheKey))
                {
                    _logger.LogError("User identity is null or empty. Cannot fetch user details.");
                    throw new InvalidOperationException("User identity is null or empty. Cannot fetch user details.");
                }
           
                if (!_cache.TryGetValue(cacheKey, out UserDto cachedUser))
                {
                    // If user is not in cache, fetch from database.
                    cachedUser = await GetUser();

                    if (cachedUser != null)
                    {
                        // Set cache options
                        var cacheEntryOptions = new MemoryCacheEntryOptions
                        {
                            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30), // Cache for 30 minutes
                            SlidingExpiration = TimeSpan.FromMinutes(5) // Reset expiration if accessed
                        };

                        // Cache the user
                        _cache.Set(cacheKey, cachedUser, cacheEntryOptions);
                    }
                }           

            return _user = UserDto.FromEmployee(cachedUser);
        }
        
        #region Fields
        protected readonly ILogger _logger;
		protected readonly IServiceProvider _serviceProvider;
		private UserDto _user;
        private IMemoryCache _cache;
        #endregion
    }
}
