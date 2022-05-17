using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Domain.Configuration;
using Domain.Model;
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using RestSharp.Authenticators;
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
        private Stopwatch _operationStopWatch;
        private bool _stopCurrentProcess;
        private System.Timers.Timer aTimer = new System.Timers.Timer(1000 * 60); //Every minute check 
        #endregion

        public DIAService(ILogger<DIAService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, BroadbandRepository networkIntelligenceRepository,
            DIARepository diaRepository,PimService pimService)
        {
            _logger = logger; _config = config.CurrentValue; 
            _quoteRepository = quoteRepository;_diaRepository = diaRepository;
            _pimService = pimService;
            _stopCurrentProcess = false;
        }

        public async Task<(ServiceAvailabilityDIAResponseEvent, MSPostResponse)> CallMSPostRfq(ServiceAvailabilityDIAResponseEvent returnEventData, MSRequest msRequest, Stopwatch operationStopWatch)
        {
            _operationStopWatch = operationStopWatch;
            setupObservability();

            MSPostResponse msPostResponse = null;
            int _quoteRequestLocationProductID = returnEventData.QuoteRequestLocationProductID;

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.PendingRFQ.ToString());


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
                await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID, QuoteDetailStatus.RFQFail.ToString());


                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ timeout after 2 hours waiting.";

                return (returnEventData, null);
            }

            _logger.LogInformation("Response MasterStream Post Call : {0} " + responseMSPost.Content?.ToString());

            if (responseMSPost.Content == null)
            {
                _logger.LogInformation("Response MasterStream Post Call ERROR null content : {0} " + responseMSPost.ErrorMessage);
                Thread.Sleep(1000);
                goto MSPostCall;
            }

            if (responseMSPost.Content.ToString().Contains("Unauthorized use."))
            {
                _logger.LogInformation("Re-Trying MasterStream Post Call : {0} " + responseMSPost.Content.ToString());
                Thread.Sleep(1000);
                goto MSPostCall;
            }

            JObject resultObj = JsonConvert.DeserializeObject<JObject>(responseMSPost.Content.ToString());
            if (responseMSPost.Content.ToString().Contains("error"))
            {
                var _error = ((Newtonsoft.Json.Linq.JValue)resultObj["error"]).Value.ToString();
                //3 Save Response Error
                var responseErrorPartnerId = await _diaRepository.SaveRFQEasyQuoteResponse(requestId, null, _error);

                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID, QuoteDetailStatus.RFQFail.ToString());


                returnEventData._msResponse = null;
                returnEventData.comment = "MS RFQ" + _error;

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

                return (returnEventData, msPostResponse);
            }



        }

        private void setupObservability()
        {
            _logger.LogInformation("Setting up timers");
            aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent);
            aTimer.Start();
        }

        private void OnTimedEvent(object source, ElapsedEventArgs e)
        {
            _logger.LogInformation("Timer check - elapsed: " + _operationStopWatch.ElapsedMilliseconds);

            if (_operationStopWatch.ElapsedMilliseconds >= 15000)  //(2 * 60 * 60 * 100))
            {
                // close out current request - 
                _logger.LogInformation("Timer check - killing process time elapsed : " + _operationStopWatch.ElapsedMilliseconds + " and target: " + (2 * 60 * 60 * 100));
                _stopCurrentProcess = true;
                aTimer.Close();
            }

        }

        public async Task<(ServiceAvailabilityDIAResponseEvent, int)> CallMSGetRfq(ServiceAvailabilityDIAResponseEvent returnEventData, string _rfqTrackNum, Stopwatch operationStopWatch)
        {
            _operationStopWatch = operationStopWatch;
            setupObservability();
            int returnPartnerResponseId = -1;
            _logger.LogInformation("starting call to GET MS - DIA - RFQID: {0}", _rfqTrackNum);
            if (string.IsNullOrEmpty(_rfqTrackNum))
            {
                //error
                _logger.LogInformation("error RFQID not valid: {0}", _rfqTrackNum);
                throw new Exception("invalid RFQ ID sent into GET MS");
            }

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
                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.GetQuoteDetailsFail.ToString());
                returnPartnerResponseId = await _diaRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, returnEventData.QuoteRequestLocationProductID, _rfqTrackNum.ToString(), null, "TIMEOUT after 2 hours");

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Invalid Response - timeout after 2 hours ";

                return (returnEventData, returnPartnerResponseId);
            }
            _logger.LogInformation("starting call to GET MS - DIA - before 10000 ms delay");
            _logger.LogInformation("calling: {0}", _config.MasterStreamAPIUrl + "/v2/allquotedetailsplus/" + _rfqTrackNum);
            Thread.Sleep(10000);


            var responseGetCall = await clientGetCall.ExecuteAsync(requestGetCall);
            var strGetContent = responseGetCall.Content;

            returnPartnerResponseId = -1;
            if (strGetContent.Contains("error") || strGetContent.Contains("Unauthorized Access"))
            {
                //dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strContent);
                // JObject obj = JObject.Parse(dobj);
                _logger.LogInformation("starting call to GET MS - DIA - Error. Response --> " + strGetContent);
                goto reTryMSGetCall;
            }

            dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strGetContent);
            _logger.LogInformation("Response: " + strGetContent);
            if (dobj == null)
            {
                _logger.LogInformation("Invalid Response - null return");
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.GetQuoteDetailsFail.ToString());

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Invalid Response -null return ";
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
                        returnPartnerResponseId = await _diaRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, returnEventData.QuoteRequestLocationProductID, _rfqTrackNum.ToString(), null, _error);

                        returnEventData._msResponse = null;
                        //returnEventData.comment = "MS Get" + _error;
                    }
                    else
                    {
                        strGetContent = strGetContent.Replace("\"class", "\"_class");
                        var rootobject = JsonConvert.DeserializeObject<MSResponse>(strGetContent);

                        _logger.LogInformation("Completed call to GET MS DIA - Success");

                        (returnPartnerResponseId) = await _diaRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, returnEventData.QuoteRequestLocationProductID, _rfqTrackNum.ToString(), rootobject);

                        if (returnPartnerResponseId == -99) //quote returned but no qualified to save
                        {
                            returnEventData._msResponse = null;
                            //Update status 
                            await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.NoQuoteFound.ToString());

                        }
                        else
                            returnEventData._msResponse = rootobject;

                    }
                }
            }


            return (returnEventData, returnPartnerResponseId);
        }

          public async Task<ServiceAvailabilityDIAResponseEvent> CallPIMAPI(ServiceAvailabilityDIAResponseEvent returnEventData, int partnerResponseId, string productType)
        {
            PimResponse pimResponse = null;

            _logger.LogInformation("Start Pim call - PartnerResponseID " + partnerResponseId);

            try
            {
                pimResponse = await _pimService.QueryPIMApiForDIA(returnEventData.QuoteRequestLocationProductID, partnerResponseId,productType);

            }
            catch (Exception e)
            {
                _logger.LogError("Exception thrown - PIM API call " + e.Message.ToString());
                returnEventData.comment = "PIM " + "Failed";
            }
            finally
            {

            }

            return returnEventData;
        }




    }
}
