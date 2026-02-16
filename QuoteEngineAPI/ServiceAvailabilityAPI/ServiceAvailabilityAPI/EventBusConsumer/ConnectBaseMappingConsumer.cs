using System;
using System.Threading.Tasks;
using Domain.Model;
using Domain.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using ServiceAvailabilityAPI.Repositories;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class ConnectBaseMappingConsumer : IConsumer<ConnectBaseMappingEvent>, IConsumer<DIAMappingEvent>
    {
        private BroadbandRepositoryExtCaching _broadbandExt;
        private DIARepository _diaRepository;
        private ILogger<ConnectBaseMappingEvent> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConnectBaseMappingConsumer"/> class.
        /// </summary>
        /// <param name="logger">The logger.</param>
        /// <param name="broadbandExt">Broadband repository class instance.</param>
        /// <exception cref="Exception">Throws if an Exception occurs during the processing of the event.</exception>

        public ConnectBaseMappingConsumer(
            BroadbandRepositoryExtCaching broadbandExt,
            DIARepository diaRepository,
            ILogger<ConnectBaseMappingEvent> logger
        )
        {
            _broadbandExt = broadbandExt;
            _diaRepository = diaRepository;
            _logger = logger;
        }

        /// <summary>
        /// Asynchronously consumes the ConnectBaseMappingEvent message from the message bus, processes the requests, and generates appropriate responses.
        /// </summary>
        /// <param name="context">The ConsumeContext contains the Message being consumed along with metadata related to the consumption.</param>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the entry and received event data
        /// 2. Creates a new ConnectBaseMappingEvent object and populates its necessary properties from the received message
        /// 3. Attempts to call the GetProviderMapping function by passing in Refresh cache message
        /// 4. Logs any exceptions that may have occurred during the processing and the exit event data
        /// </remarks>
        /// <exception cref="Exception">Throws if an Exception occurs during the processing of the event.</exception>

        public async Task Consume(ConsumeContext<ConnectBaseMappingEvent> context)
        {
            try
            {
                _logger.LogInformation(
                    "ConnectBaseMappingConsumer(6bd4edd7-9e6a-49ae-95ce-99fac0c45ef0) - Consume. Request recieved - {0}",
                    JsonConvert.SerializeObject(context)
                );
                await _broadbandExt.GetProviderMapping(context.Message.RefreshCache);
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (fd610f03-3ab9-45a0-adf0-4c68473e79e9) Connect Base Mapping Consumer Exception: {ex.Message}"
                );
            }
            finally
            {
                await context.RespondAsync<MessageAccepted>(
                    new { Value = $"Received: {context.Message.Id}" }
                );
            }
        }

        /// <summary>
        /// Asynchronously consumes the DIAMappingEvent message from the message bus, processes the requests, and generates appropriate responses.
        /// </summary>
        /// <param name="context">The ConsumeContext contains the Message being consumed along with metadata related to the consumption.</param>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the entry and received event data
        /// 2. Creates a new DIAMappingEvent object and populates its necessary properties from the received message
        /// 3. Attempts to call the GetProviderMapping function by passing in Refresh cache message
        /// 4. Logs any exceptions that may have occurred during the processing and the exit event data
        /// </remarks>
        /// <exception cref="Exception">Throws if an Exception occurs during the processing of the event.</exception>

        public async Task Consume(ConsumeContext<DIAMappingEvent> context)
        {
            try
            {
                _logger.LogInformation(
                    "DIAMappingEvent(6bd4edd7-9e6a-49ae-95ce-99fac0c45ef0) - Consume. Request recieved - {0}",
                    JsonConvert.SerializeObject(context)
                );
                await _diaRepository.GetMappedVendorToGraniteNetwork(refreshCache: true);
            }
            catch (Exception ex)
            {
                _logger.LogCritical(
                    $"{LoggingUtils.GetCallerName()} (fd610f03-3ab9-45a0-adf0-4c68473e79e9) Connect Base Mapping Consumer Exception: {ex.Message}"
                );
            }
            finally
            {
                await context.RespondAsync<MessageAccepted>(
                    new { Value = $"Received: {context.Message.Id}" }
                );
            }
        }
    }
}
