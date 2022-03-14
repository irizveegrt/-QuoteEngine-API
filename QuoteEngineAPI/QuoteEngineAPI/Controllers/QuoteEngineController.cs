using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Core;
using MassTransit;
using AutoMapper;
using EventBus.Messages.Events;
using Microsoft.AspNetCore.Http;
using QE.Business.Entities;
using DomainQE.Repositories;
using DomainQE.Models;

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
        private static int MaxCount = 100;
        public QuoteEngineController(QuoteRepository quoteRepository, ILogger<QuoteEngineController> logger
            , IPublishEndpoint publishEndpoint, IMapper mapper)
        {
            _logger = logger;
            _quoteRepository = quoteRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        [HttpPost]
        async public Task<IActionResult> Quote(QuoteRequest request)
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
                try
                {


                    var batch = new List<AddressStandardizeEvent>();

                    foreach (var location in locations)
                    {
                        batch.Add(new AddressStandardizeEvent()
                        {
                            RecordID = location.QuoteRequestLocationID.ToString(),
                            //QuoteID = qId,
                            AddressLine1 = location.LocationAddress,
                            AddressLine2 = string.Concat(location.BuildingApt, location.FloorSuite),
                            City = location.City,
                            State = location.State,
                            PostalCode = location.ZipCode
                        });

                        if (batch.Count == MaxCount)
                        {
                            // SEND a request to process address to rabbit mq
                            AddressStandardizeEventList _objPublish = new AddressStandardizeEventList()
                            {
                                eventlist = new List<AddressStandardizeEvent>()
                            };
                            _objPublish.eventlist = batch;
                            await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);

                            batch.Clear();
                        }
                    }

                    //Remaining batch
                    if (batch.Any())
                    {
                        // SEND a request to process address to rabbit mq
                        AddressStandardizeEventList _objPublish = new AddressStandardizeEventList()
                        {
                            eventlist = new List<AddressStandardizeEvent>()
                        };
                        _objPublish.eventlist = batch;
                        await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);
                    }


                    return Ok(qId);
                }
                catch (Exception ex)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

                }

            }


            return BadRequest();
        }

        [HttpPost("/Quote/Service")]
        async public Task<IActionResult> QuoteServiceAvailability_DIA(Int32 quoteId)
        {
            _logger.LogInformation("Quote for Prequal request - received", quoteId);

            //Get LocationQuotes
            var quoteServicableDbContext =  _quoteRepository.GetQuoteService(quoteId).Result.ToList();
            if(quoteServicableDbContext == null || quoteServicableDbContext.Count() == 0)
                return NotFound();

            //DIA Mapped : quoteServicableDbContext to MSRequest 
            // var _msRequests = _mapper.Map<List<QuoteServicableDB>, List<MSDIARequest>>(quoteServicableDbContext.ToList());
            //Add Filter to get DIA
            var quoteServicableDbContext_DIA = quoteServicableDbContext.Where(p => p.product.ProductType == "DIA").ToList<QuoteServicableDB>();
            foreach (var item_DIA in quoteServicableDbContext_DIA)
            {
                QuoteLocationProductEvent _objPublish = new QuoteLocationProductEvent()
                {
                    QuoteRequestLocationID = item_DIA.product.QuoteRequestLocationProductId,
                    _msDiaRquest = new MSRequest()
                    {
                        customerInfo = new customerInfo() { 
                            company =item_DIA.customerInfo.company,
                            contact= item_DIA.customerInfo.contact,
                            email=item_DIA.customerInfo.email,
                            phone = item_DIA.customerInfo.phone
                        },
                        locations = new List<LocationService> { new LocationService()
                           {
                               location_name=item_DIA.location.location_name,
                               npanxx=item_DIA.location.npanxx.Substring(0, 6),
                               street=item_DIA.location.street,
                               city= item_DIA.location.city,
                               state=item_DIA.location.state,
                               zip=item_DIA.location.zip
                           } },

                        productType =  "Internet",//item_DIA.product.ProductType ==DIA
                        terms = item_DIA.product.Term,
                        config = GetConfigString(item_DIA.product.ProductFamily, item_DIA.product.ProductType, item_DIA.product.AccessType, item_DIA.product.CircuitSpeed)

                    }
            };
               
                await _publishEndpoint.Publish<QuoteLocationProductEvent>(_objPublish);

            } //end for
            
            return Ok();
         
            
        }

        /// <summary>
        /// config: (FPA/productType/Access Type/Speed/Surcharge/Router)
        /// </summary>
        /// <returns></returns>
        private string GetConfigString(string productFamily, string productType, string productAccess, string speed)
        {
            if (productFamily.Equals("Access",StringComparison.OrdinalIgnoreCase) && productType.Equals("DIA",StringComparison.OrdinalIgnoreCase))
            {
                string config = "FPA/INT/{0}/{1}/N/N";
                var ispeed = Convert.ToDouble(speed);
                config = (productAccess == "T1") ? string.Format(config, "DS1", ispeed)
                    : (productAccess == "ANY") ? string.Format(config, "ANY", ispeed)
                    : (productAccess == "EOC") ? string.Format(config, "EOC", ispeed)
                    : (productAccess == "FW") ? string.Format(config, "EOFW", ispeed)
                    : (productAccess == "FE") ? string.Format(config, "FASTE", ispeed)
                    : (productAccess == "GE") ? string.Format(config, "GIGE", ispeed)
                    : (productAccess == "na") ? string.Format(config, "FIBPLS", ispeed)
                    : string.Empty;


                return config;

            }
            return string.Empty;
        }



        [HttpGet("{quoteId}/status")]
        public String QuoteStatus(Int32 quoteId)
        {
            _logger.LogInformation("status request - received", quoteId);
            return "In progress";
        }

        //[HttpGet("{quoteId}")]
        //public QuoteResponse QuoteResponse(Int32 quoteId)
        //{
        //    _logger.LogInformation("get quote request - received", quoteId);
        //    return new QuoteResponse();
        //}
    }
}
