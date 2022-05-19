using AutoMapper;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using QE.Business.Entities;
using QuoteEngineAPI.Service;
using System;
using System.Threading.Tasks;

namespace QuoteEngineAPI.EventBusConsumer
{
    public class ServiceAvailabilityBBResponseEventConsumer : IConsumer<ConnectedToFiberBroadbandResponseEvent>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<ServiceAvailabilityBBResponseEventConsumer> _logger;

        
        private readonly QuoteAutoResponseService _quoteAutoResponseService;

        public ServiceAvailabilityBBResponseEventConsumer(IMapper mapper, ILogger<ServiceAvailabilityBBResponseEventConsumer> logger,
            QuoteAutoResponseService quoteAutoResponseService
            )
        {
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _quoteAutoResponseService = quoteAutoResponseService;
        }

        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandResponseEvent> context)
        {
            await Task.Run(async () =>
            {
                if (context == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE context null");
                    return;
                }
                if (context.Message == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE context message empty");
                    return;
                }

                _logger.LogInformation("Service Availability Event RESPONSE consume started. {0}", context.Message.QuoteRequestLocationID);

                var result = await _quoteAutoResponseService.CheckAndSendQuoteResponse(context.Message.QuoteRequestId);


                _logger.LogInformation("Service Availability Response Event consumed successfully :{0}",
                                    context.Message.QuoteRequestLocationID);

                

            });
        }


    }
}
