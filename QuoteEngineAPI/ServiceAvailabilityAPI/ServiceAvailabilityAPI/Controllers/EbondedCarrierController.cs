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

        public EbondedCarrierController(ILogger<EbondedCarrierController> logger, IOptionsMonitor<ServerConfiguration> config, EbondedCarrierService ebondedCarrierService, EbondedCarrierRepository ebondedCarrierRepository, PimService pimService)
        {
            _logger = logger; _config = config.CurrentValue; _ebondedCarrierService = ebondedCarrierService; _ebondedCarrierRepository = ebondedCarrierRepository; _pimService = pimService;
        }

        [HttpPost("Comcast")]
        public async Task<EbondedCarrierResponse> ComcastPrequalQuery(ConnectedToFiberBroadbandEvent comcastRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Comcast", comcastRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryComcastPrequal(comcastRequest);

            _logger.LogInformation("EbondedCarrierController:Result", result);

            if (result != null)
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume  Comcast call was  SUCCESS result: {0} ", result.Status);
                var _pimResponse = await _pimService.QueryPIMApiForBB(result.QuoteRequestLocationProductId);
                if (_pimResponse != null && _pimResponse.data != null)
                {
                    //Call CMS for COST update
                }
            }

            return result;


            return result;
        }
        [HttpPost("Verizon")]
        public async Task<EbondedCarrierResponse> VerizonprequalQuery(ConnectedToFiberBroadbandEvent VerizonPrequal)
        {
            _logger.LogInformation("EbondedCarrierController:Verizon", VerizonPrequal);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryVerzionPrequal(VerizonPrequal);

            _logger.LogInformation("EbondedCarrierController:Result", result);


            if (result != null)
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume  Verizon call was  SUCCESS result: {0} ", result.Status);
                var _pimResponse = await _pimService.QueryPIMApiForBB(result.QuoteRequestLocationProductId);
                if (_pimResponse != null && _pimResponse.data != null)
                {
                    //Call CMS for COST update
                }
            }

            return result;
        }
        [HttpPost("ATT")]
        public async Task<EbondedCarrierResponse> ATTPrequalQuery(ConnectedToFiberBroadbandEvent AttPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Att", AttPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryATTPrequal(AttPrequalRequest);    

            _logger.LogInformation("EbondedCarrierController:Result", result);

            if (result != null)
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume  Att call was  SUCCESS result: {0} ", result.Status);
                var _pimResponse = await _pimService.QueryPIMApiForBB(result.QuoteRequestLocationProductId);
                if (_pimResponse != null && _pimResponse.data != null)
                {
                    //Call CMS for COST update
                }
            }

            return result;
        }

        [HttpPost("Spectrum")]
        public async Task<EbondedCarrierResponse> SpectrumPrequalQuery(ConnectedToFiberBroadbandEvent SpectrumPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Spectrum", SpectrumPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QuerySpectrumPrequal(SpectrumPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Result", result);

            if (result != null)
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume  Att call was  SUCCESS result: {0} ", result.Status);
                var _pimResponse = await _pimService.QueryPIMApiForBB(result.QuoteRequestLocationProductId);
                if (_pimResponse != null && _pimResponse.data != null)
                {
                    //Call CMS for COST update
                }
            }

            return result;
        }

        [HttpPost("Lumen")]
        public async Task<EbondedCarrierResponse> lumenPrequalQuery(ConnectedToFiberBroadbandEvent LumenPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Lumen", LumenPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryLumenPrequal(LumenPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Result", result);

            if (result != null)
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume  Att call was  SUCCESS result: {0} ", result.Status);
                var _pimResponse = await _pimService.QueryPIMApiForBB(result.QuoteRequestLocationProductId);
                if (_pimResponse != null && _pimResponse.data != null)
                {
                    //Call CMS for COST update
                }
            }
            return result;
        }

        [HttpPost("Frontier")]
        public async Task<EbondedCarrierResponse> FrontierPrequalQuery(ConnectedToFiberBroadbandEvent FrontierPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Frontier", FrontierPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryFrontierPrequal(FrontierPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Frontier", result);

            if (result != null)
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume  Att call was  SUCCESS result: {0} ", result.Status);
                var _pimResponse = await _pimService.QueryPIMApiForBB(result.QuoteRequestLocationProductId);
                if (_pimResponse != null && _pimResponse.data != null)
                {
                    //Call CMS for COST update
                }
            }

            return result;
        }

    }
}
