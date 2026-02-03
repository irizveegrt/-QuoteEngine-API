using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Domain.Configuration;
using Domain.Model;
using DomainQE.Models;
using Elastic.Apm.Api;
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using RestSharp.Authenticators;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services.PIM;

namespace ServiceAvailabilityAPI.Services
{
    /// <summary>
    /// DIAService is a class that handles the process of requesting quotes and retrieving quote details for (DIA) from the MasterStream and PIM APIs.
    /// </summary>
    /// <remarks>
    /// The class contains methods for calling the MasterStream API to post a Request for Quote (RFQ) and get RFQ details, as well as calling the PIM API to query for DIA information.
    /// It also includes methods for updating quote statuses, setting up timers for observability, and handling timed events.
    /// </remarks>
    public class DIAService
    {
        #region Fields
        /// <summary>
        /// Represents a mechanism for logging. This is a read-only field.
        /// </summary>
        private readonly ILogger<DIAService> _logger;

        /// <summary>
        /// Represents the server configuration settings. This is a read-only field.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Represents the repository of quotes. This is a read-only field.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// Represents the repository of Dedicated Internet Access (DIA). This is a read-only field.
        /// </summary>
        private readonly DIARepository _diaRepository;

        /// <summary>
        /// Represents the PIM service. This is a read-only field.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// Represents the Network Intelligence service. This is a read-only field.
        /// </summary>
        private readonly NetworkIntelligenceService _networkIntelligenceService;

        /// <summary>
        /// Represents a stopwatch for measuring the time taken by operations. This is a read-write field.
        /// </summary>
        private Stopwatch _operationStopWatch;

        /// <summary>
        /// Represents a flag indicating whether the current process should be stopped. This is a read-write field.
        /// </summary>
        private bool _stopCurrentProcess;

        private static long _msToMin = 60000;

        /// <summary>
        /// Represents a timer. This is a read-write field.
        /// </summary>
        private System.Timers.Timer aTimer = null;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="DIAService"/> class.
        /// </summary>
        /// <param name="logger">The logger.</param>
        /// <param name="config">The server configuration settings.</param>
        /// <param name="quoteRepository">The repository of quotes.</param>
        /// <param name="networkIntelligenceRepository">The repository of network intelligence.</param>
        /// <param name="diaRepository">The repository of Dedicated Internet Access (DIA).</param>
        /// <param name="pimService">The PIM service.</param>
        /// <param name="networkIntelligenceService">The network intelligence service.</param>
        public DIAService(
            ILogger<DIAService> logger,
            IOptionsMonitor<ServerConfiguration> config,
            QuoteRepository quoteRepository,
            BroadbandRepository networkIntelligenceRepository,
            DIARepository diaRepository,
            PimService pimService,
            NetworkIntelligenceService networkIntelligenceService
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _quoteRepository = quoteRepository;
            _diaRepository = diaRepository;
            _pimService = pimService;
            _stopCurrentProcess = false;
            _networkIntelligenceService = networkIntelligenceService;
        }

