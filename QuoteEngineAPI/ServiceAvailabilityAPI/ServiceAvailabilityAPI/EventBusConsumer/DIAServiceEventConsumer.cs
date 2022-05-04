using Domain.Configuration;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using System;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class DIAServiceEventConsumer : IConsumer<ServiceAvailabilityDIARequestEvent>
    {
        #region Fields
        private readonly ILogger<DIAServiceEventConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly DIAService _diaService;
        #endregion

        
        public DIAServiceEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
             IPublishEndpoint publishEndpoint,
            ILogger<DIAServiceEventConsumer> logger,
            DIAService diaService)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _diaService = diaService;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestEvent> context)
        {
            _logger.LogInformation("DIAServiceEventConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

            var returnEventData = new ServiceAvailabilityDIAResponseEvent()
            {
                QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
                QuoteRequestId = context.Message.QuoteRequesttId,
                QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
            };


            try
            {
               
                (ServiceAvailabilityDIAResponseEvent returnEventData1, MSPostResponse responseMSPost) = 
                    await _diaService.CallMSPostRfq(returnEventData, context.Message._msDiaRquest);

                returnEventData = returnEventData1;

                if (responseMSPost != null)
                {
                   //Get MS Calll
                    (ServiceAvailabilityDIAResponseEvent returnEventData2, int returnPartnerResponseId )= 
                        await _diaService.CallMSGetRfq(returnEventData, responseMSPost.rfqTrackNum);

                    returnEventData = returnEventData2;

                    if (returnPartnerResponseId>0 && returnEventData._msResponse!=null)
                    {
                        #region PIM Call
                        
                        returnEventData =await _diaService.GetPIMAPICall(returnEventData, returnPartnerResponseId);
                        
                        #endregion
                    }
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
                _logger.LogError("DIAServiceEventConsumer.Consume Exception {0} ", ex.Message);
            }
            finally
            {
                _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
            }

        }


    }

}