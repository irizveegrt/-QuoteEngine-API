using AutoMapper;
using EventBus.Messages.Core;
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
using System.Diagnostics;
using System.Text.Json;
using System.Threading.Tasks;

namespace StandardAddressAPI.EventBusConsumer
{ 
    public class AddressEventConsumer : IConsumer<AddressStandardizeEventList>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<AddressEventConsumer> _logger;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly StandardAddressRepository _repository;
        private readonly ServerConfiguration _config;
        private static Stopwatch stopWatch;
       
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        
        public AddressEventConsumer( IMapper mapper, ILogger<AddressEventConsumer> logger,
            StandardAddressRepository repository,
            ISendEndpointProvider sendEndpointProvider,
            IOptionsMonitor<ServerConfiguration> config
            )
        {
           // _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _sendEndpointProvider = sendEndpointProvider ?? throw new ArgumentNullException(nameof(sendEndpointProvider));
            _repository = repository;
            _config = config.CurrentValue;
            Dependencies = new Dictionary<string, string>(){
                { "QE_Service", _config.QEUrl},
                { "Service_Availability_Service", _config.ServiceAvailabilityUrl}
            };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
            
        }

        public async Task Consume(ConsumeContext<AddressStandardizeEventList> context)
        {
            try
            {

                // var command = _mapper.Map<command>(context.Message);
                //  var result = await _mediator.Send(command);
                var _list = context.Message.eventlist;

                RequestAddress requestAddress = new RequestAddress();

                var _address = _mapper.Map<List<AddressStandardizeEvent>, List<Address>>(_list);

                requestAddress.Addresses = _address;
                #region Get RequestID
                int requestID;
                try
                {
                    requestID = await _repository.SaveRequest(_address);
                    requestAddress.requestRefernce = requestID.ToString();
                }
                catch (Exception)
                {
                    _logger.LogInformation("Failed to get RequestID", context);
                    throw;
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

                var client = new RestClient(_config.MelissaDataClientBaseUrl);
                var request = new RestRequest();
                request.AddJsonBody(requestBodyJsonElement);

                var response = client.PostAsync<object>(request);
                var result = response.Result;

                _logger.LogInformation("Request : " + requestBodyJsonElement.ToString());
                _logger.LogInformation("Response : " + result.ToString());


                if (result == null || string.IsNullOrEmpty(result.ToString()))
                {
                    _logger.LogInformation("Response Invalid: " + result);
                }

                JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

                var items = (resultObj["Records"]);
                var lstResponse = items.ToObject<List<StandardAddressResponse>>();

                //Write to database
                var returned = await _repository.SaveResponse(lstResponse, requestID);
                #endregion

                //send response back to Queue to QuoteEngineAPI
                // SEND a request to process response to rabbit mq
                AddressStandardizeResponseEventList addressResponses = new AddressStandardizeResponseEventList();

                foreach (var add in lstResponse)
                {
                    var addressEvent = _mapper.Map<StandardAddressResponse, AddressStandardizeResponseEvent>(add);
                    addressResponses.eventlist.Add(addressEvent);
                }
                //check and wake up downstream APIs if not already awake.
                AwakeDownstreamAPIs(_logger);

                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.AddressResponseQueue));
                await provider.Send<AddressStandardizeResponseEventList>(addressResponses);

                _logger.LogInformation("Address Standardize Event consumed successfully. {0}", returned.ToString());
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical("Unhandled Exception: . message:{0}", ex.Message);
            }
            finally
            {

            }

        }

       

        public static void AwakeDownstreamAPIs(ILogger<AddressEventConsumer> _logger)
        {
            if (lastCallTimeStamp == null)
            {
                lastCallTimeStamp = DateTime.Now;
                callHealthCheckAPIS(_logger);
            }
            // great than 20 min  awaken APIs
            // _logger.LogInformation("Stop Watch Elapsed MS - " + stopWatch.ElapsedMilliseconds);
            // 60*1000 = 60000 ms = 1 min * 20 = 20 minutes.
            if (stopWatch.ElapsedMilliseconds > ((20) * (1000) * (60)))
            {
                lastCallTimeStamp = DateTime.Now;
                stopWatch.Restart();
                callHealthCheckAPIS(_logger);
            }
        }

        static void callHealthCheckAPIS(ILogger<AddressEventConsumer> _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation("Starting call to awaken- " + key + " " + Dependencies[key]);

                    var client = new RestClient(Dependencies[key]);
                    var restRequest = new RestRequest("hc", Method.Get);

                    var restResponse = client.ExecuteAsync(restRequest);
                    var restResult = restResponse.Result;

                    if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        //success waking worked
                        _logger.LogInformation("Success awaken - " + key + " " + Dependencies[key]);
                    }
                    else
                    {
                        _logger.LogInformation("error calling awaken - " + key + " " + Dependencies[key]);
                    }
                }


            }
            catch (Exception e)
            {
               _logger.LogCritical("Error with awaken call ", e.Message.ToString());

            }
        }

    }
}
