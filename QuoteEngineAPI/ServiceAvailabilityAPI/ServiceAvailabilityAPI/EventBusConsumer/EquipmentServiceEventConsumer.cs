using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Configuration;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using ServiceAvailabilityAPI.Services;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class EquipmentServiceEventConsumer : IConsumer<ServiceAvailabilityEquipRequestEvent>
    {
        #region Fields
        private readonly ILogger<DIAServiceEventConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly PimService _pimService;
        //private readonly EquipmentService _equpService;

        #endregion

        public EquipmentServiceEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
             IPublishEndpoint publishEndpoint,
            ILogger<DIAServiceEventConsumer> logger,
            PimService pimService)
            //EquipmentService equpService)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _pimService = pimService;
            //_equpService = equpService;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
           
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityEquipRequestEvent> context)
        {
            _logger.LogInformation("EquipmentServiceEventConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

            var returnEventData = new ServiceAvailabilityDIAResponseEvent()
            {
                QuoteRequestId = context.Message.QuoteRequestId,
                QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
                QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
               
            };

            try
            {
                var _pimResponse = await _pimService.QueryPIMApiForEquipment(context.Message.QuoteRequestLocationProductId, context.Message.Product);
                if (_pimResponse != null && _pimResponse.data != null)
                {
                    //Call CMS for COST update
                }


                //publish the response.
                await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);

                await context.RespondAsync<MessageAccepted>(new
                {
                    Value = $"Received: {context.Message.Id}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError("EquipmentServiceEventConsumer.Consume Exception {0} ", ex.Message);
            }
            finally
            {
                _logger.LogInformation("EquipmentServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
            }

        }
    }
}
