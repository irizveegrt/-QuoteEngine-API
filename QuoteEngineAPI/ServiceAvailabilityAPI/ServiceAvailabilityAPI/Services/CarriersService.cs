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
using NetworkIntelligence.Services;
using ServiceAvailabilityAPI.Model;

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
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly CmsService _cmsService;
        #endregion

        public CarriersService(ILogger<CarriersService> logger, IOptionsMonitor<ServerConfiguration> config,
            EbondedCarrierService ebondedCarrierService, PimService pimService, NetworkIntelligenceService networkIntelligenceService,
            QuoteRepository quoteRepository, CmsService cmsService,
            IPublishEndpoint publishEndpoint)
        {
            _logger = logger; _config = config.CurrentValue;
            _ebondedCarrierService = ebondedCarrierService;
            _quoteRepository = quoteRepository;
            _pimService = pimService;
            _cmsService = cmsService;
            _networkIntelligenceService = networkIntelligenceService;
            _publishEndpoint = publishEndpoint; 
        }

        public async Task<bool> QueryEbondedVendors(IBBRequest ebondedCarrierEvent, IEnumerable<MarketTypeDtos> marketType=null)
        {
            _logger.LogInformation("EbondedCarrierService for QuoteLocationID: ", ebondedCarrierEvent.QuoteRequestLocationId);
            
            ebondedCarrierEvent.Locations.Zip = ebondedCarrierEvent.Locations.Zip.Split('-')[0]; //StandardZipcode truncate

             var VendorMapping = await _quoteRepository.GetBroadbandVendorsByLocation(ebondedCarrierEvent.QuoteRequestLocationId);

            bool carrierSuccessfull = false;

            foreach (var vendor in VendorMapping)
            {
                int productId = vendor.QuoteRequestLocationProductId;
                //carrierSuccessfull = false;
                //Ebonded Carrier Call
                switch (vendor.GraniteVendor.ToUpper())
                {                
                    case "COMCAST":
                        var cc_result = await _ebondedCarrierService.QueryComcastPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume  Comcast call was  SUCCESS result: {0} ", cc_result.Status);
                            carrierSuccessfull = cc_result.IsSuccessful;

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
                            carrierSuccessfull = cc_result.IsSuccessful;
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
                            _logger.LogInformation("BroadbandServiceConsumer.Consume  ATT call was  SUCCESS result: {0} ", cc_result.Status);
                            carrierSuccessfull = cc_result.IsSuccessful;
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling ATT Failed");
                        }
                        break;
                    case string carrier when carrier.Contains("SPECTRUM"):
                        cc_result = await _ebondedCarrierService.QuerySpectrumPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Spectrum call was SUCCESS result: {0} ", cc_result.Status);
                            carrierSuccessfull = cc_result.IsSuccessful;
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Spectrum Failed");
                        }
                        break;
                    case string carrier when carrier.Contains("LUMEN"): case string carrier2 when carrier2.Contains("CENTURYLINK"):
                        cc_result = await _ebondedCarrierService.QueryLumenPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Lumen call was  SUCCESS result: {0} ", cc_result.Status);
                            carrierSuccessfull = cc_result.IsSuccessful;
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Lumen Failed");
                        }
                        break;

                    case string carrier when carrier.Contains("FRONTIER"):                        
                        cc_result = await _ebondedCarrierService.QueryFrontierPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Frontier call was  SUCCESS result: {0} ", cc_result.Status);
                            carrierSuccessfull = cc_result.IsSuccessful;
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Frontier Failed");
                        }
                        break;

                    case string carrier when carrier.Contains("ZIPLY"):
                        cc_result = await _ebondedCarrierService.QueryZiplyPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Ziply call was  SUCCESS result: {0} ", cc_result.Status);
                            carrierSuccessfull = cc_result.IsSuccessful;
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Ziply Failed");
                        }
                        break;
                    case string carrier when carrier.Contains("WINDSTREAM"):
                        cc_result = await _ebondedCarrierService.QueryWindstreamPrequal(ebondedCarrierEvent.Locations, productId);

                        if (cc_result != null)
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Windstream call was  SUCCESS result: {0} ", cc_result.Status);
                            carrierSuccessfull = cc_result.IsSuccessful;
                        }
                        else
                        {
                            _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Windstream Failed");
                        }
                        break;
                    default:
                        carrierSuccessfull = true;
                        break;
                }

            }

            //if (carrierSuccessfull)
            //{
                //PIM Call invocation: with Default Flag set with Cheapest product 
                foreach (int productId in ebondedCarrierEvent.QuoteRequestLocationProductIds)
                {
                    try
                    {
                        var _pimResponse = await _pimService.QueryPIMApiForBB(productId, marketType);
                        await _networkIntelligenceService.FindCheapestProduct(productId);
                    }
                    catch (Exception e)
                    {
                        _logger.LogError("Error in QueryEbonded product loop", e.Message.ToString());

                        await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.NoRecordFound.ToString());

                    }
                //}


                // CMS API invocation : product Loop is inside QuerycmsApi
                var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForBroadBand(ebondedCarrierEvent, true);


                _logger.LogInformation("QueryCmsApi(" + String.Join(",", ebondedCarrierEvent.QuoteRequestLocationProductIds.Select(x => x.ToString()).ToArray()) + ") resulted", cmsApiResponseWrapper);
            }

            return true;
        }
    }
}