        /// <summary>
        /// Calls the MasterStream API to post a Request for Quote (RFQ) and processes the response.
        /// </summary>
        /// <param name="returnEventData">The ServiceAvailabilityDIAResponseEvent object containing the event data.</param>
        /// <param name="context">The IDIARequest object containing the request context.</param>
        /// <param name="operationStopWatch">A Stopwatch object to track the duration of the operation.</param>
        /// <returns>A tuple containing the updated ServiceAvailabilityDIAResponseEvent object and the MSPostResponse object, if successful.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Sets up observability.
        /// 2. Updates the quote detail status to PendingRFQ.
        /// 3. Creates a ServiceAvailabilityRequest object and saves it to the database.
        /// 4. Serializes the MSRequest object and sends it as a POST request to the MasterStream API.
        /// 5. Processes the API response, handling errors and retries as necessary.
        /// 6. Deserializes the response content and updates the quote detail status based on the result.
        /// 7. Saves the response to the database and returns the updated event data and response object.
        /// </remarks>
        public async Task<(ServiceAvailabilityDIAResponseEvent, MSPostResponse)> CallMSPostRfq(
            ServiceAvailabilityDIAResponseEvent returnEventData,
            IDIARequest context,
            Stopwatch operationStopWatch
        )
        {
            ISpan span = APM.getSpan("CallMSPostRfq", "Masterstream");

            _operationStopWatch = operationStopWatch;
            setupObservability();

            MSPostResponse msPostResponse = null;
            MSRequest msRequest = context._msDiaRquest;

            int _quoteRequestLocationProductID = returnEventData.QuoteRequestLocationProductID;
            int cntRetry = 0;

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(
                returnEventData.QuoteRequestLocationProductID,
                QuoteDetailStatus.PendingRFQ.ToString()
            );

            msRequest.productType = MSProductType(context.ProductType);

            msRequest.config = ConfigString(
                context.productFamily,
                context.ProductType,
                context.AccessType,
                context.SpeedInMbps,
                context.QuoteBusinessUnit
            );

            ServiceAvailabilityRequest _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = _quoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.RFQEasyQuote),
            };

            var requestId = await _diaRepository.SaveServiceAvailabilityRequest(
                _serviceRequest,
                msRequest.config
            );

