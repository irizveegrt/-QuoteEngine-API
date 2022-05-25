#region Using
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuoteEngineMonitor.Model;
using QuoteEngineMonitor.Repository;
#endregion

namespace CostManagementSystem.Server.Services
{
    public class ApplicationUserService
    {
        public ApplicationUserService(ILogger<ApplicationUserService> logger, IServiceProvider serviceProvider)
        {
            _logger = logger; _serviceProvider = serviceProvider;
        }

        #region Fields
        private readonly ILogger _logger;
        private readonly IServiceProvider _serviceProvider;
        #endregion
    }
}
