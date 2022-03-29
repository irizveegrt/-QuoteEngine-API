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
        private readonly IMapper _mapper;
        private static int MaxCount=100;
        public QuoteEngineController(QuoteRepository quoteRepository, ILogger<QuoteEngineController> logger
            , IPublishEndpoint publishEndpoint, IMapper mapper)
        {
            _logger = logger;
            _quoteRepository = quoteRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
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
        public QuoteResponse QuoteTest(QuoteRequest request)
        {
            _logger.LogInformation("test request received", request);
            return buildTestResponse();
           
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
