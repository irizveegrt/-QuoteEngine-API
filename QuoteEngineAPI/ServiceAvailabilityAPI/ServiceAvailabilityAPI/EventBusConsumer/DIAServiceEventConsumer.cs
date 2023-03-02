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
using System.Threading;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class DIAServiceEventConsumer : IConsumer<ServiceAvailabilityDIARequestEvent>, IConsumer<ServiceAvailabilityDIARequestHPEvent>
    {
        #region Fields
        private readonly ILogger<DIAServiceEventConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly DIAService _diaService;
        private static Stopwatch stopWatch;
        private Stopwatch operationStopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion


        public DIAServiceEventConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<DIAServiceEventConsumer> logger,
            DIAService diaService)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _diaService = diaService;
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

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestEvent> context)
        {
            try
            {
                operationStopWatch = new Stopwatch();
                operationStopWatch.Start();

                _logger.LogInformation("DIAServiceEventConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

                var returnEventData = new ServiceAvailabilityDIAResponseEvent()
                {
                    QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
                    QuoteRequestId = context.Message.QuoteRequesttId,
                    QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
                };


                try
                {
                    (ServiceAvailabilityDIAResponseEvent returnEventData1, MSPostResponse responseMSPost) =
                        await _diaService.CallMSPostRfq(returnEventData, context.Message, operationStopWatch);

                    returnEventData = returnEventData1;

                    if (responseMSPost != null)
                    {
                        //Get MS Calll
                        (ServiceAvailabilityDIAResponseEvent returnEventData2, int returnPartnerResponseId) =
                            await _diaService.CallMSGetRfq(returnEventData, context.Message, responseMSPost.rfqTrackNum, operationStopWatch);

                        returnEventData = returnEventData2;

                        if (returnPartnerResponseId > 0 && returnEventData._msResponse != null)
                        {
                            #region PIM Call


                            returnEventData = await _diaService.CallPIMAPI(returnEventData, returnPartnerResponseId, context.Message.ProductType);

                            #endregion
                        }
                    }

                    //check and wake up downstream APIs if not already awake.
                    AwakeDownstreamAPIs(_logger);

                    //publish the response.
                    var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseDIAQueue));
                    await provider.Send<ServiceAvailabilityDIAResponseEvent>(returnEventData);

                    await context.RespondAsync<MessageAccepted>(new
                    {
                        Value = $"Received: {context.Message.Id}"
                    });

                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (cbc1b21a-dca8-41f7-be25-455c577140e9) Exception: {ex.Message}");
                }
                finally
                {
                    _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
                }
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (d53dca2d-b474-4a84-9a22-9edafe823151) Unhandled Exception: {ex.Message}");
            }
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestHPEvent> context)
        {
            try
            {
                operationStopWatch = new Stopwatch();
                operationStopWatch.Start();

                _logger.LogInformation("DIAServiceEventConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

                var returnEventData = new ServiceAvailabilityDIAResponseEvent()
                {
                    QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
                    QuoteRequestId = context.Message.QuoteRequesttId,
                    QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
                };


                try
                {
                    (ServiceAvailabilityDIAResponseEvent returnEventData1, MSPostResponse responseMSPost) =
                        await _diaService.CallMSPostRfq(returnEventData, context.Message, operationStopWatch);

                    returnEventData = returnEventData1;

                    if (responseMSPost != null)
                    {
                        //Get MS Calll
                        (ServiceAvailabilityDIAResponseEvent returnEventData2, int returnPartnerResponseId) =
                            await _diaService.CallMSGetRfq(returnEventData, context.Message, responseMSPost.rfqTrackNum, operationStopWatch);

                        returnEventData = returnEventData2;

                        if (returnPartnerResponseId > 0 && returnEventData._msResponse != null)
                        {
                            #region PIM Call


                            returnEventData = await _diaService.CallPIMAPI(returnEventData, returnPartnerResponseId, context.Message.ProductType);

                            #endregion
                        }
                    }

                    //check and wake up downstream APIs if not already awake.
                    AwakeDownstreamAPIs(_logger);

                    //publish the response.
                    var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseDIAQueue));
                    await provider.Send<ServiceAvailabilityDIAResponseEvent>(returnEventData);


                    await context.RespondAsync<MessageAccepted>(new
                    {
                        Value = $"Received: {context.Message.Id}"
                    });

                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (33495ebb-153f-4674-988e-1da4b37f2d5a) Exception: {ex.Message}");
                }
                finally
                {
                    _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
                }
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (86b7678f-823c-43d2-abfc-73337340ca37) Unhandled Exception: {ex.Message}");
            }

        }


        public static void AwakeDownstreamAPIs(ILogger<DIAServiceEventConsumer> _logger)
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

        static void callHealthCheckAPIS(ILogger<DIAServiceEventConsumer> _logger)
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
            catch (Exception ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (23a54426-9b7e-495a-958a-771014c007f1) Awaken Call Exception: {ex.Message}");
            }
        }
    }

}