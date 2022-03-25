#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using RestSharp;
using EventBus.Messages.Events;
using Domain.SARepositories;
using Core;
using Domain.Configuration;
using QE.Business.Entities;
using Domain.SAModel;
using ServiceAvailabilityAPI.Services;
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
        public async Task<ContentResult> Query(NetworkIntelligenceRequest networkIntelligenceRequest)
        {
            _logger.LogInformation("NetworkIntelligenceController:Query", networkIntelligenceRequest);

            var result = await _networkIntelligenceService.QueryNetworkIntelligenceApi(networkIntelligenceRequest);
    
            return Content(result, "application/json");
        }

        #region Fields
        private readonly ILogger<NetworkIntelligenceController> _logger;
        private readonly ServerConfiguration _config;
        private readonly NetworkIntelligenceService _networkIntelligenceService;
        private readonly NetworkIntelligenceRepository _networkIntelligenceRepository;
        #endregion
    }

    #region Procy Models
    public class NetworkIntelligenceRequest : ConnectedToFiberBroadbandEvent
    {
        // Hide IntegrationBaseEvent memebers
        protected new Guid Id;
        protected new DateTime CreationDate;
    }
    #endregion
}
