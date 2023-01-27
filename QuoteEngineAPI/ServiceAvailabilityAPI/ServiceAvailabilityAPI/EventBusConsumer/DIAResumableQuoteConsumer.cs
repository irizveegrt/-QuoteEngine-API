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
                catch (Exception ex)
                {
                    _logger.LogError("DIAResumableQuoteServiceEventConsumer.Consume Exception {0} ", ex.Message + " -- StackTrace -- " + ex.StackTrace);
                    //Update Status as Manual Review Needed for MS API call failed
                    await _diaService.UpdateQuoteStatus(returnEventData.QuoteRequestId);
                }
                finally
                {
                    _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
                }
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical("Unhandled Exception: . message:{0}", ex.Message);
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
                catch (Exception ex)
                {
                    _logger.LogError("DIAServiceEventConsumer.Consume Exception {0} ", ex.Message + " -- StackTrace -- " + ex.StackTrace);
                }
                finally
                {
                    _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
                }
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical("Unhandled Exception: . message:{0}", ex.Message);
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
                    _logger.LogInformation("Starting call to awaken- " + key + " " + Dependencies[key]);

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
                        _logger.LogInformation("error calling awaken - " + key + " " + Dependencies[key]);
                    }
                }


            }
            catch (Exception e)
            {
               _logger.LogCritical("Error with awaken call ", e.Message.ToString());

            }
        }
    }

}