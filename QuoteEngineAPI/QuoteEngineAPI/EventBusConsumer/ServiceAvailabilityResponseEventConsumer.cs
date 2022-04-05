using AutoMapper;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using QE.Business.Entities;
using System;
using System.Threading.Tasks;
using System.Linq;

namespace QuoteEngineAPI.EventBusConsumer
{
    public class ServiceAvailabilityResponseEventConsumer : IConsumer<ServiceAvailabilityDIAResponseEvent>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<ServiceAvailabilityResponseEventConsumer> _logger;

        private readonly QuoteRepository _repository;
        // private readonly ServerConfiguration _config;

        public ServiceAvailabilityResponseEventConsumer(IMapper mapper, ILogger<ServiceAvailabilityResponseEventConsumer> logger,
            QuoteRepository repository
            // IOptionsMonitor<ServerConfiguration> config
            )
        {
            // _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _repository = repository;
            // _config = config.CurrentValue;

        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIAResponseEvent> context)
        {
            await Task.Run(async ( ) =>
            {
                _logger.LogInformation("Service Availability Event RESPONSE consume started. {0}", context.Message);
                
                // TODO: implement batching to update QuoteStatus only once all products are done - for now we assume only 1 product/1 location.
                if(context.Message == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE context message empty");
                    return;
                }
                //1. Get LocationQuotes
                var quoteServicableDbContext = _repository.GetQuoteServiceByProductLocation(Convert.ToInt32(context.Message.QuoteRequestLocationID)).Result.ToList();

                await _repository.UpdateQuoteStatus(quoteServicableDbContext[0].QuoteRequestID, (int)QuoteLevelStatus.PrequalificationComplete);

                if (context.Message != null && context.Message._msResponse == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE: No Quotes for the adfress provided.");
                    await _repository.UpdateQuoteStatus(quoteServicableDbContext[0].QuoteRequestID, (int)QuoteLevelStatus.ReadyForPrequalification);
                    return;
                }
                // var command = _mapper.Map<command>(context.Message);
                //  var result = await _mediator.Send(command);
                var _list = context.Message._msResponse.quotes;

                foreach (var e in _list)
                {
                    _logger.LogInformation("event data: {1}, {0}", e.providers, e.term_months);
                }

                // TODO: update status
                await _repository.UpdateQuoteStatus(quoteServicableDbContext[0].QuoteRequestID, (int)QuoteLevelStatus.CompletedPricing);
                // TODO: check if batch is complete

                // TODO: prepare package to publish to A3


                _logger.LogInformation("Service Availability Response Event consumed successfully. notes:{0}, status:{1}", context.Message._msResponse.rfqNotes, context.Message._msResponse.rfqStatus);
            });
        }


    }
}
