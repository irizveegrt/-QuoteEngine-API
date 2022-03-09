//using AutoMapper;
//using EventBus.Messages.Events;
//using MassTransit;
//using Microsoft.Extensions.Logging;
//using Microsoft.Extensions.Options;
//using Newtonsoft.Json;
//using Newtonsoft.Json.Linq;
//using RestSharp;
//using StandardAddress.Model;
//using StandardAddressAPI.Models;
//using StandardAddressDataAccess;
//using System;
//using System.Collections.Generic;
//using System.Threading.Tasks;

//namespace StandardAddressAPI.EventBusConsumer
//{ 
//    public class ServiceAvailabilityEventConsumer : IConsumer<AddressStandardizeEventList>
//    {
//        //private readonly IMediator _mediator;
//        private readonly IMapper _mapper;
//        private readonly ILogger<ServiceAvailabilityEventConsumer> _logger;

//        private readonly StandardAddressRepository _repository;
//        private readonly ServerConfiguration _config;

//        public ServiceAvailabilityEventConsumer( IMapper mapper, ILogger<ServiceAvailabilityEventConsumer> logger,
//            StandardAddressRepository repository,
//            IOptionsMonitor<ServerConfiguration> config
//            )
//        {
//           // _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
//            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
//            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
//            _repository = repository;
//            _config = config.CurrentValue;

//        }

//        public async Task Consume(ConsumeContext<AddressStandardizeEventList> context)
//        {
//            // var command = _mapper.Map<command>(context.Message);
//            //  var result = await _mediator.Send(command);
//            var _list = context.Message.eventlist;

//            RequestAddress requestAddress = new RequestAddress();
          
//            var _address = _mapper.Map<List<AddressStandardizeEvent>,List<Address>>(_list);
          
//            requestAddress.Addresses = _address;
//            #region Get RequestID
//            int requestID;
//            try
//            {
//                requestID = await _repository.SaveRequest(_address);
//                requestAddress.requestRefernce = requestID.ToString();
//            }
//            catch(Exception)
//            {
//                _logger.LogInformation("Failed to get RequestID", context);
//                throw ;
//            }

//            #endregion

//            #region Process to get StandardAddress
//            //RequestAddress requestAddress= new RequestAddress();
//            var client = new RestClient(_config.MelissaDataClientBaseUrl);
//            var request = new RestRequest()
//                .AddJsonBody(requestAddress);

//            var response = client.PostAsync<object>(request);
//            var result = response.Result;

//            JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

//            var items = (resultObj["Records"]);
//            var lstResponse = items.ToObject<List<StandardAddressResponse>>();

//            //Write to database
//            var returned = await _repository.SaveResponse(lstResponse, requestID);
//            #endregion

//            _logger.LogInformation("Address Standardize Event consumed successfully. {0}", returned.ToString());
//        }

    
//    }
//}
