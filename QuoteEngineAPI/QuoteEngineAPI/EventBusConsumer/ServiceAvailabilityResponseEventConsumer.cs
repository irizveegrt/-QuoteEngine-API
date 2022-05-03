using AutoMapper;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using QE.Business.Entities;
using System;
using System.Threading.Tasks;
using System.Linq;
using QuoteEngineAPI.Service;

namespace QuoteEngineAPI.EventBusConsumer
{
    public class ServiceAvailabilityResponseEventConsumer : IConsumer<ServiceAvailabilityDIAResponseEvent>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<ServiceAvailabilityResponseEventConsumer> _logger;

        private readonly QuoteAutoResponseService _quoteAutoResponseService;
        // private readonly ServerConfiguration _config;

        public ServiceAvailabilityResponseEventConsumer(IMapper mapper, ILogger<ServiceAvailabilityResponseEventConsumer> logger,
             QuoteAutoResponseService quoteAutoResponseService
            )
        {
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _quoteAutoResponseService = quoteAutoResponseService;
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIAResponseEvent> context)
        {
            
            await Task.Run(async ( ) =>
            {
                if(context == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE context null" );
                    return;
                }
                if (context.Message == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE context message empty");
                    return;
                }

                _logger.LogInformation("Service Availability Event RESPONSE consume started. {0}", context.Message);
                
                var result = await _quoteAutoResponseService.CheckAndSendQuoteResponse(context.Message.QuoteRequestId);

                if (context.Message != null && context.Message._msResponse != null)
                {
                    _logger.LogInformation("Service Availability Response Event consumed successfully. ms response:{0}", context.Message._msResponse);

                    if (context.Message != null && context.Message._msResponse != null && context.Message._msResponse.rfqNotes != null && context.Message._msResponse.rfqStatus != null)
                    {
                        _logger.LogInformation("Service Availability Response Event consumed successfully. notes:{0}, status:{1}", context.Message._msResponse.rfqNotes, context.Message._msResponse.rfqStatus);
                    }
                }
                else
                {
                    _logger.LogInformation("Service Availability Response Event consumed successfully. MS response is null ");
                }

            });
        }


    }
}
