using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MassTransit;
using AutoMapper;
using EventBus.Messages.Events;
using Microsoft.AspNetCore.Http;
using System.Text;
using DomainQE.Repositories;
using DomainQE.Configuration;
using Microsoft.Extensions.Options;
using RestSharp;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using DomainQE.Models;

namespace QuoteEngineAPI.Controllers
{
    [ApiController]
    [Route("qeapi/Quote")]
    public class QuoteEngineController : ControllerBase
    {
        private readonly ILogger<QuoteEngineController> _logger;
        private readonly QuoteRepository _quoteRepository;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly ServerConfiguration _config;
        private readonly IMapper _mapper;
        private static int MaxCount=100;
        public QuoteEngineController(QuoteRepository quoteRepository, ILogger<QuoteEngineController> logger
            , IPublishEndpoint publishEndpoint, IOptionsMonitor<ServerConfiguration> config, IMapper mapper)
        {
            _logger = logger;
            _quoteRepository = quoteRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
            _config = config.CurrentValue;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        [HttpPost]
        async public Task<IActionResult> Quote(QuoteRequest request)
        {
            var resultMessage = new QuoteRequestResult();

            try
            {
                _logger.LogInformation("request received", request);
                int qId = -1;
                // QE.Business.Entities.QuoteLevelStatus.Initiated;
                //SaveQuote in DB
                var result = _quoteRepository.SaveQuoteRequest(request).Result;

                if (request != null && result.Item1 > 0 && result.Item2 != null && result.Item2.Count > 0)
                {

                    qId = result.Item1;
                    var locations = result.Item2;
                    resultMessage.QuoteRequestId = qId;
                    //Queuing
                    try
                    {


                        var batch = new List<AddressStandardizeEvent>();

                        foreach (var location in locations)
                        {
                            batch.Add(new AddressStandardizeEvent()
                            {
                                RecordID = location.QuoteRequestLocationID.ToString(),
                                //QuoteID = qId,
                                AddressLine1 = location.LocationAddress,
                                AddressLine2 = string.Concat(location.BuildingApt, location.FloorSuite),
                                City = location.City,
                                State = location.State,
                                PostalCode = location.ZipCode
                            });
                            await _quoteRepository.UpdateQuoteDetailStatus(location.QuoteRequestLocationID, QE.Business.Entities.QuoteDetailStatus.AddressStdPending);
                            if (batch.Count == MaxCount)
                            {

                                // SEND a request to process address to rabbit mq
                                AddressStandardizeEventList _objPublish = new AddressStandardizeEventList()
                                {
                                    eventlist = new List<AddressStandardizeEvent>()
                                };
                                _objPublish.eventlist = batch;
                                await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);
                                await _quoteRepository.UpdateQuoteStatus(qId, QE.Business.Entities.QuoteLevelStatus.AddressStdPending);
                                batch.Clear();
                            }
                        }

                        //Remaining batch
                        if (batch.Any())
                        {
                            // SEND a request to process address to rabbit mq
                            AddressStandardizeEventList _objPublish = new AddressStandardizeEventList()
                            {
                                eventlist = new List<AddressStandardizeEvent>()
                            };
                            _objPublish.eventlist = batch;
                            await _publishEndpoint.Publish<AddressStandardizeEventList>(_objPublish);
                            await _quoteRepository.UpdateQuoteStatus(qId, QE.Business.Entities.QuoteLevelStatus.AddressStdPending);
                        }

                        resultMessage.Status = "success";
                        return Ok(resultMessage);
                    }
                    catch (ValidationException ex)
                    {
                        resultMessage.Status = "errorValidation";
                        resultMessage.ErrorMessage = ex.Message;
                        return Ok(resultMessage);
                        // return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

                    }
                    catch (Exception ex)
                    {
                        resultMessage.Status = "error";
                        resultMessage.ErrorMessage = ex.Message;
                        return Ok(resultMessage);
                        // return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

                    }

                }

                resultMessage.ErrorMessage = "Bad Request- Invalid Data";
                resultMessage.Status = "error";

                return Ok(resultMessage);
                //TODO Set error state
                // _quoteRepository.UpdateQuoteStatus(result.Item1, QE.Business.Entities.QuoteLevelStatus.)
                // return BadRequest();
            }
            catch (AggregateException aex)
            {
                foreach(var inner in aex.InnerExceptions)
                {
                    if( inner is ValidationException)
                    {
                        resultMessage.Status = "errorValidation";
                        resultMessage.ErrorMessage = inner.Message;
                        return Ok(resultMessage);
                    }
                    resultMessage.Status = "error";
                    resultMessage.ErrorMessage = inner.Message;
                    return Ok(resultMessage);
                }
                resultMessage.Status = "error";
                resultMessage.ErrorMessage = aex.Message;
                return Ok(resultMessage);
                // return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

            }
            catch (ValidationException vex)
            {
                resultMessage.Status = "errorValidation";
                resultMessage.ErrorMessage = vex.Message;
                return Ok(resultMessage);
                // return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);

            }
            catch (Exception ex)
            {
                resultMessage.ErrorMessage = ex.Message;
                resultMessage.Status = "error";
                return Ok(resultMessage);
                //return BadRequest(ex);
            }

        }

