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
using NetworkIntelligence.Services;
#endregion

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("api/networkintelligence")]
    public class NetworkIntelligenceController : ControllerBase
    {
        public NetworkIntelligenceController(ILogger<NetworkIntelligenceController> logger, IOptionsMonitor<ServerConfiguration> config, NetworkIntelligenceService networkIntelligenceService, NetworkIntelligenceRepository networkIntelligenceRepository)
        {
            _logger = logger; _config = config.CurrentValue; _networkIntelligenceService = networkIntelligenceService; _networkIntelligenceRepository = networkIntelligenceRepository;
        }

        [HttpPost("query")]
        public async Task<IEnumerable<NetworkIntelligenceResponseDto>> Query(NetworkIntelligenceRequest networkIntelligenceRequest)
        {
            _logger.LogInformation("NetworkIntelligenceController:Query", networkIntelligenceRequest);

            var result = await _networkIntelligenceService.QueryNetworkIntelligenceApi(networkIntelligenceRequest);

            _logger.LogInformation("NetworkIntelligenceController:Result", result);

            return result;
        }

        #region Fields
        private readonly ILogger<NetworkIntelligenceController> _logger;
        private readonly ServerConfiguration _config;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly NetworkIntelligenceRepository _networkIntelligenceRepository;
        #endregion
    }

    #region Override Model
    public class NetworkIntelligenceRequest : ConnectedToFiberBroadbandEvent
    {
        // Hide IntegrationBaseEvent memebers
        protected new Guid Id;
        protected new DateTime CreationDate;
    }
    #endregion
}
