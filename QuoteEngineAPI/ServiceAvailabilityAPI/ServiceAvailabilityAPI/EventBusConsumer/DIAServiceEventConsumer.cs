using Domain.Configuration;
using Domain.Model;
using Domain.SAModel;
using Domain.SARepositories;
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
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    public class DIAServiceEventConsumer : IConsumer<ServiceAvailabilityDIARequestEvent>
    {
        #region Fields
        private readonly ILogger<DIAServiceEventConsumer> _logger;
        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly DIAService _diaService;
        private readonly QuoteRepository _quoteRepository;
        #endregion

        private readonly bool _useHardcodedAddress = true;
        private readonly string _localAddress = "https://mam1.salestreamsoft.com/api/rest";
        public DIAServiceEventConsumer(ServiceAvailabilityRepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
             IPublishEndpoint publishEndpoint,
            ILogger<DIAServiceEventConsumer> logger,
            DIAService diaService, QuoteRepository quoteRepository)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
            _diaService = diaService;
            _quoteRepository = quoteRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestEvent> context)
        {
            _logger.LogInformation("DIAServiceEventConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

            var returnEventData = new ServiceAvailabilityDIAResponseEvent()
            {
                QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
                QuoteRequesttId = context.Message.QuoteRequesttId,
                QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
            };


            try
            {
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.PendingRFQ.ToString());


                (ServiceAvailabilityDIAResponseEvent returnEventData1, MSPostResponse responseMSPost) = await CallMSPostRfq(returnEventData, context.Message._msDiaRquest);
                returnEventData = returnEventData1;

                if (responseMSPost != null)
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.PendingGetQuoteDetails.ToString());
                    //Get MS Calll

                    (ServiceAvailabilityDIAResponseEvent returnEventData2, int returnPartnerResponseId )= await CallMSGetRfq(returnEventData, responseMSPost.rfqTrackNum);
                    returnEventData = returnEventData2;
                    if (returnPartnerResponseId>0)
                    {
                        #region PIM Call
                        //Update status
                        await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.ProductandPricingPending.ToString());

                        returnEventData =await GetPIMAPICall(returnEventData, returnPartnerResponseId);
                        
                        #endregion
                    }
                }



                //publish the response.
                await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);

                await context.RespondAsync<MessageAccepted>(new
                {
                    Value = $"Received: {context.Message.Id}"
                });

            }
            catch (Exception ex)
            {
                _logger.LogError("DIAServiceEventConsumer.Consume Exception {0} ", ex.Message);
            }
            finally
            {
                _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(context));
            }

        }

        private async Task<(ServiceAvailabilityDIAResponseEvent,MSPostResponse)> CallMSPostRfq(ServiceAvailabilityDIAResponseEvent returnEventData, MSRequest msRequest)
        {
            MSPostResponse msPostResponse = null;
            int _quoteRequestLocationProductID = returnEventData.QuoteRequestLocationProductID;

            ServiceAvailabilityRequest _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = _quoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.RFQEasyQuote)
            };

            var requestId = await _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, msRequest.config);


            var requestBodyJson = JsonConvert.SerializeObject(msRequest);
            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

            var client = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };
            var request = new RestRequest("v2/rfqeasyquote", Method.Post).AddJsonBody(requestBodyJsonElement);

            _logger.LogInformation("calling: {0} ", _config.MasterStreamAPIUrl + "/v2/rfqeasyquote  " + requestBodyJson);

        MSPostCall: var responseMSPost = await client.ExecuteAsync(request);
            _logger.LogInformation("Response MasterStream Post Call : {0} " + responseMSPost.Content.ToString());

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
                var responseErrorPartnerId = await _serviceAvailabilityRepository.SaveRFQEasyQuoteResponse(requestId, null, _error);

                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(_quoteRequestLocationProductID,QuoteDetailStatus.RFQFail.ToString());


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
                var responsePartnerId = await _serviceAvailabilityRepository.SaveRFQEasyQuoteResponse(requestId, msPostResponse);

                return (returnEventData, msPostResponse);
            }



        }

        private async Task<(ServiceAvailabilityDIAResponseEvent, int)> CallMSGetRfq(ServiceAvailabilityDIAResponseEvent returnEventData, string _rfqTrackNum)
        {   
            int returnPartnerResponseId = -1;
            _logger.LogInformation("starting call to GET MS - DIA - RFQID: {0}", _rfqTrackNum);
            if(string.IsNullOrEmpty(_rfqTrackNum))
            {
                //error
                _logger.LogInformation("error RFQID not valid: {0}", _rfqTrackNum);
                throw new Exception("invalid RFQ ID sent into GET MS");
            }
            //1. Save Request
            var _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = returnEventData.QuoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.AllQuoteDetailsPlus)
            };
            var getRequestId = await _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, "", _rfqTrackNum.ToString());


            //TODO: implement retry logic - polling if needed.
            //Wait some seconds then retry
            var clientGetCall = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };

            var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);

        reTryMSGetCall:
            _logger.LogInformation("starting call to GET MS - DIA - before 20000 ms delay");
            _logger.LogInformation("calling: {0}", _useHardcodedAddress ? _localAddress + "/v2/allquotedetailsplus/" + _rfqTrackNum : _config.MasterStreamAPIUrl + "/v2/allquotedetailsplus/" + _rfqTrackNum);
            Thread.Sleep(20000);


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
                        returnPartnerResponseId =await _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, returnEventData.QuoteRequestLocationProductID, _rfqTrackNum.ToString(), null, _error);

                        returnEventData._msResponse = null;
                        returnEventData.comment = "MS Get" + _error;
                    }
                    else
                    {
                        strGetContent = strGetContent.Replace("\"class", "\"_class");
                        var rootobject = JsonConvert.DeserializeObject<MSResponse>(strGetContent);

                        _logger.LogInformation("Completed call to GET MS DIA - Success");

                        (returnPartnerResponseId) = await _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, returnEventData.QuoteRequestLocationProductID, _rfqTrackNum.ToString(), rootobject);

                        returnEventData._msResponse = rootobject;
                    }
                }
            }
            

            return (returnEventData,returnPartnerResponseId);
        }
        public async Task<ServiceAvailabilityDIAResponseEvent> GetPIMAPICall(ServiceAvailabilityDIAResponseEvent returnEventData,int partnerResponseId)
        {

            PimResponse pimResponse = null;
            _logger.LogInformation("Start Pim call - PartnerResponseID " + partnerResponseId);

            (int count, IEnumerable<dynamic> _searchList, List<GraniteDefaultRateAndCost> graniteDefaultRateAndCostList) = await _serviceAvailabilityRepository.GetServiceabilityResponse(partnerResponseId);

            //Todo: CMS calls: Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
            (List<PimSearch> _pimSearchList, GraniteDefaultRateAndCost _graniteDefaultRateAndCost) = await _diaService.GetPIMSearchRecord_DIA(_searchList, graniteDefaultRateAndCostList);

            List<int> _quoteRequestLocationProductIDs = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();

            int RequestDbId = await _serviceAvailabilityRepository.SaveInternalServiceRequestDB(_quoteRequestLocationProductIDs, Convert.ToInt32(InternalSourceType.PIM));
            try
            {
                _logger.LogInformation("Get PIM Token");
                var access_token = PIMHandler.GetToken(_config.PIMAPIConfig.PimAuthUrl, _config.PIMAPIConfig.PimClientID, _config.PIMAPIConfig.PimClientSecret);
               
                _logger.LogInformation("Received PIM Token And Do Batch productlocations");
                var _pimRequestBodyJson = JsonConvert.SerializeObject(_pimSearchList.ToArray());
                using JsonDocument _pimRequestJsonDoc = JsonDocument.Parse(_pimRequestBodyJson);
                JsonElement _pimRequestBodyJsonElement = _pimRequestJsonDoc.RootElement;

                var pimClient = new RestClient(_config.PIMAPIConfig.PimBaseUrl);
                var pimRequest = new RestRequest()
                    .AddHeader("Authorization", "Bearer " + access_token)
                    .AddHeader("Content-Type", "application/json")
                    .AddJsonBody(_pimRequestBodyJsonElement);
                pimResponse = await pimClient.PostAsync<PimResponse>(pimRequest);

                _logger.LogInformation("Received PIM Response ");

                if (pimResponse.status == "success")// && pimResponse.data.Length>0)
                {
                    int ResponseDbId = await _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, pimResponse.data.ToList(), _graniteDefaultRateAndCost);

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.CompletedPIM.ToString());

                    returnEventData._pimResponse = pimResponse;
                }
                else
                {
                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, QuoteDetailStatus.ErrorPIM.ToString());

                    returnEventData._pimResponse = null;
                    returnEventData.comment = "PIM " + "Failed";
                    int ResponseDbId = await _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, null, null, "Bad Request Error");

                }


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

        #region saved
        /*
        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestEvent> context)
        {
            _logger.LogInformation("DIAServiceEventConsumer.Consume ENTER", context);

            var returnEventData = new ServiceAvailabilityDIAResponseEvent()
            {
                QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
                QuoteRequesttId = context.Message.QuoteRequesttId,
                QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
            };

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, (int)QuoteDetailStatus.PendingRFQ);


            try
            {
                int _quoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId;
                QE.Business.Entities.MSRequest msRequest = context.Message._msDiaRquest;

                #region Call MasterStream [POST Call] & Request and Response

                //1. Create a Request and Save Request
                ServiceAvailabilityRequest _serviceRequest = new ServiceAvailabilityRequest()
                {
                    QuoteRequestLocationProductID = _quoteRequestLocationProductID,
                    RequestTypeID = Convert.ToInt32(ServiceRequestType.RFQEasyQuote)
                };

                var requestId = await _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, msRequest.config);


                var requestBodyJson = JsonConvert.SerializeObject(msRequest);
                using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
                JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

                var client = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
                {
                    Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
                };
                var request = new RestRequest("v2/rfqeasyquote", Method.Post).AddJsonBody(requestBodyJsonElement);

                _logger.LogInformation("calling: {0}", _config.MasterStreamAPIUrl + "/v2/rfqeasyquote  " + requestBodyJson);

            MSPostCall: var responseMSPost =await client.ExecuteAsync(request);

                if(responseMSPost.Content.ToString().Contains("Unauthorized use."))
                {
                    _logger.LogInformation("Re-Trying MasterStream Post Call :" + responseMSPost.Content.ToString() );
                    Thread.Sleep(1000);
                    goto MSPostCall;
                }

                JObject resultObj = JsonConvert.DeserializeObject<JObject>(responseMSPost.Content.ToString());
                if (responseMSPost.Content.ToString().Contains("error"))
                {
                    var _error = ((Newtonsoft.Json.Linq.JValue)resultObj["error"]).Value.ToString();
                    //3 Save Response Error
                    var responseErrorPartnerId = await _serviceAvailabilityRepository.SaveRFQEasyQuoteResponse(requestId, null, null, null, null, _error);

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, (int)QuoteDetailStatus.RFQFail);


                    returnEventData._msResponse = null;
                    returnEventData.comment = "MS RFQ" + _error;
                    await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);

                    return;
                }

                long _rfqTrackNum = Convert.ToInt64(((Newtonsoft.Json.Linq.JValue)resultObj["rfqTrackingNumber"]).Value.ToString());
                int _rfqId = Convert.ToInt32(((Newtonsoft.Json.Linq.JValue)resultObj["rfqId"]).Value.ToString());
                string _rfqNote = ((Newtonsoft.Json.Linq.JValue)resultObj["rfqNotes"]).Value.ToString();
                long _callRemaining = Convert.ToInt64(((Newtonsoft.Json.Linq.JValue)resultObj["callsRemaining"]).Value.ToString());

                //3 Save Response
                var responsePartnerId =await _serviceAvailabilityRepository.SaveRFQEasyQuoteResponse(requestId, _rfqTrackNum, _rfqId, _rfqNote, _callRemaining);

                #endregion

                #region Call MasterStream [Get Call] + PIM Call 
                //Update status
                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, (int)QuoteDetailStatus.PendingGetQuoteDetails);

                //1. Save Request
                _serviceRequest = new ServiceAvailabilityRequest()
                {
                    QuoteRequestLocationProductID = _quoteRequestLocationProductID,
                    RequestTypeID = Convert.ToInt32(ServiceRequestType.AllQuoteDetailsPlus)
                };
                var getRequestId = await _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, "", _rfqTrackNum.ToString());

                //2. Get Response from MasterStream
                int returnPartnerResponseId = -1;

                //TODO: implement retry logic - polling if needed.
                //Wait some seconds then retry
                var clientGetCall = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
                {
                    Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
                };

                var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);

            reTryMSGetCall:
                _logger.LogInformation("starting call to GET MS - DIA - before 20000 ms delay");
                _logger.LogInformation("calling: {0}", _useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl + "/v2/allquotedetailsplus/" + _rfqTrackNum);
                Thread.Sleep(20000);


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
                    await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, (int)QuoteDetailStatus.GetQuoteDetailsFail);


                    returnEventData._msResponse = null;
                    returnEventData.comment = "MS Get" + "Invalid Response -null return ";
                    await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);

                    return;
                }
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
                        await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, (int)QuoteDetailStatus.NoPIMProductFound);


                        //3 Save Response- Error
                        returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, _quoteRequestLocationProductID, _rfqTrackNum.ToString(), null, _error).Result;


                        returnEventData._msResponse = null;
                        returnEventData.comment = "MS Get" + _error;

                        await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);
                        return;
                    }
                    else
                    {
                        strGetContent = strGetContent.Replace("\"class", "\"_class");
                        var rootobject = JsonConvert.DeserializeObject<MSResponse>(strGetContent);

                        _logger.LogInformation("Completed call to GET MS DIA - Success");

                        (returnPartnerResponseId) = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, _quoteRequestLocationProductID, _rfqTrackNum.ToString(), rootobject).Result;


                        returnEventData._msResponse = rootobject;

                        #region PIM Call
                        //Update status
                        await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, (int)QuoteDetailStatus.ProductandPricingPending);

                        PimResponse pimResponse = null;
                        _logger.LogInformation("Start Pim call - PartnerResponseID " + returnPartnerResponseId);


                        (int count, IEnumerable<dynamic> _searchList, List<GraniteDefaultRateAndCost> graniteDefaultRateAndCostList) = _serviceAvailabilityRepository.GetServiceabilityResponse(returnPartnerResponseId).Result;

                        //Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
                        (List<PimSearch> _pimSearchList, GraniteDefaultRateAndCost _graniteDefaultRateAndCost) = await _diaService.GetPIMSearchRecord_DIA(_searchList, graniteDefaultRateAndCostList);


                        List<int> _quoteRequestLocationProductIDs = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();

                        int RequestDbId = _serviceAvailabilityRepository.SaveInternalServiceRequestDB(_quoteRequestLocationProductIDs, Convert.ToInt32(InternalSourceType.PIM)).Result;
                        try
                        {
                            _logger.LogInformation("Get PIM Token ");
                            var access_token = PIMHandler.GetToken(_config.PIMAPIConfig.PimAuthUrl, _config.PIMAPIConfig.PimClientID, _config.PIMAPIConfig.PimClientSecret);
                            _logger.LogInformation("Received PIM Token And Do Batch productlocations");

                            var _pimRequestBodyJson = JsonConvert.SerializeObject(_pimSearchList.ToArray());
                            using JsonDocument _pimRequestJsonDoc = JsonDocument.Parse(_pimRequestBodyJson);
                            JsonElement _pimRequestBodyJsonElement = _pimRequestJsonDoc.RootElement;


                            var pimClient = new RestClient(_config.PIMAPIConfig.PimBaseUrl);
                            var pimRequest = new RestRequest()
                                .AddHeader("Authorization", "Bearer " + access_token)
                                .AddHeader("Content-Type", "application/json")
                                .AddJsonBody(_pimRequestBodyJsonElement);
                            pimResponse = pimClient.PostAsync<PimResponse>(pimRequest).Result;

                            _logger.LogInformation("Received PIM Response ");

                            if (pimResponse.status == "success")// && pimResponse.data.Length>0)
                            {
                                int ResponseDbId = await _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, pimResponse.data.ToList(), _graniteDefaultRateAndCost);

                                //Update status
                                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, (int)QuoteDetailStatus.CompletedPIM);

                                returnEventData._pimResponse = pimResponse;
                            }
                            else
                            {
                                //Update status
                                await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductID, (int)QuoteDetailStatus.ErrorPIM);

                                returnEventData._pimResponse = null;
                                returnEventData.comment = "PIM " + "Failed";
                                int ResponseDbId = await _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, null, null, "Bad Request Error");

                            }


                        }
                        catch (Exception e)
                        {
                            _logger.LogInformation("Exception thrown - PIM API call " + e.Message.ToString());
                            returnEventData.comment = "PIM " + "Failed";
                        }
                        #endregion


                        //publish the response.
                        await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);
                    }


                }

                #endregion



                await context.RespondAsync<MessageAccepted>(new
                {
                    Value = $"Received: {context.Message.Id}"
                });

            }
            catch(Exception )
            {

            }
            finally{
                _logger.LogInformation("DIAServiceEventConsumer.Consume EXIT", context);
            }

        }
        */
        #endregion


    }

}