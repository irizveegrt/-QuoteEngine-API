using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Repositories;
using Core;

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("ServiceAvailability")]
    public class ServiceAvailabilityController : ControllerBase
    {
        private readonly ILogger<ServiceAvailabilityController> _logger;
        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
        public ServiceAvailabilityController(ServiceAvailabilityRepository serviceAvailabilityRepository, ILogger<ServiceAvailabilityController> logger)
        {
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
        }

        [HttpPost]
        public Int32 ServiceAvailability(ServiceAvailabilityRequest request)
        {
            _logger.LogInformation("request received", request);
            var qId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(request).Result;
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
