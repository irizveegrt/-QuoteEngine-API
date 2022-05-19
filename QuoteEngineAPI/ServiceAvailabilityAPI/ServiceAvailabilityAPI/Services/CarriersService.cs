using Domain.Configuration;
using EbondedCarrier.Services;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Services
{
    public class CarriersService
    {
        #region Fields
        private readonly ILogger _logger;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly EbondedCarrierService _ebondedCarrierService;
        private readonly QuoteRepository _quoteRepository;
        private readonly PimService _pimService;
        #endregion

        public CarriersService(ILogger<CarriersService> logger, IOptionsMonitor<ServerConfiguration> config,
            EbondedCarrierService ebondedCarrierService, PimService pimService,
            QuoteRepository quoteRepository,
            IPublishEndpoint publishEndpoint)
        {
            _logger = logger; _config = config.CurrentValue;
            _ebondedCarrierService = ebondedCarrierService;
            _quoteRepository = quoteRepository;
            _pimService = pimService;
            _publishEndpoint = publishEndpoint; 
        }

        public async Task<bool> QueryEbondedVendors(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            _logger.LogInformation("EbondedCarrierService for QuoteLocationID: ", ebondedCarrierEvent.QuoteRequestLocationId);
            

            var VendorMapping = await _quoteRepository.GetBroadbandVendorsByLocation(ebondedCarrierEvent.QuoteRequestLocationId);
            foreach (var vendor in VendorMapping)
            {
                int productId = vendor.QuoteRequestLocationProductId;

                switch (vendor.GraniteVendor)
                {
                    case "COMCAST":
                        var cc_result = await _ebondedCarrierService.QueryComcastPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume  Comcast call was  SUCCESS result: {0} ", cc_result.Status);
                            var _pimResponse = await _pimService.QueryPIMApiForBB(productId);
                            if(_pimResponse!=null && _pimResponse.data!=null)
                            {
                                //Call CMS for COST update
                            }
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Comcast Failed");
                        }

                        break;
                    case "VERIZON":
                        cc_result = await _ebondedCarrierService.QueryVerzionPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume  Verizon call was  SUCCESS result: {0} ", cc_result.Status);
                            var _pimResponse = await _pimService.QueryPIMApiForBB(productId);
                            if (_pimResponse != null && _pimResponse.data != null)
                            {
                                //Call CMS for COST update
                            }
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Verizon Failed");
                        }

                        break;
                    case "ATT":
                        cc_result = await _ebondedCarrierService.QueryATTPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume  Verizon call was  SUCCESS result: {0} ", cc_result.Status);
                            var _pimResponse = await _pimService.QueryPIMApiForBB(productId);
                            if (_pimResponse != null && _pimResponse.data != null)
                            {
                                //Call CMS for COST update
                            }
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Verizon Failed");
                        }
                        break;
                    case "SPECTRUM":
                        cc_result = await _ebondedCarrierService.QuerySpectrumPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume  Spectrum call was  SUCCESS result: {0} ", cc_result.Status);
                            var _pimResponse = await _pimService.QueryPIMApiForBB(productId);
                            if (_pimResponse != null && _pimResponse.data != null)
                            {
                                //Call CMS for COST update
                            }
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Verizon Failed");
                        }
                        break;
                    case "LUMEN":
                        cc_result = await _ebondedCarrierService.QueryLumenPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Lumen call was  SUCCESS result: {0} ", cc_result.Status);
                            var _pimResponse = await _pimService.QueryPIMApiForBB(productId);
                            if (_pimResponse != null && _pimResponse.data != null)
                            {
                                //Call CMS for COST update
                            }
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Lumen Failed");
                        }
                        break;

                    case "FRONTIER":
                        cc_result = await _ebondedCarrierService.QueryFrontierPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Frontier call was  SUCCESS result: {0} ", cc_result.Status);
                            var _pimResponse = await _pimService.QueryPIMApiForBB(productId);
                            if (_pimResponse != null && _pimResponse.data != null)
                            {
                                //Call CMS for COST update
                            }
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Frontier Failed");
                        }
                        break;
                    default:
                        var _pimResponse2 = await _pimService.QueryPIMApiForBB(productId);
                        //await _ebondedCarrierService.QueryNoMatchVendor(productId);
                        break;
                 }
            }


            return true;
        }
    }
}
