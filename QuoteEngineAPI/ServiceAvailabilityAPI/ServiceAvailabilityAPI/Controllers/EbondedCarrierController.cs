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
using QE.Business.Entities;
using Location = EventBus.Messages.Events.NetworkIntelligenceApiV6Location;
using NAPService;
using System.ServiceModel;
using System.Data;
using Newtonsoft.Json;
using System.Text;
using System.Collections.Specialized;
using System.Net;
using System.Net.Http;
using ServiceAvailabilityAPI.Handlers;
using System.Net.Http.Headers;
using System.Linq;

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
        private readonly QuoteRepository _quoteRepository;
        private readonly EbondedCarrierHandlers _EbondedCarrierHandlers;
        private readonly NAPServicePort _napServicePort;

        public EbondedCarrierController(ILogger<EbondedCarrierController> logger, IOptionsMonitor<ServerConfiguration> config, EbondedCarrierService ebondedCarrierService,
            EbondedCarrierRepository ebondedCarrierRepository, PimService pimService, QuoteRepository quoteRepository, NAPServicePort napServicePort, EbondedCarrierHandlers ebondedCarrierHandlers)
        {
            _logger = logger; _config = config.CurrentValue; _ebondedCarrierService = ebondedCarrierService; _quoteRepository = quoteRepository; _ebondedCarrierRepository = ebondedCarrierRepository; _napServicePort = napServicePort; _EbondedCarrierHandlers = ebondedCarrierHandlers; _pimService = pimService;
        }

        [HttpPost("Comcast")]
        public async Task<EbondedCarrierResponse> ComcastPrequalQuery(ConnectedToFiberBroadbandEvent request)
        {
            _logger.LogInformation("EbondedCarrierController:Frontier", request);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryComcastPrequal(request);

            _logger.LogInformation("EbondedCarrierController:Frontier", result);

            return result;
        }
        [HttpPost("Verizon")]
        public async Task<EbondedCarrierResponse> VerizonPrequalQuery(ConnectedToFiberBroadbandEvent VerizonPrequal)
        {
            _logger.LogInformation("EbondedCarrierController:Verizon", VerizonPrequal);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryVerzionPrequal(VerizonPrequal);

            _logger.LogInformation("EbondedCarrierController:Frontier", result);


            return result;
        }
        [HttpPost("ATT")]
        public async Task<EbondedCarrierResponse> ATTPrequalQuery(ConnectedToFiberBroadbandEvent AttPrequalRequest)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QueryATTPrequal -", AttPrequalRequest.QuoteRequestLocationProductIds[0]);

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(AttPrequalRequest.QuoteRequestLocationProductIds[0], QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.AttPrequal),
                     AttPrequalRequest.QuoteRequestLocationProductIds[0]);

                //var tokenClient = new Handlers.Token.TokenClient(_config.AttAPIConfig.TokenUrl, _config.AttAPIConfig.ClientId, _config.AttAPIConfig.ClientSecret);

                ////get Access Token     
                //var fields = new Dictionary<string, string>();
                ////fields.Add("scope", _config.SpectrumAPIConfig.Scope);
                //fields.Add("grant_type", _config.AttAPIConfig.GrantType);
                //Handlers.Token.TokenResponse tokenResponse = tokenClient.RequestAsync(fields).Result;
                //var access_token = tokenResponse.AccessToken;

                var access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.AttAPIConfig.TokenUrl, _config.AttAPIConfig.ClientId, _config.AttAPIConfig.ClientSecret, _config.AttAPIConfig.GrantType);

                if (access_token != null)
                {
                    //create Att Request
                    EbondedCarrierRequest.Att.AttPrequal prequalRequest = _ebondedCarrierService.GetAttQualrequest(AttPrequalRequest.Locations, AttPrequalRequest.QuoteRequestLocationProductIds[0]);

                    string requestUrl = _config.AttAPIConfig.APIUrl;
                    var client = new HttpClient();
                    client.DefaultRequestHeaders.Accept.Clear();
                    var httpRequestMessage = new HttpRequestMessage
                    {
                        Method = HttpMethod.Post,
                        RequestUri = new Uri(requestUrl),
                        Headers =
                        {
                            {  HttpRequestHeader.Authorization.ToString(), "Bearer " + access_token },
                            {  "authType", "OAUTH" }
                        },
                        Content = new StringContent(JsonConvert.SerializeObject(prequalRequest, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }), Encoding.UTF8, "application/x-www-form-urlencoded")
                    };

                    httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

                    ServicePointManager.Expect100Continue = true;
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    var responseAtt = client.SendAsync(httpRequestMessage).Result.Content.ReadAsStringAsync().Result;
                    AttReponse.AttQualResponse attReponse = JsonConvert.DeserializeObject<AttReponse.AttQualResponse>(responseAtt);
                    //att response mapping
                    DataTable attresponse = _ebondedCarrierRepository.AttReponse();
                    DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                    attresponse = _ebondedCarrierService.AttResponseMapper(attReponse, requestId, AttPrequalRequest.QuoteRequestLocationProductIds[0], out alternateAddress);

                    //Save Att Response 
                    if (await _ebondedCarrierRepository.SaveAttRepsonse(attresponse, alternateAddress))
                    {
                        dto = new();
                        //dto.QuoteRequestId = requestId;
                        dto.QuoteRequestLocationProductId = AttPrequalRequest.QuoteRequestLocationProductIds[0];
                        dto.RequestId = requestId;
                        dto.PrequalResponse = true;
                        dto.Status = "success";
                    }
                }
                else
                {

                    _logger.LogError("EbondedCarrierService Failed QueryATTPrequal", "No Token received.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("EbondedCarrierService Failed QueryATTPrequal", ex.Message);

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(AttPrequalRequest.QuoteRequestLocationProductIds[0], QuoteDetailStatus.FootprintFailed.ToString());
            }
            return dto;
        }

        [HttpPost("Spectrum")]
        public async Task<EbondedCarrierResponse> SpectrumPrequalQuery(ConnectedToFiberBroadbandEvent SpectrumPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Spectrum", SpectrumPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QuerySpectrumPrequal(SpectrumPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Result", result);

            return result;
        }

        [HttpPost("Lumen")]
        public async Task<EbondedCarrierResponse> lumenPrequalQuery(ConnectedToFiberBroadbandEvent LumenPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Lumen", LumenPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryLumenPrequal(LumenPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Result", result);

            return result;
        }

        [HttpPost("Frontier")]
        public async Task<EbondedCarrierResponse> FrontierPrequalQuery(ConnectedToFiberBroadbandEvent FrontierPrequalRequest)
        {

            _logger.LogInformation("EbondedCarrierController:Frontier", FrontierPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryFrontierPrequal(FrontierPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Frontier", result);

            return result;
        }

    }
}
