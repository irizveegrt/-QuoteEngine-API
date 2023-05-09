#region Using
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Domain.Configuration;
using ServiceAvailabilityAPI.Repositories;
using EventBus.Messages.Events;
using ServiceAvailabilityAPI.Models;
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
using ServiceAvailabilityAPI.Handlers.Lumen;
using ServiceAvailabilityAPI.Handlers.Frontier;
using System.Globalization;
using System.ServiceModel.Channels;
using System.Security.Cryptography.X509Certificates;
using System.IO;
using System.Text.RegularExpressions;
using SpectrumSVC;
using Domain.Model;
#endregion

namespace EbondedCarrier.Services
{
    public class EbondedCarrierService
    {
        private readonly ILogger<EbondedCarrierService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly EbondedCarrierRepository _ebondedCarrierRepository;
        private readonly EbondedCarrierHandlers _EbondedCarrierHandlers;
        private readonly NAPServicePort _napServicePort;

        //private readonly NAPServicePortChannel _napPort;

        public EbondedCarrierService(ILogger<EbondedCarrierService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, EbondedCarrierRepository ebondedCarrierRepository, NAPServicePort napServicePort, EbondedCarrierHandlers ebondedCarrierHandlers)
        {
            _logger = logger;
            _config = config.CurrentValue; 
            _quoteRepository = quoteRepository; 
            _ebondedCarrierRepository = ebondedCarrierRepository; 
            _napServicePort = napServicePort; 
            _EbondedCarrierHandlers = ebondedCarrierHandlers;
        }

        public async Task<bool> QueryNoMatchVendor(int quoteRequestLocationProductId)
        {

            _logger.LogInformation("EbondedCarrierService:QueryNoMatchPrequal - " + quoteRequestLocationProductId);

            //Update status: PendingDirectCarrier
            await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.NoEbondedCarrierFound.ToString());

            return true;

        }

        #region ComastPrequal
        /// <summary>
        /// <summary>
        /// Queries Comcast for prequalification information based on the given EbondedCarrierEvent.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The IBBRequest object containing information required for querying Comcast prequalification.</param>
        /// <returns>
        /// A Task containing the EbondedCarrierResponse with prequalification information, if successful.
        /// If unsuccessful, the response will have a PrequalResponse of false and a Status of "failed".
        /// </returns>
        /// <exception cref="NullReferenceException">Thrown when a required field in the input object is null.</exception>
        /// <exception cref="Exception">Thrown when a general exception occurs during the process.</exception>
        public async Task<EbondedCarrierResponse> QueryComcastPrequal(IBBRequest ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal {0}", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QueryComcastPrequal(ebondedCarrierEvent.Locations, quoteRequestLocationProductId);


            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (dc68d749-99e9-4d4c-bdeb-f3715c29e8e3) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (0ba3706d-9516-4ce2-abf2-4228e76f775c) Exception: {ex.Message}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        /// <summary>
        /// Queries Comcast for prequalification status of a location for a given quote request location product ID.
        /// </summary>
        /// <param name="location">The location object containing address information of the site.</param>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <returns>
        /// A task representing the asynchronous operation, with a result of type EbondedCarrierResponse.
        /// The EbondedCarrierResponse object contains information about the prequalification status, request ID and prequalification response.
        /// </returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the operation.</exception>
        /// <exception cref="Exception">Thrown when all retry attempts fail or an unexpected exception occurs.</exception>
        public async Task<EbondedCarrierResponse> QueryComcastPrequal(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal - " + quoteRequestLocationProductId);

            try
            {
                // Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.NationalAccountPrequal),
                    quoteRequestLocationProductId);

                PrequalifyOrderRequestType comcastRequest = new PrequalifyOrderRequestType();

                // Add AuthToken and URL
                comcastRequest.authToken = _config.ComastAPIConfig.AuthToken;

                // Add Location to Request
                comcastRequest.siteDetails = new SiteDetails();

                comcastRequest.siteDetails.address1 = location.Street;
                comcastRequest.siteDetails.address2 = "";
                comcastRequest.siteDetails.city = location.City;
                comcastRequest.siteDetails.state = location.State;
                comcastRequest.siteDetails.zipCode = location.Zip;

                var binding = new BasicHttpsBinding();
                binding.ReceiveTimeout = TimeSpan.FromSeconds(60); // Increase timeout if needed
                binding.SendTimeout = TimeSpan.FromSeconds(60); // Increase timeout if needed
                var endpoint = new EndpointAddress(new Uri(_config.ComastAPIConfig.AuthUrl));
                dynamic channelFactory = new ChannelFactory<NAPServicePort>(binding, endpoint);
                var serviceClient = channelFactory.CreateChannel();

                // Implement retry logic
                int maxRetries = 5;
                int retryCount = 0;
                bool success = false;
                PrequalifyOrderResponseType result = null;

                while (!success && retryCount < maxRetries)
                {
                    try
                    {
                        result = await serviceClient.prequalifyOrderAsync(comcastRequest);
                        success = true;
                    }
                    catch (Exception ex) when (ex is TimeoutException || ex is CommunicationException)
                    {
                        _logger.LogWarning($"{LoggingUtils.GetCallerName()}: Retry attempt for quoteRequestLocationProductId {quoteRequestLocationProductId}, count: {retryCount + 1}: {ex.Message}");
                        retryCount++;
                        if (retryCount >= maxRetries)
                        {
                            throw new Exception($"All {maxRetries} retry attempts failed for quoteRequestLocationProductId {quoteRequestLocationProductId}. Last exception message: {ex.Message}");
                        }
                    }
                }

                channelFactory.Close();

                // Save Comcast Response
                if (await _ebondedCarrierRepository.SaveComcastRepsonse(ComcastResponseMapper(result, requestId, quoteRequestLocationProductId)))
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = JsonConvert.SerializeObject(result).ToString();
                    if (comcastMappedStatus(result.orderDetails.siteDetails.prequalResults) == "Passed")
                    {
                        dto.Status = "success";
                    }
                    else
                    {
                        dto.Status = "failed Carrier";
                        await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.FootprintFailed.ToString());
                    }
                }
                else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (1628eee5-c656-4ca1-b00b-7a8bf922b0e8) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                // Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (97e75520-eef0-484a-9d54-fbe075072996) Exception: {ex.Message}");

                // Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        #endregion
        #region VerizonPrequal
        /// <summary>
        /// Queries Verizon Prequalification status for a given ConnectedToFiberBroadbandEvent object.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The ConnectedToFiberBroadbandEvent object containing location and product information.</param>
        /// <returns>A Task that represents the asynchronous operation, with an EbondedCarrierResponse object containing the prequalification status and additional information.</returns>
        /// <exception cref="NullReferenceException">Thrown when required properties in the ConnectedToFiberBroadbandEvent object are null or missing.</exception>
        /// <exception cref="Exception">Thrown when an unspecified error occurs during the processing of the request.</exception>
        public async Task<EbondedCarrierResponse> QueryVerzionPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryVerzionPrequal {0}", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryVerzionPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QueryVerzionPrequal(ebondedCarrierEvent.Locations, quoteRequestLocationProductId);


            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (9ea06876-02c7-4d70-b339-3f4a3a576cd8) Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (c042c56e-df12-4e35-afa7-610938f687c1) Exception: {ex.Message}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        /// <summary>
        /// Queries Verizon Prequalification API for a given location and quote request location product ID.
        /// </summary>
        /// <param name="location">The location object containing address information for the prequalification request.</param>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID associated with the prequalification request.</param>
        /// <returns>A task representing the asynchronous operation, with a result containing the EbondedCarrierResponse object.</returns>
        public async Task<EbondedCarrierResponse> QueryVerzionPrequal(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;
            //Results tables
            DataTable verzionResponse = _ebondedCarrierRepository.VerizonReponse();
            DataTable alternateAddressIn = _ebondedCarrierRepository.AlternateAddress();
            DataTable alternateAddressOut = _ebondedCarrierRepository.AlternateAddress();

            _logger.LogInformation("EbondedCarrierService:QueryVerzionPrequal - {0}", quoteRequestLocationProductId);

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.VerizonPrequal),
                    quoteRequestLocationProductId);


                EbondedCarrierRequest.Verizon.PrequalRequest verizonPrequalRequest = new EbondedCarrierRequest.Verizon.PrequalRequest();

                //map verizon request
                verizonPrequalRequest = VerizonRequestMapper(location, 1, quoteRequestLocationProductId);

                //get Access Token     
                var access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.VerizonAPIConfig.TokenUrl, _config.VerizonAPIConfig.ClientId, _config.VerizonAPIConfig.ClientSecret,
                    _config.VerizonAPIConfig.Scope, _config.VerizonAPIConfig.GrantType);

                if (access_token == null)
                {
                    System.Threading.Thread.Sleep(30000);
                    access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.VerizonAPIConfig.TokenUrl, _config.VerizonAPIConfig.ClientId, _config.VerizonAPIConfig.ClientSecret,
                    _config.VerizonAPIConfig.Scope, _config.VerizonAPIConfig.GrantType);
                }

                //Call Verizon API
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

                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                var verizonResponse = client.SendAsync(verizonRequest).Result.Content.ReadAsStringAsync().Result;

                if (HelperClass.IsValidJson(verizonResponse))
                {
                    VerizonResponse.ResponseObject result = JsonConvert.DeserializeObject<VerizonResponse.ResponseObject>(verizonResponse);
                    verzionResponse = VerizonResponseMapper(result, requestId, quoteRequestLocationProductId, alternateAddressIn, out alternateAddressOut);

                    if (result.exactMatchAddressIndicator == "No")
                    {
                        System.Threading.Thread.Sleep(10000);
                        access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.VerizonAPIConfig.TokenUrl, _config.VerizonAPIConfig.ClientId, _config.VerizonAPIConfig.ClientSecret, _config.VerizonAPIConfig.Scope, _config.VerizonAPIConfig.GrantType);
                        verizonPrequalRequest = VerizonAutoAddressMapper(result, 1, location);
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

                        ServicePointManager.Expect100Continue = true;
                        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                        verizonResponse = client.SendAsync(verizonRequest).Result.Content.ReadAsStringAsync().Result;

                        if (HelperClass.IsValidJson(verizonResponse))
                        {
                            result = JsonConvert.DeserializeObject<VerizonResponse.ResponseObject>(verizonResponse);
                            alternateAddressIn.Merge(alternateAddressOut);
                            verzionResponse = _ebondedCarrierRepository.VerizonReponse();
                            verzionResponse = VerizonResponseMapper(result, requestId, quoteRequestLocationProductId, alternateAddressIn, out alternateAddressOut);
                        }                        
                    }

                    //Save Verizon Response      
                    if (await _ebondedCarrierRepository.SaveVerizonReponse(verzionResponse, alternateAddressOut))
                    {
                        dto = new();
                        //dto.QuoteRequestId = requestId;
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = verizonResponse;
                        //dto.PrequalResponse = true;
                        dto.Status = "success";
                    }
                    else
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (bbc397db-55f4-4a21-8ed2-269afe2ffa17) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (eb97ba59-d7e5-4e4f-8a53-55b3496ed5a6) Exception: {ex.Message}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        #endregion
        #region AttPrequal
        public async Task<EbondedCarrierResponse> QueryATTPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryATTPrequal {0}", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryATTPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QueryATTPrequal(ebondedCarrierEvent.Locations, quoteRequestLocationProductId);


            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (b3acbbbd-aa70-4979-9280-f5ec6971ea28) Null Reference Exception: {ex.Message} | {ex.StackTrace}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (b78a0b4a-4b1f-498d-be37-5116d4c9d3ad) Exception: {ex.Message}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        public async Task<EbondedCarrierResponse> QueryATTPrequal(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QueryATTPrequal - " + quoteRequestLocationProductId);

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.AttPrequal),
                    quoteRequestLocationProductId);

                var access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.AttAPIConfig.TokenUrl, _config.AttAPIConfig.ClientId, _config.AttAPIConfig.ClientSecret, _config.AttAPIConfig.Scope, _config.AttAPIConfig.GrantType);

                if (access_token != null)
                {
                    //create Att Request
                    EbondedCarrierRequest.Att.AttPrequal prequalRequest = GetAttQualrequest(location, quoteRequestLocationProductId);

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

                    var test = JsonConvert.SerializeObject(prequalRequest);

                    httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

                    ServicePointManager.Expect100Continue = true;
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    var responseAtt = client.SendAsync(httpRequestMessage).Result.Content.ReadAsStringAsync().Result;

                    AttReponse.attAltAddress altAddress = new AttReponse.attAltAddress();
                    AttReponse.AttQualResponse attReponse = new AttReponse.AttQualResponse();

                    if (responseAtt.Contains("ApsException: Service not available"))
                    {
                        System.Threading.Thread.Sleep(10000);

                        for (int i = 0; i > 5; i++)
                        {

                            ServicePointManager.Expect100Continue = true;
                            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                            responseAtt = client.SendAsync(httpRequestMessage).Result.Content.ReadAsStringAsync().Result;
                            if (!responseAtt.Contains("ApsException: Service not available")) break;

                        }
                    }
                    if (responseAtt.Contains("upstream request timeout"))
                    {
                        dto = new();
                        //dto.QuoteRequestId = requestId;
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        //dto.PrequalResponse = JsonConvert.SerializeObject(attReponse);
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;

                    }

                    if (HelperClass.IsValidJson(responseAtt))
                    {
                        if (responseAtt.Contains("alternateAddresses"))
                        {
                            altAddress = JsonConvert.DeserializeObject<AttReponse.attAltAddress>(responseAtt);
                        }
                        else
                        {
                            attReponse = JsonConvert.DeserializeObject<AttReponse.AttQualResponse>(responseAtt);
                        }
                    }


                    //att response mapping
                    DataTable attresponse = _ebondedCarrierRepository.AttReponse();
                    DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                    attresponse = AttResponseMapper(attReponse, location, altAddress, requestId, quoteRequestLocationProductId, out alternateAddress);

                    //Save Att Response 
                    if (await _ebondedCarrierRepository.SaveAttRepsonse(attresponse, alternateAddress))
                    {
                        dto = new();
                        //dto.QuoteRequestId = requestId;
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = JsonConvert.SerializeObject(attReponse);
                        //dto.PrequalResponse = true;
                        dto.Status = "success";
                    } else
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }
                else
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (777b6377-3a42-40b0-aad3-3e7b9709e63c) Failed: No Token Received");
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (a4129405-370f-4730-933a-2e18f54fd223) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (4a9ce180-05c8-4db1-ab67-c844e5eda285) Exception: {ex.Message}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        #endregion
        #region SpectrumPrequal
        /// <summary>
        /// Queries the Spectrum Prequal service using the provided ConnectedToFiberBroadbandEvent object and returns an EbondedCarrierResponse.
        /// </summary>
        /// <param name="ebondedCarrierEvent">The ConnectedToFiberBroadbandEvent object containing the location and quote request location product ID for the Spectrum Prequal query.</param>
        /// <returns>
        /// A Task containing an EbondedCarrierResponse object with the QuoteRequestLocationProductId, PrequalResponse, and Status.
        /// In case of successful query, the PrequalResponse will be true and Status will be "success". In case of a failed query,
        /// the PrequalResponse will be false and Status will be "failed".
        /// </returns>
        /// <exception cref="NullReferenceException">Thrown when the provided ConnectedToFiberBroadbandEvent object or its properties are null.</exception>
        /// <exception cref="Exception">Thrown when an unspecified exception occurs during the Spectrum Prequal query.</exception>
        public async Task<EbondedCarrierResponse> QuerySpectrumPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QuerySpectrumPrequal {0}", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuerySpectrumPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QuerySpectrumPrequal(ebondedCarrierEvent.Locations, quoteRequestLocationProductId);


            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (9007755d-6f52-4ab5-8152-7582560f207a) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (bd9beb7e-2a88-418b-9eee-0bd0e7019777) Exception: {ex.Message}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        /// <summary>
        /// Queries the Spectrum Prequal service for a given location and quote request location product ID and returns an EbondedCarrierResponse.
        /// </summary>
        /// <param name="location">The location for which the Spectrum Prequal service is to be queried.</param>
        /// <param name="quoteRequestLocationProductId">The quote request location product ID associated with the location.</param>
        /// <returns>
        /// A Task containing an EbondedCarrierResponse object with the QuoteRequestLocationProductId, RequestId, PrequalResponse, and Status.
        /// In case of successful query, the PrequalResponse will be true and Status will be "success". In case of a failed query,
        /// the PrequalResponse will be false and Status will be "failed".
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when the provided location is null.</exception>
        /// <exception cref="NullReferenceException">Thrown when the result of the PartnerCoaxCheckAsync call is null.</exception>
        /// <exception cref="Exception">Thrown when all retry attempts fail for the PartnerCoaxCheckAsync call due to timeout or communication issues.</exception>
        public async Task<EbondedCarrierResponse> QuerySpectrumPrequal(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QuerySpectrumPrequal - {0}", quoteRequestLocationProductId);

            try
            {
                // Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.SpectrumPrequal),
                    quoteRequestLocationProductId);

                PartnerCoaxCheckRequest SpectrumRequest = new PartnerCoaxCheckRequest();
                if (location == null)
                {
                    throw new ArgumentNullException(nameof(location));
                }

                SpectrumRequest = SpectrumRequestMapper(location);

                var binding = new BasicHttpsBinding();
                binding.ReceiveTimeout = TimeSpan.FromSeconds(60); // Increase timeout if needed
                binding.SendTimeout = TimeSpan.FromSeconds(60); // Increase timeout if needed
                var endpoint = new EndpointAddress(new Uri(_config.SpectrumAPIConfig.APIUrl));
                dynamic channelFactory = new ChannelFactory<CPPServiceabilitySoap>(binding, endpoint);
                var serviceClient = channelFactory.CreateChannel();

                // Implement retry logic
                int maxRetries = 5;
                int retryCount = 0;
                bool success = false;
                PartnerCoaxCheckResponse result = null;

                while (!success && retryCount < maxRetries)
                {
                    try
                    {
                        result = await serviceClient.PartnerCoaxCheckAsync(SpectrumRequest);
                        success = true;
                    }
                    catch (Exception ex) when (ex is TimeoutException || ex is CommunicationException)
                    {
                        _logger.LogWarning($"{LoggingUtils.GetCallerName()}: Retry attempt for quoteRequestLocationProductId {quoteRequestLocationProductId}, count: {retryCount + 1}: {ex.Message}");
                        retryCount++;
                        if (retryCount >= maxRetries)
                        {
                            throw new Exception($"All {maxRetries} retry attempts failed for quoteRequestLocationProductId {quoteRequestLocationProductId}. Last exception message: {ex.Message}");
                        }
                    }
                }

                if (result == null)
                {
                    throw new NullReferenceException(nameof(result));
                }

                // Save Spectrum Response
                if (await _ebondedCarrierRepository.SaveSpetrumRepsonse(SpectrumResponseMapper(result, requestId, quoteRequestLocationProductId)))
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = true;
                    dto.Status = "success";
                }
                else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (245e8c20-8948-4912-a169-18b005eedbca) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (b685d0c3-f543-4ccd-ae1a-377aab1debd1) Exception: {ex.Message}");

                // Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }

            return dto;
        }
        #endregion
        #region BrightspeedPrequal
        public async Task<EbondedCarrierResponse> QueryBrightspeedPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryBrightspeedPrequal {0}", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryBrightspeedPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - a quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QueryBrightspeedPrequal(ebondedCarrierEvent.Locations, quoteRequestLocationProductId);


            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (63694327-73b8-4e72-b5b0-08909a0e58a4) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (16d27461-53af-4f1d-9f23-78095f7956f8) Exception: {ex.Message}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        public async Task<EbondedCarrierResponse> QueryBrightspeedPrequal(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QueryBrightspeedPrequal - {0}", quoteRequestLocationProductId);

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.LumenPrequal),
                    quoteRequestLocationProductId);


                //get Access Token     
                var access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.LumenAPIConfig.TokenUrl, _config.LumenAPIConfig.ClientId, _config.LumenAPIConfig.ClientSecret, "", _config.LumenAPIConfig.GrantType);

                if (access_token != null)
                {
                    LSR_PO_REQ clRequest = new LSR_PO_REQ();
                    clRequest = LumenRequestMapper(location, quoteRequestLocationProductId);
                    ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader _tmlHeader = LumenHeaderMapper();

                    var binding = new BasicHttpsBinding();
                    var endpoint = new EndpointAddress(new Uri(_config.LumenAPIConfig.APIUrl));
                    dynamic channelFactory = new ChannelFactory<CenturyLinkService.lsrport>(binding, endpoint);
                    var serviceClient = channelFactory.CreateChannel();
                    LSR_PO_RESP BrightspeedResponse = new LSR_PO_RESP();

                    using (new OperationContextScope((IClientChannel)serviceClient))
                    {
                        HttpRequestMessageProperty request = new HttpRequestMessageProperty();

                        MessageHeader tmlHeader = MessageHeader.CreateHeader("tMLHeader", "http://tml.t1m1.org/tML.Transport.xsd", _tmlHeader);
                        OperationContext.Current.OutgoingMessageHeaders.Add(tmlHeader);
                        request.Headers["Authorization"] = string.Format("Bearer {0}", access_token);

                        OperationContext.Current.OutgoingMessageProperties[HttpRequestMessageProperty.Name] = request;

                        //var test = Serializer.SerializeToXmlString(clRequest);

                        var result = await serviceClient.processSyncRequestAsync(Serializer.SerializeToXmlString(clRequest));
                        BrightspeedResponse = Serializer.DeserializeFromXmlString<LSR_PO_RESP>(result);
                    }

                    if (BrightspeedResponse?.ADDR_VAL_RESP != null && BrightspeedResponse?.ADDR_VAL_RESP?.SVC_ADDR_INFO?.SVC_ADDR_RANGE?.Length > 0)
                    {
                        DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                        alternateAddress = LumenAltAddressMapper(BrightspeedResponse.ADDR_VAL_RESP.SVC_ADDR_INFO.SVC_ADDR_RANGE);
                    }

                    //Save Lumen Response                           
                    if (await _ebondedCarrierRepository.SaveLumenRepsonse(BrightspeedResponseMapper(BrightspeedResponse, requestId, quoteRequestLocationProductId)))
                    {
                        dto = new();
                        //dto.QuoteRequestId = requestId;
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = Serializer.SerializeToXmlString(BrightspeedResponse);
                        dto.Status = "success";
                    } else
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }
                else
                {
                    _logger.LogInformation("EbondedCarrierService Brightspeed Token failed");
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }

            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (1e80e8da-61e9-46f8-8a81-8c2f98ba6c5b) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.FootprintFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (ac9945f7-96ac-4204-b3e8-166b1d4e663b) quoteRequestLocationProductId: {quoteRequestLocationProductId} Exception: {ex.Message}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.FootprintFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        #endregion
        #region LumenPrequal
        public async Task<EbondedCarrierResponse> QueryLumenPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QuerySpectrumPrequal {0}", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuerySpectrumPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QueryLumenPrequal(ebondedCarrierEvent.Locations, quoteRequestLocationProductId);
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (a663d41e-efd4-4b6a-b462-7372c119b203) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (06465fb2-2d5c-4864-ae9c-42187b82c71a) Exception: {ex.Message}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        public async Task<EbondedCarrierResponse> QueryLumenPrequal(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QueryLumenPrequal - {0}", quoteRequestLocationProductId);

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.LumenPrequal),
                    quoteRequestLocationProductId);


                //get Access Token     
                var access_token = _EbondedCarrierHandlers.GenerateOAuth2TokenAsync(_config.LumenAPIConfig.TokenUrl, _config.LumenAPIConfig.ClientId, _config.LumenAPIConfig.ClientSecret, "", _config.LumenAPIConfig.GrantType);

                if (access_token != null)
                {
                    LSR_PO_REQ clRequest = new LSR_PO_REQ();
                    clRequest = LumenRequestMapper(location, quoteRequestLocationProductId);
                    ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader _tmlHeader = LumenHeaderMapper();

                    var binding = new BasicHttpsBinding();
                    var endpoint = new EndpointAddress(new Uri(_config.LumenAPIConfig.APIUrl));
                    dynamic channelFactory = new ChannelFactory<CenturyLinkService.lsrport>(binding, endpoint);
                    var serviceClient = channelFactory.CreateChannel();
                    LSR_PO_RESP LumenResponse = new LSR_PO_RESP();

                    using (new OperationContextScope((IClientChannel)serviceClient))
                    {
                        HttpRequestMessageProperty request = new HttpRequestMessageProperty();

                        MessageHeader tmlHeader = MessageHeader.CreateHeader("tMLHeader", "http://tml.t1m1.org/tML.Transport.xsd", _tmlHeader);
                        OperationContext.Current.OutgoingMessageHeaders.Add(tmlHeader);
                        request.Headers["Authorization"] = string.Format("Bearer {0}", access_token);

                        OperationContext.Current.OutgoingMessageProperties[HttpRequestMessageProperty.Name] = request;

                        //var test = Serializer.SerializeToXmlString(clRequest);

                        var result = await serviceClient.processSyncRequestAsync(Serializer.SerializeToXmlString(clRequest));
                        LumenResponse = Serializer.DeserializeFromXmlString<LSR_PO_RESP>(result);
                    }

                    if (LumenResponse?.ADDR_VAL_RESP != null && LumenResponse?.ADDR_VAL_RESP?.SVC_ADDR_INFO?.SVC_ADDR_RANGE?.Length > 0)
                    {
                        DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                        alternateAddress = LumenAltAddressMapper(LumenResponse.ADDR_VAL_RESP.SVC_ADDR_INFO.SVC_ADDR_RANGE);
                    }

                    //Save Lumen Response                           
                    if (await _ebondedCarrierRepository.SaveLumenRepsonse(LumenResponseMapper(LumenResponse, requestId, quoteRequestLocationProductId)))
                    {
                        dto = new();
                        //dto.QuoteRequestId = requestId;
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = Serializer.SerializeToXmlString(LumenResponse);
                        dto.Status = "success";
                    } else
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }
                else
                {
                    _logger.LogInformation("EbondedCarrierService Lumen Token failed");
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (4fdf3496-5108-47f4-9d9b-7446e3c24cd6) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.FootprintFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (690b5c43-68c4-4f7d-bcae-b49a924af144) Exception: {ex.Message}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.FootprintFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        #endregion
        #region FrontierPrequal
        public async Task<EbondedCarrierResponse> QueryFrontierPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryFrontierPrequal {0}", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryFrontierPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QueryFrontierPrequal(ebondedCarrierEvent.Locations, quoteRequestLocationProductId);
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (1458437c-8b38-4a8e-8a25-14ee467e3367) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (f7d6f057-f9f6-4e37-9de8-6c65532db1a7) Exception: {ex.Message}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        public async Task<EbondedCarrierResponse> QueryFrontierPrequal(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QueryFrontierPrequal - " + quoteRequestLocationProductId);

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.NationalAccountPrequal),
                    quoteRequestLocationProductId);

                //Map request
                localserviceporequestLoopqualificationdsl frontierRequest = new localserviceporequestLoopqualificationdsl();
                frontierRequest = frontierRequestMapper(location, quoteRequestLocationProductId, false);
                localserviceporequest lsr = new localserviceporequest() { Item = frontierRequest };
                FrontierSoapHeader.SecurityHeader securityHeader = FrontierHeaderSecurity();
                ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader tmlHeader = FrontierHeaderTml();

                X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadOnly);

                var binding = new BasicHttpsBinding();
                var endpoint = new EndpointAddress(new Uri(_config.FrontierAPIConfig.APIUrl));
                dynamic channelFactory = new ChannelFactory<FrontierRequest.lsrport>(binding, endpoint);


                var cert = store.Certificates.Find(X509FindType.FindBySubjectName, _config.FrontierAPIConfig.CertName, true);
                if (cert.Count > 0)
                {
                    channelFactory.Credentials.ClientCertificate.Certificate = cert[0];


                    var serviceClient = channelFactory.CreateChannel();
                    binding.Security.Transport.ClientCredentialType = HttpClientCredentialType.Certificate;
                    localserviceporesponse FrontierResponse = new localserviceporesponse();

                    using (new OperationContextScope((IClientChannel)serviceClient))
                    {
                        HttpRequestMessageProperty request = new HttpRequestMessageProperty();

                        MessageHeader SecurityHeader = MessageHeader.CreateHeader("Security", "http://schemas.xmlsoap.org/ws/2002/07/secext", securityHeader);
                        OperationContext.Current.OutgoingMessageHeaders.Add(SecurityHeader);


                        MessageHeader _tmlHeader = MessageHeader.CreateHeader("tMLHeader", "http://tml.t1m1.org/tML.Transport.xsd", tmlHeader);
                        OperationContext.Current.OutgoingMessageHeaders.Add(_tmlHeader);
                        var result = await serviceClient.processSyncRequestAsync(Serializer.SerializeToXmlString(lsr));
                        FrontierResponse = Serializer.DeserializeFromXmlString<localserviceporesponse>(result);
                    }


                    localserviceporesponseLoopqualificationdslresponse objResponseItem = (localserviceporesponseLoopqualificationdslresponse)FrontierResponse.Item;

                    //frontier alt address
                    DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                    if (objResponseItem.location.Length > 1) { alternateAddress = MapFrontierAltAddress(objResponseItem.location); };

                    //Save frontier Response                               
                    if (await _ebondedCarrierRepository.SaveFrontierResponse(FrontierResponseMapper(objResponseItem, requestId, quoteRequestLocationProductId)))
                    {
                        dto = new();
                        //dto.QuoteRequestId = requestId;
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = Serializer.SerializeToXmlString(FrontierResponse);
                        dto.Status = "success";
                    } else
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }
                else
                {
                    _logger.LogInformation("EbondedCarrierService Failed QueryFrontierPrequal: No Certificate Found " + _config.FrontierAPIConfig.CertName);
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (ded181d8-ff4e-46c3-89e1-78fb976bb68d) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (094e4236-fd75-4e62-a30e-c0f8c37d28ce) Exception: {ex.Message}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        #endregion
        #region ZiplyPrequal
        public async Task<EbondedCarrierResponse> QueryZiplyPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryZiplyPrequal {0}", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryZiplyPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QueryZiplyPrequal(ebondedCarrierEvent.Locations, quoteRequestLocationProductId);
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (2173a994-b022-42e4-9c79-9ac1a5b0694b) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (c2d827a8-1496-4ab0-85db-9a63b26df58c) Exception: {ex.Message}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        public async Task<EbondedCarrierResponse> QueryZiplyPrequal(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QueryZipleyPrequal - {0}", quoteRequestLocationProductId);

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.ZiplyPrequal),
                    quoteRequestLocationProductId);

                //Map request
                localserviceporequestLoopqualificationdsl ziplyRequest = new localserviceporequestLoopqualificationdsl();
                ziplyRequest = frontierRequestMapper(location, quoteRequestLocationProductId, true);
                localserviceporequest lsr = new localserviceporequest() { Item = ziplyRequest };
                FrontierSoapHeader.SecurityHeader securityHeader = FrontierHeaderSecurity();
                ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader tmlHeader = ZiplyHeaderTml();

                X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadOnly);

                var binding = new BasicHttpsBinding();
                var endpoint = new EndpointAddress(new Uri(_config.ZiplyAPIConfig.APIUrl));
                dynamic channelFactory = new ChannelFactory<FrontierRequest.lsrport>(binding, endpoint);


                var cert = store.Certificates.Find(X509FindType.FindBySubjectName, _config.ZiplyAPIConfig.CertName, true);
                if (cert.Count > 0)
                {
                    channelFactory.Credentials.ClientCertificate.Certificate = cert[0];


                    var serviceClient = channelFactory.CreateChannel();
                    binding.Security.Transport.ClientCredentialType = HttpClientCredentialType.Certificate;
                    localserviceporesponse ZiplyResponse = new localserviceporesponse();

                    using (new OperationContextScope((IClientChannel)serviceClient))
                    {
                        HttpRequestMessageProperty request = new HttpRequestMessageProperty();

                        MessageHeader SecurityHeader = MessageHeader.CreateHeader("Security", "http://schemas.xmlsoap.org/ws/2002/07/secext", securityHeader);
                        OperationContext.Current.OutgoingMessageHeaders.Add(SecurityHeader);


                        MessageHeader _tmlHeader = MessageHeader.CreateHeader("tMLHeader", "http://tml.t1m1.org/tML.Transport.xsd", tmlHeader);
                        OperationContext.Current.OutgoingMessageHeaders.Add(_tmlHeader);
                        var result = await serviceClient.processSyncRequestAsync(Serializer.SerializeToXmlString(lsr));
                        ZiplyResponse = Serializer.DeserializeFromXmlString<localserviceporesponse>(result);
                    }


                    localserviceporesponseLoopqualificationdslresponse objResponseItem = (localserviceporesponseLoopqualificationdslresponse)ZiplyResponse.Item;

                    //frontier alt address
                    DataTable alternateAddress = _ebondedCarrierRepository.AlternateAddress();
                    if (objResponseItem.location.Length > 1) { alternateAddress = MapFrontierAltAddress(objResponseItem.location); };
                    //Save frontier Response                               
                    if (await _ebondedCarrierRepository.SaveZiplyResponse(ZiplyResponseMapper(objResponseItem, requestId, quoteRequestLocationProductId)))
                    {
                        dto = new();
                        //dto.QuoteRequestId = requestId;
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = JsonConvert.SerializeObject(objResponseItem);
                        dto.Status = "success";
                    } else
                    {
                        dto = new();
                        dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                        dto.RequestId = requestId;
                        dto.PrequalResponse = false;
                        dto.Status = "failed";
                        return dto;
                    }
                }
                else
                {
                    _logger.LogInformation("EbondedCarrierService Failed QueryZiplyPrequal: No Certificate Found " + _config.FrontierAPIConfig.CertName);
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (6899ddcb-3624-4b27-a133-63e40b5c9649) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (ed5b5882-172f-420e-a094-9bcb061f4a9d) Exception: {ex.Message}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        #endregion
        #region WindstreamPrequal
        public async Task<EbondedCarrierResponse> QueryWindstreamPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryWindstream Prequal {0}", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryWindstream Prequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QueryWindstreamPrequal(ebondedCarrierEvent.Locations, quoteRequestLocationProductId);
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (ad5c450a-c36f-41b9-86b8-1dbafc93a1a0) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (d66b51b8-0d84-44ee-9f9a-c2711e3c5682) Exception: {ex.Message}");
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        public async Task<EbondedCarrierResponse> QueryWindstreamPrequal(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QueryWindstreamPrequal - " + quoteRequestLocationProductId);

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.NationalAccountPrequal),
                    quoteRequestLocationProductId);

                EbondedCarrierRequest.Windstream.WindstreamRequest WSRequest = WindstreamRequestMapper(location);
                WindstreamResponse.WindstreamPrequalResponse WindstreamResponse = new WindstreamResponse.WindstreamPrequalResponse();

                string jsonRequest = JsonConvert.SerializeObject(WSRequest, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                string responseWS = string.Empty;

                //used for debugging
                _logger.LogInformation("EbondedCarrierService:QueryWindstreamPrequal - " + quoteRequestLocationProductId + "; jsonRequest - " + jsonRequest);

                using (var httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Accept.Clear();

                    ServicePointManager.Expect100Continue = true;
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");
                    responseWS = httpClient.PostAsync(_config.WindstreamAPIConfig.APIUrl, content).Result.Content.ReadAsStringAsync().Result;
                }

                if (HelperClass.IsValidJson(responseWS))
                {
                    if (responseWS.Contains("error") || responseWS.Contains("ERROR")) responseWS = responseWS.Replace("[]", "{}").Replace("\"addressInfo\":{}", "\"addressInfo\":[]");
                    WindstreamResponse = JsonConvert.DeserializeObject<WindstreamResponse.WindstreamPrequalResponse>(responseWS);
                }

                //Save frontier Response                              
                if (await _ebondedCarrierRepository.SaveWindstreamResponse(WindstreamResponseMapper(WindstreamResponse, requestId, quoteRequestLocationProductId)))
                {
                    dto = new();
                    //dto.QuoteRequestId = requestId;
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = responseWS;
                    dto.Status = "success";
                } else
                {
                    dto = new();
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = false;
                    dto.Status = "failed";
                    return dto;
                }

            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (3a90cb8a-e029-42f7-9713-9c0f46b8dd04) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (e3f9225b-c687-4746-870e-3f1583f3b230) Exception: {ex.Message}");

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.EbondedCarrierFailed.ToString());
                dto = new();
                dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                dto.PrequalResponse = false;
                dto.Status = "failed";
                return dto;
            }
            return dto;
        }
        #endregion
        #region mappers
        #region Comcast
        public DataTable ComcastResponseMapper(PrequalifyOrderResponseType comcastResponse, int RequestID, int QuoteLocationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.ComcastTable();
            DataRow dr = dt.NewRow();


            dr["RequestID"] = RequestID;
            dr["QuoteLocationProductID"] = QuoteLocationProductID;
            dr["ErrorMessage"] = comcastResponse.orderDetails.message;
            dr["ServiceabilityId"] = comcastResponse.orderDetails.serviceabilityId;
            dr["Address1"] = comcastResponse.orderDetails.siteDetails.address1;
            dr["Address2"] = comcastResponse.orderDetails.siteDetails.address2;
            dr["City"] = comcastResponse.orderDetails.siteDetails.city;
            dr["State"] = comcastResponse.orderDetails.siteDetails.state;
            dr["ZipCode"] = comcastResponse.orderDetails.siteDetails.zipCode;

            dr["PrequalResults"] = comcastResponse.orderDetails.siteDetails.prequalResults;
            dr["PrequalMappedStatus"] = comcastMappedStatus(comcastResponse.orderDetails.siteDetails.prequalResults);


            dr["GraniteProductFamily"] = "Broadband";
            dr["GraniteProductType"] = "";
            dr["GraniteProductDescription"] = "INTERNET ACCESS";
            dr["GraniteProductGroup"] = "COAX";
            dr["GraniteProductDetail1"] = "";
            dr["GraniteProductDetail2"] = "";
            dr["GraniteProductDetail3"] = "";
            dr["GraniteAccessType"] = "CABLE";
            dr["GraniteVendor"] = "Comcast";
            dr["GraniteSpeed"] = comcastResponse.orderDetails.productDetails.downloadSpeed;
            if (comcastResponse.orderDetails.productDetails.downloadSpeed != null) dr["GraniteSpeedUnit"] = comcastResponse.orderDetails.productDetails.downloadSpeed.ToString()[(comcastResponse.orderDetails.productDetails.downloadSpeed.Length - 3)..];

            dt.Rows.Add(dr);

            return dt;
        }
        public string comcastMappedStatus(string requalResponse)
        {
            return requalResponse switch
            {
                "System Error" => "Passed",
                "Existing Comcast Network at Address" => "Passed",
                "Comcast Network in Close Proximity" => "Passed",
                "Comcast Service Nearby" => "Passed",
                "Comcast Services Identified at address" => "Passed",
                "In Comcast Territory" => "Passed",
                "Invalid Address - Zip Code in Comcast Territory" => "Passed",
                "Invalid Address - Zip Code not in Comcast Territory" => "Failed",
                "Not in Comcast Territory" => "Failed",
                _ => "Failed",
            };
        }
        #endregion
        #region Verzion
        public EbondedCarrierRequest.Verizon.PrequalRequest VerizonRequestMapper(Location location, int quoteID, int quotelocationID)
        {
            EbondedCarrierRequest.Verizon.PrequalRequest VerizonRequestMapped = new EbondedCarrierRequest.Verizon.PrequalRequest();

            VerizonRequestMapped.messageId = "GRT" + quoteID;
            VerizonRequestMapped.interactionDate = DateTime.Now.ToString();
            VerizonRequestMapped.companyCode = "GIM";
            VerizonRequestMapped.stateOrProvince = location.State;
            VerizonRequestMapped.workingTelephoneNumber = null;

            VerizonRequestMapped.address = VerizonAddressMapper(location);


            return VerizonRequestMapped;
        }
        public EbondedCarrierRequest.Verizon.AddressInput VerizonAddressMapper(Location prequalLocation)
        {
            EbondedCarrierRequest.Verizon.AddressInput address = new EbondedCarrierRequest.Verizon.AddressInput();

            string[] sAddrParts = null; //Used to split the address into its constituent parts
            string[] sAddrLines = new string[2]; //Used to split addresses if provided with multiple lines
            string[] sSubLocParts = null; //Used to split address sub locations
            string sCurSubLocType = string.Empty;
            string sCurSubLocVal = string.Empty;
            List<string> StreetTypeList = null;
            StringCollection StreetDirectionals = null;
            Dictionary<string, string> sStreetIdentifiers = null;
            string StreetAddress_Line1 = "";
            string StreetAddress_Line2 = "";
            string streetShort = "";
            Regex rgx = new Regex("[^a-zA-Z0-9 -]");


            try
            {
                //Load Verizon Mapping References              
                StreetTypeList = _ebondedCarrierRepository.GetCommonStreetTypeList();
                StreetDirectionals = _ebondedCarrierRepository.LoadStreetDirectional();
                sStreetIdentifiers = _ebondedCarrierRepository.VerizonThoroughfare();

                prequalLocation.Street = rgx.Replace(prequalLocation.Street, "");
                prequalLocation.Street = prequalLocation.Street.ToUpper();

                if ((!string.IsNullOrEmpty(prequalLocation.Street) && prequalLocation.Street.Contains(" ")))
                // || (!string.IsNullOrEmpty(StreetAddress_Line2) && StreetAddress_Line2.Contains(" ")))
                {
                    //Make sure the address wasn't submitted as multiple lines in 1 string
                    if (!string.IsNullOrEmpty(prequalLocation.Street) && prequalLocation.Street.Contains(Environment.NewLine))
                    {
                        //If no value was provided for line 2 of the address, use that to store the remaining line values
                        if (string.IsNullOrEmpty(StreetAddress_Line2))
                        {
                            prequalLocation.Street = sAddrLines[0];

                            for (int iAddLines = 1; iAddLines < sAddrLines.Length; iAddLines++)
                            {
                                if (!string.IsNullOrEmpty(StreetAddress_Line2))
                                    StreetAddress_Line2 += " ";

                                StreetAddress_Line2 += sAddrLines[iAddLines];
                            }
                        }
                        else //Line 2 was used for something else, so just merge the lines into a 1 line string separated by commas
                            prequalLocation.Street = string.Join(", ", sAddrLines);

                        //Clean up
                        if (sAddrLines != null)
                        {
                            Array.Clear(sAddrLines, 0, sAddrLines.Length);
                            Array.Resize(ref sAddrLines, 0);
                            sAddrLines = null;
                        }
                    }



                    if (!string.IsNullOrEmpty(prequalLocation.Street) && prequalLocation.Street.Contains(" "))
                    {
                        sAddrLines = prequalLocation.Street.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        int intStreetType = -1;
                        int prevStreetType = -1;
                        foreach (string str in sAddrLines)
                        {
                            if (Array.IndexOf(StreetTypeList.ToArray(), str.ToUpper()) != -1) intStreetType = Array.IndexOf(StreetTypeList.ToArray(), str.ToUpper());

                            if (intStreetType == -1 || prevStreetType != intStreetType)
                            {
                                StreetAddress_Line1 += str + " ";
                                if (intStreetType != -1 && prevStreetType == -1) prevStreetType = intStreetType;
                            }

                        }

                        if (intStreetType != -1)
                        {
                            sAddrLines = prequalLocation.Street.Split(StreetTypeList[intStreetType].ToString(), StringSplitOptions.RemoveEmptyEntries);
                            if (prevStreetType == -1)
                            {
                                sAddrLines[0] = StreetAddress_Line1 + char.ToUpper(StreetTypeList[intStreetType].ToString().First()) + (StreetTypeList[intStreetType].ToString().Substring(1).ToLower());
                            }
                            else if (prevStreetType == intStreetType || prevStreetType != intStreetType)
                            {
                                sAddrLines[0] = StreetAddress_Line1;
                            }
                            else
                            {
                                sAddrLines[0] = StreetAddress_Line1.Split(StreetTypeList[intStreetType].ToString())[0].ToString();
                            }
                        }
                        else
                        {
                            sAddrLines[0] = StreetAddress_Line1;
                        }



                        if (sAddrLines.Length > 1) StreetAddress_Line2 = sAddrLines[1].TrimStart(' ');
                        sAddrParts = sAddrLines[0].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                        //The first piece will always be the street number
                        //if(sAddrParts[0].IsNumeric())
                        address.houseNumber = sAddrParts[0];
                        bool IsExists = false;
                        bool stTypefound = false;
                        
                        //Evaluate the remaining parts and determine what they mean
                        for (int iAddParts = sAddrParts.Length - 1; iAddParts >= 1; iAddParts--)
                        {
                            bool isNumber = false;
                            int Number;

                            //isNumber = int.TryParse(sAddrParts[iAddParts].Trim(), out Number);
                            //if (isNumber && !firstnumCheck)
                            //{
                            //    if (!string.IsNullOrEmpty(address.houseNumber))
                            //        address.houseNumber = prequalLocation.Street.Replace(sAddrParts[0], "");

                            //    else
                            //        address.houseNumber = prequalLocation.Street;

                            //    break; // stop further checking of street type
                            //}
                            //if street type found please stop checking further for street type
                            //already checked for first number
                            
                            if (!stTypefound)
                                IsExists = StreetTypeList.Contains(sAddrParts[iAddParts].Trim().ToUpper());
                            //Consider it a street number until a non-numeric value is found
                            if (IsExists && !stTypefound)
                            {
                                address.thoroughfare += sAddrParts[iAddParts];
                                stTypefound = true;
                            }

                            else if (string.IsNullOrEmpty(address.streetName) && string.IsNullOrEmpty(address.streetPrefix) && isNumber)
                                address.houseNumber += (" " + sAddrParts[iAddParts]);
                            //Check the list of known street types if the street's name has already been found
                            else if ((iAddParts == (sAddrParts.Length - 1)) || (!string.IsNullOrEmpty(address.streetName) && sStreetIdentifiers.TryGetValue(sAddrParts[iAddParts], out streetShort)))
                            {
                                //Account for addresses like '123 Main Street SW' where 'Street' would be the StreetType and 'SW' the suffix
                                if (!string.IsNullOrEmpty(address.thoroughfare) || StreetDirectionals.Contains(sAddrParts[iAddParts]))
                                {
                                    if (StreetDirectionals.Contains(sAddrParts[iAddParts]))
                                    {
                                        if (!string.IsNullOrEmpty(address.streetSuffix))
                                            address.streetSuffix += ", ";

                                        address.streetSuffix = sAddrParts[iAddParts];
                                        //Check if after directinal numric entry then stop checking for street type further
                                        if (int.TryParse(sAddrParts[iAddParts - 1], out Number))
                                        {
                                            address.streetName = prequalLocation.Street.Remove(prequalLocation.Street.LastIndexOf(address.streetSuffix));
                                            if (!string.IsNullOrEmpty(address.houseNumber))
                                                address.streetName = address.streetName.Replace(address.houseNumber, "");
                                            //stop checking further for street type
                                            break;
                                        }
                                    }
                                    else if (IsExists && !stTypefound)
                                    {
                                        address.thoroughfare += " ";
                                        address.thoroughfare += sAddrParts[iAddParts];
                                    }
                                    else
                                    {
                                        address.streetName = sAddrParts[iAddParts] + address.streetName;
                                    }

                                }
                                else if (IsExists && !stTypefound)
                                    address.thoroughfare += sAddrParts[iAddParts];
                                else
                                {
                                    // add string in same order as it was before since iterating in reverse order
                                    if (!string.IsNullOrEmpty(address.streetName))
                                        address.streetName = string.Concat(" ", address.streetName);
                                    string temp = sAddrParts[iAddParts];
                                    address.streetName = address.streetName + temp;
                                }
                            }
                            else
                            {
                                //If the StreetName and StreetPrefix hasn't been identified yet, look in the list of known prefixes
                                if (string.IsNullOrEmpty(address.streetName) && string.IsNullOrEmpty(address.streetPrefix) &&
                                    StreetDirectionals.Contains(sAddrParts[iAddParts]))
                                    address.streetPrefix = sAddrParts[iAddParts];
                                //Check if street name identified and directinal prefix exists
                                else if (!string.IsNullOrEmpty(address.streetName) && string.IsNullOrEmpty(address.streetPrefix) &&
                                   StreetDirectionals.Contains(sAddrParts[iAddParts]))
                                    address.streetPrefix = sAddrParts[iAddParts];
                                else
                                {
                                    string name = string.Empty;
                                    //The only other piece this value can be is the StreetName
                                    if (!string.IsNullOrEmpty(address.streetName))
                                        address.streetName = string.Concat(" ", address.streetName);
                                    name = sAddrParts[iAddParts];
                                    //Add string in the left to keep street name same order as iterating in reverse order to check for number ending street name first.
                                    address.streetName = name + "" + address.streetName;

                                }
                            }

                        }
                    }
                }
                else
                    address.streetName = prequalLocation.Street; //No way to determine the address components so use StreetName as the default value holder

                if (!string.IsNullOrEmpty(StreetAddress_Line2))
                {
                    if (StreetAddress_Line2.Contains(","))
                    {
                        //The sub-location type contains multiple identifiers; for each identifier, use the 1st word as the type and the remaining as the value
                        sAddrLines = StreetAddress_Line2.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                        for (int iLocTypeParts = 0; iLocTypeParts < sAddrLines.Length; iLocTypeParts++)
                        {
                            sCurSubLocType = string.Empty;
                            sCurSubLocVal = string.Empty;

                            if (sAddrLines[iLocTypeParts].Contains(" "))
                                sSubLocParts = sAddrLines[iLocTypeParts].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            else
                            {
                                sSubLocParts = new string[] { };

                                Array.Resize(ref sSubLocParts, 1);
                                sSubLocParts[0] = sAddrLines[iLocTypeParts].Trim();
                            }

                            //Break the sublocation into it's constituent parts
                            sCurSubLocType = sSubLocParts[0].Trim();

                            if (sSubLocParts.Length > 1)
                            {
                                for (int iSubLocParts = 1; iSubLocParts < sSubLocParts.Length; iSubLocParts++)
                                {
                                    if (!string.IsNullOrEmpty(sCurSubLocVal))
                                        sCurSubLocVal += " ";

                                    sCurSubLocVal += sSubLocParts[iSubLocParts].Trim();
                                }
                            }

                            //Store the sub location values into the appropriate fields
                            switch (iLocTypeParts)
                            {
                                case 0:
                                    address.unitType = sCurSubLocType;
                                    address.unitValue = sCurSubLocVal;

                                    break;

                                case 1:
                                    address.elevationType = sCurSubLocType;
                                    address.elevationValue = sCurSubLocVal;

                                    break;

                                default:
                                    if (string.IsNullOrEmpty(address.structureType))
                                    {
                                        address.structureType = sCurSubLocType;
                                        address.structureValue = sCurSubLocVal;
                                    }
                                    else //If there's anything left after the 3rd sub location, put it all into the SubLocation3Value
                                    {
                                        address.structureType += ", " + sCurSubLocType;

                                        if (!string.IsNullOrEmpty(sCurSubLocVal))
                                            address.structureValue += " " + sCurSubLocVal;
                                    }

                                    break;
                            }
                        }

                        //Clean up
                        if (sAddrLines != null)
                        {
                            Array.Clear(sAddrLines, 0, sAddrLines.Length);
                            Array.Resize(ref sAddrLines, 0);
                            sAddrLines = null;
                        }
                    }
                    else if (StreetAddress_Line2.Contains(" "))
                    {
                        //The first part of the 2nd line is the type, the remaining is the value (e.g. Apartment 700)
                        address.unitType = StreetAddress_Line2.Substring(0, StreetAddress_Line2.IndexOf(" ", StringComparison.OrdinalIgnoreCase)).Trim();
                        address.unitValue = StreetAddress_Line2.Substring(StreetAddress_Line2.IndexOf(" ", StringComparison.OrdinalIgnoreCase)).Trim();
                    }
                    else
                        address.unitType = StreetAddress_Line2;
                }

                //Populate the remaining fields
                address.city = (!string.IsNullOrEmpty(prequalLocation.City)) ? prequalLocation.City.Trim() : string.Empty;
                address.zipCode = (!string.IsNullOrEmpty(prequalLocation.Zip)) ? prequalLocation.Zip.Trim() : string.Empty;
                //ret_paAddress.StateOrProvince = (!string.IsNullOrEmpty(StateOrProv)) ? StateOrProv.Trim() : string.Empty;
                //address = (!string.IsNullOrEmpty(CountryName)) ? CountryName.Trim() : string.Empty;

                //Clean up the return values
                // ret_paAddress = AddressParser_LeftOver(ret_paAddress, _sStreetDirectionals);

                address.streetName = (!string.IsNullOrEmpty(address.streetName)) ? address.streetName.Trim() : string.Empty;
                address.houseNumber = (!string.IsNullOrEmpty(address.houseNumber)) ? address.houseNumber.Trim() : string.Empty;
                address.streetPrefix = (!string.IsNullOrEmpty(address.streetPrefix)) ? address.streetPrefix.Trim() : string.Empty;
                address.thoroughfare = (!string.IsNullOrEmpty(address.thoroughfare)) ? address.thoroughfare.Trim() : string.Empty;
                address.streetSuffix = (!string.IsNullOrEmpty(address.streetSuffix)) ? address.streetSuffix.Trim() : string.Empty;
                //ret_paAddress.SubLocationType = (!string.IsNullOrEmpty(ret_paAddress.SubLocationType)) ? ret_paAddress.SubLocationType.Trim() : string.Empty;
                //ret_paAddress.SubLocationValue = (!string.IsNullOrEmpty(ret_paAddress.SubLocationValue)) ? ret_paAddress.SubLocationValue.Trim() : string.Empty;
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (2381e9cb-c433-4322-bee3-4746387199b6) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (501cbb6a-f31d-4d22-8b56-4a207ed71cd2) Exception: {ex.Message}");
            }
            finally
            {
                //Clean up
                if (sSubLocParts != null)
                {
                    Array.Clear(sSubLocParts, 0, sSubLocParts.Length);
                    Array.Resize(ref sSubLocParts, 0);
                    sSubLocParts = null;
                }

                if (sAddrParts != null)
                {
                    Array.Clear(sAddrParts, 0, sAddrParts.Length);
                    Array.Resize(ref sAddrParts, 0);
                    sAddrParts = null;
                }

                if (sAddrLines != null)
                {
                    Array.Clear(sAddrLines, 0, sAddrLines.Length);
                    Array.Resize(ref sAddrLines, 0);
                    sAddrLines = null;
                }
            }

            return address;
        }
        public EbondedCarrierRequest.Verizon.PrequalRequest VerizonAutoAddressMapper(VerizonResponse.ResponseObject verizonMappedResponse, int quoteID, Location location)
        {
            EbondedCarrierRequest.Verizon.PrequalRequest prequalRequest = new EbondedCarrierRequest.Verizon.PrequalRequest();

            prequalRequest.messageId = "GRT" + quoteID;
            prequalRequest.interactionDate = DateTime.Now.ToString();
            prequalRequest.companyCode = "GIM";
            prequalRequest.stateOrProvince = location.State;
            prequalRequest.workingTelephoneNumber = "";

            if (verizonMappedResponse.exactMatchAddressIndicator == "No")
            {
                List<VerizonResponse.AddressOutput> addressOutputs = verizonMappedResponse.address;
                if (addressOutputs != null)
                {
                    int TotalRows = addressOutputs.Count;

                    int houseNumber = addressOutputs.Where(x => x.houseNumber.Contains(addressOutputs[0].houseNumber.ToString())).Count();
                    int streetName = addressOutputs.Where(x => x.streetName.Contains(addressOutputs[0].streetName.ToString())).Count();
                    int city = addressOutputs.Where(x => x.city.Contains(addressOutputs[0].city.ToString())).Count();
                    int zipCode = addressOutputs.Where(x => x.zipCode.Contains(addressOutputs[0].zipCode.ToString())).Count();
                    VerizonResponse.AddressOutput firstUnit = addressOutputs.Where(x => x.unitValue.Contains("100")).FirstOrDefault();

                    if (TotalRows == houseNumber && TotalRows == streetName && TotalRows == zipCode)
                    {
                        int i = addressOutputs.Count == 1 ? 0 : 1;
                        if (firstUnit == null && addressOutputs[i].zipCode == location.Zip)
                        {
                            prequalRequest.address = new EbondedCarrierRequest.Verizon.AddressInput();
                            prequalRequest.address.addressId = addressOutputs[i].addressId;
                            prequalRequest.address.city = addressOutputs[i].city;
                            prequalRequest.address.elevationType = addressOutputs[i].elevationType;
                            prequalRequest.address.elevationValue = addressOutputs[i].elevationValue;
                            prequalRequest.address.houseNumber = addressOutputs[i].houseNumber;
                            prequalRequest.address.houseNumberSuffix = addressOutputs[i].houseNumberSuffix;
                            prequalRequest.address.streetName = addressOutputs[i].streetName;
                            prequalRequest.address.streetPrefix = addressOutputs[i].streetPrefix;
                            prequalRequest.address.streetSuffix = addressOutputs[i].streetSuffix;
                            prequalRequest.address.structureType = addressOutputs[i].structureType;
                            prequalRequest.address.structureValue = addressOutputs[i].structureValue;
                            prequalRequest.address.thoroughfare = addressOutputs[i].thoroughfare;
                            prequalRequest.address.unitType = addressOutputs[i].unitType;
                            prequalRequest.address.unitValue = addressOutputs[i].unitValue;
                            prequalRequest.address.zipCode = addressOutputs[i].zipCode;
                        }
                        else
                        {
                            if (firstUnit.zipCode == location.Zip)
                            {
                                prequalRequest.address = new EbondedCarrierRequest.Verizon.AddressInput();
                                prequalRequest.address.addressId = firstUnit.addressId;
                                prequalRequest.address.city = firstUnit.city;
                                prequalRequest.address.elevationType = firstUnit.elevationType;
                                prequalRequest.address.elevationValue = firstUnit.elevationValue;
                                prequalRequest.address.houseNumber = firstUnit.houseNumber;
                                prequalRequest.address.houseNumberSuffix = firstUnit.houseNumberSuffix;
                                prequalRequest.address.streetName = firstUnit.streetName;
                                prequalRequest.address.streetPrefix = firstUnit.streetPrefix;
                                prequalRequest.address.streetSuffix = firstUnit.streetSuffix;
                                prequalRequest.address.structureType = firstUnit.structureType;
                                prequalRequest.address.structureValue = firstUnit.structureValue;
                                prequalRequest.address.thoroughfare = firstUnit.thoroughfare;
                                prequalRequest.address.unitType = firstUnit.unitType;
                                prequalRequest.address.unitValue = firstUnit.unitValue;
                                prequalRequest.address.zipCode = firstUnit.zipCode;
                            }
                        }
                    }
                    else if (TotalRows == houseNumber && TotalRows == streetName && TotalRows == city)
                    {
                        int i = addressOutputs.Count - 1;
                        if (addressOutputs[i].zipCode == location.Zip)
                        {
                            prequalRequest.address = new EbondedCarrierRequest.Verizon.AddressInput();
                            prequalRequest.address.addressId = addressOutputs[i].addressId;
                            prequalRequest.address.city = addressOutputs[i].city;
                            prequalRequest.address.elevationType = addressOutputs[i].elevationType;
                            prequalRequest.address.elevationValue = addressOutputs[i].elevationValue;
                            prequalRequest.address.houseNumber = addressOutputs[i].houseNumber;
                            prequalRequest.address.houseNumberSuffix = addressOutputs[i].houseNumberSuffix;
                            prequalRequest.address.streetName = addressOutputs[i].streetName;
                            prequalRequest.address.streetPrefix = addressOutputs[i].streetPrefix;
                            prequalRequest.address.streetSuffix = addressOutputs[i].streetSuffix;
                            prequalRequest.address.structureType = addressOutputs[i].structureType;
                            prequalRequest.address.structureValue = addressOutputs[i].structureValue;
                            prequalRequest.address.thoroughfare = addressOutputs[i].thoroughfare;
                            prequalRequest.address.unitType = addressOutputs[i].unitType;
                            prequalRequest.address.unitValue = addressOutputs[i].unitValue;
                            prequalRequest.address.zipCode = addressOutputs[i].zipCode;
                        }
                    }
                }
                else
                {

                }
            }
            return prequalRequest;
        }
        public DataTable VerizonResponseMapper(VerizonResponse.ResponseObject verizonResponse, int RequestID, int QuoteLocationProductID, DataTable altAddressIn, out DataTable altAddressOut)
        {
            altAddressOut = _ebondedCarrierRepository.AlternateAddress();
            DataTable verizonResponseTable = _ebondedCarrierRepository.VerizonReponse();
            VerizonResponse.ResponseObject verizonMappedResponse = verizonResponse;
            DataRow responseRow = verizonResponseTable.NewRow();
            altAddressOut.Merge(altAddressIn);
            try
            {
                if (verizonResponse.errors == null)
                {
                    if (verizonMappedResponse.broadBandQualifiedProducts != null)
                    {
                        for (int i = 0; i <= verizonMappedResponse.broadBandQualifiedProducts.Count - 1; i++)
                        {
                            int productCount = -1;
                            if (verizonMappedResponse.broadBandQualifiedProducts[i].dsl != null && verizonMappedResponse.broadBandQualifiedProducts[i].dsl.business != null) productCount += 2;
                            //if (verizonMappedResponse.broadBandQualifiedProducts[i].dsl != null && verizonMappedResponse.broadBandQualifiedProducts[i].dsl.residential != null) productCount += 1;
                            if (verizonMappedResponse.broadBandQualifiedProducts[i].ftti != null && verizonMappedResponse.broadBandQualifiedProducts[i].ftti.business != null) productCount += 1;
                            //if (verizonMappedResponse.broadBandQualifiedProducts[i].ftti != null && verizonMappedResponse.broadBandQualifiedProducts[i].ftti.residential != null) productCount += 1;
                            for (int n = 0; n <= productCount; n++)
                            {

                                responseRow.Table.PrimaryKey = null;
                                responseRow = verizonResponseTable.NewRow();
                                responseRow["RequestID"] = RequestID;
                                responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                                responseRow["ErrorMessage"] = verizonMappedResponse.errors;

                                if (verizonMappedResponse.rangeAddress != null)
                                {
                                    responseRow["rangeStartNumber"] = Convert.ToString(verizonMappedResponse.rangeAddress[0].rangeStartNumber);
                                    responseRow["rangeEndNumber"] = Convert.ToString(verizonMappedResponse.rangeAddress[0].rangeEndNumber);
                                    responseRow["rangeSideType"] = Convert.ToString(verizonMappedResponse.rangeAddress[0].rangeSideType);
                                }
                                else
                                {
                                    responseRow["rangeStartNumber"] = "";
                                    responseRow["rangeEndNumber"] = "";
                                    responseRow["rangeSideType"] = "";
                                }
                                responseRow["InteractionDate"] = DateTime.Now;
                                responseRow["CompanyCode"] = verizonMappedResponse.companyCode;
                                responseRow["ExactMatchAddressIndicator"] = verizonMappedResponse.exactMatchAddressIndicator != "No";
                                responseRow["RangeAddressIndicator"] = verizonMappedResponse.rangeAddressIndicator != "No";
                                responseRow["ExistingFIOSCustomerIndicator"] = verizonMappedResponse.existingFIOSCustomerIndicator != "No";
                                responseRow["FttiCapableIndicator"] = verizonMappedResponse.fttiCapableIndicator != "No";
                                responseRow["DslCapableIndicator"] = verizonMappedResponse.dslCapableIndicator != "No";
                                responseRow["AddressBuildIndicator"] = verizonMappedResponse.addressBuildIndicator != "No";
                                responseRow["EstimatedBuildPlanInfo"] = false;
                                responseRow["broadbandQualifiedProduct"] = "";
                                responseRow["maximumDownloadSpeed"] = "";
                                responseRow["maximumUploadSpeed"] = "";
                                responseRow["GraniteProductFamily"] = "";
                                responseRow["GraniteProductType"] = "";
                                responseRow["GraniteProductDescription"] = "";

                                //Map to granite product
                                if (verizonMappedResponse.fttiCapableIndicator != "No")
                                {
                                    responseRow["GraniteProductGroup"] = "Fiber";
                                    responseRow["GraniteAccessType"] = "Dry Loop";
                                    if (verizonMappedResponse.broadBandQualifiedProducts != null)
                                    {
                                        if (verizonMappedResponse.broadBandQualifiedProducts[i].ftti.business != null)
                                        {
                                            responseRow["broadbandQualifiedProduct"] = "FTTI - Business";
                                            responseRow["maximumDownloadSpeed"] = Convert.ToString(verizonMappedResponse.broadBandQualifiedProducts[i].ftti.business.maximumDownloadSpeed);
                                            responseRow["maximumUploadSpeed"] = Convert.ToString(verizonMappedResponse.broadBandQualifiedProducts[i].ftti.business.maximumUploadSpeed);

                                            verizonMappedResponse.broadBandQualifiedProducts[i].ftti.business = null;
                                            verizonMappedResponse.fttiCapableIndicator = "No";
                                        }
                                        //else if (verizonMappedResponse.broadBandQualifiedProducts[i].ftti.residential != null)
                                        //{
                                        //    responseRow["broadbandQualifiedProduct"] = "FTTI - Residential";
                                        //    responseRow["maximumDownloadSpeed"] = Convert.ToString(verizonMappedResponse.broadBandQualifiedProducts[i].ftti.residential.maximumDownloadSpeed);
                                        //    responseRow["maximumUploadSpeed"] = Convert.ToString(verizonMappedResponse.broadBandQualifiedProducts[i].ftti.residential.maximumUploadSpeed);
                                        //    verizonMappedResponse.broadBandQualifiedProducts[i].ftti.residential = null;
                                        //}

                                    }
                                }
                                else if (verizonMappedResponse.dslCapableIndicator != "No")
                                {
                                    responseRow["GraniteProductGroup"] = "Copper";
                                    responseRow["GraniteAccessType"] = "Dry Loop";
                                    if (verizonMappedResponse.broadBandQualifiedProducts != null)
                                    {
                                        if (verizonMappedResponse.broadBandQualifiedProducts[i].dsl.business != null)
                                        {
                                            responseRow["broadbandQualifiedProduct"] = "DSL - Business";
                                            responseRow["maximumDownloadSpeed"] = Convert.ToString(verizonMappedResponse.broadBandQualifiedProducts[i].dsl.business.maximumDownloadSpeed);
                                            responseRow["maximumUploadSpeed"] = Convert.ToString(verizonMappedResponse.broadBandQualifiedProducts[i].dsl.business.maximumUploadSpeed);
                                            //verizonMappedResponse.broadBandQualifiedProducts[i].dsl.business = null;
                                            verizonMappedResponse.dslCapableIndicator = "No";
                                        }
                                    }
                                }
                                else if (verizonMappedResponse.dslCapableIndicator == "No" && verizonMappedResponse.fttiCapableIndicator == "No" && verizonMappedResponse.errors == null)
                                {
                                    responseRow["GraniteProductGroup"] = "Copper";
                                    responseRow["GraniteAccessType"] = "LINE SHARE";
                                    if (verizonMappedResponse.broadBandQualifiedProducts != null)
                                    {
                                        responseRow["broadbandQualifiedProduct"] = "Copper - Business";
                                        responseRow["maximumDownloadSpeed"] = Convert.ToString(verizonMappedResponse.broadBandQualifiedProducts[0].dsl.business.maximumDownloadSpeed);
                                        responseRow["maximumUploadSpeed"] = Convert.ToString(verizonMappedResponse.broadBandQualifiedProducts[0].dsl.business.maximumUploadSpeed);
                                        responseRow["DslCapableIndicator"] = true;
                                    }
                                }
                                else
                                {
                                    responseRow["GraniteProductGroup"] = "";
                                    responseRow["GraniteAccessType"] = "";
                                }
                                responseRow["GraniteProductDetail1"] = "";
                                responseRow["GraniteProductDetail2"] = "";
                                responseRow["GraniteProductDetail3"] = "";
                                responseRow["GraniteVendor"] = "Verizon";
                                responseRow["GraniteSpeed"] = "";
                                responseRow["GraniteSpeedUnit"] = "";




                                if (verizonMappedResponse.address != null)
                                {
                                    //map alt adress
                                    if (verizonMappedResponse.address.Count > 1)
                                    {
                                        foreach (VerizonResponse.AddressOutput address in verizonMappedResponse.address)
                                        {
                                            DataRow addressRow = altAddressOut.NewRow();

                                            addressRow["RequestID"] = RequestID;
                                            addressRow["QuoteLocationProductID"] = QuoteLocationProductID;
                                            addressRow["Address"] = address.addressId;
                                            addressRow["houseNumber"] = Convert.ToString(address.houseNumber);
                                            addressRow["houseNumberSuffix"] = Convert.ToString(address.houseNumberSuffix);
                                            addressRow["streetPrefix"] = Convert.ToString(address.streetPrefix);
                                            addressRow["streetName"] = Convert.ToString(address.streetName);
                                            addressRow["streetSuffix"] = Convert.ToString(address.streetSuffix);
                                            addressRow["Thoroughfare"] = Convert.ToString(address.thoroughfare);
                                            addressRow["unitType"] = Convert.ToString(address.unitType);
                                            addressRow["unitValue"] = Convert.ToString(address.unitValue);
                                            addressRow["elevationType"] = Convert.ToString(address.elevationType);
                                            addressRow["elevationValue"] = Convert.ToString(address.elevationValue);
                                            addressRow["structureType"] = Convert.ToString(address.structureType);
                                            addressRow["structureValue"] = Convert.ToString(address.structureValue);
                                            if (verizonMappedResponse.rangeAddress != null)
                                            {
                                                addressRow["rangeStartNumber"] = Convert.ToString(verizonMappedResponse.rangeAddress[0].rangeStartNumber);
                                                addressRow["rangeEndNumber"] = Convert.ToString(verizonMappedResponse.rangeAddress[0].rangeEndNumber);
                                                addressRow["rangeSideType"] = Convert.ToString(verizonMappedResponse.rangeAddress[0].rangeSideType);
                                            }
                                            addressRow["City"] = address.city;
                                            addressRow["ZipCode"] = address.zipCode;
                                            altAddressOut.Rows.Add(addressRow);
                                        }
                                    }
                                    else
                                    {
                                        responseRow["Address"] = verizonMappedResponse.address[0].houseNumber + " " + Convert.ToString(verizonMappedResponse.address[0].streetName) + " " + Convert.ToString(verizonMappedResponse.address[0].thoroughfare);
                                        responseRow["houseNumber"] = verizonMappedResponse.address[0].houseNumber;
                                        responseRow["houseNumberSuffix"] = Convert.ToString(verizonMappedResponse.address[0].houseNumberSuffix);
                                        responseRow["streetPrefix"] = Convert.ToString(verizonMappedResponse.address[0].streetPrefix);
                                        responseRow["streetName"] = Convert.ToString(verizonMappedResponse.address[0].streetName);
                                        responseRow["streetSuffix"] = Convert.ToString(verizonMappedResponse.address[0].streetSuffix);
                                        responseRow["Thoroughfare"] = Convert.ToString(verizonMappedResponse.address[0].thoroughfare);
                                        responseRow["unitType"] = Convert.ToString(verizonMappedResponse.address[0].unitType);
                                        responseRow["unitValue"] = Convert.ToString(verizonMappedResponse.address[0].unitValue);
                                        responseRow["elevationType"] = Convert.ToString(verizonMappedResponse.address[0].elevationType);
                                        responseRow["elevationValue"] = Convert.ToString(verizonMappedResponse.address[0].elevationValue);
                                        responseRow["structureType"] = Convert.ToString(verizonMappedResponse.address[0].structureType);
                                        responseRow["structureValue"] = Convert.ToString(verizonMappedResponse.address[0].structureValue);
                                        responseRow["City"] = verizonMappedResponse.address[0].city;
                                        responseRow["ZipCode"] = verizonMappedResponse.address[0].zipCode;
                                    }
                                }

                                //Map range Addresses
                                if (verizonMappedResponse.rangeAddress != null && verizonMappedResponse.rangeAddress.Count > 1)
                                {
                                    foreach (VerizonResponse.RangeAddress address in verizonMappedResponse.rangeAddress)
                                    {
                                        DataRow addressRow = altAddressOut.NewRow();

                                        addressRow["RequestID"] = RequestID;
                                        addressRow["QuoteLocationProductID"] = QuoteLocationProductID;
                                        addressRow["Address"] = address.rangeSideType;
                                        addressRow["houseNumber"] = "";
                                        addressRow["houseNumberSuffix"] = "";
                                        addressRow["streetPrefix"] = Convert.ToString(address.streetPrefix);
                                        addressRow["streetName"] = Convert.ToString(address.streetName);
                                        addressRow["streetSuffix"] = Convert.ToString(address.streetSuffix);
                                        addressRow["Thoroughfare"] = Convert.ToString(address.thoroughfare);
                                        addressRow["unitType"] = "";
                                        addressRow["unitValue"] = "";
                                        addressRow["elevationType"] = "";
                                        addressRow["elevationValue"] = "";
                                        addressRow["structureType"] = "";
                                        addressRow["structureValue"] = "";
                                        addressRow["rangeStartNumber"] = Convert.ToString(address.rangeStartNumber);
                                        addressRow["rangeEndNumber"] = Convert.ToString(address.rangeEndNumber);
                                        addressRow["rangeSideType"] = Convert.ToString(address.rangeSideType);
                                        addressRow["City"] = address.city;
                                        addressRow["ZipCode"] = address.zipCode;
                                        altAddressOut.Rows.Add(addressRow);
                                    }
                                }
                                verizonResponseTable.Rows.Add(responseRow);
                            }
                        }


                    }
                    else
                    {
                        responseRow["RequestID"] = RequestID;
                        responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                        responseRow["ErrorMessage"] = verizonMappedResponse.errors;
                        responseRow["rangeStartNumber"] = "";
                        responseRow["rangeEndNumber"] = "";
                        responseRow["rangeSideType"] = "";
                        responseRow["InteractionDate"] = DateTime.Now;
                        responseRow["CompanyCode"] = verizonMappedResponse.companyCode;
                        responseRow["ExactMatchAddressIndicator"] = verizonMappedResponse.exactMatchAddressIndicator != "No";
                        responseRow["RangeAddressIndicator"] = verizonMappedResponse.rangeAddressIndicator != "No";
                        responseRow["ExistingFIOSCustomerIndicator"] = verizonMappedResponse.existingFIOSCustomerIndicator != "No";
                        responseRow["FttiCapableIndicator"] = verizonMappedResponse.fttiCapableIndicator != "No";
                        responseRow["DslCapableIndicator"] = verizonMappedResponse.dslCapableIndicator != "No";
                        responseRow["AddressBuildIndicator"] = verizonMappedResponse.addressBuildIndicator != "No";
                        responseRow["EstimatedBuildPlanInfo"] = false;
                        responseRow["maximumDownloadSpeed"] = "";
                        responseRow["maximumUploadSpeed"] = "";
                        responseRow["GraniteProductFamily"] = "Verizon";
                        responseRow["GraniteProductType"] = "";
                        responseRow["GraniteProductDescription"] = "";
                        responseRow["GraniteProductDetail1"] = "";
                        responseRow["GraniteProductDetail2"] = "";
                        responseRow["GraniteProductDetail3"] = "";
                        responseRow["GraniteVendor"] = "Verizon";
                        responseRow["GraniteSpeed"] = "";
                        responseRow["GraniteSpeedUnit"] = "";

                        //Map to granite product
                        if (verizonMappedResponse.fttiCapableIndicator != "No")
                        {
                            responseRow["GraniteProductGroup"] = "Fiber";
                            responseRow["GraniteAccessType"] = "Dry Loop";
                            responseRow["broadbandQualifiedProduct"] = "FTTI - Business";
                        }
                        else if (verizonMappedResponse.dslCapableIndicator != "No")
                        {
                            responseRow["GraniteProductGroup"] = "Copper";
                            responseRow["GraniteAccessType"] = "Dry Loop";
                            responseRow["broadbandQualifiedProduct"] = "DSL - Business";
                        }
                        else if (verizonMappedResponse.dslCapableIndicator == "No" && verizonMappedResponse.fttiCapableIndicator == "No" && verizonMappedResponse.errors == null)
                        {
                            responseRow["GraniteProductGroup"] = "Copper";
                            responseRow["GraniteAccessType"] = "LINE SHARE";
                            responseRow["broadbandQualifiedProduct"] = "Copper - Business";
                        }
                        else
                        {
                            responseRow["GraniteProductGroup"] = "";
                            responseRow["GraniteAccessType"] = "";
                            responseRow["broadbandQualifiedProduct"] = "";
                        }

                        if (verizonMappedResponse.address != null)
                        {
                            //map alt adress
                            if (verizonMappedResponse.address.Count > 1)
                            {
                                foreach (VerizonResponse.AddressOutput address in verizonMappedResponse.address)
                                {
                                    DataRow addressRow = altAddressOut.NewRow();

                                    addressRow["RequestID"] = RequestID;
                                    addressRow["QuoteLocationProductID"] = QuoteLocationProductID;
                                    addressRow["Address"] = address.addressId;
                                    addressRow["houseNumber"] = Convert.ToString(address.houseNumber);
                                    addressRow["houseNumberSuffix"] = Convert.ToString(address.houseNumberSuffix);
                                    addressRow["streetPrefix"] = Convert.ToString(address.streetPrefix);
                                    addressRow["streetName"] = Convert.ToString(address.streetName);
                                    addressRow["streetSuffix"] = Convert.ToString(address.streetSuffix);
                                    addressRow["Thoroughfare"] = Convert.ToString(address.thoroughfare);
                                    addressRow["unitType"] = Convert.ToString(address.unitType);
                                    addressRow["unitValue"] = Convert.ToString(address.unitValue);
                                    addressRow["elevationType"] = Convert.ToString(address.elevationType);
                                    addressRow["elevationValue"] = Convert.ToString(address.elevationValue);
                                    addressRow["structureType"] = Convert.ToString(address.structureType);
                                    addressRow["structureValue"] = Convert.ToString(address.structureValue);
                                    if (verizonMappedResponse.rangeAddress != null)
                                    {
                                        addressRow["rangeStartNumber"] = Convert.ToString(verizonMappedResponse.rangeAddress[0].rangeStartNumber);
                                        addressRow["rangeEndNumber"] = Convert.ToString(verizonMappedResponse.rangeAddress[0].rangeEndNumber);
                                        addressRow["rangeSideType"] = Convert.ToString(verizonMappedResponse.rangeAddress[0].rangeSideType);
                                    }
                                    addressRow["City"] = address.city;
                                    addressRow["ZipCode"] = address.zipCode;
                                    altAddressOut.Rows.Add(addressRow);
                                }
                            }
                            else
                            {
                                responseRow["Address"] = verizonMappedResponse.address[0].houseNumber + " " + Convert.ToString(verizonMappedResponse.address[0].streetName) + " " + Convert.ToString(verizonMappedResponse.address[0].thoroughfare);
                                responseRow["houseNumber"] = verizonMappedResponse.address[0].houseNumber;
                                responseRow["houseNumberSuffix"] = Convert.ToString(verizonMappedResponse.address[0].houseNumberSuffix);
                                responseRow["streetPrefix"] = Convert.ToString(verizonMappedResponse.address[0].streetPrefix);
                                responseRow["streetName"] = Convert.ToString(verizonMappedResponse.address[0].streetName);
                                responseRow["streetSuffix"] = Convert.ToString(verizonMappedResponse.address[0].streetSuffix);
                                responseRow["Thoroughfare"] = Convert.ToString(verizonMappedResponse.address[0].thoroughfare);
                                responseRow["unitType"] = Convert.ToString(verizonMappedResponse.address[0].unitType);
                                responseRow["unitValue"] = Convert.ToString(verizonMappedResponse.address[0].unitValue);
                                responseRow["elevationType"] = Convert.ToString(verizonMappedResponse.address[0].elevationType);
                                responseRow["elevationValue"] = Convert.ToString(verizonMappedResponse.address[0].elevationValue);
                                responseRow["structureType"] = Convert.ToString(verizonMappedResponse.address[0].structureType);
                                responseRow["structureValue"] = Convert.ToString(verizonMappedResponse.address[0].structureValue);
                                responseRow["City"] = verizonMappedResponse.address[0].city;
                                responseRow["ZipCode"] = verizonMappedResponse.address[0].zipCode;
                            }
                        }

                        //Map range Addresses
                        if (verizonMappedResponse.rangeAddress != null && verizonMappedResponse.rangeAddress.Count > 1)
                        {
                            foreach (VerizonResponse.RangeAddress address in verizonMappedResponse.rangeAddress)
                            {
                                DataRow addressRow = altAddressOut.NewRow();

                                addressRow["RequestID"] = RequestID;
                                addressRow["QuoteLocationProductID"] = QuoteLocationProductID;
                                addressRow["Address"] = address.rangeSideType;
                                addressRow["houseNumber"] = "";
                                addressRow["houseNumberSuffix"] = "";
                                addressRow["streetPrefix"] = Convert.ToString(address.streetPrefix);
                                addressRow["streetName"] = Convert.ToString(address.streetName);
                                addressRow["streetSuffix"] = Convert.ToString(address.streetSuffix);
                                addressRow["Thoroughfare"] = Convert.ToString(address.thoroughfare);
                                addressRow["unitType"] = "";
                                addressRow["unitValue"] = "";
                                addressRow["elevationType"] = "";
                                addressRow["elevationValue"] = "";
                                addressRow["structureType"] = "";
                                addressRow["structureValue"] = "";
                                addressRow["rangeStartNumber"] = Convert.ToString(address.rangeStartNumber);
                                addressRow["rangeEndNumber"] = Convert.ToString(address.rangeEndNumber);
                                addressRow["rangeSideType"] = Convert.ToString(address.rangeSideType);
                                addressRow["City"] = address.city;
                                addressRow["ZipCode"] = address.zipCode;
                                altAddressOut.Rows.Add(addressRow);
                            }
                        }
                        verizonResponseTable.Rows.Add(responseRow);
                    }
                }
                else
                {
                    responseRow["RequestID"] = RequestID;
                    responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                    responseRow["ErrorMessage"] = verizonMappedResponse.errors;
                    responseRow["InteractionDate"] = DateTime.Now;
                    responseRow["broadbandQualifiedProduct"] = "";
                    responseRow["maximumDownloadSpeed"] = "";
                    responseRow["maximumUploadSpeed"] = "";
                    responseRow["GraniteProductFamily"] = "";
                    responseRow["GraniteProductType"] = "";
                    responseRow["GraniteProductDescription"] = "";

                    verizonResponseTable.Rows.Add(responseRow);
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (f729a8d4-23e7-45e8-8b46-8a05791826d2) Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (f729a8d4-23e7-45e8-8b46-8a05791826d2) Exception: {ex.Message}");
            }

            return verizonResponseTable;
        }
        #endregion
        #region Att
        public EbondedCarrierRequest.Att.AttPrequal GetAttQualrequest(Location location, int quoteRequestLocationProductId)
        {
            EbondedCarrierRequest.Att.AttPrequal attrequest = new EbondedCarrierRequest.Att.AttPrequal();
            attrequest.externalId = "GRT:" + quoteRequestLocationProductId.ToString();
            attrequest.site = new List<EbondedCarrierRequest.Att.Site>();
            EbondedCarrierRequest.Att.Site SiteDetails = new EbondedCarrierRequest.Att.Site();
            EbondedCarrierRequest.Att.Place place = new EbondedCarrierRequest.Att.Place();
            place.Location = new EbondedCarrierRequest.Att.Location();
            place.Location.LocationOptions = new EbondedCarrierRequest.Att.LocationOptions();
            place.Location.LocationOptions.UnfieldedAddress = new EbondedCarrierRequest.Att.UnfieldedAddress();
            place.Location.LocationOptions.UnfieldedAddress = attAdressMapper(location);
            SiteDetails.place = place;
            SiteDetails.id = quoteRequestLocationProductId.ToString();
            EbondedCarrierRequest.Att.Service service = new EbondedCarrierRequest.Att.Service();
            SiteDetails.service = new List<EbondedCarrierRequest.Att.Service>();
            service.id = "IPBB";
            SiteDetails.service.Add(service);
            attrequest.site.Add(SiteDetails);


            return attrequest;
        }
        public EbondedCarrierRequest.Att.UnfieldedAddress attAdressMapper(Location location)
        {
            EbondedCarrierRequest.Att.UnfieldedAddress mappedLocation = new EbondedCarrierRequest.Att.UnfieldedAddress();
            mappedLocation.city = location.City.ToUpper();
            mappedLocation.state = location.State;
            mappedLocation.postalCode = location.Zip;
            mappedLocation.addressLine = location.Street;

            return mappedLocation;

        }
        public DataTable AttResponseMapper(AttReponse.AttQualResponse attResponse, Location location, AttReponse.attAltAddress attAltAddresses, int RequestID, int QuoteLocationProductID, out DataTable altAddress)
        {
            altAddress = _ebondedCarrierRepository.AlternateAddress();
            DataTable response = _ebondedCarrierRepository.AttReponse();

            //map response to datatable      
            DataRow responseRow = response.NewRow();

            EbondedCarrierRequest.Verizon.AddressInput addressParsed = VerizonAddressMapper(location);

            bool FTTBAdded = false;
            bool DryloopAdded = false;

            if (attResponse.site != null)
            {
                int count = attResponse.site[0].serviceAvailability.service[0].serviceSpecification.Count();

                for (int i = 0; i <= count - 1; i++)
                {
                    responseRow = response.NewRow();
                    responseRow["RequestID"] = RequestID;
                    responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                    responseRow["ErrorMessage"] = "";
                    if (attResponse.site[0].place != null)
                    {
                        responseRow["AddressMatchStatus"] = attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS" ? true : false;
                        responseRow["Address"] = location.Street;
                        responseRow["houseNumberLow"] = addressParsed.houseNumber;
                        responseRow["houseNumberHigh"] = addressParsed.houseNumber;
                        responseRow["streetName"] = addressParsed.streetName;
                        responseRow["StreetThoroughfare"] = addressParsed.thoroughfare;
                        responseRow["unitValue"] = addressParsed.unitValue;
                        responseRow["levelValue"] = addressParsed.elevationValue;
                        responseRow["structureValue"] = addressParsed.structureValue;
                        responseRow["City"] = location.City;
                        responseRow["State"] = location.State;
                        responseRow["ZipCode"] = location.Zip;
                        responseRow["qualTimestamp"] = DateTime.UtcNow;
                        responseRow["addressValid"] = attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS" ? true : false;
                        responseRow["siteQualified"] = attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS" ? true : false;
                        responseRow["siteInvalidityReason"] = "";
                        responseRow["globalLocationId"] = attResponse.site[0].place.id;
                        responseRow["taxGeoCode"] = attResponse.site[0].place.href;
                        if (attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "LIGHT GREEN STATUS") != null)
                        {
                            responseRow["LocationServiceStatus"] = attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "LIGHT GREEN STATUS").value;
                        }
                    }

                    if (attResponse.site[0].serviceAvailability.service[0].serviceSpecification[i].name.Contains("ABF") && !FTTBAdded)
                    {

                        var speedlist = attResponse.site[0].serviceAvailability.service[0].serviceSpecification.Where(x => x.name.Contains("ABF")).ToList();
                        decimal downloadSpeed = 0;
                        decimal uploadSpeed = 0;
                        string download = "";
                        string upload = "";
                        foreach (AttReponse.ServiceSpecification service in speedlist)
                        {
                            var namestrs = service.name.Split(' ');
                            if (downloadSpeed <= Convert.ToDecimal(service.characteristic.Where(x => x.name.Contains("downloadSpeed")).FirstOrDefault().value))
                            {
                                downloadSpeed = Convert.ToDecimal(service.characteristic.Where(x => x.name.Contains("downloadSpeed")).FirstOrDefault().value);
                                download = namestrs[0].ToString();
                            }
                            if (uploadSpeed <= Convert.ToDecimal(service.characteristic.Where(x => x.name.Contains("uploadSpeed")).FirstOrDefault().value))
                            {
                                uploadSpeed = Convert.ToDecimal(service.characteristic.Where(x => x.name.Contains("uploadSpeed")).FirstOrDefault().value);
                                upload = namestrs[3].ToString();
                            }
                        }

                        responseRow["ServiceType"] = attResponse.site[0].serviceAvailability.service[0].serviceSpecification[i].characteristic.Where(x => x.name.Contains("serviceCode")).FirstOrDefault().value;
                        responseRow["TransportType"] = attResponse.site[0].serviceAvailability.service[0].serviceSpecification[i].characteristic.Where(x => x.name.Contains("accessType")).FirstOrDefault().value;
                        responseRow["DownloadSpeed"] = download;
                        responseRow["UploadSpeed"] = upload;
                        responseRow["GraniteProductFamily"] = "";
                        responseRow["GraniteProductType"] = "";
                        responseRow["GraniteProductDescription"] = "";
                        responseRow["GraniteProductGroup"] = "Fiber";
                        responseRow["GraniteAccessType"] = "Dry Loop";
                        responseRow["GraniteProductDetail1"] = "";
                        responseRow["GraniteProductDetail2"] = "";
                        responseRow["GraniteProductDetail3"] = "";
                        responseRow["GraniteVendor"] = "ATT";
                        responseRow["GraniteSpeed"] = "";
                        responseRow["GraniteSpeedUnit"] = "";
                        responseRow["GraniteProductAlias"] = "FTTB";
                        if (attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "BUILDINGFIBERSTAUS/COLOR") != null)
                        {
                            responseRow["AbfQualificationStatus"] = attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "BUILDINGFIBERSTAUS/COLOR").value;
                        }
                        if (attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "BUILDINGFIBERSTAUS/CODE") != null)
                        {
                            responseRow["AbfIntervalType"] = attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "BUILDINGFIBERSTATUS/CODE").value;
                        }
                        if (attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "FIBERSTATUS") != null)
                        {
                            responseRow["AbfIntervalTypeDescription"] = attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "FIBERSTATUS").value;
                        }
                        if (attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "FIBERDASTQUALINDICATOR") != null)
                        {
                            responseRow["AbfInterval"] = attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "FIBERDASTQUALINDICATOR").value;
                        }
                        if (attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "QUALIFICATIONTIER") != null)
                        {
                            responseRow["insideWireRecommendedCode"] = attResponse.site[0].place.characteristic.FirstOrDefault(item => item.name.ToUpper() == "QUALIFICATIONTIER").value;
                        }
                        response.Rows.Add(responseRow);
                        FTTBAdded = true;

                    }
                    else if (!DryloopAdded && (attResponse.site[0].serviceAvailability.service[0].serviceSpecification[i].name.Contains("VDSL") || attResponse.site[0].serviceAvailability.service[0].serviceSpecification[i].name.Contains("IPDSL")))
                    {

                        var speedlist = attResponse.site[0].serviceAvailability.service[0].serviceSpecification.Where(x => x.name.Contains("VDSL")).ToList();
                        speedlist.AddRange(attResponse.site[0].serviceAvailability.service[0].serviceSpecification.Where(x => x.name.Contains("IPDSL")).ToList());
                        decimal downloadSpeed = 0;
                        decimal uploadSpeed = 0;
                        string download = "";
                        string upload = "";
                        foreach (AttReponse.ServiceSpecification service in speedlist)
                        {
                            var namestrs = service.name.Split(' ');
                            if (downloadSpeed <= Convert.ToDecimal(service.characteristic.Where(x => x.name.Contains("downloadSpeed")).FirstOrDefault().value))
                            {
                                downloadSpeed = Convert.ToDecimal(service.characteristic.Where(x => x.name.Contains("downloadSpeed")).FirstOrDefault().value);
                                download = namestrs[0].ToString();
                            }
                            if (uploadSpeed <= Convert.ToDecimal(service.characteristic.Where(x => x.name.Contains("uploadSpeed")).FirstOrDefault().value))
                            {
                                uploadSpeed = Convert.ToDecimal(service.characteristic.Where(x => x.name.Contains("uploadSpeed")).FirstOrDefault().value);
                                upload = namestrs[3].ToString();
                            }
                        }

                        responseRow["ServiceType"] = attResponse.site[0].serviceAvailability.service[0].serviceSpecification[i].characteristic.Where(x => x.name.Contains("serviceCode")).FirstOrDefault().value;
                        responseRow["TransportType"] = attResponse.site[0].serviceAvailability.service[0].serviceSpecification[i].characteristic.Where(x => x.name.Contains("accessType")).FirstOrDefault().value;
                        responseRow["DownloadSpeed"] = download;
                        responseRow["UploadSpeed"] = upload;
                        responseRow["GraniteProductFamily"] = "";
                        responseRow["GraniteProductType"] = "";
                        responseRow["GraniteProductDescription"] = "";
                        responseRow["GraniteProductGroup"] = "Fiber";
                        responseRow["GraniteAccessType"] = "Dry Loop";
                        responseRow["GraniteProductDetail1"] = "";
                        responseRow["GraniteProductDetail2"] = "";
                        responseRow["GraniteProductDetail3"] = "";
                        responseRow["GraniteVendor"] = "ATT";
                        responseRow["GraniteSpeed"] = "";
                        responseRow["GraniteSpeedUnit"] = "";
                        responseRow["GraniteProductAlias"] = "";
                        response.Rows.Add(responseRow);
                        DryloopAdded = true;
                    }
                }
            }
            else
            {

                responseRow = response.NewRow();
                responseRow["RequestID"] = RequestID;
                responseRow["QuoteLocationProductID"] = QuoteLocationProductID;
                responseRow["ErrorMessage"] = "";
                responseRow["qualTimestamp"] = DateTime.UtcNow;
                responseRow["addressValid"] = "";

                if (attResponse.site?[0].place != null)
                {
                    responseRow["qualTimestamp"] = DateTime.UtcNow;
                    responseRow["addressValid"] = attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS" ? true : false;
                    responseRow["siteQualified"] = attResponse.site[0].interactionStatus.ToUpper() == "SUCCESS" ? true : false;
                    responseRow["siteInvalidityReason"] = "";
                    responseRow["globalLocationId"] = attResponse.site[0].place.id;
                    responseRow["taxGeoCode"] = attResponse.site[0].place.href;
                    responseRow["Address"] = location.Street;
                    responseRow["houseNumberLow"] = addressParsed.houseNumber;
                    responseRow["houseNumberHigh"] = addressParsed.houseNumber;
                    responseRow["streetName"] = addressParsed.streetName;
                    responseRow["StreetThoroughfare"] = addressParsed.thoroughfare;
                    responseRow["unitValue"] = addressParsed.unitValue;
                    responseRow["levelValue"] = addressParsed.elevationValue;
                    responseRow["structureValue"] = addressParsed.structureValue;
                    responseRow["City"] = location.City;
                    responseRow["State"] = location.State;
                    responseRow["ZipCode"] = location.Zip;
                }

                responseRow["siteQualified"] = "";
                responseRow["siteInvalidityReason"] = "";
                responseRow["globalLocationId"] = "";
                responseRow["taxGeoCode"] = "";
                responseRow["ServiceType"] = "";
                responseRow["TransportType"] = "";
                responseRow["DownloadSpeed"] = "";
                responseRow["UploadSpeed"] = "";
                responseRow["GraniteProductFamily"] = "";
                responseRow["GraniteProductType"] = "";
                responseRow["GraniteProductDescription"] = "";
                responseRow["GraniteProductGroup"] = "Fiber";
                responseRow["GraniteAccessType"] = "Dry Loop";
                responseRow["GraniteProductDetail1"] = "";
                responseRow["GraniteProductDetail2"] = "";
                responseRow["GraniteProductDetail3"] = "";
                responseRow["GraniteVendor"] = "ATT";
                responseRow["GraniteSpeed"] = "";
                responseRow["GraniteSpeedUnit"] = "";
                responseRow["GraniteProductAlias"] = "";

                //map alt adress
                if (attAltAddresses.alternateAddresses != null)
                {
                    foreach (AttReponse.alternateAddresses address in attAltAddresses.alternateAddresses)
                    {
                        DataRow addressRow = altAddress.NewRow();

                        addressRow["RequestID"] = RequestID;
                        addressRow["QuoteLocationProductID"] = QuoteLocationProductID;
                        addressRow["Address"] = address.addressLine;
                        addressRow["houseNumber"] = "";
                        addressRow["houseNumberSuffix"] = "";
                        addressRow["streetPrefix"] = "";
                        addressRow["streetName"] = "";
                        addressRow["streetSuffix"] = "";
                        addressRow["Thoroughfare"] = "";
                        addressRow["unitType"] = Convert.ToString(address.unitType);
                        addressRow["unitValue"] = Convert.ToString(address.unitValue);
                        addressRow["elevationType"] = "";
                        addressRow["elevationValue"] = "";
                        addressRow["structureType"] = "";
                        addressRow["structureValue"] = "";

                        addressRow["rangeStartNumber"] = "";
                        addressRow["rangeEndNumber"] = "";
                        addressRow["rangeSideType"] = "";

                        addressRow["City"] = address.city;
                        addressRow["State"] = address.state;
                        addressRow["ZipCode"] = address.postalCode;
                        altAddress.Rows.Add(addressRow);
                    }
                }

                response.Rows.Add(responseRow);
            }


            return response;
        }
        #endregion
        #region Spectrum
        private PartnerCoaxCheckRequest SpectrumRequestMapper(Location location)
        {
            PartnerCoaxCheckRequest MapperSpectrumRequest = new PartnerCoaxCheckRequest();
            MapperSpectrumRequest.Body = new PartnerCoaxCheckRequestBody();
            MapperSpectrumRequest.Body.organizationname = "GIS";
            MapperSpectrumRequest.Body.username = _config.SpectrumAPIConfig.ClientId;
            MapperSpectrumRequest.Body.securitytoken = _config.SpectrumAPIConfig.ClientPwd;
            MapperSpectrumRequest.Body.sourcedesc = "Channel Partner API";
            MapperSpectrumRequest.Body.searchaddress = location.Street;
            MapperSpectrumRequest.Body.searchcity = location.City;
            MapperSpectrumRequest.Body.searchstate = location.State;
            MapperSpectrumRequest.Body.searchzip5 = location.Zip;

            return MapperSpectrumRequest;


        }
        private DataTable SpectrumResponseMapper(PartnerCoaxCheckResponse spectrumPrequalReponse, int RequestID, int QuoteLocationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.SpectrumResponse();
            DataRow dr = dt.NewRow();


            dr["RequestID"] = RequestID;
            dr["QuoteLocationProductID"] = QuoteLocationProductID;

            dr["ResponseCode"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.coaxstatusmsg.Contains("Success") ? 1 : 0;
            dr["ResponseMessage"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.coaxstatusmsg;
            dr["AddressStatusCode"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.coaxstatuscode != null ? spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.coaxstatuscode : string.Empty;
            dr["AddressStatusMessage"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.servreasontext;
            dr["Address1"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.gisstdaddr;
            dr["Address2"] = "";
            dr["City"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.gisstdcity;
            dr["State"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.gisstdstate;
            dr["ZipCode"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.gisstdzip5;
            dr["FiberStatus"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.servicesavailable;
            dr["CoaxServiceabilityColor"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.servindicator;
            dr["PrequalMappedStatus"] = spectrumMappedStatus(spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.servindicator, spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.locationdesc);
            dr["PrequalResults"] = spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.servindicator.ToString() + ": " + spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.locationdesc;


            dr["GraniteProductFamily"] = "Broadband";
            dr["GraniteProductType"] = "";
            dr["GraniteProductDescription"] = "INTERNET ACCESS";
            dr["GraniteProductGroup"] = "COAX";
            dr["GraniteProductDetail1"] = "";
            dr["GraniteProductDetail2"] = "";
            dr["GraniteProductDetail3"] = "";
            dr["GraniteAccessType"] = "CABLE";
            dr["GraniteVendor"] = "Spectrum - " + spectrumPrequalReponse.Body.PartnerCoaxCheckResult.partnerresponseOut.cableprovider?.ToString();
            dr["GraniteSpeed"] = "";
            dr["GraniteSpeedUnit"] = "";

            dt.Rows.Add(dr);

            return dt;
        }

        public string spectrumMappedStatus(string color, string status)
        {
            if (color.ToUpper() == "GREEN")
            {
                return "Pass";
            }
            else if (color.ToUpper() == "YELLOW")
            {
                return "Pass";
            }
            else if (color.ToUpper() == "ORANGE")
            {
                return "Pass";
            }
            else
            {
                return "Failed";
            };
        }
        #endregion
        #region Brightspeed
        public DataTable BrightspeedResponseMapper(LSR_PO_RESP LumenPrequalReponse, int RequestID, int QuoteLocationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.LumenResponse();
            DataRow dr = dt.NewRow();
            string prevproduct = "";
            string currProduct = "";
            string copperFastestDownload = "0";
            string currentDownload = "";

            if (LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP != null)
            {

                int resultsCount = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP.Count();
                for (int j = 0; j < resultsCount; j++)
                {

                    bool test = dt.AsEnumerable().Any(row => currProduct == row.Field<string>("QualifiedProduct"));
                    currProduct = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Split(" ")[1];
                    if (prevproduct != currProduct && !test)
                    {
                        prevproduct = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Split(" ")[1];
                        dr = dt.NewRow();
                        dr["RequestID"] = RequestID;
                        dr["QuoteLocationProductID"] = QuoteLocationProductID;

                        dr["Address"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO + " " + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN + " " + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                        dr["streetPrefix"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASD != null ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASD : "";
                        dr["StreetNumber"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO.ToString();
                        dr["streetName"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN;
                        dr["streeType"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                        dr["streetSuffix"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS != null ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS : "";
                        dr["City"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.CITY;
                        dr["State"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.STATE;
                        dr["ZipCode"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.ZIP;
                        dr["MessageID"] = LumenPrequalReponse.HDR.MESSAGE_ID != null ? LumenPrequalReponse.HDR.MESSAGE_ID : "";
                        dr["InteractionDate"] = DateTime.Now;
                        dr["CompanyCode"] = LumenPrequalReponse.HDR.CC;
                        dr["TXNUM"] = LumenPrequalReponse.HDR.TXNUM;
                        dr["TXTYP"] = LumenPrequalReponse.HDR.TXNUM;
                        if (LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP != null)
                            dr["ExactMatchAddressIndicator"] = LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD == "Exact Address Match Found" ? 1 : 0;


                        if (LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT != null)
                        {
                            dr["QualifiedProduct"] = prevproduct;

                            if (LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Length > 499)
                                dr["QualMessage"] = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Substring(0, 499);
                            else
                                dr["QualMessage"] = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.ToString();

                            string[] qualmsgParts = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Split(":");
                            int indexOfDownSpeed = Array.IndexOf(qualmsgParts, "Max Down to");

                            if ((prevproduct == "VDSL2" || prevproduct == "ADSL2" || prevproduct == "ATM" || prevproduct == "ADSL2+"))
                            {
                                currentDownload = qualmsgParts[indexOfDownSpeed + 1].ToString().Substring(0, qualmsgParts[indexOfDownSpeed + 1].IndexOf(","));
                                currentDownload = currentDownload.Substring(0, currentDownload.Length - 1);

                                if (Convert.ToDecimal(currentDownload) > Convert.ToDecimal(copperFastestDownload))
                                {
                                    dr["maximumDownloadSpeed"] = qualmsgParts[indexOfDownSpeed + 1].ToString().Substring(0, qualmsgParts[indexOfDownSpeed + 1].IndexOf(","));
                                    dr["maximumUploadSpeed"] = qualmsgParts[indexOfDownSpeed + 2].Substring(0, qualmsgParts[indexOfDownSpeed + 2].IndexOf(";")); ;
                                    dr["PrequalStatus"] = "Passed";
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Dry Loop";
                                    dr["GraniteVendor"] = "Brightspeed";
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";
                                    copperFastestDownload = currentDownload;

                                    dt.Rows.Cast<DataRow>().Where(r => r.ItemArray[0].ToString() == "GraniteProductGroup").ToList().ForEach(r => r.Delete());
                                    dt.Rows.Add(dr);
                                }
                            }
                            else
                            {
                                if (indexOfDownSpeed != -1)
                                {
                                    dr["maximumDownloadSpeed"] = qualmsgParts[indexOfDownSpeed + 1].ToString().Substring(0, qualmsgParts[indexOfDownSpeed + 1].IndexOf(","));
                                    dr["maximumUploadSpeed"] = qualmsgParts[indexOfDownSpeed + 2].ToString().Substring(0, qualmsgParts[indexOfDownSpeed + 2].IndexOf(";"));
                                }
                                else
                                {
                                    dr["maximumDownloadSpeed"] = "";
                                    dr["maximumUploadSpeed"] = "";

                                }
                                dr["PrequalStatus"] = "Passed";
                                dr["GraniteProductFamily"] = "Broadband";
                                dr["GraniteProductType"] = "";
                                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                dr["GraniteProductGroup"] = "Fiber";
                                dr["GraniteProductDetail1"] = "";
                                dr["GraniteProductDetail2"] = "";
                                dr["GraniteProductDetail3"] = "";
                                dr["GraniteAccessType"] = "Dry Loop";
                                dr["GraniteVendor"] = "Brightspeed";
                                dr["GraniteSpeed"] = "";
                                dr["GraniteSpeedUnit"] = "";
                                dt.Rows.Add(dr);
                            }
                        }

                    }
                }
            }
            else
            {
                dr["RequestID"] = RequestID;
                dr["QuoteLocationProductID"] = QuoteLocationProductID;
                dr["Address"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO + " " + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN + " " + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                dr["StreetNumber"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO.ToString();
                dr["streetName"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN;
                dr["streeType"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                dr["streetSuffix"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS != null ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS : "";
                dr["City"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.CITY;
                dr["State"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.STATE;
                dr["ZipCode"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.ZIP;
                dr["MessageID"] = LumenPrequalReponse.HDR.MESSAGE_ID != null ? LumenPrequalReponse.HDR.MESSAGE_ID : "";
                dr["InteractionDate"] = DateTime.Now;
                dr["CompanyCode"] = LumenPrequalReponse.HDR.CC;
                dr["TXNUM"] = LumenPrequalReponse.HDR.TXNUM;
                dr["TXTYP"] = LumenPrequalReponse.HDR.TXNUM;
                dr["ExactMatchAddressIndicator"] = 0;
                dr["QualifiedProduct"] = "";
                if (LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP != null) dr["QualMessage"] = LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD.Substring(0, 499);
                dr["maximumDownloadSpeed"] = "";
                dr["maximumUploadSpeed"] = "";
                dr["PrequalStatus"] = "Failed";
                dr["GraniteProductFamily"] = "Broadband";
                dr["GraniteProductType"] = "";
                dr["GraniteProductDescription"] = "";
                dr["GraniteProductGroup"] = "";
                dr["GraniteProductDetail1"] = "";
                dr["GraniteProductDetail2"] = "";
                dr["GraniteProductDetail3"] = "";
                dr["GraniteAccessType"] = "";
                dr["GraniteVendor"] = "Brightspeed";
                dr["GraniteSpeed"] = "";
                dr["GraniteSpeedUnit"] = "";
                dt.Rows.Add(dr);
            }

            return dt;
        }
        #endregion
        #region Lumen
        public ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader LumenHeaderMapper()
        {
            ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader tmlheader;

            const int iRandomValue = 1;

            //Set tml Header
            tmlheader = new ServiceAvailabilityAPI.Handlers.Lumen.tMLHeader
            {
                ApplicationType = "LSRPO",//LSRPO
                CorrelationID = string.Format("{0}", iRandomValue),
                ApplicationVersion = "1.0",
                TrackID = string.Format("{0}", iRandomValue),
                TransportID = "EMBQG09_GRANITE" + DateTime.Now.ToString("o") + (iRandomValue + 1).ToString(CultureInfo.InvariantCulture).PadLeft(3, '0'),
                From = "G09_GRANITE",
                To = "EMBQ",
                SendTimestamp = DateTime.Now,
                RetryCount = "0"
            };

            return tmlheader;


        }
        public LSR_PO_REQ LumenRequestMapper(Location location, int quoteLocationProductID)
        {
            LSR_PO_REQ lpr = new LSR_PO_REQ();
            EbondedCarrierRequest.Verizon.AddressInput addressParts = VerizonAddressMapper(location);

            const int iRandomValue = 1;

            //set 
            LSR_INQUIRY_HDR_Type HDR = new LSR_INQUIRY_HDR_Type
            {
                MESSAGE_ID = "GRNT" + quoteLocationProductID,
                CCNA = "GIM",
                TPID = "GRNT" + (iRandomValue + 1).ToString(CultureInfo.InvariantCulture).PadLeft(3, '0'),
                MSG_TIMESTAMP = DateTime.Now.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ss"),
                CC = "876B",
                TXNUM = quoteLocationProductID.ToString(),
                TXTYP = "H",
                STATE = location.State.ToString(),
                TXACT = "A"
                //LSOG_VER = "",
                //RVER = "",


            };

            LOOP_QUAL_REQ loop = new LOOP_QUAL_REQ
            {
                MS = "A"

            };

            SVC_ADDR_GRP addr = new SVC_ADDR_GRP
            {
                ZIP = location.Zip,
                STATE = location.State,
                CITY = location.City,
                SANO = addressParts.houseNumber,
                SASN = addressParts.streetName,
                SATH = addressParts.thoroughfare,
                SASD = addressParts.streetPrefix,
                SASS = addressParts.streetSuffix

            };

            loop.SVC_ADDR_GRP = new SVC_ADDR_GRP[1] { addr };
            lpr.HDR = HDR;
            lpr.LOOP_QUAL_REQ = loop;


            return lpr;


        }
        public DataTable LumenResponseMapper(LSR_PO_RESP LumenPrequalReponse, int RequestID, int QuoteLocationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.LumenResponse();
            DataRow dr = dt.NewRow();
            string prevproduct = "";
            string currProduct = "";
            string copperFastestDownload = "0";
            string currentDownload = "";

            if (LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP != null)
            {

                int resultsCount = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP.Count();
                for (int j = 0; j < resultsCount; j++)
                {

                    bool test = dt.AsEnumerable().Any(row => currProduct == row.Field<string>("QualifiedProduct"));
                    currProduct = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Split(" ")[1];
                    if (prevproduct != currProduct && !test)
                    {
                        prevproduct = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Split(" ")[1];
                        dr = dt.NewRow();
                        dr["RequestID"] = RequestID;
                        dr["QuoteLocationProductID"] = QuoteLocationProductID;

                        dr["Address"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO + " " + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN + " " + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                        dr["streetPrefix"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASD != null ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASD : "";
                        dr["StreetNumber"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO.ToString();
                        dr["streetName"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN;
                        dr["streeType"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                        dr["streetSuffix"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS != null ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS : "";
                        dr["City"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.CITY;
                        dr["State"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.STATE;
                        dr["ZipCode"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.ZIP;
                        dr["MessageID"] = LumenPrequalReponse.HDR.MESSAGE_ID != null ? LumenPrequalReponse.HDR.MESSAGE_ID : "";
                        dr["InteractionDate"] = DateTime.Now;
                        dr["CompanyCode"] = LumenPrequalReponse.HDR.CC;
                        dr["TXNUM"] = LumenPrequalReponse.HDR.TXNUM;
                        dr["TXTYP"] = LumenPrequalReponse.HDR.TXNUM;
                        if (LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP != null)
                            dr["ExactMatchAddressIndicator"] = LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD == "Exact Address Match Found" ? 1 : 0;


                        if (LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT != null)
                        {
                            dr["QualifiedProduct"] = prevproduct;

                            if (LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Length > 499)
                                dr["QualMessage"] = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Substring(0, 499);
                            else
                                dr["QualMessage"] = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.ToString();


                            string[] qualmsgParts = LumenPrequalReponse.LOOP_QUAL_RESP.LOOP_QUAL_MAKEUP[j].MAKEUP_SEGMENT[0].LOOPQUALMESG.Split(":");
                            int indexOfDownSpeed = Array.IndexOf(qualmsgParts, "Max Down to");

                            if ((prevproduct == "VDSL2" || prevproduct == "ADSL2" || prevproduct == "ATM" || prevproduct == "ADSL2+"))
                            {
                                currentDownload = qualmsgParts[indexOfDownSpeed + 1].ToString().Substring(0, qualmsgParts[indexOfDownSpeed + 1].IndexOf(","));
                                currentDownload = currentDownload.Substring(0, currentDownload.Length - 1);

                                if (Convert.ToDecimal(currentDownload) > Convert.ToDecimal(copperFastestDownload))
                                {
                                    dr["maximumDownloadSpeed"] = qualmsgParts[indexOfDownSpeed + 1].ToString().Substring(0, qualmsgParts[indexOfDownSpeed + 1].IndexOf(","));
                                    dr["maximumUploadSpeed"] = qualmsgParts[indexOfDownSpeed + 2].Substring(0, qualmsgParts[indexOfDownSpeed + 2].IndexOf(";")); ;
                                    dr["PrequalStatus"] = "Passed";
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Dry Loop";
                                    dr["GraniteVendor"] = "CenturyLink - Century Tel/CenturyLink - QWest/CenturyLink - Sprint";
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";
                                    copperFastestDownload = currentDownload;

                                    dt.Rows.Cast<DataRow>().Where(r => r.ItemArray[0].ToString() == "GraniteProductGroup").ToList().ForEach(r => r.Delete());
                                    dt.Rows.Add(dr);
                                }
                            }
                            else
                            {
                                if (indexOfDownSpeed != -1)
                                {
                                    dr["maximumDownloadSpeed"] = qualmsgParts[indexOfDownSpeed + 1].ToString().Substring(0, qualmsgParts[indexOfDownSpeed + 1].IndexOf(","));
                                    dr["maximumUploadSpeed"] = qualmsgParts[indexOfDownSpeed + 2].ToString().Substring(0, qualmsgParts[indexOfDownSpeed + 2].IndexOf(";"));
                                }
                                else
                                {
                                    dr["maximumDownloadSpeed"] = "";
                                    dr["maximumUploadSpeed"] = "";

                                }
                                dr["PrequalStatus"] = "Passed";
                                dr["GraniteProductFamily"] = "Broadband";
                                dr["GraniteProductType"] = "";
                                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                dr["GraniteProductGroup"] = "Fiber";
                                dr["GraniteProductDetail1"] = "";
                                dr["GraniteProductDetail2"] = "";
                                dr["GraniteProductDetail3"] = "";
                                dr["GraniteAccessType"] = "Dry Loop";
                                dr["GraniteVendor"] = "CenturyLink - Century Tel/CenturyLink - QWest/CenturyLink - Sprint";
                                dr["GraniteSpeed"] = "";
                                dr["GraniteSpeedUnit"] = "";
                                dt.Rows.Add(dr);
                            }
                        }

                    }
                }
            }
            else
            {
                dr["RequestID"] = RequestID;
                dr["QuoteLocationProductID"] = QuoteLocationProductID;
                dr["Address"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO + " " + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN + " " + LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                dr["StreetNumber"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SANO.ToString();
                dr["streetName"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASN;
                dr["streeType"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SATH;
                dr["streetSuffix"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS != null ? LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.SASS : "";
                dr["City"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.CITY;
                dr["State"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.STATE;
                dr["ZipCode"] = LumenPrequalReponse.LOOP_QUAL_RESP.SVC_ADDR_GRP.ZIP;
                dr["MessageID"] = LumenPrequalReponse.HDR.MESSAGE_ID != null ? LumenPrequalReponse.HDR.MESSAGE_ID : "";
                dr["InteractionDate"] = DateTime.Now;
                dr["CompanyCode"] = LumenPrequalReponse.HDR.CC;
                dr["TXNUM"] = LumenPrequalReponse.HDR.TXNUM;
                dr["TXTYP"] = LumenPrequalReponse.HDR.TXNUM;
                dr["ExactMatchAddressIndicator"] = 0;
                dr["QualifiedProduct"] = "";
                if (LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP != null) dr["QualMessage"] = LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD.Substring(0, LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD.Length < 500 ? LumenPrequalReponse.LOOP_QUAL_RESP.RESP_STATUS_GRP[0].PRESPD.Length : 499);
                dr["maximumDownloadSpeed"] = "";
                dr["maximumUploadSpeed"] = "";
                dr["PrequalStatus"] = "Failed";
                dr["GraniteProductFamily"] = "Broadband";
                dr["GraniteProductType"] = "";
                dr["GraniteProductDescription"] = "";
                dr["GraniteProductGroup"] = "";
                dr["GraniteProductDetail1"] = "";
                dr["GraniteProductDetail2"] = "";
                dr["GraniteProductDetail3"] = "";
                dr["GraniteAccessType"] = "";
                dr["GraniteVendor"] = "CenturyLink - Century Tel/CenturyLink - QWest/CenturyLink - Sprint";
                dr["GraniteSpeed"] = "";
                dr["GraniteSpeedUnit"] = "";
                dt.Rows.Add(dr);
            }

            return dt;
        }
        public DataTable LumenAltAddressMapper(SVC_ADDR_RANGE[] LumenAltAddress)
        {
            DataTable altAddress = _ebondedCarrierRepository.AlternateAddress();

            foreach (SVC_ADDR_RANGE address in LumenAltAddress)
            {
                DataRow addressRow = altAddress.NewRow();

                addressRow["Address"] = address.SVC_ADDR_GRP[0].SANO.ToString();
                addressRow["houseNumber"] = address.SVC_ADDR_GRP[0].SANO.ToString();
                addressRow["houseNumberSuffix"] = "";
                addressRow["streetPrefix"] = "";
                addressRow["streetName"] = address.SVC_ADDR_GRP[0].SASN.ToString();
                addressRow["streetSuffix"] = "";
                addressRow["Thoroughfare"] = address.SVC_ADDR_GRP[0].SATH.ToString();
                addressRow["unitType"] = "";
                addressRow["unitValue"] = "";
                addressRow["elevationType"] = "";
                addressRow["elevationValue"] = "";
                addressRow["structureType"] = "";
                addressRow["structureValue"] = "";

                addressRow["rangeStartNumber"] = "";
                addressRow["rangeEndNumber"] = "";
                addressRow["rangeSideType"] = "";

                addressRow["City"] = address.SVC_ADDR_GRP[0].CITY.ToString();
                addressRow["State"] = address.SVC_ADDR_GRP[0].STATE.ToString();
                addressRow["ZipCode"] = address.SVC_ADDR_GRP[0].ZIP.ToString();
                altAddress.Rows.Add(addressRow);

            }

            return altAddress;
        }
        #endregion
        #region Frontier/Ziply
        public ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader FrontierHeaderTml()
        {
            const int iRandomValue = 1;

            var _tmlHeader = new ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader
            {
                ApplicationType = "TMLAPP",
                CorrelationID = string.Format("{0}", 1),
                ApplicationVersion = "1.0",
                TrackID = string.Format("{0}", 1),
                TransportID = "FTRPOGTFTRP" + DateTime.Now.ToString("o") + (iRandomValue + 1).ToString(CultureInfo.InvariantCulture).PadLeft(3, '0'),
                From = "GTFTRPO",
                To = "FTRPO",
                SendTimestamp = DateTime.Now,
                RetryCount = "0"
            };

            return _tmlHeader;

        }
        public ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader ZiplyHeaderTml()
        {
            const int iRandomValue = 1;

            var _tmlHeader = new ServiceAvailabilityAPI.Handlers.Frontier.tMLHeader
            {
                ApplicationType = "TMLAPP",
                CorrelationID = string.Format("{0}", 1),
                ApplicationVersion = "1.0",
                TrackID = string.Format("{0}", 1),
                TransportID = "FTRPOGTFTRP" + DateTime.Now.ToString("o") + (iRandomValue + 1).ToString(CultureInfo.InvariantCulture).PadLeft(3, '0'),
                From = "GTNWFPO",
                To = "NWFPO",
                SendTimestamp = DateTime.Now,
                RetryCount = "0"
            };

            return _tmlHeader;

        }
        public FrontierSoapHeader.SecurityHeader FrontierHeaderSecurity()
        {
            var securityHeader = new FrontierSoapHeader.SecurityHeader
            {
                UsernameToken = new FrontierSoapHeader.UsernameTokenHeader
                {
                    Username = "grntuser",
                    Password = "grntpwd"
                }
            };

            return securityHeader;

        }
        public localserviceporequestLoopqualificationdsl frontierRequestMapper(Location location, int RequestID, bool isZiply)
        {
            localserviceporequestLoopqualificationdsl mappedRequest = new localserviceporequestLoopqualificationdsl();
            EbondedCarrierRequest.Verizon.AddressInput addressParts = VerizonAddressMapper(location);
            mappedRequest.ccna = new localserviceporequestLoopqualificationdslCcna();
            mappedRequest.ccna.Value = "GIM";
            mappedRequest.dtsent = new localserviceporequestLoopqualificationdslDtsent();
            mappedRequest.dtsent.Value = String.Concat(DateTime.Now.ToString("yyyyMMdd"), DateTime.Now.ToString("HHmmss")).ToString();
            mappedRequest.txnum = new localserviceporequestLoopqualificationdslTxnum();
            mappedRequest.txnum.Value = "GRTY" + RequestID;
            mappedRequest.txtyp = new localserviceporequestLoopqualificationdslTxtyp();
            mappedRequest.txtyp.Value = TXTYP_VZE_Type.X;
            mappedRequest.txact = new localserviceporequestLoopqualificationdslTxact();
            mappedRequest.txact.Value = TXACT_VZE_Type.A;
            mappedRequest.cc = new localserviceporequestLoopqualificationdslCC();
            if (isZiply)
            {
                mappedRequest.cc.Value = "595B";
            }
            else
            {
                mappedRequest.cc.Value = "969B";
            }


            localserviceporequestLoopqualificationdslLocation requestLocation = new localserviceporequestLoopqualificationdslLocation();
            requestLocation.state = new localserviceporequestLoopqualificationdslLocationState();
            requestLocation.aft = new localserviceporequestLoopqualificationdslLocationAft();
            requestLocation.state.Value = (STATE_VZE_Type)Enum.Parse(typeof(STATE_VZE_Type), location.State);
            requestLocation.aft.Value = AFT_VZE_PO_Type.N;

            requestLocation.zip = new localserviceporequestLoopqualificationdslLocationZip();
            requestLocation.city = new localserviceporequestLoopqualificationdslLocationCity();
            requestLocation.zip.Value = location.Zip;
            requestLocation.city.Value = location.City;

            requestLocation.sano = new localserviceporequestLoopqualificationdslLocationSano();
            requestLocation.sano.Value = addressParts.houseNumber;//ServiceAdddressNumber
            requestLocation.sasn = new localserviceporequestLoopqualificationdslLocationSasn();
            requestLocation.sasn.Value = addressParts.streetName;//ServiceAddressStreetName           

            requestLocation.sath = new localserviceporequestLoopqualificationdslLocationSath();
            requestLocation.sath.Value = addressParts.thoroughfare;//ServiceAddressStreetType

            //Frontier Fort Hill Weirdness
            if (addressParts.thoroughfare.ToUpper() == "HILL" || addressParts.thoroughfare.ToUpper() == "HL")
            {
                requestLocation.sasn.Value += " " + addressParts.thoroughfare;
                requestLocation.sath.Value = "";
            }

            if (addressParts.streetPrefix != "")
            {
                requestLocation.sasd = new localserviceporequestLoopqualificationdslLocationSasd();
                requestLocation.sasd.Value = (SASD_Type)Enum.Parse(typeof(SASD_Type), addressParts.streetPrefix); //ServiceAddressStreetDirectionalPrefix
            }
            if (addressParts.streetSuffix != "")
            {
                requestLocation.sass = new localserviceporequestLoopqualificationdslLocationSass();
                requestLocation.sass.Value = (SASS_Type)Enum.Parse(typeof(SASS_Type), addressParts.streetSuffix); //ServiceAddressNumberSuffix
            }



            mappedRequest.location = requestLocation;

            return mappedRequest;


        }
        public DataTable FrontierResponseMapper(localserviceporesponseLoopqualificationdslresponse FrontierPrequalReponse, int RequestID, int QuoteLocationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.FrontierResponse();
            DataRow dr = dt.NewRow();

            string Carrier = "FRONTIER/FRONTIER EAST/FRONTIER WEST";

            if (FrontierPrequalReponse.loopdata[0] != null)
            {
                if (FrontierPrequalReponse.loopdata[0].lsa != null)
                {
                    string[] products = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-');
                    int productCount = products.Where(x => x.ToString() != "").Count();
                    for (int i = 0; i <= productCount - 1; i++)
                    {
                        dr = dt.NewRow();
                        dr["RequestID"] = RequestID;
                        dr["QuoteLocationProductID"] = QuoteLocationProductID;

                        string thoroughfare = FrontierPrequalReponse.location[0].sass != null ? FrontierPrequalReponse.location[0].sass.Value.ToString() : "";
                        dr["Address"] = FrontierPrequalReponse.location[0].sano.Value.ToString() + " " + FrontierPrequalReponse.location[0].sasn.Value + " " + thoroughfare;
                        dr["streetPrefix"] = FrontierPrequalReponse.location[0].sasd != null ? FrontierPrequalReponse.location[0].sasd.Value : "";
                        dr["StreetNumber"] = FrontierPrequalReponse.location[0].sano.Value;
                        dr["streetName"] = FrontierPrequalReponse.location[0].sasn.Value;
                        dr["streeType"] = thoroughfare;
                        dr["streetSuffix"] = FrontierPrequalReponse.location[0].sass != null ? FrontierPrequalReponse.location[0].sass.Value : "";
                        dr["City"] = FrontierPrequalReponse.location[0].city.Value;
                        dr["State"] = FrontierPrequalReponse.location[0].state.Value;
                        dr["ZipCode"] = FrontierPrequalReponse.location[0].zip.Value;
                        dr["MessageID"] = FrontierPrequalReponse.msgid != null ? FrontierPrequalReponse.msgid.Value : "";
                        dr["InteractionDate"] = DateTime.Now;
                        dr["CompanyCode"] = FrontierPrequalReponse.cc.Value;
                        dr["TXNUM"] = FrontierPrequalReponse.txnum.Value;
                        dr["TXTYP"] = FrontierPrequalReponse.txtyp.Value;
                        dr["TXACT"] = FrontierPrequalReponse.txact.Value;
                        dr["lst"] = FrontierPrequalReponse.fci != null ? FrontierPrequalReponse.fci.Value : "";
                        dr["rtind"] = FrontierPrequalReponse.resid;
                        dr["lsa"] = FrontierPrequalReponse.loopdata[0].lsa.Value;

                        if (FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Contains("-"))
                        {
                            if (GetPrequalLoopStatDescription(FrontierPrequalReponse.location[0].fe.Value.ToString()).Item1 == "Copper")
                            {
                                if (i == productCount - 1)
                                {
                                    dr["LoopStat"] = FrontierPrequalReponse.location[0].fe.Value.ToString();
                                    dr["maximumDownloadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[0].ToString();
                                    dr["maximumUploadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[1].ToString();
                                    dr["PrequalStatus"] = "Passed";
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Line Share";
                                    dr["GraniteVendor"] = Carrier;
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";
                                }
                                else
                                {
                                    dr["LoopStat"] = FrontierPrequalReponse.location[0].fe.Value.ToString();
                                    dr["maximumDownloadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[0].ToString();
                                    dr["maximumUploadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[1].ToString();
                                    dr["PrequalStatus"] = "Passed";
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Dry Loop";
                                    dr["GraniteVendor"] = Carrier;
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";
                                }
                            }
                            else
                            {
                                dr["LoopStat"] = FrontierPrequalReponse.location[0].fe.Value.ToString();
                                dr["maximumDownloadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[0].ToString();
                                dr["maximumUploadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[1].ToString();
                                dr["PrequalStatus"] = "Passed";
                                dr["GraniteProductFamily"] = "Broadband";
                                dr["GraniteProductType"] = "";
                                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                dr["GraniteProductGroup"] = "Fiber";
                                dr["GraniteProductDetail1"] = "";
                                dr["GraniteProductDetail2"] = "";
                                dr["GraniteProductDetail3"] = "";
                                dr["GraniteAccessType"] = "Dry Loop";
                                dr["GraniteVendor"] = Carrier;
                                dr["GraniteSpeed"] = "";
                                dr["GraniteSpeedUnit"] = "";
                            }
                        }
                        else
                        {
                            dr["LoopStat"] = FrontierPrequalReponse.location[0].fe.Value.ToString();
                            dr["maximumDownloadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('/')[0].ToString();
                            dr["maximumUploadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('/')[1].ToString();
                            dr["PrequalStatus"] = "Passed";
                            dr["GraniteProductFamily"] = "Broadband";
                            dr["GraniteProductType"] = "";
                            dr["GraniteProductDescription"] = "INTERNET ACCESS";
                            dr["GraniteProductGroup"] = FrontierPrequalReponse.location[0].fe != null ? GetPrequalLoopStatDescription(FrontierPrequalReponse.location[0].fe.Value.ToString()).Item1 : "";
                            dr["GraniteProductDetail1"] = "";
                            dr["GraniteProductDetail2"] = "";
                            dr["GraniteProductDetail3"] = "";
                            dr["GraniteAccessType"] = "Dry Loop";
                            dr["GraniteVendor"] = Carrier;
                            dr["GraniteSpeed"] = "";
                            dr["GraniteSpeedUnit"] = "";
                        }
                        dt.Rows.Add(dr);
                    }
                }
                else
                {
                    dr = dt.NewRow();
                    dr["RequestID"] = RequestID;
                    dr["QuoteLocationProductID"] = QuoteLocationProductID;
                    dr["Address"] = FrontierPrequalReponse.location[0].aft.Value;
                    dr["StreetNumber"] = FrontierPrequalReponse.location[0].sano.Value;
                    dr["streetName"] = FrontierPrequalReponse.location[0].sasn.Value;
                    dr["streeType"] = FrontierPrequalReponse.location[0].sath != null ? FrontierPrequalReponse.location[0].sath.Value : "";
                    dr["streetSuffix"] = FrontierPrequalReponse.location[0].sass != null ? FrontierPrequalReponse.location[0].sass.Value : "";
                    dr["City"] = FrontierPrequalReponse.location[0].city.Value;
                    dr["State"] = FrontierPrequalReponse.location[0].state.Value;
                    dr["ZipCode"] = FrontierPrequalReponse.location[0].zip.Value;
                    dr["MessageID"] = FrontierPrequalReponse.msgid != null ? FrontierPrequalReponse.msgid.Value : "";
                    dr["InteractionDate"] = DateTime.Now;
                    dr["CompanyCode"] = FrontierPrequalReponse.cc.Value;
                    dr["TXNUM"] = FrontierPrequalReponse.txnum.Value;
                    dr["TXTYP"] = FrontierPrequalReponse.txtyp.Value;
                    dr["TXACT"] = FrontierPrequalReponse.txact.Value;
                    dr["lst"] = FrontierPrequalReponse.fci != null ? FrontierPrequalReponse.fci.Value : "";
                    dr["LoopStat"] = FrontierPrequalReponse.loopdata[0].loopstat.Value;
                    dr["rtind"] = FrontierPrequalReponse.resid;
                    dr["lsa"] = FrontierPrequalReponse.loopdata[0].lsa != null ? FrontierPrequalReponse.loopdata[0].lsa.Value : "";
                    dr["maximumDownloadSpeed"] = "";
                    dr["maximumUploadSpeed"] = "";
                    dr["PrequalStatus"] = "Failed";
                    dr["GraniteProductFamily"] = "Broadband";
                    dr["GraniteProductType"] = "";
                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                    dr["GraniteProductGroup"] = FrontierPrequalReponse.location[0].fe != null ? GetPrequalLoopStatDescription(FrontierPrequalReponse.location[0].fe.Value.ToString()).Item1 : "";
                    dr["GraniteProductDetail1"] = "";
                    dr["GraniteProductDetail2"] = "";
                    dr["GraniteProductDetail3"] = "";
                    dr["GraniteAccessType"] = "Dry Loop";
                    dr["GraniteVendor"] = Carrier;
                    dr["GraniteSpeed"] = "";
                    dr["GraniteSpeedUnit"] = "";

                }
            }

            return dt;
        }
        public DataTable ZiplyResponseMapper(localserviceporesponseLoopqualificationdslresponse FrontierPrequalReponse, int RequestID, int QuoteLocationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.FrontierResponse();
            DataRow dr = dt.NewRow();

            string Carrier = "NW FIBER";


            if (FrontierPrequalReponse.loopdata[0] != null)
            {
                if (FrontierPrequalReponse.loopdata[0].lsa != null)
                {
                    string[] products = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-');
                    int productCount = products.Where(x => x.ToString() != "").Count();
                    for (int i = 0; i <= productCount - 1; i++)
                    {
                        dr = dt.NewRow();
                        dr["RequestID"] = RequestID;
                        dr["QuoteLocationProductID"] = QuoteLocationProductID;
                        dr["ErrorMessage"] = "";

                        dr["Address"] = FrontierPrequalReponse.location[0].sano.Value.ToString() + " " + FrontierPrequalReponse.location[0].sasn.Value + " " + FrontierPrequalReponse.location[0].sath != null ? FrontierPrequalReponse.location[0].sath.Value.ToString() : "";
                        dr["streetPrefix"] = FrontierPrequalReponse.location[0].sasd != null ? FrontierPrequalReponse.location[0].sasd.Value : "";
                        dr["StreetNumber"] = FrontierPrequalReponse.location[0].sano.Value;
                        dr["streetName"] = FrontierPrequalReponse.location[0].sasn.Value;
                        dr["streeType"] = FrontierPrequalReponse.location[0].sath != null ? FrontierPrequalReponse.location[0].sath.Value.ToString() : "";
                        dr["streetSuffix"] = FrontierPrequalReponse.location[0].sass != null ? FrontierPrequalReponse.location[0].sass.Value : "";
                        dr["City"] = FrontierPrequalReponse.location[0].city.Value;
                        dr["State"] = FrontierPrequalReponse.location[0].state.Value;
                        dr["ZipCode"] = FrontierPrequalReponse.location[0].zip.Value;
                        dr["MessageID"] = FrontierPrequalReponse.msgid != null ? FrontierPrequalReponse.msgid.Value : "";
                        dr["InteractionDate"] = DateTime.Now;
                        dr["CompanyCode"] = FrontierPrequalReponse.cc.Value;
                        dr["TXNUM"] = FrontierPrequalReponse.txnum.Value;
                        dr["TXTYP"] = FrontierPrequalReponse.txtyp.Value;
                        dr["TXACT"] = FrontierPrequalReponse.txact.Value;
                        dr["lst"] = FrontierPrequalReponse.fci != null ? FrontierPrequalReponse.fci.Value : "";
                        dr["rtind"] = FrontierPrequalReponse.resid;
                        dr["lsa"] = FrontierPrequalReponse.loopdata[0].lsa.Value;

                        if (FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Contains("-"))
                        {
                            if (GetPrequalLoopStatDescription(FrontierPrequalReponse.location[0].fe.Value.ToString()).Item1 == "Copper")
                            {
                                if (i == productCount - 1)
                                {
                                    dr["LoopStat"] = FrontierPrequalReponse.location[0].fe.Value.ToString();
                                    dr["maximumDownloadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[0].ToString();
                                    dr["maximumUploadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[1].ToString();
                                    dr["PrequalStatus"] = "Passed";
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Line Share";
                                    dr["GraniteVendor"] = Carrier;
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";
                                }
                                else
                                {
                                    dr["LoopStat"] = FrontierPrequalReponse.location[0].fe.Value.ToString();
                                    dr["maximumDownloadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[0].ToString();
                                    dr["maximumUploadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[1].ToString();
                                    dr["PrequalStatus"] = "Passed";
                                    dr["GraniteProductFamily"] = "Broadband";
                                    dr["GraniteProductType"] = "";
                                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                    dr["GraniteProductGroup"] = "Copper";
                                    dr["GraniteProductDetail1"] = "";
                                    dr["GraniteProductDetail2"] = "";
                                    dr["GraniteProductDetail3"] = "";
                                    dr["GraniteAccessType"] = "Dry Loop";
                                    dr["GraniteVendor"] = Carrier;
                                    dr["GraniteSpeed"] = "";
                                    dr["GraniteSpeedUnit"] = "";
                                }
                            }
                            else
                            {
                                dr["LoopStat"] = FrontierPrequalReponse.location[0].fe.Value.ToString();
                                dr["maximumDownloadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[0].ToString();
                                dr["maximumUploadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('-')[0].ToString().Split('/')[1].ToString();
                                dr["PrequalStatus"] = "Passed";
                                dr["GraniteProductFamily"] = "Broadband";
                                dr["GraniteProductType"] = "";
                                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                                dr["GraniteProductGroup"] = "Fiber";
                                dr["GraniteProductDetail1"] = "";
                                dr["GraniteProductDetail2"] = "";
                                dr["GraniteProductDetail3"] = "";
                                dr["GraniteAccessType"] = "Dry Loop";
                                dr["GraniteVendor"] = Carrier;
                                dr["GraniteSpeed"] = "";
                                dr["GraniteSpeedUnit"] = "";
                            }
                        }
                        else
                        {
                            dr["LoopStat"] = FrontierPrequalReponse.location[0].fe.Value.ToString();
                            dr["maximumDownloadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('/')[0].ToString();
                            dr["maximumUploadSpeed"] = FrontierPrequalReponse.loopdata[0].lsa.Value.ToString().Split('/')[1].ToString();
                            dr["PrequalStatus"] = "Passed";
                            dr["GraniteProductFamily"] = "Broadband";
                            dr["GraniteProductType"] = "";
                            dr["GraniteProductDescription"] = "INTERNET ACCESS";
                            dr["GraniteProductGroup"] = FrontierPrequalReponse.location[0].fe != null ? GetPrequalLoopStatDescription(FrontierPrequalReponse.location[0].fe.Value.ToString()).Item1 : "";
                            dr["GraniteProductDetail1"] = "";
                            dr["GraniteProductDetail2"] = "";
                            dr["GraniteProductDetail3"] = "";
                            dr["GraniteAccessType"] = "Dry Loop";
                            dr["GraniteVendor"] = Carrier;
                            dr["GraniteSpeed"] = "";
                            dr["GraniteSpeedUnit"] = "";
                        }
                        dt.Rows.Add(dr);
                    }
                }
                else
                {
                    dr = dt.NewRow();
                    dr["RequestID"] = RequestID;
                    dr["QuoteLocationProductID"] = QuoteLocationProductID;
                    dr["Address"] = FrontierPrequalReponse.location[0].aft.Value;
                    dr["StreetNumber"] = FrontierPrequalReponse.location[0].sano.Value;
                    dr["streetName"] = FrontierPrequalReponse.location[0].sasn.Value;
                    dr["streeType"] = FrontierPrequalReponse.location[0].sath != null ? FrontierPrequalReponse.location[0].sath.Value : "";
                    dr["streetSuffix"] = FrontierPrequalReponse.location[0].sass != null ? FrontierPrequalReponse.location[0].sass.Value : "";
                    dr["City"] = FrontierPrequalReponse.location[0].city.Value;
                    dr["State"] = FrontierPrequalReponse.location[0].state.Value;
                    dr["ZipCode"] = FrontierPrequalReponse.location[0].zip.Value;
                    dr["MessageID"] = FrontierPrequalReponse.msgid != null ? FrontierPrequalReponse.msgid.Value : "";
                    dr["InteractionDate"] = DateTime.Now;
                    dr["CompanyCode"] = FrontierPrequalReponse.cc.Value;
                    dr["TXNUM"] = FrontierPrequalReponse.txnum.Value;
                    dr["TXTYP"] = FrontierPrequalReponse.txtyp.Value;
                    dr["TXACT"] = FrontierPrequalReponse.txact.Value;
                    dr["lst"] = FrontierPrequalReponse.fci != null ? FrontierPrequalReponse.fci.Value : "";
                    dr["LoopStat"] = FrontierPrequalReponse.loopdata[0].loopstat.Value;
                    dr["rtind"] = FrontierPrequalReponse.resid;
                    dr["lsa"] = FrontierPrequalReponse.loopdata[0].lsa != null ? FrontierPrequalReponse.loopdata[0].lsa.Value : "";
                    dr["maximumDownloadSpeed"] = "";
                    dr["maximumUploadSpeed"] = "";
                    dr["PrequalStatus"] = "Failed";
                    dr["GraniteProductFamily"] = "Broadband";
                    dr["GraniteProductType"] = "";
                    dr["GraniteProductDescription"] = "INTERNET ACCESS";
                    dr["GraniteProductGroup"] = FrontierPrequalReponse.location[0].fe != null ? GetPrequalLoopStatDescription(FrontierPrequalReponse.location[0].fe.Value.ToString()).Item1 : "";
                    dr["GraniteProductDetail1"] = "";
                    dr["GraniteProductDetail2"] = "";
                    dr["GraniteProductDetail3"] = "";
                    dr["GraniteAccessType"] = "Dry Loop";
                    dr["GraniteVendor"] = Carrier;
                    dr["GraniteSpeed"] = "";
                    dr["GraniteSpeedUnit"] = "";

                }
            }

            return dt;
        }
        public DataTable MapFrontierAltAddress(localserviceporesponseLoopqualificationdslresponseLocation[] Locations)
        {
            DataTable altAddress = _ebondedCarrierRepository.AlternateAddress();

            for (int i = 0; i <= Locations.Length - 1; i++)
            {
                DataRow addressRow = altAddress.NewRow();

                addressRow["Address"] = Locations[i].sano.ToString() + " " + Locations[i].sasn.ToString() + " " + Convert.ToString(Locations[i].sath.Value) != null ? Convert.ToString(Locations[i].sath.Value) : "";
                addressRow["houseNumber"] = Locations[i].sano.ToString();
                addressRow["houseNumberSuffix"] = "";
                addressRow["streetPrefix"] = Convert.ToString(Locations[i].sasd.Value) != null ? Convert.ToString(Locations[i].sasd.Value) : "";
                addressRow["streetName"] = Locations[i].sasn.ToString();
                addressRow["streetSuffix"] = "";
                addressRow["Thoroughfare"] = Convert.ToString(Locations[i].sath.Value) != null ? Convert.ToString(Locations[i].sath.Value) : "";
                addressRow["unitType"] = Convert.ToString(Locations[i].ld1.Value) != null ? Convert.ToString(Locations[i].ld1.Value) : "";
                addressRow["unitValue"] = Convert.ToString(Locations[i].lv1.Value) != null ? Convert.ToString(Locations[i].lv1.Value) : "";
                addressRow["elevationType"] = Convert.ToString(Locations[i].ld2.Value) != null ? Convert.ToString(Locations[i].ld2.Value) : "";
                addressRow["elevationValue"] = Convert.ToString(Locations[i].lv2.Value) != null ? Convert.ToString(Locations[i].lv2.Value) : "";
                addressRow["structureType"] = Convert.ToString(Locations[i].ld3.Value) != null ? Convert.ToString(Locations[i].ld3.Value) : "";
                addressRow["structureValue"] = Convert.ToString(Locations[i].lv3.Value) != null ? Convert.ToString(Locations[i].lv3.Value) : "";

                addressRow["rangeStartNumber"] = "";
                addressRow["rangeEndNumber"] = "";
                addressRow["rangeSideType"] = "";

                addressRow["City"] = Locations[i].city;
                addressRow["State"] = Locations[i].state;
                addressRow["ZipCode"] = Locations[i].zip;
                altAddress.Rows.Add(addressRow);
            }

            return altAddress;
        }
        public static Tuple<string, string> GetPrequalLoopStatDescription(string input)
        {
            string ret = string.Empty;
            string loopStatus = string.Empty;
            switch (input.ToUpper())
            {
                case "A":
                    ret = "Fiber to Premise";
                    loopStatus = "No Service Available";// "Fios/Fiber only";
                    break;
                case "B":
                    ret = "Fiber to Premise and Copper";
                    break;
                case "C":
                    ret = "Copper";
                    break;
                case "D":
                    ret = "Provisioning is not available at the address";
                    loopStatus = "TN provided not serviceable for DSL";
                    break;
                case "E":
                    ret = "Facilities qualified, conditioning Required";
                    break;
                case "F":
                    ret = "Not Qualified due to Length";
                    loopStatus = "Loop Length";
                    break;
                case "H":
                    ret = "Not Qualified due to Digital Single Subscriber Carrier (DSCC)";
                    loopStatus = "No Service Available";//"DSCC - not serviceable for DSL";
                    break;
                case "J":
                    ret = "Not Qualified due to disturber";
                    loopStatus = "No Service Available";//"Line unable to support DSL";
                    break;
                case "K":
                    ret = "Work Order in progress";
                    loopStatus = "No Service Available";// "Location currently unable to support DSL";
                    break;
                case "L":
                    ret = "Facilities qualified, no conditioning Required";
                    break;
                case "M":
                    ret = "Not Qualified due to DSL service not available";
                    loopStatus = "No Service Available";
                    break;
                case "N":
                    ret = "Data already exists on TN specified";
                    loopStatus = "Data Exists on TN";
                    break;
                case "P":
                    ret = "Temporarily not Qualified";
                    loopStatus = "No Service Available"; // "Location currently unable to support DSL";
                    break;
                case "12101":
                    ret = "All searches unsuccessful, please try additional or new search criteria and try again";
                    loopStatus = "Invalid TN";
                    break;
                default:
                    break;
            }

            Tuple<string, string> t = new Tuple<string, string>(ret, loopStatus);

            return t;
        }
        #endregion
        #region WindStream
        EbondedCarrierRequest.Windstream.WindstreamRequest WindstreamRequestMapper(Location RequestLocation)
        {
            EbondedCarrierRequest.Windstream.WindstreamRequest windstreamRequest = new EbondedCarrierRequest.Windstream.WindstreamRequest();

            windstreamRequest.UserInfo = new EbondedCarrierRequest.Windstream.UserInfo();
            windstreamRequest.UserInfo.Username = _config.WindstreamAPIConfig.ClientUN;
            windstreamRequest.UserInfo.Password = _config.WindstreamAPIConfig.ClientPwd;

            windstreamRequest.Address = new EbondedCarrierRequest.Windstream.Address();
            windstreamRequest.Address.AddressLine = RequestLocation.Street;
            windstreamRequest.Address.City = RequestLocation.City;
            windstreamRequest.Address.State = RequestLocation.State;
            windstreamRequest.Address.Zip = RequestLocation.Zip;

            windstreamRequest.options = new EbondedCarrierRequest.Windstream.Options();
            windstreamRequest.options.Modem_rental = "Y";
            //windstreamRequest.options.Bandwidth_needed = RequestLocation.Bandwidth_needed != "" ? RequestLocation.Bandwidth_needed + " MB" : "10 MB";
            windstreamRequest.options.Bandwidth_needed = "10 MB";
            windstreamRequest.options.Static_ips = RequestLocation.IPQty != "" ? RequestLocation.IPQty : "0";


            return windstreamRequest;
        }

        DataTable WindstreamResponseMapper(WindstreamResponse.WindstreamPrequalResponse Response, int requestID, int locationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.WindstreamResponse();
            DataRow dr = dt.NewRow();

            if (Response.Status == "ERROR")
            {

                dr["RequestID"] = requestID;
                dr["QuoteLocationProductID"] = locationProductID;
                dr["ResponseStatus"] = Response.Status;
                dr["Message"] = Response.Message.ToString();
                dr["IsQulaified"] = 0;
                dr["maximumDownloadSpeed"] = "";
                dr["maximumUploadSpeed"] = "";
                dr["Chipset"] = "";

                if (Response.AddressInfo.Length > 0)
                {
                    dr["Address"] = Response.AddressInfo[0].Sano.ToString() + " " + Response.AddressInfo[0].Sasn.ToString() + " " + Response.AddressInfo[0].Sath.ToString();
                    dr["streetPrefix"] = Response.AddressInfo[0].Sasd != null ? Response.AddressInfo[0].Sasd.ToString() : "";
                    dr["StreetNumber"] = Response.AddressInfo[0].Sano;
                    dr["streetName"] = Response.AddressInfo[0].Sasn;
                    dr["streeType"] = Response.AddressInfo[0].Sath;
                    dr["streetSuffix"] = Response.AddressInfo[0].Sass != null ? Response.AddressInfo[0].Sass.ToString() : "";
                    dr["City"] = Response.AddressInfo[0].City.ToString();
                    dr["State"] = Response.AddressInfo[0].State.ToString();
                    dr["ZipCode"] = Response.AddressInfo[0].Zip.ToString();
                }
                dr["PriceDescription"] = "";
                dr["PriceTier"] = "";
                dr["MRC"] = 0;
                dr["NRC"] = 0;
                dr["PrequalStatus"] = "Failed";
                dr["GraniteProductFamily"] = "Broadband";
                dr["GraniteProductType"] = "";
                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                dr["GraniteProductGroup"] = "Copper";
                dr["GraniteProductDetail1"] = "";
                dr["GraniteProductDetail2"] = "";
                dr["GraniteProductDetail3"] = "";
                dr["GraniteAccessType"] = "Dry Loop";
                dr["GraniteVendor"] = "Windstream";
                dr["GraniteSpeed"] = "";
                dr["GraniteSpeedUnit"] = "";

                dt.Rows.Add(dr);

            }
            else
            {
                dr["RequestID"] = requestID;
                dr["QuoteLocationProductID"] = locationProductID;
                dr["ResponseStatus"] = Response.Status;
                dr["Message"] = Response.Message.ToString();
                dr["IsQulaified"] = Response.Qualification.Qualified;
                dr["maximumDownloadSpeed"] = Response.Qualification.MaxBandwidth;
                dr["maximumUploadSpeed"] = Response.Qualification.MaxBandwidth;
                dr["Chipset"] = Response.Qualification.Chipset;

                dr["Address"] = Response.AddressInfo[0].Sano.ToString() + " " + Response.AddressInfo[0].Sasn.ToString() + " " + Response.AddressInfo[0].Sath.ToString();
                dr["streetPrefix"] = Response.AddressInfo[0].Sasd != null ? Response.AddressInfo[0].Sasd.ToString() : "";
                dr["StreetNumber"] = Response.AddressInfo[0].Sano;
                dr["streetName"] = Response.AddressInfo[0].Sasn;
                dr["streeType"] = Response.AddressInfo[0].Sath;
                dr["streetSuffix"] = Response.AddressInfo[0].Sass != null ? Response.AddressInfo[0].Sass.ToString() : "";
                dr["City"] = Response.AddressInfo[0].City.ToString();
                dr["State"] = Response.AddressInfo[0].State.ToString();
                dr["ZipCode"] = Response.AddressInfo[0].Zip.ToString();

                if (Response.Price != null)
                {
                    dr["PriceDescription"] = Response.Price.Description;
                    dr["PriceTier"] = Response.Price.Description.Contains("-") ? Response.Price.Description.Split("-")[1].ToString().Replace(" ", "") : "";
                    dr["MRC"] = Response.Price.Mrc;
                    dr["NRC"] = Response.Price.Nrc;
                }
                else
                {
                    dr["PriceDescription"] = "";
                    dr["MRC"] = 0;
                    dr["NRC"] = 0;
                }

                dr["PrequalStatus"] = "Passed";
                dr["GraniteProductFamily"] = "Broadband";
                dr["GraniteProductType"] = "";
                dr["GraniteProductDescription"] = "INTERNET ACCESS";
                if (Response.Qualification.Chipset != "FTTP")
                { dr["GraniteProductGroup"] = "Copper"; }
                else { dr["GraniteProductGroup"] = "Fiber"; }
                dr["GraniteProductDetail1"] = "";
                dr["GraniteProductDetail2"] = "";
                dr["GraniteProductDetail3"] = "";
                dr["GraniteAccessType"] = "Dry Loop";
                dr["GraniteVendor"] = "Windstream";
                dr["GraniteSpeed"] = "";
                dr["GraniteSpeedUnit"] = "";

                dt.Rows.Add(dr);

            }


            return dt;

        }
        #endregion
        #endregion
    }
}
