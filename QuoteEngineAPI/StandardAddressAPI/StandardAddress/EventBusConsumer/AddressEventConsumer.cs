using AutoMapper;
using EventBus.Messages.Events;
using MassTransit;
//using MediatR;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace StandardAddressAPI.EventBusConsumer
{ 
    public class AddressEventConsumer : IConsumer<AddressStandardizeEventList>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<AddressEventConsumer> _logger;

        public AddressEventConsumer( IMapper mapper, ILogger<AddressEventConsumer> logger)
        {
           // _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        }

        public async Task Consume(ConsumeContext<AddressStandardizeEventList> context)
        {
            // var command = _mapper.Map<command>(context.Message);
            //  var result = await _mediator.Send(command);

            var _list = context.Message;


            _logger.LogInformation("Address Standardize Event consumed successfully. {0}", context);
        }

    
    }
}
