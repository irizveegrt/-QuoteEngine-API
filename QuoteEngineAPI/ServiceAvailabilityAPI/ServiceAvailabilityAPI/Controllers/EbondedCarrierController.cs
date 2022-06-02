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
using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;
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
            EbondedCarrierResponse result = new EbondedCarrierResponse();   

            PrequalifyOrderRequestType comcastRequest = new PrequalifyOrderRequestType();

            //Add AuthToken and URL
            comcastRequest.authToken = _config.ComastAPIConfig.AuthToken;

            //Add Location to Request
            comcastRequest.siteDetails = new SiteDetails();

            comcastRequest.siteDetails.address1 = request.Locations.Street;
            comcastRequest.siteDetails.address2 = "";
            comcastRequest.siteDetails.city = request.Locations.City;
            comcastRequest.siteDetails.state = request.Locations.State;
            comcastRequest.siteDetails.zipCode = request.Locations.Zip;

            var binding = new BasicHttpsBinding();
            var endpoint = new EndpointAddress(new Uri(_config.ComastAPIConfig.AuthUrl));
            dynamic channelFactory = new ChannelFactory<NAPServicePort>(binding, endpoint);
            var serviceClient = channelFactory.CreateChannel();
            PrequalifyOrderResponseType comcastResult = await serviceClient.prequalifyOrderAsync(comcastRequest);
            channelFactory.Close();

            //return Comcast Response         
            result.QuoteRequestLocationProductId = request.QuoteRequestLocationProductIds[0];
            result.RequestId = 1;
            result.PrequalResponse = JsonConvert.SerializeObject(comcastResult).ToString();
            result.Status = "success";

            return result;
        }
        [HttpPost("Verizon")]
        public async Task<EbondedCarrierResponse> VerizonPrequalQuery(ConnectedToFiberBroadbandEvent VerizonPrequal)
        {
            _logger.LogInformation("EbondedCarrierController:Verizon", VerizonPrequal);

            EbondedCarrierResponse dto = new EbondedCarrierResponse();
            EbondedCarrierRequest.Verizon.PrequalRequest verizonPrequalRequest = new EbondedCarrierRequest.Verizon.PrequalRequest();

            //map verizon request
            verizonPrequalRequest = _ebondedCarrierService.VerizonRequestMapper(VerizonPrequal.Locations, 1, VerizonPrequal.QuoteRequestLocationProductIds[0]);

            //get Access Token     
            var access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.VerizonAPIConfig.TokenUrl, _config.VerizonAPIConfig.ClientId, _config.VerizonAPIConfig.ClientSecret,
                _config.VerizonAPIConfig.Scope, _config.VerizonAPIConfig.GrantType);

            if (access_token == null)
            {
                System.Threading.Thread.Sleep(30000);
                access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.VerizonAPIConfig.TokenUrl, _config.VerizonAPIConfig.ClientId, _config.VerizonAPIConfig.ClientSecret,
           _config.VerizonAPIConfig.Scope, _config.VerizonAPIConfig.GrantType);
            }

            var client = new HttpClient();
            var verizonRequest = new HttpRequestMessage
            {
                Method = HttpMethod.Post,
                RequestUri = new Uri(_config.VerizonAPIConfig.APIUrl),
                Headers =
                        {
                            {  HttpRequestHeader.Authorization.ToString(), "Bearer " + access_token },
                            {  "authType", "OAUTH" },
                            {   "CC", "GIM" }
                        },
                Content = new StringContent(JsonConvert.SerializeObject(verizonPrequalRequest), Encoding.UTF8, "application/json")
            };

            //var testContent = JsonConvert.SerializeObject(verizonPrequalRequest);

            ServicePointManager.Expect100Continue = true;
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var verizonResponse = client.SendAsync(verizonRequest).Result.Content.ReadAsStringAsync().Result;

            VerizonResponse.ResponseObject result = JsonConvert.DeserializeObject<VerizonResponse.ResponseObject>(verizonResponse);

            if (result.exactMatchAddressIndicator == "No")
            {
                System.Threading.Thread.Sleep(10000);
                access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.VerizonAPIConfig.TokenUrl, _config.VerizonAPIConfig.ClientId, _config.VerizonAPIConfig.ClientSecret, _config.VerizonAPIConfig.Scope, _config.VerizonAPIConfig.GrantType);
                verizonPrequalRequest = _ebondedCarrierService.VerizonAutoAddressMapper(result, 1, VerizonPrequal.Locations.State);
                client = new HttpClient();
                verizonRequest = new HttpRequestMessage
                {
                    Method = HttpMethod.Post,
                    RequestUri = new Uri(_config.VerizonAPIConfig.APIUrl),
                    Headers =
                        {
                            {  HttpRequestHeader.Authorization.ToString(), "Bearer " + access_token },
                            {  "authType", "OAUTH" },
                            {   "CC", "GIM" }
                        },
                    Content = new StringContent(JsonConvert.SerializeObject(verizonPrequalRequest), Encoding.UTF8, "application/json")
                };

                //var testContent = JsonConvert.SerializeObject(verizonPrequalRequest);

                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                verizonResponse = client.SendAsync(verizonRequest).Result.Content.ReadAsStringAsync().Result;
                result = JsonConvert.DeserializeObject<VerizonResponse.ResponseObject>(verizonResponse);
            }

            //return Verizon Response
            dto = new();
            //dto.QuoteRequestId = requestId;
            dto.QuoteRequestLocationProductId = VerizonPrequal.QuoteRequestLocationProductIds[0];
            dto.RequestId = 1;
            dto.PrequalResponse = verizonResponse;
            dto.Status = "success";

            return dto;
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

            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QuerySpectrumPrequal -", SpectrumPrequalRequest.QuoteRequestLocationProductIds[0]);


            //Update status: PendingDirectCarrier
            await _quoteRepository.UpdateQuoteDetailStatus(SpectrumPrequalRequest.QuoteRequestLocationProductIds[0], QuoteDetailStatus.PendingDirectCarrier.ToString());

            int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.SpectrumPrequal),
                SpectrumPrequalRequest.QuoteRequestLocationProductIds[0]);

            var client = new Handlers.Token.TokenClient(_config.SpectrumAPIConfig.TokenUrl, _config.SpectrumAPIConfig.ClientId, _config.SpectrumAPIConfig.ClientPwd);

            //get Access Token     
            var fields = new Dictionary<string, string>();
            fields.Add("scope", _config.SpectrumAPIConfig.Scope);
            fields.Add("grant_type", _config.SpectrumAPIConfig.GrantType);
            Handlers.Token.TokenResponse chtokenresponse = client.RequestAsync(fields).Result;
            var access_token = chtokenresponse.AccessToken;

            string requestAddressquery = "trackingId={0}&address={1}&city={2}&state={3}&zip={4}&clientAddressKey={5}";
            requestAddressquery = string.Format(requestAddressquery, SpectrumPrequalRequest.QuoteRequestLocationProductIds[0], SpectrumPrequalRequest.Locations.Street, SpectrumPrequalRequest.Locations.City, SpectrumPrequalRequest.Locations.State, SpectrumPrequalRequest.Locations.Zip, "Granite");
            string charterUrl = _config.SpectrumAPIConfig.APIUrl;
            string requesturi = string.Concat(charterUrl, "?", requestAddressquery);
            SpectrumResponse.SpectrumPrequalReponse parsedObject = new SpectrumResponse.SpectrumPrequalReponse();

            using (var httpClient = new HttpClient())
            {
                httpClient.DefaultRequestHeaders.Accept.Clear();
                httpClient.DefaultRequestHeaders.Accept.Add(
                    new MediaTypeWithQualityHeaderValue("application/json"));
                //To set token as bearer token
                httpClient.SetBearerToken(access_token);
                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                var prequalResponse = httpClient.GetStringAsync(requesturi).Result;
                parsedObject = JsonConvert.DeserializeObject<SpectrumResponse.SpectrumPrequalReponse>(prequalResponse);
            }


            dto = new();
            //dto.QuoteRequestId = requestId;
            dto.QuoteRequestLocationProductId = SpectrumPrequalRequest.QuoteRequestLocationProductIds[0];
            dto.RequestId = requestId;
            dto.PrequalResponse = parsedObject;
            dto.Status = "success";



            _logger.LogInformation("EbondedCarrierController:Result", parsedObject);

            return dto;
        }

        [HttpPost("Lumen")]
        public async Task<EbondedCarrierResponse> lumenPrequalQuery(ConnectedToFiberBroadbandEvent LumenPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Lumen", LumenPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryLumenPrequal(LumenPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Result", result);

            if (result != null)
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume  Att call was  SUCCESS result: {0} ", result.Status);
                var _pimResponse = await _pimService.QueryPIMApiForBB(result.QuoteRequestLocationProductId);
                if (_pimResponse != null && _pimResponse.data != null)
                {
                    //Call CMS for COST update
                }
            }
            return result;
        }

        [HttpPost("Frontier")]
        public async Task<EbondedCarrierResponse> FrontierPrequalQuery(ConnectedToFiberBroadbandEvent FrontierPrequalRequest)
        {
            _logger.LogInformation("EbondedCarrierController:Frontier", FrontierPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryFrontierPrequal(FrontierPrequalRequest);

            _logger.LogInformation("EbondedCarrierController:Frontier", result);

            if (result != null)
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume  Att call was  SUCCESS result: {0} ", result.Status);
                var _pimResponse = await _pimService.QueryPIMApiForBB(result.QuoteRequestLocationProductId);
                if (_pimResponse != null && _pimResponse.data != null)
                {
                    //Call CMS for COST update
                }
            }

            return result;
        }

    }
}
