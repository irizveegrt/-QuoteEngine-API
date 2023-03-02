using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ServiceAvailabilityAPI.Repositories;
using RestSharp;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using Microsoft.Extensions.Options;
using Domain.Configuration;
using QE.Business.Entities;
using Domain.SAModel;
using System.Text.Json;
using Domain.Model;
using RestSharp.Authenticators;
using ServiceAvailabilityAPI.Services;
using DomainQE.Models;

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("ServiceAvailability")]
    public class ServiceAvailabilityController : ControllerBase
    {
        private readonly ILogger<ServiceAvailabilityController> _logger;
        private readonly DIARepository _serviceAvailabilityRepository;
        private readonly ServerConfiguration _config;
        private readonly DIAService _diaService;
        private readonly PimService _pimService;

        public ServiceAvailabilityController(DIARepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityController> logger, DIAService diaService, PimService pimService)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
            _diaService=diaService;
            _pimService = pimService;
        }

        [HttpPost]
        [Route("CallMSPOSTViaProxy")]
        public async Task<object> CallMSPOSTViaProxy([FromBody] RequestTestMSPOST requestTestMSPOST)
        {
            //var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            var options = new RestClientOptions(requestTestMSPOST.proxyUrl + "/api/rest")
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000
            };

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestTestMSPOST.jsonPayload);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;
            var client = new RestClient(options)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };
         
            var request = new RestRequest("v2/rfqeasyquote", Method.Post).AddJsonBody(requestBodyJsonElement);

            var responseMSPost = await client.ExecuteAsync(request);

            return responseMSPost.Content;

        }

        [HttpPost]
        [Route("CallMSGETViaProxy")]
        public async Task<object> CallMSGETViaProxy([FromBody] RequestTestMSGET requestTestMSGET)
        {
            //var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            var options = new RestClientOptions(requestTestMSGET.proxyUrl + "/api/rest")
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000
            };

            var client = new RestClient(options)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };
            
            var request = new RestRequest("v2/allquotedetailsplus/" + requestTestMSGET.RFQNum, Method.Get);

            var response = await client.GetAsync<object>(request);

            return response;

        }

        [HttpGet("ServiceAvailabilityEquipment/{partnerResponseId}")]
        public async Task<PimResponse> CallEquipment(int quoteRequestLocationProductId, Product_DB product)
        {
            _logger.LogInformation("Get Equipment request - received");

            PimResponse pimResponse = await  _pimService.QueryPIMApiForEquipment(quoteRequestLocationProductId, product);
            return pimResponse;

        }

        [HttpGet("ServiceAvailabilityPimLookup/{partnerResponseId}")]
        public async Task<PimResponse> ServiceAvailabilityPimLookup(int quoteRequestLocationProductID, Int32 partnerResponseId)
        {
            _logger.LogInformation("Get ServiceAvailability request - received ", partnerResponseId);

            PimResponse pimResponse = await _pimService.QueryPIMApiForDIA(quoteRequestLocationProductID, partnerResponseId, "DIA", true);

            return pimResponse;

        }



    }
}
