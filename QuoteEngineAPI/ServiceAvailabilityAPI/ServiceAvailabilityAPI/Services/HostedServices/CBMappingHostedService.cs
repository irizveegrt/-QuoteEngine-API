using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ServiceAvailabilityAPI.Services.HostedServices
{
    /// <summary>
    /// A hosted service that retrieves exchange rate data when the application starts.
    /// The service is meant to run in the background and make sure that the latest
    /// exchange rate between Canadian Dollars (CAD) and United States Dollars (USD)
    /// is retrieved and made available for the application.
    /// </summary>
    public class CBMappingHostedService : IHostedService
    {
        /// <summary>
        /// The service provider for dependency injection.
        /// </summary>
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// Initializes a new instance of the <see cref="CBMappingHostedService"/> class.
        /// </summary>
        /// <param name="serviceProvider">An instance of <see cref="IServiceProvider"/> used for dependency injection.</param>
        public CBMappingHostedService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// Starts the hosted service asynchronously. This method is called when the application starts.
        /// It retrieves the current exchange rate between CAD and USD.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> used to observe when the start process has been aborted.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            // Asynchronously get the exchange rate when the application starts
            using (var scope = _serviceProvider.CreateScope())
            {
                var exchangeRateRespository =
                    scope.ServiceProvider.GetRequiredService<BroadbandRepositoryExtCaching>();
                await exchangeRateRespository.GetProviderMapping(true);
            }
        }

        /// <summary>
        /// Triggered when the application host is performing a graceful shutdown. Any cleanup can be implemented here.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> used to observe when the shutdown process has been aborted.</param>
        /// <returns>A <see cref="Task"/> representing the completion of the shutdown process.</returns>
        public Task StopAsync(CancellationToken cancellationToken)
        {
            //Any cleanup code would go here.
            return Task.CompletedTask;
        }
    }
}
