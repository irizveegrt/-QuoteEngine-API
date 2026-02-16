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

        [HttpGet("getDIAMapping")]
        public async Task<IEnumerable<DIAMappingDetails>> GetDIAGraniteNetworkMapping()
        {
            return await _broadbandRepository.FetchDIAGraniteNetworkMapping();
        }

        [HttpPost("updateDIANetworkMapping")]
        public async Task<SaveDetails> UpdateDIANetworkMapping([FromBody] DIAMappingDetails mappingDetails)
        {
            SaveDetails savedDetails = await _broadbandRepository.UpdateDIANetwork(mappingDetails, ApplicationUser);

            if ((bool)(savedDetails?.IsSuccessful)) SendDIARefreshMessage();

            return savedDetails;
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
        public async Task<SaveDetails> UpdateProviderMappings([FromBody] ConnectBaseMappingEdit mappingDetails)
        {
            SaveDetails savedDetails = await _broadbandRepository.UpdateProviderMappings(mappingDetails, ApplicationUser);

            if((bool)(savedDetails?.IsSuccessful)) SendConnectBaseRefreshMessage();

            return savedDetails;
        }

        [HttpPost("updateVendorDetails")]
        public async Task<SaveDetails> UpdateVendorDetails([FromBody] ConnectBaseVendorUpdate vendorDetails)
        {
            SaveDetails savedDetails = await _broadbandRepository.UpdateVendorDatabase(vendorDetails, ApplicationUser);

            if ((bool)(savedDetails?.IsSuccessful)) SendConnectBaseRefreshMessage();

            return savedDetails;
        }

        [HttpPost("updateProductDetails")]
        public async Task<SaveDetails> UpdateProductDetails([FromBody] ConnectBaseProductUpdate productDetails)
        {
            SaveDetails savedDetails = await _broadbandRepository.UpdateProductDatabase(productDetails, ApplicationUser);

            if ((bool)(savedDetails?.IsSuccessful)) SendConnectBaseRefreshMessage();

            return savedDetails;
        }

        private async void SendConnectBaseRefreshMessage()
        {
            var updateJob = new ConnectBaseMappingEvent{ RefreshCache = true };
            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ConnectBaseMappingQueue));
            await provider.Send<ConnectBaseMappingEvent>(updateJob);
        }

        private async void SendDIARefreshMessage()
        {
            var updateJob = new DIAMappingEvent { RefreshCache = true };
            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.DIAMappingQueue));
            await provider.Send<DIAMappingEvent>(updateJob);
        }

        [HttpPost("import")]
        public async Task<List<ConnectBaseMappingImport>> ImportExcel([FromBody] List<ConnectBaseMappingImport> mappingList)
        {
            List<ConnectBaseMappingImport> savedDetails = await _broadbandRepository.BulkUpdateProviderMappings(mappingList, ApplicationUser);

            SendConnectBaseRefreshMessage();

            return mappingList;
        }

        #region Fields

        private readonly BroadbandRepository _broadbandRepository;
        #endregion
    }
}