        [HttpPost("qeapi/QuoteTest")]
        public QuoteResponse QuoteTest(Int32 quoteID)
        {
            _logger.LogInformation("QE- A3 Data Submission Requested ", quoteID);

            var access_token = GetA3Token();

            return buildTestResponse();
           
        }

        string GetA3Token()
        {
            var client = new RestClient(_config.BaseUrl);
            //"https://granitenet--partial21.my.salesforce.com/services/oauth2/token?grant_type=password&client_id=3MVG9S6qnsIUe5wCQNZbmIKOUPwWroo7989HWus7cKRRcZn.fJQeAY4i9t_iCqBVBWodJjkBbJt4K6nNyMgpG&client_secret=DBD44433924F6A949BA4DBECB869C6D68BBC36ADF0DF73F084B88FE825C6A048&username=qe_integration@granitenet.com.partial21&password=A3SFDC@2022LaUfzB8Q6atdZdNtBmmo1sbb");
            var restRequest = new RestRequest(_config.AuthRoute, Method.Post)
                .AddParameter("grant_type", _config.GrantType)
                .AddParameter("client_id", _config.ClientID)
                .AddParameter("client_secret", _config.ClientSecret)
                .AddParameter("username", _config.Username)
                .AddParameter("password", _config.Password);

            var restResponse = client.ExecuteAsync(restRequest);
            var restResult = restResponse.Result;

            if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
            {
                var tokenResponse =  JsonConvert.DeserializeObject<JObject>(restResult.Content.ToString());
                var token = tokenResponse["access_token"].ToString();
                return token;// tokenResponse["access_token"].toString();
                
            }

            _logger.LogInformation("Bad Request A3 endpoint");
            return string.Empty;
        }

        void ProcessQuote(dynamic o)
        {
            //A3Request _records = new A3Request();
            List<A3Record> _request = new List<A3Record>()
            {
                new A3Record()
                {
                 attributes= new A3Attributes(){
                    type="Quote_Request_Rates__c",
                    url="",
                    referenceId=""
                 },   
                Name="",
                CurrencyIsoCode=o.Currency,
                Quote_Location_Option__c="",
                Access_Type__c=o.AccessType,
               
                //Equpiment
                Activation_Cost__c=o.Cost,
                Activation_MRC_NRC_Rate__c="",
                Activation_PIM_Product_Pricing_ID__c=o.PimProductPricingID,
                
                Building_Status__c="",
                Cheapest_Product__c=o.ReadFlag,
                

                Circuit_MRC_Rate__c="",
                Circuit_PIM_Product_Pricing_ID__c=o.PimProductPricingID,
                Circuit_Product_Cost__c=o.Cost,

                Download_Speed__c=o.DownloadSpeedInKbps,

                //IPBlock
                IP_Cost__c=o.Cost,
                IP_MRC_Rate__c="",
                IP_PIM_Product_Pricing_ID__c=o.PimProductPricingID,
                IP_Type__c="",
                Number_of_IPs__c="",

                Product_Cost__c=o.Cost,
                Product_Rate__c="",

                Product_Description__c=o.ProductDesc,
                Product_Frequency_MRC_NRC__c=o.FREQUENCY,
                Product_Type__c=o.ProductType,
                Product_Term__c=o.ContractTerm,

                QE_Request_Id__c="",
                Record_Error_Info__c="",
                Record_Status__c="",

                Upload_Speed__c=o.UploadSpeedInKbps,
                Vendor__c=o.VendorName
                
                }
            };


        }

        [HttpGet("{quoteId}/status")]
        public String QuoteStatus(Int32 quoteId)
        {
            _logger.LogInformation("status request - received", quoteId);
            return "In progress";
        }

        [HttpGet("{quoteId}")]
        public QuoteResponse QuoteResponse(Int32 quoteId)
        {
            _logger.LogInformation("get quote request - received", quoteId);
            return buildTestResponse();
        }

        private QuoteResponse buildTestResponse()
        {
            var location = new ProductLocationResponse() {
                AccessType = RandomString(5),
                BuildingStatus = "OnNet", //"Nearnet, OffNet"
                DownloadSpeed = "100",
                UploadSpeed = "10",
                CheapestProductFlag = "T",
                ActivationCost = "1223",
                ActivationNRCRate ="1",
                RecordStatus = "COMPLETED",
                ProdutDescription = "FIBER",
                ActivationPIMProductPricingID = "123",
                CircuitMRCRate = "32",
                CircuitPIMProductPricing = "3",
                CircuitProductCost = "4",
                IPCost = "3",
                IPMRCRate = "5",
                RecordErrorInfo = "",
                IPPIMProductPricing = "3",
                IPType = "1",
                Vendor = "COMCAST",
                NumberOfIPs= "10",
                ProductTerm = "3",
                ProductType = "DIA"
            };
            var resp =  new QuoteResponse()
            {
                QuoteID = random.Next(100, 1000).ToString(),
                QuoteStatus = "Completed"
            };
            resp.ProductLocation.Add(location);
            return resp;
        }
        private static Random random = new Random((int)DateTime.Now.Ticks);
        private string RandomString(int size)
        {
            const string pool = "abcdefghijklmnopqrstuvwxyz0123456789 ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var builder = new StringBuilder();

            for (var i = 0; i < size; i++)
            {
                var c = pool[random.Next(0, pool.Length)];
                builder.Append(c);
            }

            return builder.ToString();
        }
    }
}
