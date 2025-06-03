#region Using
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using QuoteEngineMonitor.Repository;
using QuoteEngineMonitor.Model;
using EventBus.Messages.Events;
using EventBus.Messages.Core;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;

#endregion

namespace QuoteEngineMonitor.Controllers
{
    [Authorize, Route("api/connectBaseMapping")]
    public class ConnectBaseMappingController : BaseController
    {
        private readonly ISendEndpointProvider _sendEndpointProvider;

        public ConnectBaseMappingController(ILogger<UserController> logger, IServiceProvider serviceProvider, BroadbandRepository broadbandRepository,ISendEndpointProvider sendEndpointProvider, IMemoryCache cache) : base(logger, serviceProvider, cache)
        {
            _broadbandRepository = broadbandRepository;
            _sendEndpointProvider = sendEndpointProvider;
        }

        [HttpGet("getConnectBaseMapping")]
        public async Task<IEnumerable<ConnectBaseMappingUI>> GetConnectBaseMapping()
        {
            return await _broadbandRepository.GetProviderMappingsFromStoredProc();
        }

        [HttpGet("getConnectBaseVendors")]
        public async Task<IEnumerable<ConnectBaseVendors>> GetConnectBaseVendors()
        {
            return await _broadbandRepository.GetConnectBaseVendors();
        }

        [HttpGet("getConnectBaseProducts")]
        public async Task<IEnumerable<ConnectBaseProducts>> GetConnectBaseProducts()
        {
            return await _broadbandRepository.GetConnectBaseProducts();
        }

        [HttpPost("updateMappingDetails")]
        public async Task<Boolean> UpdateProviderMappings([FromBody] ConnectBaseMappingUI mappingDetails)
        {
            bool updateSuccessful = await _broadbandRepository.UpdateProviderMappings(mappingDetails, ApplicationUser);

            if(updateSuccessful) SendRefreshMessage();           

            return updateSuccessful;
        }

        [HttpPost("updateVendorDetails")]
        public async Task<Boolean> UpdateVendorDetails([FromBody] ConnectBaseVendorUpdate vendorDetails)
        {
            bool updateSuccessful = await _broadbandRepository.UpdateVendorDatabase(vendorDetails, ApplicationUser);

            if (updateSuccessful) SendRefreshMessage();

            return updateSuccessful;
        }

        private async void SendRefreshMessage()
        {
            var updateJob = new ConnectBaseMappingEvent{ RefreshCache = true };
            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ConnectBaseMappingQueue));
            await provider.Send<ConnectBaseMappingEvent>(updateJob);
        }   

        #region Fields      

        private readonly BroadbandRepository _broadbandRepository;
        #endregion
    }
}
