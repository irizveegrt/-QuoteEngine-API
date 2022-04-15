using AutoMapper;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using QE.Business.Entities;
using System;
using System.Threading.Tasks;

namespace QuoteEngineAPI.EventBusConsumer
{
    public class ServiceAvailabilityBBResponseEventConsumer : IConsumer<ConnectedToFiberBroadbandResponseEvent>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<ServiceAvailabilityBBResponseEventConsumer> _logger;

        private readonly QuoteRepository _repository;
        // private readonly ServerConfiguration _config;

        public ServiceAvailabilityBBResponseEventConsumer(IMapper mapper, ILogger<ServiceAvailabilityBBResponseEventConsumer> logger,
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

        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandResponseEvent> context)
        {
            await Task.Run(( ) =>
            {
                _logger.LogInformation("Service Availability Event RESPONSE consume started. {0}", context?.Message);

                if(context!= null && context.Message != null && context.Message._networkIntelligenceResponse == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE: No Quotes for the adfress provided.");
                    return;
                }
                //// var command = _mapper.Map<command>(context.Message);
                ////  var result = await _mediator.Send(command);
                //var _list = context.Message._msResponse.quotes;

                //foreach (var e in _list)
                //{
                //    _logger.LogInformation("event data: {1}, {0}", e.providers, e.term_months);
                //}

                // TODO: update status

                // TODO: check if batch is complete

                // TODO: prepare package to publish to A3

                _logger.LogInformation("Service Availability Response Event consumed successfully. id:{0}, quotelocationid:{1}", context.Message.Id, context.Message.QuoteRequestLocationID);
            });
        }


    }
}
