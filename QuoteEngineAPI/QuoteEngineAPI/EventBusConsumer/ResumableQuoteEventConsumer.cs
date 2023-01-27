using AutoMapper;
using DomainQE.Models;
using DomainQE.Repositories;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QE.Business.Entities;
using DomainQE.Configuration;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using RestSharp;

namespace QuoteEngineAPI.EventBusConsumer
{ 
    public class ResumableQuoteEventConsumer : IConsumer<ResumableQuoteEventList>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<ResumableQuoteEventConsumer> _logger;
        private readonly QuoteRepository _repository;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private bool highPriority = false;
        // private readonly ServerConfiguration _config;
        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        private readonly ServerConfiguration _config;

        public ResumableQuoteEventConsumer( IMapper mapper, IOptionsMonitor<ServerConfiguration> config, ILogger<ResumableQuoteEventConsumer> logger,
            QuoteRepository repository,
            ISendEndpointProvider sendEndpointProvider
           // IOptionsMonitor<ServerConfiguration> config
            )
        {
           // _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _repository = repository;
            _sendEndpointProvider = sendEndpointProvider;
            _config = config.CurrentValue;
            // _config = config.CurrentValue;
            Dependencies = new Dictionary<string, string>(){
                { "Address_Service", _config.AddressUrl},
            { "Service_Availability_Service", _config.ServiceAvailabilityUrl}
            };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        public async Task Consume(ConsumeContext<ResumableQuoteEventList> context)
        {
            try { 
            _logger.LogInformation("Resumable Quote Event RESPONSE consume started. {0}", context.Message);
            
            //check and wake up downstream APIs if not already awake. - this is case where Queue for addresses is backlogged for 20+ min address API will fall asleep.
            AwakeDownstreamAPIs(_logger);
            var _list = context.Message.eventlist;

            foreach (var e in _list)
            {
               // _logger.LogInformation("event data: {1}", e.QuoteID);

                string quoteRequestID = e.QuoteID;

                //1. Get LocationQuotes
                var quoteServicableDbContext = _repository.GetQuoteService(Convert.ToInt32(quoteRequestID)).Result.ToList();

                //2.1 Add Filter to get DIA
                #region DIA Process
                var quoteServicableDbContext_DIA = quoteServicableDbContext
                    .Where(p => p.product.ProductType.ToUpper() == "DIA" 
                    && (p.product.QuoteLocationProductStatus == "PendingRFQ" || p.product.QuoteLocationProductStatus == "RFQUnavailable"))
                    .ToList();

                foreach (var item_DIA in quoteServicableDbContext_DIA)
                {
                    //3. Publish

                    ServiceAvailabilityDIARequestEvent _objPublishDIA = new ServiceAvailabilityDIARequestEvent()
                    {
                        QuoteRequesttId = item_DIA.QuoteRequestID,
                        QuoteRequestLocationId = item_DIA.location.QuoteRequestLocationID,
                        QuoteRequestLocationProductId = item_DIA.product.QuoteRequestLocationProductId,
                        QuoteBusinessUnit = item_DIA.QuoteBusinessUnit,
                        productFamily = item_DIA.product.ProductFamily,
                        ProductType = item_DIA.product.ProductType,
                        AccessType = item_DIA.product.AccessType,
                        SpeedInMbps = item_DIA.product.DisplaySpeed,

                        _msDiaRquest = new MSRequest()
                        {
                            customerInfo = new customerInfo()
                            {
                                company = item_DIA.customerInfo.company,
                                contact = item_DIA.customerInfo.contact,
                                email = item_DIA.customerInfo.email,
                                phone = item_DIA.customerInfo.phone
                            },
                            locations = new List<LocationService> { new LocationService()
                           {
                               location_name=item_DIA.location.location_name,
                               npanxx=item_DIA.location.npanxx == null ? "" : item_DIA.location.npanxx.Substring(0, 6),
                               street=item_DIA.location.street,
                               city= item_DIA.location.city,
                               state=item_DIA.location.state,
                               zip=item_DIA.location.zip
                           } },

                            terms = item_DIA.product.Term
                        }
                    };
                    var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.DIAResumableQueue));
                    await provider.Send<ServiceAvailabilityDIARequestEvent>(_objPublishDIA);

                    //await _repository.UpdateQuoteStatus(item_DIA.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                }
                #endregion
            }
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical("Unhandled Exception: . message:{0}", ex.Message);
            }
        }

        public static void AwakeDownstreamAPIs(ILogger<ResumableQuoteEventConsumer> _logger)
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

        static void callHealthCheckAPIS(ILogger<ResumableQuoteEventConsumer> _logger)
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
