using AutoMapper;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace QuoteEngineAPI.EventBusConsumer
{ 
    public class AddressResponseEventConsumer : IConsumer<AddressStandardizeResponseEventList>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<AddressResponseEventConsumer> _logger;

        private readonly QuoteRepository _repository;
       // private readonly ServerConfiguration _config;

        public AddressResponseEventConsumer( IMapper mapper, ILogger<AddressResponseEventConsumer> logger,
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

        public async Task Consume(ConsumeContext<AddressStandardizeResponseEventList> context)
        {
            _logger.LogInformation("Address Standardize Event RESPONSE consume started. {0}", context.Message);
            // var command = _mapper.Map<command>(context.Message);
            //  var result = await _mediator.Send(command);
            var _list = context.Message.eventlist;

            foreach (var e in _list) {
                _logger.LogInformation("event data: {1}, {2}, {0}", e.AddressLine1, e.RecordID, e.Results);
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

            _logger.LogInformation("Address Standardize Event consumed successfully. size:{0}", _list.Count);
        }

    
    }
}
