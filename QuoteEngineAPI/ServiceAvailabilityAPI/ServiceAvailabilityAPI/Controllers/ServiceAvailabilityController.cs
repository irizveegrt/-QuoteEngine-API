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
    /// <summary>
    /// The ServiceAvailabilityController class is a controller in the API that handles service availability requests.
    /// It checks the availability of various carriers at a given address.
    /// </summary>
    [ApiController]
    [Route("ServiceAvailability")]
    public class ServiceAvailabilityController : ControllerBase
    {
        /// <summary>
        /// The ILogger instance used for logging in the ServiceAvailabilityController class.
        /// </summary>
        private readonly ILogger<ServiceAvailabilityController> _logger;

        /// <summary>
        /// The DIARepository instance used for accessing the service availability data.
        /// </summary>
        private readonly DIARepository _serviceAvailabilityRepository;

        /// <summary>
        /// The ServerConfiguration instance used for accessing the server configuration.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The DIAService instance used for accessing the DIA service.
        /// </summary>
        private readonly DIAService _diaService;

        /// <summary>
        /// The PimService instance used for accessing the PIM service.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// Initializes a new instance of the ServiceAvailabilityController class.
        /// </summary>
        /// <param name="serviceAvailabilityRepository">The DIARepository instance to use.</param>
        /// <param name="config">The IOptionsMonitor instance to use for server configuration.</param>
        /// <param name="logger">The ILogger instance to use for logging.</param>
        /// <param name="diaService">The DIAService instance to use.</param>
        /// <param name="pimService">The PimService instance to use.</param>
        public ServiceAvailabilityController(DIARepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityController> logger, DIAService diaService, PimService pimService)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
            _diaService = diaService;
            _pimService = pimService;
        }

        /// <summary>
        /// Sends a POST request to a specified proxy URL with a JSON payload.
        /// </summary>
        /// <param name="requestTestMSPOST">An object containing the proxy URL and JSON payload to be sent in the request.</param>
        /// <returns>Returns the content of the response from the POST request as an object.</returns>
        /// <remarks>
        /// This function creates a RestClient with the specified proxy URL and options, including a 15-second timeout.
        /// It then sends a POST request to the "v2/rfqeasyquote" endpoint with the JSON payload provided in the input object.
        /// The function uses HttpBasicAuthenticator for authentication with token1 and tokenSecret1 from the configuration.
        /// </remarks>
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

        /// <summary>
        /// This function makes an asynchronous GET request to an external API via a proxy using the provided RequestTestMSGET object.
        /// </summary>
        /// <param name="requestTestMSGET">An object containing the necessary information for the GET request, including the proxy URL and RFQ number.</param>
        /// <returns>Returns an object containing the response from the external API.</returns>
        /// <remarks>
        /// The function constructs a RestClient with the specified options, including following redirects, throwing on any error, and a 15-second timeout.
        /// It then sets the authenticator for the client using the provided token and token secret from the configuration.
        /// The function creates a RestRequest with the specified endpoint and RFQ number, and sends the request using the RestClient.
        /// </remarks>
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

        /// <summary>
        /// Handles HTTP GET request for retrieving equipment information based on the provided parameters.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">An integer representing the quote request location product ID.</param>
        /// <param name="product">A Product_DB object containing product information.</param>
        /// <returns>A PimResponse object containing the equipment information.</returns>
        [HttpGet("ServiceAvailabilityEquipment/{partnerResponseId}")]
        public async Task<PimResponse> CallEquipment(int quoteRequestLocationProductId, Product_DB product)
        {
            _logger.LogInformation("Get Equipment request - received");

            PimResponse pimResponse = await  _pimService.QueryForEquipment(quoteRequestLocationProductId, product);
            return pimResponse;

        }

        /// <summary>
        /// Handles HTTP GET request for Service Availability PIM Lookup.
        /// </summary>
        /// <param name="quoteRequestLocationProductID">The Quote Request Location Product ID.</param>
        /// <param name="partnerResponseId">The Partner Response ID.</param>
        /// <returns>A PimResponse object containing the service availability information.</returns>
        /// <remarks>
        /// This method queries the PIM service for DIA (Dedicated Internet Access) service availability
        /// based on the provided Quote Request Location Product ID and Partner Response ID.
        /// </remarks>
        [HttpGet("ServiceAvailabilityPimLookup/{partnerResponseId}")]
        public async Task<PimResponse> ServiceAvailabilityPimLookup(int quoteRequestLocationProductID, Int32 partnerResponseId)
        {
            _logger.LogInformation("Get ServiceAvailability request - received ", partnerResponseId);

            PimResponse pimResponse = await _pimService.QueryForDIA(quoteRequestLocationProductID, partnerResponseId, "DIA", true);

            return pimResponse;

        }



    }
}
