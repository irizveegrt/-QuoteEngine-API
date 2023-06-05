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
using System.Collections;

namespace QuoteEngineAPI.EventBusConsumer
{
    public class AddressResponseEventConsumer : IConsumer<AddressStandardizeResponseEventList>
    {
        //private readonly IMediator _mediator;
        private readonly IMapper _mapper;
        private readonly ILogger<AddressResponseEventConsumer> _logger;
        private readonly QuoteRepository _repository;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private static bool highPriority = false;
        // private readonly ServerConfiguration _config;
        private static Stopwatch stopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        private readonly ServerConfiguration _config;

        public AddressResponseEventConsumer(IMapper mapper, IOptionsMonitor<ServerConfiguration> config, ILogger<AddressResponseEventConsumer> logger,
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

        public async Task Consume(ConsumeContext<AddressStandardizeResponseEventList> context)
        {
            try
            {


                _logger.LogInformation("Address Standardize Event RESPONSE consume started. {0}", context.Message);

                //check and wake up downstream APIs if not already awake. - this is case where Queue for addresses is backlogged for 20+ min address API will fall asleep.
                AwakeDownstreamAPIs(_logger);

                int quoteRequestID;
                bool isCanada = false;
                var _list = context.Message.eventlist;
                List<string> canadaStates = new List<string>(new string[] { "BC", "ON", "QC", "SK", "NL", "PE", "NS", "NB", "MB", "AB", "YT", "NT", "NU" });

                foreach (var e in _list)
                {
                    _logger.LogInformation("event data: {1}, {2}, {0}", e.AddressLine1, e.RecordID, e.Results);

                    //1. Get LocationQuotes
                    var quoteServicableDbContext = _repository.GetQuoteServiceByLocation(Convert.ToInt32(e.RecordID)).Result.ToList();
                    quoteRequestID = quoteServicableDbContext[0].QuoteRequestID;


                    // get products for quote - 
                    // SKIP ae09 ERROR OTHERWISE IT IS AN ERROR.
                    var isSuccess = e.Results.Contains("AS") || e.Results.Contains("AE02") || e.Results.Contains("AE10") ? true : false;

                    // TODO: refactor so that it works with groups of products/quotes batching for status updates. assumes just 1 quote/product/location.
                    await _repository.UpdateQuoteStatus(quoteRequestID, QuoteLevelStatus.AddressStdComplete.ToString());


                    //Update all product with same location
                    foreach (var item in quoteServicableDbContext)
                    {
                        if (item.product.ProductType.ToUpper() == "EQUIPMENT" || item.product.ProductType.ToUpper() == "GUARDIAN"
                             || item.product.ProductType.ToUpper() == "EPIK" || item.product.ProductType.ToUpper() == "POTS" ||
                             (!string.IsNullOrEmpty(item.product.ProductFamily) && item.product.ProductFamily.ToUpper() == "VOIP")
                             || item.product.ProductType.ToUpper() == "MOBILITY")
                        {
                            isSuccess = true;// : Always for mentioned products
                        }

                        if (e.PostalCode.Any(x => char.IsLetter(x)) || canadaStates.Where(x => x.Contains(e.State)).Any())
                        {
                            await _repository.UpdateQuoteDetailStatus(item.product.QuoteRequestLocationProductId, QuoteDetailStatus.LocationOutsideUSA.ToString());
                            isCanada = true;
                            isSuccess = false;
                        }
                        else
                        {
                            await _repository.UpdateQuoteDetailStatus(item.product.QuoteRequestLocationProductId,
                            isSuccess ? QuoteDetailStatus.AddressStdSuccess.ToString() : QuoteDetailStatus.AddressStdError.ToString());
                            isCanada = false;

                        }
                    }

                    //Determine if High Priority
                    //if (_list.Count < 25)
                    {
                        //highPriority = true;

                    }

                    //if (quoteServicableDbContext == null || quoteServicableDbContext.Count() == 0)
                    //    return NotFound();
                    // IF THERE IS ERROR / NOTHING TO PROCESS WE PUSH TO A3 by creating a DIA response event that is "empty"
                    if (!isSuccess || isCanada)
                    {
                        var returnResponseEventData = new ServiceAvailabilityDIAResponseEvent()
                        {
                            QuoteRequestId = quoteRequestID
                        };
                        if (isCanada) await _repository.UpdateQuoteStatus(quoteRequestID, QuoteLevelStatus.ManualReviewNeeded.ToString());
                        var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseDIAQueue));
                        await provider.Send<ServiceAvailabilityDIAResponseEvent>(returnResponseEventData);
                    }
                    else if (isSuccess)
                    {

                        //2.1 Add Filter to get DIA
                        #region DIA Process
                        var quoteServicableDbContext_DIA = quoteServicableDbContext
                            .Where(p => p.product.ProductType.ToUpper() == "DIA" || p.product.ProductType.ToUpper() == "GSE" || p.product.ProductType.ToUpper() == "PIP")
                            .ToList<QuoteServicableDB>();

                        foreach (var item_DIA in quoteServicableDbContext_DIA)
                        {
                            highPriority = !highPriority;
                            if (item_DIA.product.AccessType.ToUpper() == "GE")
                            {
                                double currentSpeed;
                                double limitSpeed = 100;
                                var invalid_speed = false;
                                if (double.TryParse(item_DIA.product.DownloadCircuitSpeedinMbps, out currentSpeed))
                                {
                                    invalid_speed = currentSpeed < limitSpeed;
                                }
                                if (invalid_speed)
                                {
                                    // set status to invalid input and SKIP this item
                                    await _repository.UpdateQuoteDetailStatus(item_DIA.product.QuoteRequestLocationProductId, QuoteDetailStatus.MasterStreamInvalidInput.ToString());

                                    // update quote Status - and send through to Queue.
                                    var returnResponseEventData = new ServiceAvailabilityDIAResponseEvent()
                                    {
                                        QuoteRequestId = quoteRequestID
                                    };
                                    var providerGeneric = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseDIAQueue));
                                    await providerGeneric.Send<ServiceAvailabilityDIAResponseEvent>(returnResponseEventData);

                                    continue;
                                }
                            }

                            //3. Publish
                            if (highPriority)
                            {

                                ServiceAvailabilityDIARequestHPEvent _objPublishDIA = new ServiceAvailabilityDIARequestHPEvent()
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
                                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceDIAHPQueue));
                                await provider.Send<ServiceAvailabilityDIARequestHPEvent>(_objPublishDIA);
                            }
                            else
                            {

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
                                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceDIAQueue));
                                await provider.Send<ServiceAvailabilityDIARequestEvent>(_objPublishDIA);
                            }
                            await _repository.UpdateQuoteStatus(item_DIA.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                        }


                        #endregion

                        //2.2 Add Filter to get Broadband
                        #region Broadband Process
                        var quoteServicableDbContext_BB = quoteServicableDbContext.Where(p => p.product.ProductType.ToUpper() == "BROADBAND")
                            .ToList<QuoteServicableDB>();

                        if (quoteServicableDbContext_BB != null && quoteServicableDbContext_BB.Count >= 1)
                        {
                            var item_BB = quoteServicableDbContext_BB.FirstOrDefault();

                            //Creating both hp and non hp object
                             var _objPublishBBHP = new ConnectedToFiberBroadbandHPEvent()
                                {
                                    QuoteRequestLocationId = item_BB.location.QuoteRequestLocationID,

                                    QuoteRequestId = item_BB.QuoteRequestID,
                                    QuoteBusinessUnit = item_BB.QuoteBusinessUnit,
                                    QuoteRequestLocationProductIds = new List<int>(),
                                    Locations =
                                            new NetworkIntelligenceApiV6Location()
                                            {
                                                City = item_BB.location.city,
                                                State = item_BB.location.state,
                                                Street = item_BB.location.street,
                                                Zip = item_BB.location.zip,
                                                Bandwidth_needed = item_BB.product.UploadCircuitSpeedinMbps ?? "",
                                                IPQty = item_BB.product.IpQuantity ?? ""
                                            },
                                };
                            var _objPublishBB = new ConnectedToFiberBroadbandEvent()
                            {
                                QuoteRequestLocationId = item_BB.location.QuoteRequestLocationID,

                                QuoteRequestId = item_BB.QuoteRequestID,
                                QuoteBusinessUnit = item_BB.QuoteBusinessUnit,
                                QuoteRequestLocationProductIds = new List<int>(),
                                Locations =
                                            new NetworkIntelligenceApiV6Location()
                                            {
                                                City = item_BB.location.city,
                                                State = item_BB.location.state,
                                                Street = item_BB.location.street,
                                                Zip = item_BB.location.zip,
                                                Bandwidth_needed = item_BB.product.UploadCircuitSpeedinMbps ?? "",
                                                IPQty = item_BB.product.IpQuantity ?? ""
                                            }
                            };
                            //Add BB products to lovation
                            foreach (var item in quoteServicableDbContext_BB)
                            {
                                _objPublishBBHP.QuoteRequestLocationProductIds.Add(item.product.QuoteRequestLocationProductId);
                                _objPublishBB.QuoteRequestLocationProductIds.Add(item.product.QuoteRequestLocationProductId);
                            }

                            //Now Publish to bb-Queue  : Single Location but contains quoteLocationProductId(s) for later use
                            highPriority = !highPriority;
                            if (highPriority)
                            {
                                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceBBHPQueue));
                                await provider.Send<ConnectedToFiberBroadbandHPEvent>(_objPublishBB);
                            }
                            else
                            {
                                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceBBQueue));
                                await provider.Send<ConnectedToFiberBroadbandEvent>(_objPublishBB);
                            }


                            await _repository.UpdateQuoteStatus(item_BB.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                        }
                        #endregion

                        //2.3 Add Filter for Equipment and Grid, GUARDIAN and EPIK
                        #region Access Equipment

                        var quoteServicableDbContext_Equp = quoteServicableDbContext
                                .Where(p => p.product.ProductType.ToUpper() == "EQUIPMENT"
                                            || p.product.ProductType.ToUpper() == "GUARDIAN" || p.product.ProductType.ToUpper() == "EPIK")
                                .ToList<QuoteServicableDB>();

                        foreach (var item in quoteServicableDbContext_Equp)


                        {
                            ServiceAvailabilityRequestEvent _objPublish = new()
                            {
                                QuoteRequestId = item.QuoteRequestID,
                                QuoteRequestLocationId = item.location.QuoteRequestLocationID,
                                QuoteRequestLocationProductId = item.product.QuoteRequestLocationProductId,
                                QuoteBusinessUnit = item.QuoteBusinessUnit,
                                Product = item.product

                            };
                            //Now Publish
                            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceEqupimentQueue));
                            await provider.Send<ServiceAvailabilityRequestEvent>(_objPublish);
                            await _repository.UpdateQuoteStatus(item.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                        }

                        #endregion

                        //2.4 Add Filter to get POTS Standalone
                        #region POTS Process
                        var quoteServicableDbContext_POTS = quoteServicableDbContext.Where(p => p.product.ProductType.ToUpper() == "POTS")
                            .ToList<QuoteServicableDB>();

                        if (quoteServicableDbContext_POTS != null && quoteServicableDbContext_POTS.Count >= 1)


                        {
                            foreach (var item_POTS in quoteServicableDbContext_POTS)

                            {


                                ServiceAvailabilityPOTSRequestEvent _objPublishPOTS = new ServiceAvailabilityPOTSRequestEvent()
                                {
                                    QuoteRequestLocationId = item_POTS.location.QuoteRequestLocationID,

                                    QuoteRequestId = item_POTS.QuoteRequestID,
                                    QuoteBusinessUnit = item_POTS.QuoteBusinessUnit,
                                    QuoteRequestLocationProductId = item_POTS.product.QuoteRequestLocationProductId,
                                    QuoteLocationState = item_POTS.location.state,
                                    QuoteRequestLocationPhoneNumber = item_POTS.location.npanxx,
                                    productFamily = item_POTS.product.ProductFamily,
                                    ProductType = item_POTS.product.ProductType,
                                    productDescription = item_POTS.product.ProductDesc,
                                    term = item_POTS.product.Term,
                                    vendor = item_POTS.product.ProductVendor
                                };
                                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServicePOTSQueue));
                                await provider.Send<ServiceAvailabilityPOTSRequestEvent>(_objPublishPOTS);
                                await _repository.UpdateQuoteStatus(item_POTS.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                            }
                        }
                        #endregion

                        //2.5 Add Filter to get GRID Standalone
                        #region GRID standalone Process
                        var quoteServicableDbContext_GRID = quoteServicableDbContext.Where(p => p.product.ProductType.ToUpper() == "GRID")
                            .ToList<QuoteServicableDB>();

                        if (quoteServicableDbContext_GRID != null && quoteServicableDbContext_GRID.Count >= 1)
                        {
                            var item_GRID = quoteServicableDbContext_GRID.FirstOrDefault();



                            //Now Publish to grid-Queue  : Single Location but contains quoteLocationProductId for later use
                            var _objPublishGRID = new ConnectedToFiberBroadbandEvent()
                            {
                                QuoteRequestLocationId = item_GRID.location.QuoteRequestLocationID,

                                QuoteRequestId = item_GRID.QuoteRequestID,
                                QuoteBusinessUnit = item_GRID.QuoteBusinessUnit,
                                QuoteRequestLocationProductIds = new List<int>(),
                                Locations =
                                        new NetworkIntelligenceApiV6Location()
                                        {
                                            City = item_GRID.location.city,
                                            State = item_GRID.location.state,
                                            Street = item_GRID.location.street,
                                            Zip = item_GRID.location.zip,
                                            Bandwidth_needed = item_GRID.product.UploadCircuitSpeedinMbps ?? "",
                                            IPQty = item_GRID.product.IpQuantity ?? ""
                                        }
                            };

                            foreach (var item in quoteServicableDbContext_GRID)
                            {
                                _objPublishGRID.QuoteRequestLocationProductIds.Add(item.product.QuoteRequestLocationProductId);
                            }
                            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceGridQueue));
                            await provider.Send<ConnectedToFiberBroadbandEvent>(_objPublishGRID);



                            await _repository.UpdateQuoteStatus(item_GRID.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                        }
                        #endregion

                        //2.6 Add Filter to get Voip - Epots
                        #region VOIP - ePOTS Process
                        var quoteServicableDbContext_voip = quoteServicableDbContext.Where(p => !string.IsNullOrEmpty(p.product.ProductFamily) && p.product.ProductFamily.ToUpper() == "VOIP")
                            .ToList<QuoteServicableDB>();

                        if (quoteServicableDbContext_voip != null && quoteServicableDbContext_voip.Count >= 1)
                        {
                            foreach (var item in quoteServicableDbContext_voip)
                            {
                                ServiceAvailabilityRequestEvent _objPublishVOIP = new()
                                {
                                    QuoteRequestId = item.QuoteRequestID,
                                    QuoteBusinessUnit = item.QuoteBusinessUnit,
                                    QuoteRequestLocationId = item.location.QuoteRequestLocationID,
                                    QuoteRequestLocationProductId = item.product.QuoteRequestLocationProductId,

                                    Product = item.product

                                };
                                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceVoipQueue));
                                await provider.Send<ServiceAvailabilityRequestEvent>(_objPublishVOIP);
                                await _repository.UpdateQuoteStatus(item.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                            }
                        }
                        #endregion

                        //2.7 Add Filter to get Mobility Standalone
                        #region Mobility Process
                        var quoteServicableDbContext_Mobility = quoteServicableDbContext.Where(p => p.product.ProductType.ToUpper() == "MOBILITY")
                            .ToList<QuoteServicableDB>();

                        if (quoteServicableDbContext_Mobility != null && quoteServicableDbContext_Mobility.Count >= 1)
                        {
                            foreach (var item in quoteServicableDbContext_Mobility)
                            {

                                ServiceAvailabilityRequestEvent _objPublishMobility = new()
                                {
                                    QuoteRequestId = item.QuoteRequestID,
                                    QuoteBusinessUnit = item.QuoteBusinessUnit,
                                    QuoteRequestLocationId = item.location.QuoteRequestLocationID,
                                    QuoteRequestLocationProductId = item.product.QuoteRequestLocationProductId,

                                    Product = item.product

                                };

                                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceMobilityQueue));
                                await provider.Send<ServiceAvailabilityRequestEvent>(_objPublishMobility);
                                await _repository.UpdateQuoteStatus(item.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                            }
                        }
                        #endregion

                        //2.8 Add Filter to get VOC Standalone
                        #region VOC standalone Process
                        var quoteServicableDbContext_VOC = quoteServicableDbContext.Where(p => p.product.ProductType.ToUpper() == "VOC")
                            .ToList<QuoteServicableDB>();

                        if (quoteServicableDbContext_VOC != null && quoteServicableDbContext_VOC.Count >= 1)
                        {
                            var item_VOC = quoteServicableDbContext_VOC.FirstOrDefault();

                            //Now Publish to grid-Queue  : Single Location but contains quoteLocationProductId for later use
                            var _objPublishVOC = new ConnectedToFiberBroadbandEvent()
                            {
                                QuoteRequestLocationId = item_VOC.location.QuoteRequestLocationID,

                                QuoteRequestId = item_VOC.QuoteRequestID,
                                QuoteBusinessUnit = item_VOC.QuoteBusinessUnit,
                                QuoteRequestLocationProductIds = new List<int>(),
                                Locations =
                                        new NetworkIntelligenceApiV6Location()
                                        {
                                            City = item_VOC.location.city,
                                            State = item_VOC.location.state,
                                            Street = item_VOC.location.street,
                                            Zip = item_VOC.location.zip,
                                            Bandwidth_needed = item_VOC.product.UploadCircuitSpeedinMbps ?? "",
                                            IPQty = item_VOC.product.IpQuantity ?? ""
                                        }
                            };

                            foreach (var item in quoteServicableDbContext_VOC)
                            {
                                _objPublishVOC.QuoteRequestLocationProductIds.Add(item.product.QuoteRequestLocationProductId);
                            }
                            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceVOCQueue));
                            await provider.Send<ConnectedToFiberBroadbandEvent>(_objPublishVOC);



                            await _repository.UpdateQuoteStatus(item_VOC.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                        }
                        #endregion

                        //2.9 Edgeboot
                        #region Edgoeboot process
                        var quoteServicableDbContext_Edgeboot = quoteServicableDbContext.Where(p => p.product.ProductType.ToUpper() == "EDGEBOOT")
                            .ToList<QuoteServicableDB>();

                        if (quoteServicableDbContext_Edgeboot != null && quoteServicableDbContext_Edgeboot.Count >= 1)
                        {
                            foreach (var item in quoteServicableDbContext_Edgeboot)
                            {

                                ServiceAvailabilityRequestEvent _objPublishEdgeboot = new()
                                {
                                    QuoteRequestId = item.QuoteRequestID,
                                    QuoteBusinessUnit = item.QuoteBusinessUnit,
                                    QuoteRequestLocationId = item.location.QuoteRequestLocationID,
                                    QuoteRequestLocationProductId = item.product.QuoteRequestLocationProductId,

                                    Product = item.product

                                };

                                var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.EdgeBootQueue));
                                await provider.Send<ServiceAvailabilityRequestEvent>(_objPublishEdgeboot);
                                await _repository.UpdateQuoteStatus(item.QuoteRequestID, QuoteLevelStatus.PendingPrequalification.ToString());
                            }
                        }
                            #endregion
                        }
                }
                _logger.LogInformation("Address Standardize Event consumed successfully. size:{0}", _list.Count);
            }
            catch(Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical("Unhandled Exception: . message:{0}", ex.Message);
            }
        }

        public static void AwakeDownstreamAPIs(ILogger<AddressResponseEventConsumer> _logger)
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

        static void callHealthCheckAPIS(ILogger<AddressResponseEventConsumer> _logger)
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