            var requestBodyJson = JsonConvert.SerializeObject(msRequest);
            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            var requestBodyJsonElement = requestJsonDoc;
            var options = new RestClientOptions(_config.MasterstreamConfig.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.MasterstreamConfig.EasyQuoteToken, _config.MasterstreamConfig.EasyQuoteSecret)
            };
            var client = new RestClient(options);
            
            var request = new RestRequest("v2/rfqeasyquote", Method.Post).AddJsonBody(
                requestBodyJsonElement
            );

            _logger.LogInformation(
                "calling: {0} ",
                _config.MasterstreamConfig.MasterStreamAPIUrl + "/v2/rfqeasyquote  " + requestBodyJson
            );

            MSPostCall:
            var responseMSPost = await client.ExecuteAsync(request);

            if (_stopCurrentProcess)
            {
                _logger.LogInformation("Cancelling Masterstream call it has been over 2 hours. ");
                var responseErrorPartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(
                    requestId,
                    null,
                    "timeout after 2 hours waiting."
                );
                await _quoteRepository.UpdateQuoteDetailStatus(
                    _quoteRequestLocationProductID,
                    QuoteDetailStatus.RFQTimeout.ToString()
                );

                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ timeout after 2 hours waiting.";
                aTimer.Close();
                APM.endSpan(span);
                return (returnEventData, null);
            }

            _logger.LogInformation(
                "Response MasterStream Post Call : {0}",
                responseMSPost.Content?.ToString()
            );

            if (responseMSPost.Content == null || string.IsNullOrEmpty(responseMSPost.Content))
            {
                _logger.LogInformation(
                    "Response MasterStream Post Call ERROR null content : {0}",
                    responseMSPost.ErrorMessage
                );
            }

            if (
                responseMSPost.Content == null
                || string.IsNullOrEmpty(responseMSPost.Content)
                || responseMSPost.Content.ToString().Contains("Unauthorized use.")
                || responseMSPost.Content.ToString().Contains("upstream request timeout")
            )
            {
                _logger.LogInformation(
                    $"Re-Trying MasterStream Post Call : {responseMSPost.Content}"
                );

                ISpan childSpan = APM.getChildSpan("CallMSPostRfq-Polling", "Polling");

                Thread.Sleep(10000);

                APM.endSpan(childSpan);

                cntRetry++;

                if (cntRetry < 5)
                    goto MSPostCall;

                //After re-try if still these response contains
                string _error = responseMSPost.Content.ToString().Contains("Unauthorized use.")
                    ? "Unauthorized use."
                    : "MasterStream upstream request timeout";

                //3 Save Response Error
                var responseErrorPartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(
                    requestId,
                    null,
                    _error
                );

                //Update status
                if (
                    responseMSPost.Content.ToString().Contains("Unauthorized use.")
                    || responseMSPost.Content.ToString().Contains("upstream request timeout")
                )
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        _quoteRequestLocationProductID,
                        QuoteDetailStatus.RFQTimeout.ToString()
                    );
                else
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        _quoteRequestLocationProductID,
                        QuoteDetailStatus.RFQFail.ToString()
                    );

                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ" + _error;
                aTimer.Close();
                APM.endSpan(span);
                return (returnEventData, null);
            }

            JObject resultObj = null;
            try
            {
                if (HelperClass.IsValidJson(responseMSPost.Content))
                {
                    resultObj = JsonConvert.DeserializeObject<JObject>(
                        responseMSPost.Content.ToString()
                    );
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (0499e99b-c3e4-4624-8051-4ee4efe41511) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );

                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    _quoteRequestLocationProductID,
                    QuoteDetailStatus.RFQFail.ToString()
                );

                returnEventData._msResponse = null;
                returnEventData.comment =
                    "MS RFQ" + "Response invalid and failed parsing to Json Object";
                aTimer.Close();
                APM.spanCaptureException(span, ex);
                APM.endSpan(span);
                return (returnEventData, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (cb4148f4-6bf4-4f59-8541-f9ccc40ee901) Exception: {ex.Message}"
                );

                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    _quoteRequestLocationProductID,
                    QuoteDetailStatus.RFQFail.ToString()
                );

                returnEventData._msResponse = null;
                returnEventData.comment =
                    "MS RFQ" + "Response invalid and failed parsing to Json Object";
                aTimer.Close();
                APM.spanCaptureException(span, ex);
                APM.endSpan(span);
                return (returnEventData, null);
            }

            if (responseMSPost.Content.ToString().Contains("error"))
            {
                var _error = ((Newtonsoft.Json.Linq.JValue)resultObj["error"]).Value.ToString();
                //3 Save Response Error
                var responseErrorPartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(
                    requestId,
                    null,
                    _error
                );
                if (_error.ToLower().Contains("request inputs"))
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        _quoteRequestLocationProductID,
                        QuoteDetailStatus.MasterStreamInvalidInput.ToString()
                    );
                }
                else if (_error.ToLower().Contains("exceeded your allowed"))
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        _quoteRequestLocationProductID,
                        QuoteDetailStatus.MasterStreamAPICallsExhausted.ToString()
                    );
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        _quoteRequestLocationProductID,
                        QuoteDetailStatus.RFQFail.ToString()
                    );
                }

                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ" + _error;
                aTimer.Close();
                APM.endSpan(span);
                return (returnEventData, null);
            }
            else
            {
                msPostResponse = new MSPostResponse()
                {
                    rfqTrackNum = (
                        (Newtonsoft.Json.Linq.JValue)resultObj["rfqTrackingNumber"]
                    ).Value.ToString(),
                    rfqId = Convert.ToInt32(
                        ((Newtonsoft.Json.Linq.JValue)resultObj["rfqId"]).Value.ToString()
                    ),
                    rfqNote = ((Newtonsoft.Json.Linq.JValue)resultObj["rfqNotes"]).Value.ToString(),
                    callRemaining = Convert.ToInt64(
                        ((Newtonsoft.Json.Linq.JValue)resultObj["callsRemaining"]).Value.ToString()
                    ),
                };
                //3 Save Response
                var responsePartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(
                    requestId,
                    msPostResponse
                );
                aTimer.Close();
                APM.endSpan(span);
                return (returnEventData, msPostResponse);
            }
        }

        /// <summary>
        /// Sets up a timer to trigger a specified event at regular intervals.
        /// </summary>
        /// <remarks>
        /// This method initializes a timer with an 8-minute interval and associates it with the OnTimedEvent method.
        /// If the timer is already initialized, it checks whether the timer is running and starts it if it's not.
        /// </remarks>
        private void setupObservability()
        {
            _logger.LogInformation("Setting up timers");
            if (aTimer == null)
            {
                var twoMin = 120000;
                aTimer = new System.Timers.Timer(twoMin); //Every 2 minute check
                aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent);
                aTimer.Start();
            }
            else
            {
                //see if it is running
                if (!aTimer.Enabled)
                {
                    aTimer.Start();
                }
            }
        }
        
        /// <summary>
        /// Handles the OnTimedEvent which is triggered at regular intervals by a Timer object.
        /// This method checks if the elapsed time since the start of an operation has exceeded a specified threshold (2 hours),
        /// and if so, it sets a flag to stop the current process and closes the timer.
        /// </summary>
        /// <param name="source">The source of the event, typically the Timer object that triggered the event.</param>
        /// <param name="e">An ElapsedEventArgs object containing the event data, such as the elapsed time since the timer started.</param>
        private void OnTimedEvent(object source, ElapsedEventArgs e)
        {
            _logger.LogInformation(
                $"Timer check - elapsed: {_operationStopWatch.ElapsedMilliseconds / _msToMin} (mins)"
            );
            var tenMin = 600000;
            if (_operationStopWatch.ElapsedMilliseconds >= tenMin)
            {
                // close out current request -
                _logger.LogInformation(
                    $"Timer check - killing process time elapsed: {_operationStopWatch.ElapsedMilliseconds / _msToMin} (mins) and target: 10 minutes"
                );
                _stopCurrentProcess = true;
                aTimer.Close();
            }
        }

        /// <summary>
        /// Return Internet for DIA
        /// Return GSE for GSE and PIP
        /// </summary>
        /// <param name="productType"></param>
        /// <returns></returns>
        protected string MSProductType(string productType) =>
            productType == "DIA" ? "Internet" : "GSE";

        /// <summary>
        /// config: (FPA/productType/Access Type/Speed/Surcharge/Router)
        /// </summary>
        /// <returns></returns>
        protected string ConfigString(
            string productFamily,
            string productType,
            string productAccess,
            string speed,
            string businessUnit
        )
        {
            var speedAndUnit = HelperClass.GetSpeedAndUnit(speed);
            var ispeed = this.ConvertToMBPSMS(speedAndUnit.Item1, speedAndUnit.Item2);
            string config = string.Empty;

            if (productType.Equals("DIA", StringComparison.OrdinalIgnoreCase))
            {
                config = businessUnit.Equals(
                    "wholesale",
                    StringComparison.InvariantCultureIgnoreCase
                )
                    ? "PLT/INT/{0}/{1}/N/N"
                    : "FPA/INT/{0}/{1}/N/N";

                config =
                    (productAccess == "T1") ? string.Format(config, "DS1", ispeed)
                    : (productAccess == "ANY") ? string.Format(config, "ANY", ispeed)
                    : (productAccess == "EOC") ? string.Format(config, "EOC", ispeed)
                    : (productAccess == "FW") ? string.Format(config, "EOFW", ispeed)
                    : (productAccess == "FE" || productAccess == "FE TAIL")
                        ? string.Format(config, "FASTE", ispeed)
                    : (productAccess == "GE" || productAccess == "GE TAIL")
                        ? string.Format(config, "GIGE", ispeed)
                    : (productAccess == "10GE" || productAccess == "100GE")
                        ? string.Format(config, "GIGE", ispeed)
                    : string.Empty;
            }
            else if (
                productType.Equals("GSE", StringComparison.OrdinalIgnoreCase)
                || productType.Equals("PIP", StringComparison.OrdinalIgnoreCase)
            )
            {
                config = businessUnit.Equals(
                    "wholesale",
                    StringComparison.InvariantCultureIgnoreCase
                )
                    ? "PLT/GSE/{0}/{1}"
                    : "FPA/GSE/{0}/{1}";

                config =
                    (productAccess == "ANY") ? string.Format(config, "ANY", ispeed)
                    : (productAccess == "FE" || productAccess == "FE TAIL")
                        ? string.Format(config, "FASTE", ispeed)
                    : (productAccess == "GE" || productAccess == "GE TAIL")
                        ? string.Format(config, "GIGE", ispeed)
                    : (productAccess == "10GE" || productAccess == "100GE")
                        ? string.Format(config, "GIGE", ispeed)
                    : string.Empty;
            }

            return config;
        }

        /// <summary>
        /// Converts a given speed value to Megabits per second (Mbps) based on the provided unit.
        /// </summary>
        /// <param name="speedValue">The speed value to be converted.</param>
        /// <param name="unit">The unit of the speed value. Accepts "GBPS", "G", "KBPS", "K", "MBPS", and "M" (case-insensitive).</param>
        /// <returns>The speed value converted to Mbps.</returns>
        /// <remarks>
        /// If the unit is "GBPS" or "G", the speed value is multiplied by 1000.
        /// If the unit is "KBPS" or "K", the speed value is divided by 1000.
        /// If the unit is "MBPS" or "M" or any other value, the speed value is returned unchanged.
        /// </remarks>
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
        /// Calls the Masterstream API to get RFQ (Request for Quote) details for a specific RFQ ID and updates the quote status accordingly.
        /// </summary>
        /// <param name="returnEventData">An object containing the response event data for the service availability.</param>
        /// <param name="context">An object containing the DIA request information.</param>
        /// <param name="_rfqTrackNum">A string representing the RFQ tracking number.</param>
        /// <param name="operationStopWatch">A Stopwatch object to track the duration of the operation.</param>
        /// <returns>A tuple containing the updated ServiceAvailabilityDIAResponseEvent object and an integer representing the partner response ID.</returns>
        /// <remarks>
        /// This method performs the following tasks:
        /// 1. Validates the input RFQ ID.
        /// 2. Updates the quote detail status to PendingGetQuoteDetails.
        /// 3. Saves the service availability request.
        /// 4. Calls the Masterstream API to get RFQ details.
        /// 5. Implements retry logic in case of invalid responses or errors.
        /// 6. Updates the quote detail status based on the API response.
        /// 7. Deserializes the API response and saves the quote details.
        /// 8. Returns the updated ServiceAvailabilityDIAResponseEvent object and partner response ID.
        /// </remarks>
        public async Task<(ServiceAvailabilityDIAResponseEvent, int)> CallMSGetRfq(
            ServiceAvailabilityDIAResponseEvent returnEventData,
            IDIARequest context,
            string _rfqTrackNum,
            Stopwatch operationStopWatch
        )
        {
            ISpan span = APM.getSpan("CallMSGetRfq", "Masterstream");

            _operationStopWatch = operationStopWatch;
            setupObservability();

            int returnPartnerResponseId = -1;
            int cntRetry = 0;

            _logger.LogInformation(
                "DIAService.CallMSGetRfq Starting call to GET MS - DIA - RFQID: {0}",
                _rfqTrackNum
            );
            if (string.IsNullOrEmpty(_rfqTrackNum))
            {
                //error
                _logger.LogInformation("error RFQID not valid: {0}", _rfqTrackNum);
                Exception ex = new Exception("invalid RFQ ID sent into GET MS");

                APM.spanCaptureException(span, ex);
                APM.endSpan(span);
                throw ex;
            }

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(
                returnEventData.QuoteRequestLocationProductID,
                QuoteDetailStatus.PendingGetQuoteDetails.ToString()
            );

            //1. Save Request
            var _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = returnEventData.QuoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.AllQuoteDetailsPlus),
            };
            var getRequestId = await _diaRepository.SaveServiceAvailabilityRequest(
                _serviceRequest,
                "",
                _rfqTrackNum.ToString()
            );
            var options = new RestClientOptions(_config.MasterstreamConfig.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.MasterstreamConfig.GetQuoteToken, _config.MasterstreamConfig.GetQuoteSecret)
            };
            var client = new RestClient(options);
            //TODO: implement retry logic - polling if needed.
            //Wait some seconds then retry
            var clientGetCall = new RestClient(options);

            var requestGetCall = new RestRequest(
                "v2/allquotedetailsplus/" + _rfqTrackNum,
                Method.Get
            );

            reTryMSGetCall:
            if (_stopCurrentProcess)
            {
                _logger.LogInformation("Cancelling Masterstream call it has been over 10 minutes.");
                await _quoteRepository.UpdateQuoteDetailStatus(
                    returnEventData.QuoteRequestLocationProductID,
                    QuoteDetailStatus.GetQuoteDetailsTimeout.ToString()
                );
                returnPartnerResponseId = await _diaRepository.SaveAllQuoteDetailsPlusResponse(
                    getRequestId,
                    returnEventData.QuoteRequestLocationProductID,
                    _rfqTrackNum.ToString(),
                    null,
                    "",
                    context.AccessType,
                    errorMsg: "TIMEOUT after 2 hours"
                );

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Invalid Response - timeout after 2 hours ";

                APM.endSpan(span);
                return (returnEventData, returnPartnerResponseId);
            }

            ISpan childSpan = APM.getChildSpan("CallMSGetRfq-Polling", "Polling");

            _logger.LogInformation(
                "DIAService.CallMSGetRfq calling 10000ms delay: {0}",
                _config.MasterstreamConfig.MasterStreamAPIUrl + "/v2/allquotedetailsplus/" + _rfqTrackNum
            );
            Thread.Sleep(10000);

            APM.endSpan(childSpan);

            var responseGetCall = await clientGetCall.ExecuteAsync(requestGetCall);
            var strGetContent = responseGetCall.Content;
            _logger.LogInformation("DIAService.CallMSGetRfq Response: " + strGetContent);

            returnPartnerResponseId = -1;
            if (
                string.IsNullOrEmpty(strGetContent)
                || strGetContent.Contains("error")
                || strGetContent.Contains("Unauthorized Access")
                || strGetContent.Contains("upstream request timeout")
            )
            {
                _logger.LogInformation(
                    "DIAService.CallMSGetRfq. Invalid Response --> " + strGetContent
                );
                ISpan childSpanError = APM.getChildSpan("CallMSGetRfq-Error-Polling", "Polling");

                Thread.Sleep(30000);

                APM.endSpan(childSpanError);

                cntRetry++;

                if (cntRetry < 5)
                    goto reTryMSGetCall;

                //After re-try if still these response contains
                //if (strGetContent.Contains("error") || strGetContent.Contains("Unauthorized Access") || strGetContent.Contains("upstream request timeout"))

                _logger.LogInformation(
                    "After Re try complete. Invalid Response --> " + strGetContent
                );

                //Update status
                if (
                    responseGetCall.StatusCode == HttpStatusCode.Unauthorized
                    || responseGetCall.StatusCode == HttpStatusCode.ServiceUnavailable
                    || strGetContent.Contains("Unauthorized Access")
                    || strGetContent.Contains("System Unavailable")
                )
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        returnEventData.QuoteRequestLocationProductID,
                        QuoteDetailStatus.RFQUnavailable.ToString()
                    );
                }
                else
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(
                        returnEventData.QuoteRequestLocationProductID,
                        QuoteDetailStatus.GetQuoteDetailsTimeout.ToString()
                    );
                }

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Response - null return ";

                aTimer.Close();
                APM.endSpan(span);
                return (returnEventData, returnPartnerResponseId);
            }

            MSBase masterstreamBaseCheck = null;
            try
            {
                if (HelperClass.IsValidJson(strGetContent))
                {
                    masterstreamBaseCheck = JsonConvert.DeserializeObject<MSBase>(strGetContent);
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (4642ea22-ffc2-42fb-9872-369909349f65) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                APM.spanCaptureException(span, ex);

                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    returnEventData.QuoteRequestLocationProductID,
                    QuoteDetailStatus.GetQuoteDetailsFail.ToString()
                );

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Response Exception return ";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (445fbca6-1d66-4ec1-9c9a-def4f0096fe9) Exception: {ex.Message}"
                );
                APM.spanCaptureException(span, ex);

                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    returnEventData.QuoteRequestLocationProductID,
                    QuoteDetailStatus.GetQuoteDetailsFail.ToString()
                );

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Response Exception return ";
            }

            if (masterstreamBaseCheck == null)
            {
                _logger.LogInformation("Invalid Response - null return");
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(
                    returnEventData.QuoteRequestLocationProductID,
                    QuoteDetailStatus.GetQuoteDetailsFail.ToString()
                );

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + " Response -null ";
            }
            else
            {
                if (Shared.StringHelper.CompareString(masterstreamBaseCheck.rfqStatus, "Executing", Shared.StringHelper.ComparisonType.Equals))
                {
                    _logger.LogInformation("Retry GET MS - DIA : rfqNum: " + _rfqTrackNum);

                    // TODO isExecuting
                    goto reTryMSGetCall;
                }
                else if (Shared.StringHelper.CompareString(masterstreamBaseCheck.rfqStatus, "Completed", Shared.StringHelper.ComparisonType.Equals))
                {
                    if (strGetContent.Contains("No quotes returned."))
                    {
                        var _error = "No quotes returned.";
                        _logger.LogInformation("Completed call to GET MS DIA - No quotes Returned");

                        //Update status todo
                        await _quoteRepository.UpdateQuoteDetailStatus(
                            returnEventData.QuoteRequestLocationProductID,
                            QuoteDetailStatus.NoQuoteFound.ToString()
                        );

                        //Save Response- Error
                        returnPartnerResponseId =
                            await _diaRepository.SaveAllQuoteDetailsPlusResponse(
                                getRequestId,
                                returnEventData.QuoteRequestLocationProductID,
                                _rfqTrackNum.ToString(),
                                null,
                                "",
                                context.AccessType,
                                errorMsg: _error
                            );

                        returnEventData._msResponse = null;
                        //returnEventData.comment = "MS Get" + _error;
                    }
                    else
                    {
                        strGetContent = strGetContent.Replace("\"class", "\"_class");
                        var rootobject = JsonConvert.DeserializeObject<MSResponse>(strGetContent);

                        _logger.LogInformation("Completed call to GET MS DIA - Success");

                        if (
                            !string.IsNullOrEmpty(context.ProductType)
                            && (
                                context.ProductType.Equals(
                                    "DIA",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                || context.ProductType.Equals(
                                    "GSE",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                                || context.ProductType.Equals(
                                    "PIP",
                                    StringComparison.InvariantCultureIgnoreCase
                                )
                            )
                        )
                        {
                            var quoteAddress = rootobject
                                ?.quotes.SelectMany(q =>
                                    q?.providers ?? Enumerable.Empty<Provider>()
                                )
                                .SelectMany(p => p?.locations ?? Enumerable.Empty<QE.Business.Entities.Location>())
                                .Select(l => l?.location_info)
                                .FirstOrDefault();

                            var locationObj = new NetworkIntelligenceApiV6Location
                            {
                                Street = quoteAddress.address,
                                City = quoteAddress.city,
                                State = quoteAddress.state,
                                Zip = quoteAddress.zip,
                            };

                            string BuildingName =
                                await _networkIntelligenceService.FetchBuildingName(
                                    context.QuoteRequesttId,
                                    context.ProductType,
                                    locationObj
                                );

                            if (rootobject?.quotes != null && !string.IsNullOrEmpty(BuildingName))
                            {
                                var locationsList = rootobject
                                    .quotes.Where(q => q?.providers != null)
                                    .SelectMany(q => q.providers)
                                    .Where(p => p?.locations != null)
                                    .SelectMany(p => p.locations)
                                    .Where(l => l?.location_info != null)
                                    .Select(l => l.location_info);

                                foreach (var locationInfo in locationsList)
                                {
                                    locationInfo.building_name = BuildingName;
                                }
                            }
                        }

                        (returnPartnerResponseId) =
                            await _diaRepository.SaveAllQuoteDetailsPlusResponse(
                                getRequestId,
                                returnEventData.QuoteRequestLocationProductID,
                                _rfqTrackNum.ToString(),
                                rootobject,
                                productType: context.ProductType,
                                context.AccessType
                            );

                        if (returnPartnerResponseId == -99) //quote returned but no qualified to save
                        {
                            returnEventData._msResponse = null;
                            //Update status
                            await _quoteRepository.UpdateQuoteDetailStatus(
                                returnEventData.QuoteRequestLocationProductID,
                                QuoteDetailStatus.NoQuoteFound.ToString()
                            );
                        }
                        else
                            returnEventData._msResponse = rootobject; //SUCCESS SAVE
                    }
                }
            }

            aTimer.Close();

            APM.endSpan(span);
            return (returnEventData, returnPartnerResponseId);
        }

        /// <summary>
        /// Calls the PIM API to query for DIA (Digital Insurance Application) information and updates the ServiceAvailabilityDIAResponseEvent object with the response.
        /// </summary>
        /// <param name="returnEventData">The ServiceAvailabilityDIAResponseEvent object containing the QuoteRequestLocationProductID to be used in the PIM API call.</param>
        /// <param name="partnerResponseId">The partner response ID to be used in the PIM API call.</param>
        /// <param name="productType">The product type to be used in the PIM API call.</param>
        /// <returns>Returns an updated ServiceAvailabilityDIAResponseEvent object with the PIM API response or an error message if the call fails.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the PIM API call.</exception>
        /// <exception cref="Exception">Thrown when any other exception occurs during the PIM API call.</exception>
        public async Task<ServiceAvailabilityDIAResponseEvent> CallPIMAPI(
            ServiceAvailabilityDIAResponseEvent returnEventData,
            int partnerResponseId,
            string productType
        )
        {
            _logger.LogInformation(
                "DIAService.CallPIMAPI Start Pim call - QuoteLocationProductId: {0} and PartnerResponseID: {1} ",
                returnEventData.QuoteRequestLocationProductID,
                partnerResponseId
            );

            try
            {
                // Get search list etc.
                returnEventData._pimResponse = await _pimService.QueryForDIA(
                    returnEventData.QuoteRequestLocationProductID,
                    partnerResponseId,
                    productType: productType,
                    quoteCurrencyType: returnEventData.QuoteCurrencyType
                );
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (3ed2c7c4-b3eb-4789-849e-6f07d2d0a180) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                returnEventData.comment = "PIM " + "Failed";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (86c2dd84-cf76-46ee-b3a3-5b93106b5998) Exception: {ex.Message}"
                );
                returnEventData.comment = "PIM " + "Failed";
            }

            return returnEventData;
        }

        /// <summary>
        /// Asynchronously retrieves the RFQ (Request for Quote) tracking number for a given product.
        /// </summary>
        /// <param name="quoteRequestLocationProductID">The unique identifier for the quote request location product.</param>
        /// <param name="productType">The type of the product for which the RFQ tracking number is requested.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the RFQ tracking number as a string.</returns>
        public async Task<string> CallGetRfqTrackNum(
            int quoteRequestLocationProductID,
            string productType
        )
        {
            var partnerRequestId = await _diaRepository.GetPartnerRequestId(
                quoteRequestLocationProductID
            );
            var RFQTrackingId = await _diaRepository.GetRFQTrackingNumber(
                quoteRequestLocationProductID,
                partnerRequestId,
                productType
            );
            return RFQTrackingId;
        }

        /// <summary>
        /// Updates the status of a quote to "ManualReviewNeeded" by calling the UpdateQuoteDetailStatus method from the _quoteRepository.
        /// </summary>
        /// <param name="quoteId">The unique identifier of the quote to be updated.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public async Task UpdateQuoteStatus(int quoteId)
        {
            await _quoteRepository.UpdateQuoteDetailStatus(
                quoteId,
                QuoteLevelStatus.ManualReviewNeeded.ToString()
            );
        }
    }
}
