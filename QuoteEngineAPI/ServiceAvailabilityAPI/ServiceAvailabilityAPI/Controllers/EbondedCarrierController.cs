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

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("api/ebondedcarriers")]
    public class EbondedCarrierController : ControllerBase
    {

        public EbondedCarrierController(ILogger<EbondedCarrierController> logger, IOptionsMonitor<ServerConfiguration> config, EbondedCarrierService ebondedCarrierService, EbondedCarrierRepository ebondedCarrierRepository)
        {
            _logger = logger; _config = config.CurrentValue; _ebondedCarrierService = ebondedCarrierService; _ebondedCarrierRepository = ebondedCarrierRepository;
        }

        [HttpPost("Comcast")]
        public async Task<EbondedCarrierResponse> Query(ConnectedToFiberBroadbandEvent comcastRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Comcast", comcastRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryComcastPrequal(comcastRequest);

            _logger.LogInformation("EbondedCarrierController:Result", result);

            

            return result;
        }

        private readonly ILogger<EbondedCarrierController> _logger;
        private readonly ServerConfiguration _config;
        private readonly EbondedCarrierService _ebondedCarrierService;
        private readonly EbondedCarrierRepository  _ebondedCarrierRepository;

    }
}
