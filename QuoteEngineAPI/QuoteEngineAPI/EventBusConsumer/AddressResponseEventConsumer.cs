using AutoMapper;
using DomainQE.Models;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using QE.Business.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QuoteEngineAPI.EventBusConsumer
{ 
    public class AddressResponseEventConsumer : IConsumer<AddressStandardizeResponseEventList>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<AddressResponseEventConsumer> _logger;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly QuoteRepository _repository;
       // private readonly ServerConfiguration _config;

        public AddressResponseEventConsumer( IMapper mapper, ILogger<AddressResponseEventConsumer> logger,
            QuoteRepository repository,
              IPublishEndpoint publishEndpoint
           // IOptionsMonitor<ServerConfiguration> config
            )
        {
           // _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
            _repository = repository;
           // _config = config.CurrentValue;

        }

        public async Task Consume(ConsumeContext<AddressStandardizeResponseEventList> context)
        {
            _logger.LogInformation("Address Standardize Event RESPONSE consume started. {0}", context.Message);
            int quoteRequestID;
            var _list = context.Message.eventlist;

            foreach (var e in _list)
            {
                _logger.LogInformation("event data: {1}, {2}, {0}", e.AddressLine1, e.RecordID, e.Results);

                //1. Get LocationQuotes
                var quoteServicableDbContext = _repository.GetQuoteServiceByLocation(Convert.ToInt32(e.RecordID)).Result.ToList();
                quoteRequestID = quoteServicableDbContext[0].QuoteRequestID;
                // get products for quote - 
                // SKIP ae09 ERROR OTHERWISE IT IS AN ERROR.
                var isSuccess = e.Results.Contains("AS") ? true : false;

                // TODO: refactor so that it works with groups of products/quotes batching for status updates. assumes just 1 quote/product/location.
                await _repository.UpdateQuoteStatus(quoteRequestID, QuoteLevelStatus.AddressStdComplete.ToString());

                //Update all product with same location
                foreach(var item in quoteServicableDbContext)
                {
                    await _repository.UpdateQuoteDetailStatus(item.product.QuoteRequestLocationProductId,
                   isSuccess ? QuoteDetailStatus.AddressStdSuccess.ToString() : QuoteDetailStatus.AddressStdError.ToString());
                }

                //if (quoteServicableDbContext == null || quoteServicableDbContext.Count() == 0)
                //    return NotFound();
                if (!isSuccess)
                {
                    var returnResponseEventData = new ServiceAvailabilityDIAResponseEvent()
                    {
                        QuoteRequestId = quoteRequestID
                    };
                    await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnResponseEventData);
                }
                else if (isSuccess)
                {
                    //2.1 Add Filter to get DIA
                    #region DIA Process
                    var quoteServicableDbContext_DIA = quoteServicableDbContext
                        .Where(p => p.product.ProductType.ToUpper() == "DIA" || p.product.ProductType.ToUpper() == "GSE")
                        .ToList<QuoteServicableDB>();

                    foreach (var item_DIA in quoteServicableDbContext_DIA)
                    {
                        ServiceAvailabilityDIARequestEvent _objPublishDIA = new ServiceAvailabilityDIARequestEvent()
                        {
                            QuoteRequesttId = item_DIA.QuoteRequestID,
                            QuoteRequestLocationId = item_DIA.location.QuoteRequestLocationID,
                            QuoteRequestLocationProductId = item_DIA.product.QuoteRequestLocationProductId,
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

                                productType = item_DIA.product.ProductType == "DIA" ? "Internet": item_DIA.product.ProductType,
                                terms = item_DIA.product.Term,
                                config = GetConfigString(item_DIA.product.ProductFamily, item_DIA.product.ProductType, item_DIA.product.AccessType, item_DIA.product.DownloadCircuitSpeedinMbps)
                            }
                        };

                        //3. Publish
                        await _publishEndpoint.Publish<ServiceAvailabilityDIARequestEvent>(_objPublishDIA);
                        await _repository.UpdateQuoteStatus(item_DIA.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                    }
                    #endregion

                    //2.2 Add Filter to get Broadband
                    #region Broadband Process
                    var quoteServicableDbContext_BB = quoteServicableDbContext.Where(p => p.product.ProductFamily.ToUpper() == "BROADBAND")
                        //.Select(l => new QuoteServicableDB
                        //{
                        //    QuoteRequestID = l.QuoteRequestID,
                        //    customerInfo = l.customerInfo,
                        //    location = l.location
                        //}).Distinct()
                        .ToList<QuoteServicableDB>();

                    if (quoteServicableDbContext_BB != null && quoteServicableDbContext_BB.Count >= 1)
                    {
                        var item_BB = quoteServicableDbContext_BB.FirstOrDefault();

                        var _objPublishBB = new ConnectedToFiberBroadbandEvent()
                        {
                            QuoteRequestLocationId = item_BB.location.QuoteRequestLocationID,

                            QuoteRequestId = item_BB.QuoteRequestID,

                            QuoteRequestLocationProductIds = new List<int>(),
                            Locations = 
                                        new ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location()
                                        {
                                            City = item_BB.location.city,
                                            State = item_BB.location.state,
                                            Street = item_BB.location.street,
                                            Zip = item_BB.location.zip
                                        }
                        };

                        foreach (var item in quoteServicableDbContext_BB)
                        {
                            _objPublishBB.QuoteRequestLocationProductIds.Add(item.product.QuoteRequestLocationProductId);
                        }

                        //Now Publish to bb-Queue  : Single Location but contains quoteLocationProductId for later use
                        await _publishEndpoint.Publish<ConnectedToFiberBroadbandEvent>(_objPublishBB);
                        await _repository.UpdateQuoteStatus(item_BB.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                    }
                    #endregion

                }
            }

            _logger.LogInformation("Address Standardize Event consumed successfully. size:{0}", _list.Count);
        }

        /// <summary>
        /// config: (FPA/productType/Access Type/Speed/Surcharge/Router)
        /// </summary>
        /// <returns></returns>
        private string GetConfigString(string productFamily, string productType, string productAccess, string speed)
        {
            //For productFamily.Equals("Access", StringComparison.OrdinalIgnoreCase)
            if (productType.Equals("DIA", StringComparison.OrdinalIgnoreCase))
            {
                string config = "FPA/INT/{0}/{1}/N/N";
                var ispeed = Convert.ToDouble(speed);
                config = (productAccess == "T1") ? string.Format(config, "DS1", ispeed)
                    : (productAccess == "ANY") ? string.Format(config, "ANY", ispeed)
                    : (productAccess == "EOC") ? string.Format(config, "EOC", ispeed)
                    : (productAccess == "FW") ? string.Format(config, "EOFW", ispeed)
                    : (productAccess == "FE" || productAccess == "FE TAIL") ? string.Format(config, "FASTE", ispeed)
                    : (productAccess == "GE" || productAccess == "GE TAIL") ? string.Format(config, "GIGE", ispeed)
                    //: (productAccess == "na") ? string.Format(config, "FIBPLS", ispeed)
                    : string.Empty;

                return config;

            }
            else if (productType.Equals("GSE", StringComparison.OrdinalIgnoreCase))
            {
                string config = "FPA/GSE/{0}/{1}";
                var ispeed = Convert.ToDouble(speed);
                config = 
                     (productAccess == "ANY") ? string.Format(config, "ANY", ispeed)
                    : (productAccess == "FE" || productAccess == "FE TAIL") ? string.Format(config, "FASTE", ispeed)
                    : (productAccess == "GE" || productAccess == "GE TAIL") ? string.Format(config, "GIGE", ispeed)
                    : string.Empty;

                return config;

            }
            else if (productType.Equals("PIP", StringComparison.OrdinalIgnoreCase)) //todo pip
            {
                string config = "FPA/PIP/{0}/{1}";
                var ispeed = Convert.ToDouble(speed);
                config =
                     (productAccess == "ANY") ? string.Format(config, "ANY", ispeed)
                    : (productAccess == "FE" || productAccess == "FE TAIL") ? string.Format(config, "FASTE", ispeed)
                    : (productAccess == "GE" || productAccess == "GE TAIL") ? string.Format(config, "GIGE", ispeed)
                    : string.Empty;

                return config;

            }
            return string.Empty;
        }



    }


}
