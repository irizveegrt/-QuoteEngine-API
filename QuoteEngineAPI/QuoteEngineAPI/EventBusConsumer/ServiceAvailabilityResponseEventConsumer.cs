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
            await Task.Run(( ) =>
            {
                _logger.LogInformation("Service Availability Event RESPONSE consume started. {0}", context.Message);

                if(context.Message != null && context.Message._msResponse == null)
                {
                    _logger.LogInformation("Service Availability Event RESPONSE: No Quotes for the adfress provided.");
                    return;
                }
                // var command = _mapper.Map<command>(context.Message);
                //  var result = await _mediator.Send(command);
                var _list = context.Message._msResponse.quotes;

                foreach (var e in _list)
                {
                    _logger.LogInformation("event data: {1}, {0}", e.providers, e.term_months);
                }
                // TODO: check to see if batches are completed
                //#region Get RequestID
                //int requestID;
                //try
                //{
                //    requestID = await _repository.SaveRequest(_address);
                //    requestAddress.requestRefernce = requestID.ToString();
                //}
                //catch(Exception)
                //{
                //    _logger.LogInformation("Failed to get RequestID", context);
                //    throw ;
                //}

                //#endregion

                //#region Process to get StandardAddress
                ////RequestAddress requestAddress= new RequestAddress();
                //var client = new RestClient(_config.MelissaDataClientBaseUrl);
                //var request = new RestRequest()
                //    .AddJsonBody(requestAddress);

                //var response = client.PostAsync<object>(request);
                //var result = response.Result;

                //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

                //var items = (resultObj["Records"]);
                //var lstResponse = items.ToObject<List<StandardAddressResponse>>();

                ////update database
                //var returned = await _repository.SaveResponse(lstResponse, requestID);
                //#endregion

                _logger.LogInformation("Service Availability Response Event consumed successfully. notes:{0}, status:{1}", context.Message._msResponse.rfqNotes, context.Message._msResponse.rfqStatus);
            });
        }


    }
}
