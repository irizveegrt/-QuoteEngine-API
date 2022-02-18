using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Repositories;
using Core;
using MassTransit;
using AutoMapper;
using EventBus.Messages.Events;

namespace QuoteEngineAPI.Controllers
{
    [ApiController]
    [Route("Quote")]
    public class QuoteEngineController : ControllerBase
    {
        private readonly ILogger<QuoteEngineController> _logger;
        private readonly QuoteRepository _quoteRepository;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly IMapper _mapper;
        private static int MaxCount=2;
        public QuoteEngineController(QuoteRepository quoteRepository, ILogger<QuoteEngineController> logger
            , IPublishEndpoint publishEndpoint, IMapper mapper)
        {
            _logger = logger;
            _quoteRepository = quoteRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        ////[HttpPost]
        ////async public Task<Int32> Quote(QuoteRequest request)
        ////{
        ////    _logger.LogInformation("request received", request);
        ////    int qId = 77;

        ////    List<AddressStandardizeEvent> AddressEvents = new List<AddressStandardizeEvent>()
        ////    {
        ////         new AddressStandardizeEvent()
        ////                    {
        ////                        RecordID = "93",
        ////                        QuoteID = 86,
        ////                        AddressLine1 = "location.LocationAddress",
        ////                        AddressLine2 = null,
        ////                        City = "location.LocationAddress",
        ////                        State = "location.LocationAddress",
        ////                        PostalCode = "02171"
        ////                    },
        ////          new AddressStandardizeEvent()
        ////                    {
        ////                        RecordID = "92",
        ////                        QuoteID = 86,
        ////                        AddressLine1 = "location.LocationAddress",
        ////                        AddressLine2 = null,
        ////                        City = "location.LocationAddress",
        ////                        State = "location.LocationAddress",
        ////                        PostalCode = "02171"
        ////                    },
        ////                            new AddressStandardizeEvent()
        ////                    {
        ////                        RecordID = "91",
        ////                        QuoteID = 86,
        ////                        AddressLine1 = "location.LocationAddress",
        ////                        AddressLine2 = null,
        ////                        City = "location.LocationAddress",
        ////                        State = "location.LocationAddress",
        ////                        PostalCode = "02171"
        ////                    },
        ////    };



        ////    AddressStandardizeEventList _obj = new AddressStandardizeEventList()
        ////    {
        ////        eventlist = new List<AddressStandardizeEvent>()
        ////    };
        ////    _obj.eventlist = AddressEvents;

        ////    // SEND a request to process address to rabbit mq
        ////    //var eventMessage = _mapper.Map<AddressEventList>(_obj);
        ////    //await _publishEndpoint.Publish<AddressStandardizeEventList>(eventMessage);
        ////    await _publishEndpoint.Publish<AddressStandardizeEventList>(_obj);



        ////    return 9999;
        ////}

        
        [HttpPost]
        async public Task<Int32> Quote(QuoteRequest request)
        {
            _logger.LogInformation("request received", request);
            int qId = -1;
            //SaveQuote in DB
            var result = _quoteRepository.SaveQuoteRequest(request).Result;

            if (request != null && result.Item1 > 0 && result.Item2 != null && result.Item2.Count > 0)
            {

                qId = result.Item1;
                var locations = result.Item2;

                //Queuing
                AddressStandardizeEventList _objPublish = new AddressStandardizeEventList()
                {
                    eventlist = new List<AddressStandardizeEvent>()
                };

                if (request != null && locations != null && locations.Count > 0)
                {
                    var batch = new List<AddressStandardizeEvent>();

                    foreach (var location in locations)
                    {
                        batch.Add(new AddressStandardizeEvent() {
                            RecordID = location.QuoteRequestLocationID.ToString(),
                            QuoteID = qId,
                            AddressLine1 = location.LocationAddress,
                            AddressLine2 = string.Concat(location.LocationAddress, location.BuildingApt, location.FloorSuite),
                            City = location.City,
                            State = location.State,
                            PostalCode = location.ZipCode
                        });

                        if (batch.Count == MaxCount)
                        {
                            // SEND a request to process address to rabbit mq
                            _objPublish.eventlist = batch;
                            await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);

                            batch.Clear();
                        }
                    }

                    //Remaining batch
                    if(batch.Any())
                    {
                        // SEND a request to process address to rabbit mq
                        _objPublish.eventlist = batch;
                        await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);
                    }

                    

                }
            }

            return qId;
        }


        [HttpGet("{quoteId}/status")]
        public String QuoteStatus(Int32 quoteId)
        {
            _logger.LogInformation("status request - received", quoteId);
            return "In progress";
        }

        [HttpGet("{quoteId}")]
        public QuoteResponse QuoteResponse(Int32 quoteId)
        {
            _logger.LogInformation("get quote request - received", quoteId);
            return new QuoteResponse();
        }
    }
}
