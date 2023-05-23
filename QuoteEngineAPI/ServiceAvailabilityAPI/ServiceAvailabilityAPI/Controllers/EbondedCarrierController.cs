#region Using
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using EventBus.Messages.Events;
using ServiceAvailabilityAPI.Repositories;
using Domain.Configuration;
using ServiceAvailabilityAPI.Models;
using EbondedCarrier.Services;
using ServiceAvailabilityAPI.Services;
using QE.Business.Entities;
using Location = EventBus.Messages.Events.NetworkIntelligenceApiV6Location;
using NAPService;
using System.ServiceModel;
using System.Data;
using Newtonsoft.Json;
using System.Text;
using System.Collections.Specialized;
using System.Net;
using System.Net.Http;
using ServiceAvailabilityAPI.Handlers;
using System.Net.Http.Headers;
using System.Linq;
using NetworkIntelligence.Services;
using Domain.Model;
using ServiceAvailabilityAPI.Model;
#endregion

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("api/ebondedcarriers")]
    public class EbondedCarrierController : ControllerBase
    {
        private readonly ILogger<EbondedCarrierController> _logger;
        private readonly ServerConfiguration _config;
        private readonly EbondedCarrierService _ebondedCarrierService;
        private readonly EbondedCarrierRepository _ebondedCarrierRepository;
        private readonly PimService _pimService;
        private readonly QuoteRepository _quoteRepository;
        private readonly EbondedCarrierHandlers _EbondedCarrierHandlers;
        private readonly NAPServicePort _napServicePort;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly BroadbandRepository _broadbandRepository;

        public EbondedCarrierController(ILogger<EbondedCarrierController> logger, IOptionsMonitor<ServerConfiguration> config, EbondedCarrierService ebondedCarrierService,
            EbondedCarrierRepository ebondedCarrierRepository, PimService pimService, QuoteRepository quoteRepository, NAPServicePort napServicePort, EbondedCarrierHandlers ebondedCarrierHandlers,
            NetworkIntelligenceService networkIntelligenceService, BroadbandRepository broadbandRepository)
        {
            _logger = logger; 
            _config = config.CurrentValue;
            _ebondedCarrierService = ebondedCarrierService; 
            _quoteRepository = quoteRepository;
            _ebondedCarrierRepository = ebondedCarrierRepository; 
            _napServicePort = napServicePort; 
            _EbondedCarrierHandlers = ebondedCarrierHandlers; 
            _pimService = pimService;
            _networkIntelligenceService = networkIntelligenceService; 
            _broadbandRepository = broadbandRepository;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Comcast")]
        public async Task<EbondedCarrierResponse> ComcastPrequalQuery(ConnectedToFiberBroadbandEvent request)
        {
            _logger.LogInformation("EbondedCarrierController:Frontier ", request.QuoteRequestLocationProductIds.ToString());

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryComcastPrequal(request);

            _logger.LogInformation("EbondedCarrierController:Frontier ", result);

            return result;
        }

        /// <summary>
        /// Handles Verizon prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Verizon")]
        public async Task<EbondedCarrierResponse> VerizonPrequalQuery(ConnectedToFiberBroadbandEvent VerizonPrequal)
        {
            _logger.LogInformation("EbondedCarrierController:Verizon ", VerizonPrequal);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryVerzionPrequal(VerizonPrequal);

            _logger.LogInformation("EbondedCarrierController:Frontier ", result);


            return result;
        }

        /// <summary>
        /// Handles ATT prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("ATT")]
        public async Task<EbondedCarrierResponse> ATTPrequalQuery(ConnectedToFiberBroadbandEvent AttPrequalRequest)
        {
            {
                _logger.LogInformation("EbondedCarrierController:Att ", AttPrequalRequest);

                EbondedCarrierResponse result = await _ebondedCarrierService.QueryATTPrequal(AttPrequalRequest);

                _logger.LogInformation("EbondedCarrierController:Att:Result ", result);

                return result;
            }
        }

        /// <summary>
        /// Handles Spectrum prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Spectrum")]
        public async Task<EbondedCarrierResponse> SpectrumPrequalQuery(ConnectedToFiberBroadbandEvent SpectrumPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Spectrum ", SpectrumPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QuerySpectrumPrequal(SpectrumPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Result ", result);

            return result;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Lumen")]
        public async Task<EbondedCarrierResponse> lumenPrequalQuery(ConnectedToFiberBroadbandEvent LumenPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Lumen ", LumenPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryLumenPrequal(LumenPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Result ", result);

            return result;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Brightspeed")]
        public async Task<EbondedCarrierResponse> BrightspeedPrequalQuery(ConnectedToFiberBroadbandEvent LumenPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Lumen ", LumenPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryBrightspeedPrequal(LumenPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Result ", result);

            return result;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Frontier")]
        public async Task<EbondedCarrierResponse> FrontierPrequalQuery(ConnectedToFiberBroadbandEvent FrontierPrequalRequest)
        {

            _logger.LogInformation("EbondedCarrierController:Frontier ", FrontierPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryFrontierPrequal(FrontierPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Frontier ", result);

            return result;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Ziply")]
        public async Task<EbondedCarrierResponse> ZiplyPrequalQuery(ConnectedToFiberBroadbandEvent ZiplyPrequalRequest)
        {

            _logger.LogInformation("EbondedCarrierController:Ziply ", ZiplyPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryZiplyPrequal(ZiplyPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Ziply ", result);

            return result;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Windstream")]
        public async Task<EbondedCarrierResponse> WindstreamPrequalQuery(ConnectedToFiberBroadbandEvent WindstreamPrequalRequest)
        {

            _logger.LogInformation("EbondedCarrierController:Windstream ", WindstreamPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryWindstreamPrequal(WindstreamPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Windstream ", result);

            return result;
        }

        /// <summary>
        /// Queries the PIM API for Broadband information based on the given parameters.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The unique identifier for the quote request location product.</param>
        /// <param name="zipcode">The zipcode for the location of the quote request.</param>
        /// <param name="quoteBusinessUnit">The business unit associated with the quote request.</param>
        /// <returns>A PimResponse object containing the results of the PIM API query.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the quoteRequestLocationProductId for informational purposes.
        /// 2. Retrieves the market type based on the provided zipcode.
        /// 3. Updates the quote detail status to ProductandPricingPending.
        /// 4. Retrieves a list of Connected2FiberResponseDto objects for the given quoteRequestLocationProductId.
        /// 5. If the list is not empty, iterates through the list and processes each Connected2FiberResponseDto object based on the GraniteVendor value.
        /// 6. If the list is empty, updates the quote detail status to NoCarrierFound.
        /// 7. Returns the PimResponse object containing the results of the PIM API query.
        /// </remarks>
        [HttpPost("BB Pim Call")]
        public async Task<PimResponse> QueryPIMApiForBB(int quoteRequestLocationProductId, string zipcode, string quoteBusinessUnit)
        {
            _logger.LogInformation("QueryPIMApiBB for BroabBand QuoteRequestLocationProductId - {0}", quoteRequestLocationProductId);

            PimResponse _pimResponse = null;

            var marketType = await _networkIntelligenceService.QueryBBMarketType(zipcode);

            //Update status: ProductandPricingPending
            await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.ProductandPricingPending.ToString());

            var _connectFiberResponseList = await _broadbandRepository.GetConnected2FiberResponse(quoteRequestLocationProductId);

            if (_connectFiberResponseList != null && _connectFiberResponseList.Count > 0)
            {
                int i = 0;
                foreach (Connected2FiberResponseDto dto in _connectFiberResponseList)
                {
                    ++i;

                    if (dto.GraniteVendor.ToUpper() == "ATT")
                    {
                        List<PimSearch> _listPimSearchRecord = await _pimService.QueryForBB_GetPIMSearchRecord_BB_ATT(dto);
                        _pimResponse = await _pimService.QueryForBB_ProcessResponse_BB_ATT(quoteBusinessUnit: quoteBusinessUnit,quoteRequestLocationProductId, dto, _listPimSearchRecord);
                    }
                    else
                    {
                        List<PimSearch> _listPimSearchRecord = await _pimService.QueryForBB_GetPIMSearchRecord_BB(dto, marketType);
                        _pimResponse = await _pimService.QueryForBB_ProcessResponse_BB(quoteBusinessUnit: quoteBusinessUnit, quoteRequestLocationProductId, dto, _listPimSearchRecord);
                    }
                }
            }
            else
            {
                //Update status: NoCarrierFound - no saved of required Data
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.NoCarrierFound.ToString());

            }
            return _pimResponse;
        }

    }
}
