using Domain.Repositories;
using Microsoft.Extensions.Hosting;
using System.Threading;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Domain.Model;

namespace ServiceAvailabilityAPI.Services.HostedServices
{
    /// <summary>
    /// Hosted Service to load and check the Redis cache
    /// </summary>
    public class RedisHostedService : IHostedService
    {
        /// <summary>
        /// The service provider for dependency injection.
        /// </summary>
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// Initializes a new instance of the <see cref="RedisHostedService"/> class.
        /// </summary>
        /// <param name="serviceProvider">An instance of <see cref="IServiceProvider"/> used for dependency injection.</param>
        public RedisHostedService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// Starts the hosted service asynchronously. This method is called when the application starts.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> used to observe when the start process has been aborted.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            // Asynchronously get the exchange rate when the application starts
            using (var scope = _serviceProvider.CreateScope())
            {
                var carrierCachingRespository =
                    scope.ServiceProvider.GetRequiredService<CarrierCachingRepository>();
                await carrierCachingRespository.LoadAndCheck();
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
