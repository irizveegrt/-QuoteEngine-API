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

        public EbondedCarrierController(ILogger<EbondedCarrierController> logger, IOptionsMonitor<ServerConfiguration> config, EbondedCarrierService ebondedCarrierService,
            EbondedCarrierRepository ebondedCarrierRepository, PimService pimService, QuoteRepository quoteRepository, NAPServicePort napServicePort, EbondedCarrierHandlers ebondedCarrierHandlers,
            NetworkIntelligenceService networkIntelligenceService)
        {
            _logger = logger; _config = config.CurrentValue; _ebondedCarrierService = ebondedCarrierService; _quoteRepository = quoteRepository;
            _ebondedCarrierRepository = ebondedCarrierRepository; _napServicePort = napServicePort; _EbondedCarrierHandlers = ebondedCarrierHandlers; _pimService = pimService;
            _networkIntelligenceService = networkIntelligenceService;
        }

        [HttpPost("Comcast")]
        public async Task<EbondedCarrierResponse> ComcastPrequalQuery(ConnectedToFiberBroadbandEvent request)
        {
            _logger.LogInformation("EbondedCarrierController:Comcast: " + request.QuoteRequestLocationProductIds.ToString());

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryComcastPrequal(request);

            _logger.LogInformation("EbondedCarrierController:Comcast:Result: " + result.ToString());

            return result;
        }
        [HttpPost("Verizon")]
        public async Task<EbondedCarrierResponse> VerizonPrequalQuery(ConnectedToFiberBroadbandEvent VerizonPrequal)
        {
            _logger.LogInformation("EbondedCarrierController:Verizon: " + VerizonPrequal.ToString());

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryVerzionPrequal(VerizonPrequal);

            _logger.LogInformation("EbondedCarrierController:Verizon:Result" + result.ToString());


            return result;
        }
        [HttpPost("ATT")]
        public async Task<EbondedCarrierResponse> ATTPrequalQuery(ConnectedToFiberBroadbandEvent AttPrequalRequest)
        {
            {
                _logger.LogInformation("EbondedCarrierController:Att: " + AttPrequalRequest.ToString());

                EbondedCarrierResponse result = await _ebondedCarrierService.QueryATTPrequal(AttPrequalRequest);

                _logger.LogInformation("EbondedCarrierController:Att:Result: " + result.ToString());

                return result;
            }
        }
        [HttpPost("Spectrum")]
        public async Task<EbondedCarrierResponse> SpectrumPrequalQuery(ConnectedToFiberBroadbandEvent SpectrumPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Spectrum: " + SpectrumPrequalRequest.ToString());

            EbondedCarrierResponse result = await _ebondedCarrierService.QuerySpectrumPrequal(SpectrumPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Spectrum:Result: " + result.ToString());

            return result;
        }

        [HttpPost("Lumen")]
        public async Task<EbondedCarrierResponse> lumenPrequalQuery(ConnectedToFiberBroadbandEvent LumenPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Lumen:" + LumenPrequalRequest.ToString());

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryLumenPrequal(LumenPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Lumen:Result: " + result.ToString());

            return result;
        }

        [HttpPost("Frontier")]
        public async Task<EbondedCarrierResponse> FrontierPrequalQuery(ConnectedToFiberBroadbandEvent FrontierPrequalRequest)
        {

            _logger.LogInformation("EbondedCarrierController:Frontier", FrontierPrequalRequest.ToString());

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryFrontierPrequal(FrontierPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Frontier:Result: " + result.ToString());

            return result;
        }
        [HttpPost("Ziply")]
        public async Task<EbondedCarrierResponse> ZiplyPrequalQuery(ConnectedToFiberBroadbandEvent ZiplyPrequalRequest)
        {

            _logger.LogInformation("EbondedCarrierController:Ziply", ZiplyPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryZiplyPrequal(ZiplyPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Ziply", result);

            return result;
        }
        [HttpPost("Windstream")]
        public async Task<EbondedCarrierResponse> WindstreamPrequalQuery(ConnectedToFiberBroadbandEvent WindstreamPrequalRequest)
        {

            _logger.LogInformation("EbondedCarrierController:Windstream", WindstreamPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryWindstreamPrequal(WindstreamPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Windstream", result);

            return result;
        }
    }
}
