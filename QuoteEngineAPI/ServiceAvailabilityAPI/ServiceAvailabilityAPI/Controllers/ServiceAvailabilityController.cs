using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Repositories;
using Core;
using RestSharp;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using Microsoft.Extensions.Options;
using Domain.Configuration;
using QE.Business.Entities;

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("ServiceAvailability")]
    public class ServiceAvailabilityController : ControllerBase
    {
        private readonly ILogger<ServiceAvailabilityController> _logger;
        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
        private readonly ServerConfiguration _config;
        

        public ServiceAvailabilityController(ServiceAvailabilityRepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityController> logger)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
        }

        [HttpPost]
        public Int32 ServiceAvailability(ServiceAvailabilityRequest request)
        {
            _logger.LogInformation("request received", request);
            var qId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(request).Result;

            
            //CALL Master stream.
            var client = new RestClient(_config.PartnerAPILinkUrl);
            MSRequest requestMS = new MSRequest();
            var partnerRequest = new RestRequest()
                .AddJsonBody(requestMS);

            var response = client.PostAsync<object>(partnerRequest);
            var result = response.Result;

            var rfqId = result.ToString(); 
            //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

            //var items = (resultObj["Records"]);
            //var lstResponse = items.ToObject<List<StandardAddressResponse>>();

            //Write to database
            // var returned = await _serviceAvailabilityRepository.SaveResponse(lstResponse);

            //write to RabbitMQ queue


            //return result;

            return qId;
        }

        [HttpGet("{ServiceAvailabilityId}/status")]
        public String ServiceAvailabilityStatus(Int32 ServiceAvailabilityId)
        {
            _logger.LogInformation("status request - received", ServiceAvailabilityId);
            return "In progress";
        }

        [HttpGet("{ServiceAvailabilityId}")]
        public ServiceAvailabilityResponse ServiceAvailabilityResponse(Int32 ServiceAvailabilityId)
        {
            _logger.LogInformation("get ServiceAvailability request - received", ServiceAvailabilityId);
            return new ServiceAvailabilityResponse();
        }
    }
}
