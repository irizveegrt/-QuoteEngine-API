using AutoMapper;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RestSharp;
using StandardAddress.Model;
using StandardAddressAPI.Models;
using StandardAddressDataAccess;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace StandardAddressAPI.EventBusConsumer
{ 
    public class AddressEventConsumer : IConsumer<AddressStandardizeEventList>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<AddressEventConsumer> _logger;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly StandardAddressRepository _repository;
        private readonly ServerConfiguration _config;
        private readonly bool _useHardcodedAddress = false;
        private readonly string _localAddress = "https://personator.melissadata.net/v3/WEB/ContactVerify/doContactVerify";
        public AddressEventConsumer( IMapper mapper, ILogger<AddressEventConsumer> logger,
            StandardAddressRepository repository,
            IPublishEndpoint publishEndpoint,
            IOptionsMonitor<ServerConfiguration> config
            )
        {
           // _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
            _repository = repository;
            _config = config.CurrentValue;

        }

        public async Task Consume(ConsumeContext<AddressStandardizeEventList> context)
        {
            // var command = _mapper.Map<command>(context.Message);
            //  var result = await _mediator.Send(command);
            var _list = context.Message.eventlist;

            RequestAddress requestAddress = new RequestAddress();
          
            var _address = _mapper.Map<List<AddressStandardizeEvent>,List<Address>>(_list);
          
            requestAddress.Addresses = _address;
            #region Get RequestID
            int requestID;
            try
            {
                requestID = await _repository.SaveRequest(_address);
                requestAddress.requestRefernce = requestID.ToString();
            }
            catch(Exception)
            {
                _logger.LogInformation("Failed to get RequestID", context);
                throw ;
            }

            #endregion

            #region Process to get StandardAddress - MD Client
            ////RequestAddress requestAddress= new RequestAddress();
            //var client = new RestClient(_config.MelissaDataClientBaseUrl);
            //var request = new RestRequest()
            //    .AddJsonBody(requestAddress);

            //var response = client.PostAsync<object>(request);
            //var result = response.Result;

            //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

            //var items = (resultObj["Records"]);
            //var lstResponse = items.ToObject<List<StandardAddressResponse>>();

            ////Write to database
            //var returned = await _repository.SaveResponse(lstResponse, requestID);
            #endregion

            #region Process to get StandardAddress- Direct MD 
            MelisaDataRequest melissaDataRequest = new MelisaDataRequest();
            melissaDataRequest.TransmissionReference = string.IsNullOrEmpty(requestAddress.requestRefernce) ? "" : requestAddress.requestRefernce;
            melissaDataRequest.Records = requestAddress.Addresses.ToArray();

            var requestBodyJson = JsonConvert.SerializeObject(melissaDataRequest);

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

            var client = new RestClient(_useHardcodedAddress ? _localAddress : _config.MelissaDataClientBaseUrl);
            var request = new RestRequest();
            request.AddJsonBody(requestBodyJsonElement);

            var response = client.PostAsync<object>(request);
            var result = response.Result;

            JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

            var items = (resultObj["Records"]);
            var lstResponse = items.ToObject<List<StandardAddressResponse>>();

            //Write to database
            var returned = await _repository.SaveResponse(lstResponse, requestID);
            #endregion

            //send response back to Queue to QuoteEngineAPI
            // SEND a request to process response to rabbit mq
            AddressStandardizeResponseEventList addressResponses = new AddressStandardizeResponseEventList();
            
            foreach(var add in lstResponse)
            {
                var addressEvent = _mapper.Map<StandardAddressResponse, AddressStandardizeResponseEvent>(add);
                addressResponses.eventlist.Add(addressEvent);
            }
     
            await _publishEndpoint.Publish<AddressStandardizeResponseEventList>(addressResponses);

            _logger.LogInformation("Address Standardize Event consumed successfully. {0}", returned.ToString());
        }

    
    }
}
