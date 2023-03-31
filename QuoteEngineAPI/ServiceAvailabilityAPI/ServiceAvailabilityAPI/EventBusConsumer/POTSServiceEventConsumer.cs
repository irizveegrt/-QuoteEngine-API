using Domain.Configuration;
using Domain.Model;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class POTSServiceEventConsumer : IConsumer<ServiceAvailabilityPOTSRequestEvent>
    {
        #region Fields
        private readonly ILogger<POTSServiceEventConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly POTSService _potsService;
        private readonly QuoteRepository _quoteRepository;
        private static Stopwatch stopWatch;
        private Stopwatch operationStopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        private readonly CmsService _cmsService;
        #endregion


        public POTSServiceEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<POTSServiceEventConsumer> logger,
            POTSService potsService,
            QuoteRepository quoteRepository,
            CmsService cmsService)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _potsService = potsService;
            _quoteRepository = quoteRepository;
            _cmsService = cmsService;

            _sendEndpointProvider = sendEndpointProvider ?? throw new ArgumentNullException(nameof(sendEndpointProvider));
            Dependencies = new Dictionary<string, string>(){
                { "QE_Service", _config.QEUrl},
            };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityPOTSRequestEvent> context)
        {
            try
            {
                operationStopWatch = new Stopwatch();
                operationStopWatch.Start();

                _logger.LogInformation("POTSServiceEventConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

                var returnEventData = new ServiceAvailabilityPOTSResponseEvent()
                {
                    QuoteRequestLocationProductId = context.Message.QuoteRequestLocationProductId,
                    QuoteRequestId = context.Message.QuoteRequestId,
                    QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
                    QuoteRequestLocationPhoneNumber = context.Message.QuoteRequestLocationPhoneNumber,
                    QuoteLocationState = context.Message.QuoteLocationState
                };

                try
                {
                    var isTelephoneNum = CheckTelephone(returnEventData.QuoteRequestLocationPhoneNumber);
                    if (isTelephoneNum)
                    {
                        NPANXXResponse returnEventData1 = new NPANXXResponse();
                        returnEventData1 =
                            await _potsService.CallNPANXXInfo(returnEventData, operationStopWatch);

                        // Checking whether the state and the carrier are null
                        //LEC is NOT NULL and State is null : take A3 send state
                        if (!string.IsNullOrEmpty(returnEventData1.Carrier) &&
                            (!string.IsNullOrEmpty(returnEventData1.StateCode) || (!string.IsNullOrEmpty(context.Message.QuoteLocationState)))
                           )
                        {
                            // Calling the Save Proc to save the Internal response

                            PotsResponse pots = new PotsResponse();

                            var postPOTSdata = new PotsResponse()
                            {
                                QuoteRequestLocationProductID = returnEventData1.QuotelocationProductId,
                                GraniteProductDescription = context.Message.productDescription,
                                GraniteProductGroup = context.Message.productGroup,
                                GraniteProductFamily = context.Message.productFamily,
                                GraniteVendor = returnEventData1.Carrier,
                                State = string.IsNullOrEmpty(returnEventData1.StateCode) ? context.Message.QuoteLocationState : returnEventData1.StateCode,
                                UsageGroup = returnEventData1.UsageGroup,
                                RateGroup = returnEventData1.RateGroup,
                                GraniteProductType = context.Message.ProductType,
                                term = context.Message.term,
                                Vendor = context.Message.vendor
                            };

                            int result;

                            result = await _potsService.SaveInternalPOTSResponse(postPOTSdata, operationStopWatch);

                            if (result == 0)
                            {
                                #region PIM Call


                                returnEventData = await _potsService.CallPIMAPI(context.Message.QuoteBusinessUnit, returnEventData, postPOTSdata);

                                #endregion
                            }

                            //CMS POTS
                            // CMS API invocation :
                            if (returnEventData != null)
                            {
                                var cmsApiResponseWrapper = await _cmsService.QueryCmsApiForPOTS(returnEventData, true);
                            }
                        }
                        else
                        {
                            _logger.LogError($"{LoggingUtils.GetCallerName()} (899e0b45-4eea-481f-a1b2-6cb91a181ab5) Exception: Carrier or State is not Defined");
                            await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductId, QuoteDetailStatus.FootprintFailedPots.ToString());
                        }
                    }
                    else
                    {
                        _logger.LogError($"{LoggingUtils.GetCallerName()} (f9bbb10b-543b-4c9a-8d97-31817502ded0) Exception: TelephoneNum for Location is Null");
                        await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductId, QuoteDetailStatus.PotsValidationError.ToString());
                    }

                    //check and wake up downstream APIs if not already awake.
                    AwakeDownstreamAPIs(_logger);

                    //publish the response.
                    var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponsePOTSQueue));
                    await provider.Send<ServiceAvailabilityPOTSResponseEvent>(returnEventData);

                    await context.RespondAsync<MessageAccepted>(new
                    {
                        Value = $"Received: {context.Message.Id}"
                    });

                }
                catch (NullReferenceException ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (0a493734-5f42-47e2-b32f-12c800d2ecde) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (760de35d-bae0-42d9-9536-967e5e495fb8) Exception: {ex.Message}");
                }
                finally
                {
                    _logger.LogInformation("POTSServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (606287e7-1451-4209-97d8-6c98360f590c) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (1cc09544-11ec-4bc5-a21d-8fa615b236d8) Unhandled Exception: {ex.Message}");
            }
        }

        public bool CheckTelephone(string telephoneNum)
        {
            bool isSuccess = true;
            if (string.IsNullOrEmpty(telephoneNum))
            {
                isSuccess = false;
            }
            return isSuccess;
        }


        public static void AwakeDownstreamAPIs(ILogger<POTSServiceEventConsumer> _logger)
        {
            if (lastCallTimeStamp == null)
            {
                lastCallTimeStamp = DateTime.Now;
                callHealthCheckAPIS(_logger);
            }
            // great than 20 min  awaken APIs
            // _logger.LogInformation("Stop Watch Elapsed MS - " + stopWatch.ElapsedMilliseconds);
            // 60*1000 = 60000 ms = 1 min * 20 = 20 minutes.
            if (stopWatch.ElapsedMilliseconds > ((20) * (1000) * (60)))
            {
                lastCallTimeStamp = DateTime.Now;
                stopWatch.Restart();
                callHealthCheckAPIS(_logger);
            }
        }

        static void callHealthCheckAPIS(ILogger<POTSServiceEventConsumer> _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation("Starting call to awaken - " + key + " " + Dependencies[key]);

                    var client = new RestClient(Dependencies[key]);
                    var restRequest = new RestRequest("hc", Method.Get);

                    var restResponse = client.ExecuteAsync(restRequest);
                    var restResult = restResponse.Result;

                    if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        //success waking worked
                        _logger.LogInformation("Success awaken - " + key + " " + Dependencies[key]);
                    }
                    else
                    {
                        _logger.LogInformation("Error calling awaken - " + key + " " + Dependencies[key]);
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (a6205b9d-9121-4da3-a6ad-7727e9cfb035) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (70aec7cc-a93f-4119-9198-7d4d77acf2cd) Awaken Call Exception: {ex.Message}");
            }
        }

    }

}