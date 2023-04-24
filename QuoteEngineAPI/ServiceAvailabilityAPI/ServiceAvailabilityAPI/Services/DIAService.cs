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
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using RestSharp.Authenticators;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;

namespace ServiceAvailabilityAPI.Services
{
    public class DIAService
    {
        #region Fields
        private readonly ILogger<DIAService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly DIARepository _diaRepository;
        private readonly PimService _pimService;
        private readonly CmsService _cmsService;
        private Stopwatch _operationStopWatch;
        private bool _stopCurrentProcess;
        private System.Timers.Timer aTimer = null;
        #endregion

        public DIAService(ILogger<DIAService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, BroadbandRepository networkIntelligenceRepository,
            DIARepository diaRepository,PimService pimService, CmsService cmsService)
        {
            _logger = logger; 
            _config = config.CurrentValue; 
            _quoteRepository = quoteRepository;
            _diaRepository = diaRepository;
            _pimService = pimService;
            _cmsService = cmsService;
            _stopCurrentProcess = false;
        }

        public async Task<(ServiceAvailabilityDIAResponseEvent, MSPostResponse)> CallMSPostRfq(ServiceAvailabilityDIAResponseEvent returnEventData, IDIARequest context, Stopwatch operationStopWatch)
        {
                _operationStopWatch = operationStopWatch;
                setupObservability();
 

            MSPostResponse msPostResponse = null;
            MSRequest msRequest = context._msDiaRquest;
            
            int _quoteRequestLocationProductID = returnEventData.QuoteRequestLocationProductID;
            int cntRetry = 0;

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.PendingRFQ.ToString());

            msRequest.productType = MSProductType(context.ProductType);

            msRequest.config = ConfigString(context.productFamily, context.ProductType, context.AccessType, context.SpeedInMbps, context.QuoteBusinessUnit);

