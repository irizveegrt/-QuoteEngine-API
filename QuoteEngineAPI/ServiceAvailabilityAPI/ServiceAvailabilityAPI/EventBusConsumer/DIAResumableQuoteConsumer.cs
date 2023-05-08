using Domain.Configuration;
using Domain.Model;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using RestSharp.Authenticators;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class DIAResumableQuoteConsumer : IConsumer<ServiceAvailabilityDIARequestEvent>, IConsumer<ServiceAvailabilityDIARequestHPEvent>
    {
        #region Fields
        private readonly ILogger<DIAResumableQuoteConsumer> _logger;
        private readonly ServerConfiguration _config;
        private readonly ISendEndpointProvider _sendEndpointProvider;
        private readonly DIAService _diaService;
        private static Stopwatch stopWatch;
        private Stopwatch operationStopWatch;
        private static DateTime? lastCallTimeStamp = null;
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion


        public DIAResumableQuoteConsumer(
            IOptionsMonitor<ServerConfiguration> config,
            ISendEndpointProvider sendEndpointProvider,
            ILogger<DIAResumableQuoteConsumer> logger,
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
        /// <summary>
        /// Return Internet for DIA
        /// Return GSE for GSE and PIP
        /// </summary>
        /// <param name="productType"></param>
        /// <returns></returns>
        protected string MSProductType(string productType) => productType == "DIA" ? "Internet" : "GSE";

        decimal ConvertToMBPSMS(decimal speedValue, string unit)
        {
            if (new string[] { "GBPS", "G" }.Any(s => unit.ToUpper().Contains(s)))
            {
                return (speedValue * 1000);
            }
            else if (new string[] { "KBPS", "K" }.Any(s => unit.ToUpper().Contains(s)))
            {
                return (speedValue / 1000);
            }
            else //if (new string[] { "MBPS", "M" }.Any(s => unit.Item2.Contains(s)))
            {
                return speedValue;
            }
        }

        /// <summary>
        /// config: (FPA/productType/Access Type/Speed/Surcharge/Router)
        /// </summary>
        /// <returns></returns>
        protected string ConfigString(string productFamily, string productType, string productAccess, string speed)
        {
            //For productFamily.Equals("Access", StringComparison.OrdinalIgnoreCase)
            var speedAndUnit = HelperClass.GetSpeedAndUnit(speed);
            var ispeed = this.ConvertToMBPSMS(speedAndUnit.Item1, speedAndUnit.Item2);

            if (productType.Equals("DIA", StringComparison.OrdinalIgnoreCase))
            {
                string config = "FPA/INT/{0}/{1}/N/N";

                config = (productAccess == "T1") ? string.Format(config, "DS1", ispeed)
                    : (productAccess == "ANY") ? string.Format(config, "ANY", ispeed)
                    : (productAccess == "EOC") ? string.Format(config, "EOC", ispeed)
                    : (productAccess == "FW") ? string.Format(config, "EOFW", ispeed)
                    : (productAccess == "FE" || productAccess == "FE TAIL") ? string.Format(config, "FASTE", ispeed)
                    : (productAccess == "GE" || productAccess == "GE TAIL") ? string.Format(config, "GIGE", ispeed)
                    //: (productAccess == "na") ? string.Format(config, "FIBPLS", ispeed)
                    : string.Empty;

                return config;

            }
            else if (productType.Equals("GSE", StringComparison.OrdinalIgnoreCase) ||
                productType.Equals("PIP", StringComparison.OrdinalIgnoreCase))
            {
                string config = "FPA/GSE/{0}/{1}";
                // var ispeed = Convert.ToDouble(speed);
                config =
                     (productAccess == "ANY") ? string.Format(config, "ANY", ispeed)
                    : (productAccess == "FE" || productAccess == "FE TAIL") ? string.Format(config, "FASTE", ispeed)
                    : (productAccess == "GE" || productAccess == "GE TAIL") ? string.Format(config, "GIGE", ispeed)
                    : string.Empty;

                return config;

            }

            return string.Empty;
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
                    //Get RFQ tracking number if exist for QuoteRequestId
                    //var status = await _diaService.CallGetStatus(context.Message.QuoteRequestLocationProductId, context.Message.ProductType);

                    //Get RFQ tracking number if exist for QuoteRequestLocationProductId
                    var rfqTrackNo = await _diaService.CallGetRfqTrackNum(context.Message.QuoteRequestLocationProductId, context.Message.ProductType);
                    var partnerResponseId = 0;
                    if (!string.IsNullOrEmpty(rfqTrackNo))
                    {
                        //Get MS Call
                        (ServiceAvailabilityDIAResponseEvent returnEventData1, int returnPartnerResponseId) =
                            await _diaService.CallMSGetRfq(returnEventData, context.Message, rfqTrackNo, operationStopWatch);

                        returnEventData = returnEventData1;
                        partnerResponseId = returnPartnerResponseId;
                    }
                    else
                    {

                        (ServiceAvailabilityDIAResponseEvent returnEventData1, MSPostResponse responseMSPost) =
                            await _diaService.CallMSPostRfq(returnEventData, context.Message, operationStopWatch);
                        returnEventData = returnEventData1;

                        if (responseMSPost != null)
                        {
                            //Get MS Call
                            (ServiceAvailabilityDIAResponseEvent returnEventData2, int returnPartnerResponseId) =
                                await _diaService.CallMSGetRfq(returnEventData, context.Message, responseMSPost.rfqTrackNum, operationStopWatch);
                            returnEventData = returnEventData2;
                            partnerResponseId = returnPartnerResponseId;
                        }
                    }

                    if (partnerResponseId > 0 && returnEventData._msResponse != null)
                    {
                        //PIM Call
                        returnEventData = await _diaService.CallPIMAPI(returnEventData, partnerResponseId, context.Message.ProductType);
                    }

                    //check and wake up downstream APIs if not already awake.
                    AwakeDownstreamAPIs(_logger);

                    //Update Status as Manual Review Needed for Non-Resumable errors
                    //if (returnEventData.comment.Contains("RFQ Fail") || returnEventData.comment.Contains("easy quote translations") ||
                    //    returnEventData.comment.Contains("No Matching Product"))
                    //{
                    //    await _diaService.UpdateQuoteStatus(returnEventData.QuoteRequestId);
                    //}

                    await context.RespondAsync<MessageAccepted>(new
                    {
                        Value = $"Received: {context.Message.Id}"
                    });

                }
                catch (NullReferenceException ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (5803b956-4380-4d0c-9a67-029751244006) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                    //Update Status as Manual Review Needed for MS API call failed
                    await _diaService.UpdateQuoteStatus(returnEventData.QuoteRequestId);
                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (c7fb74fb-a91f-49df-b91c-5d30cff89d98) Exception: {ex.Message}");
                    //Update Status as Manual Review Needed for MS API call failed
                    await _diaService.UpdateQuoteStatus(returnEventData.QuoteRequestId);
                }
                finally
                {
                    _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled null ref exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (208e541b-a667-4d4d-b48a-dab43fcce3d8) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (1a38458b-38bc-4b3d-888c-f8008ef05c21) Unhandled Exception: {ex.Message}");
            }
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestHPEvent> context)
        {
            try { 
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
                catch (NullReferenceException ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (41c18d4b-32cf-47f1-907a-65ec8a4878d4) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"{LoggingUtils.GetCallerName()} (8c9f90ed-1786-4536-b6d3-42e9e4d51d24) Exception: {ex.Message}");
                }
                finally
                {
                    _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
                }
            }
            catch (NullReferenceException ex)
            {
                // unhandled null ref exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (8875cd51-a97a-4cad-b177-c649d9ad6883) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (9821d00c-cb1f-48ae-a96e-f9ac3b2bb678) Unhandled Exception: {ex.Message}");
            }
        }


        public static void AwakeDownstreamAPIs(ILogger<DIAResumableQuoteConsumer> _logger)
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

        static void callHealthCheckAPIS(ILogger<DIAResumableQuoteConsumer> _logger)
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
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (05e27d05-0e4a-42fc-b997-9c54a7ce75fb) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (d42097e4-738f-46d8-8596-3a7ceddcd6d9) Awaken Call Exception: {ex.Message}");
            }
        }
    }
}