            ServiceAvailabilityRequest _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = _quoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.RFQEasyQuote)
            };

            var requestId = await _diaRepository.SaveServiceAvailabilityRequest(_serviceRequest, msRequest.config);


            var requestBodyJson = JsonConvert.SerializeObject(msRequest);
            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

            var client = new RestClient(_config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };
            var request = new RestRequest("v2/rfqeasyquote", Method.Post).AddJsonBody(requestBodyJsonElement);

            _logger.LogInformation("calling: {0} ", _config.MasterStreamAPIUrl + "/v2/rfqeasyquote  " + requestBodyJson);

        MSPostCall: var responseMSPost = await client.ExecuteAsync(request);

            if (_stopCurrentProcess)
            {
                _logger.LogInformation("Cancelling Masterstream call it has been over 2 hours. ");
                var responseErrorPartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(requestId, null, "timeout after 2 hours waiting.");
                await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID, QuoteDetailStatus.RFQTimeout.ToString());


                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ timeout after 2 hours waiting.";
                aTimer.Close();
                return (returnEventData, null);
            }

            _logger.LogInformation("Response MasterStream Post Call : {0}", responseMSPost.Content?.ToString());

            if (responseMSPost.Content == null || string.IsNullOrEmpty(responseMSPost.Content))
            {
                _logger.LogInformation("Response MasterStream Post Call ERROR null content : {0}", responseMSPost.ErrorMessage);
            }

            if (responseMSPost.Content == null || string.IsNullOrEmpty(responseMSPost.Content)
                            || responseMSPost.Content.ToString().Contains("Unauthorized use.") ||
                            responseMSPost.Content.ToString().Contains("upstream request timeout"))
            {
                _logger.LogInformation("Re-Trying MasterStream Post Call : {0} " + responseMSPost.Content?.ToString());
                Thread.Sleep(10000);

                cntRetry++;

                if (cntRetry < 5)
                    goto MSPostCall;

                //After re-try if still these response contains
                string _error = responseMSPost.Content.ToString().Contains("Unauthorized use.") ? "Unauthorized use."
                    : "MasterStream upstream request timeout";

                //3 Save Response Error
                var responseErrorPartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(requestId, null, _error);

                //Update status
                if (responseMSPost.Content.ToString().Contains("Unauthorized use.") ||
                            responseMSPost.Content.ToString().Contains("upstream request timeout"))
                    await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID, QuoteDetailStatus.RFQTimeout.ToString());
                else
                    await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID, QuoteDetailStatus.RFQFail.ToString());

                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ" + _error;
                aTimer.Close();
                return (returnEventData, null);

            }

            JObject resultObj = null;
            try
            {
                if (HelperClass.IsValidJson(responseMSPost.Content))
                {
                    resultObj = JsonConvert.DeserializeObject<JObject>(responseMSPost.Content.ToString());
                }
            }
            catch(Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (cb4148f4-6bf4-4f59-8541-f9ccc40ee901) Exception: {ex.Message}");

                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID, QuoteDetailStatus.RFQFail.ToString());

                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ" + "Response invalid and failed parsing to Json Object" ;
                aTimer.Close();
                return (returnEventData, null);
            }


            if (responseMSPost.Content.ToString().Contains("error"))
            {
                var _error = ((Newtonsoft.Json.Linq.JValue)resultObj["error"]).Value.ToString();
                //3 Save Response Error
                var responseErrorPartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(requestId, null, _error);
                if (_error.ToLower().Contains("request inputs"))
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID, QuoteDetailStatus.MasterStreamInvalidInput.ToString());
                }else
                if (_error.ToLower().Contains("exceeded your allowed"))
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID, QuoteDetailStatus.MasterStreamAPICallsExhausted.ToString());
                }
                else {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID, QuoteDetailStatus.RFQFail.ToString());
                }

                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ" + _error;
                aTimer.Close();
                return (returnEventData, null);
            }
            else
            {
                msPostResponse = new MSPostResponse()
                {
                    rfqTrackNum = ((Newtonsoft.Json.Linq.JValue)resultObj["rfqTrackingNumber"]).Value.ToString(),
                    rfqId = Convert.ToInt32(((Newtonsoft.Json.Linq.JValue)resultObj["rfqId"]).Value.ToString()),
                    rfqNote = ((Newtonsoft.Json.Linq.JValue)resultObj["rfqNotes"]).Value.ToString(),
                    callRemaining = Convert.ToInt64(((Newtonsoft.Json.Linq.JValue)resultObj["callsRemaining"]).Value.ToString())
                };
                //3 Save Response
                var responsePartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(requestId, msPostResponse);
                aTimer.Close();
                return (returnEventData, msPostResponse);
            }



        }

        private void setupObservability()
        {
            _logger.LogInformation("Setting up timers");
            if (aTimer == null)
            {
                aTimer = new System.Timers.Timer(8000*60); //Every 8 minute check 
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

        private void OnTimedEvent(object source, ElapsedEventArgs e)
        {
            _logger.LogInformation("Timer check - elapsed: " + _operationStopWatch.ElapsedMilliseconds);

            if (_operationStopWatch.ElapsedMilliseconds >= (2 * 60 * 60 * 1000))
            {
                // close out current request - 
                _logger.LogInformation("Timer check - killing process time elapsed : " + _operationStopWatch.ElapsedMilliseconds + " and target: " + (2 * 60 * 60 * 1000));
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
        protected string MSProductType(string productType) => productType == "DIA" ? "Internet" : "GSE";

        /// <summary>
        /// config: (FPA/productType/Access Type/Speed/Surcharge/Router)
        /// </summary>
        /// <returns></returns>
        protected string ConfigString(string productFamily, string productType, string productAccess, string speed, string businessUnit)
        {
            //For productFamily.Equals("Access", StringComparison.OrdinalIgnoreCase)
            var speedAndUnit = HelperClass.GetSpeedAndUnit(speed);
            var ispeed = this.ConvertToMBPSMS(speedAndUnit.Item1,speedAndUnit.Item2);

            if (productType.Equals("DIA", StringComparison.OrdinalIgnoreCase))
            {
                string config = businessUnit.Equals("wholesale",StringComparison.InvariantCultureIgnoreCase) ? "PLT/INT/{0}/{1}/N/N"
                            : "FPA/INT/{0}/{1}/N/N";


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

        public async Task<(ServiceAvailabilityDIAResponseEvent, int)> CallMSGetRfq(ServiceAvailabilityDIAResponseEvent returnEventData, IDIARequest context, string _rfqTrackNum, Stopwatch operationStopWatch)
        {
            _operationStopWatch = operationStopWatch;
            setupObservability();

            int returnPartnerResponseId = -1;
            int cntRetry = 0;

            _logger.LogInformation("DIAService.CallMSGetRfq Starting call to GET MS - DIA - RFQID: {0}", _rfqTrackNum);
            if (string.IsNullOrEmpty(_rfqTrackNum))
            {
                //error
                _logger.LogInformation("error RFQID not valid: {0}", _rfqTrackNum);
                throw new Exception("invalid RFQ ID sent into GET MS");
            }

            CmsApiResponseWrapperVendorMap cmsVendors = null;
            #region GetCMS Vendor
            try
            {
                _logger.LogInformation("DIAService.CallCMSVendor");
                cmsVendors = await CallCMSVendor();

                if (cmsVendors == null)
                    throw new Exception("CMS Vendor Not found");
            }
            catch (Exception )
            {
                returnEventData._msResponse = null;
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.ErrorCMS.ToString());

                return (returnEventData, returnPartnerResponseId);
            }

            #endregion

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.PendingGetQuoteDetails.ToString());

            //1. Save Request
            var _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = returnEventData.QuoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.AllQuoteDetailsPlus)
            };
            var getRequestId = await _diaRepository.SaveServiceAvailabilityRequest(_serviceRequest, "", _rfqTrackNum.ToString());


            //TODO: implement retry logic - polling if needed.
            //Wait some seconds then retry
            var clientGetCall = new RestClient(_config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };

            var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);

        reTryMSGetCall:
            if (_stopCurrentProcess)
            {
                _logger.LogInformation("Cancelling Masterstream call it has been over 2 hours. ");
                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.GetQuoteDetailsTimeout.ToString());
                returnPartnerResponseId = await _diaRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, returnEventData.QuoteRequestLocationProductID, _rfqTrackNum.ToString(), null,"", errorMsg: "TIMEOUT after 2 hours");

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Invalid Response - timeout after 2 hours ";

                return (returnEventData, returnPartnerResponseId);
            }
            
            _logger.LogInformation("DIAService.CallMSGetRfq calling 10000ms delay: {0}", _config.MasterStreamAPIUrl + "/v2/allquotedetailsplus/" + _rfqTrackNum);
            Thread.Sleep(10000);

            var responseGetCall = await clientGetCall.ExecuteAsync(requestGetCall);
            var strGetContent = responseGetCall.Content;
            _logger.LogInformation("DIAService.CallMSGetRfq Response: " + strGetContent);           

            returnPartnerResponseId = -1;
            if (string.IsNullOrEmpty(strGetContent) || strGetContent.Contains("error") || strGetContent.Contains("Unauthorized Access") || strGetContent.Contains("upstream request timeout"))
            {
                _logger.LogInformation("DIAService.CallMSGetRfq. Invalid Response --> " + strGetContent);
                Thread.Sleep(30000);
                cntRetry++;

                if (cntRetry < 5)
                    goto reTryMSGetCall;

                //After re-try if still these response contains
                //if (strGetContent.Contains("error") || strGetContent.Contains("Unauthorized Access") || strGetContent.Contains("upstream request timeout"))

                _logger.LogInformation("After Re try complete. Invalid Response --> " + strGetContent);

                //Update status
                if (responseGetCall.StatusCode == HttpStatusCode.Unauthorized || responseGetCall.StatusCode == HttpStatusCode.ServiceUnavailable || strGetContent.Contains("Unauthorized Access") || strGetContent.Contains("System Unavailable"))
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.RFQUnavailable.ToString());
                }
                else
                {
                    await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.GetQuoteDetailsTimeout.ToString());
                }

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Response - null return ";

                aTimer.Close();
                return (returnEventData, returnPartnerResponseId);
            }

            dynamic dobj = null;
            try
            {
                if (HelperClass.IsValidJson(strGetContent))
                {
                    dobj = JsonConvert.DeserializeObject<dynamic>(strGetContent);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (445fbca6-1d66-4ec1-9c9a-def4f0096fe9) Exception: {ex.Message}");

                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.GetQuoteDetailsFail.ToString());

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Response Exception return ";
            }

            if (dobj == null)
            {
                _logger.LogInformation("Invalid Response - null return");
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.GetQuoteDetailsFail.ToString());

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + " Response -null ";
            }
            else
            {
                if ((string)dobj["rfqStatus"] == "Executing") //strContent.Contains("Executing"))
                {
                    _logger.LogInformation("Retry GET MS - DIA : rfqNum: " + _rfqTrackNum);
                    goto reTryMSGetCall;
                }
                else if ((string)dobj["rfqStatus"] == "Completed")
                {
                    if (strGetContent.Contains("No quotes returned."))
                    {
                        var _error = "No quotes returned.";
                        _logger.LogInformation("Completed call to GET MS DIA - No quotes Returned");

                        //Update status todo
                        await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.NoQuoteFound.ToString());

                        //Save Response- Error
                        returnPartnerResponseId = await _diaRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, returnEventData.QuoteRequestLocationProductID, _rfqTrackNum.ToString(), null,"", errorMsg: _error);

                        returnEventData._msResponse = null;
                        //returnEventData.comment = "MS Get" + _error;
                    }
                    else
                    {
                        strGetContent = strGetContent.Replace("\"class", "\"_class");
                        var rootobject = JsonConvert.DeserializeObject<MSResponse>(strGetContent);

                        _logger.LogInformation("Completed call to GET MS DIA - Success");

                        (returnPartnerResponseId) = await _diaRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, returnEventData.QuoteRequestLocationProductID, _rfqTrackNum.ToString(), rootobject, 
                                productType : context.ProductType, errorMsg: "", cmsVendor : cmsVendors);

                        if (returnPartnerResponseId == -99) //quote returned but no qualified to save
                        {
                            returnEventData._msResponse = null;
                            //Update status 
                            await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.NoQuoteFound.ToString());

                        }
                        else
                            returnEventData._msResponse = rootobject; //SUCCESS SAVE 

                    }
                }
            }

            aTimer.Close();
            return (returnEventData, returnPartnerResponseId);
        }

        public async Task<ServiceAvailabilityDIAResponseEvent> CallPIMAPI(ServiceAvailabilityDIAResponseEvent returnEventData, int partnerResponseId, string productType)
        {
            PimResponse pimResponse = null;

            _logger.LogInformation("DIAService.CallPIMAPI Start Pim call - QuoteLocationProductId: {0} and PartnerResponseID: {1} " , returnEventData.QuoteRequestLocationProductID, partnerResponseId);

            try
            {
                pimResponse = await _pimService.QueryPIMApiForDIA(returnEventData.QuoteRequestLocationProductID, partnerResponseId,productType);

            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (86c2dd84-cf76-46ee-b3a3-5b93106b5998) Exception: {ex.Message}");
                returnEventData.comment = "PIM " + "Failed";
            }
            finally
            {

            }

            return returnEventData;
        }

        public async Task<string> CallGetRfqTrackNum(int quoteRequestLocationProductID, string productType)
        {
            var partnerRequestId = await _diaRepository.GetPartnerRequestId(quoteRequestLocationProductID);
            var RFQTrackingId = await _diaRepository.GetRFQTrackingNumber(quoteRequestLocationProductID, partnerRequestId, productType);
             return RFQTrackingId;
        }

        public async Task UpdateQuoteStatus(int quoteId)
        {
            await _quoteRepository.UpdateQuoteDetailStatus(quoteId, QuoteLevelStatus.ManualReviewNeeded.ToString());

        }

        public async Task<CmsApiResponseWrapperVendorMap> CallCMSVendor()
        {
            CmsApiResponseWrapperVendorMap cmsApiResponse = null;

            _logger.LogInformation("DIAService.CallCMSVendor");

            try
            {
                cmsApiResponse = await _cmsService.QueryCmsApiForVendor();

                if (cmsApiResponse == null)
                {
                    throw new Exception("CMS Vendor Map Not found");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (A4BDAAA6-D627-4F2C-80B9-00A40A007E10) Exception: {ex.Message}");
                
            }
            

            return cmsApiResponse;
        }

    }
}
