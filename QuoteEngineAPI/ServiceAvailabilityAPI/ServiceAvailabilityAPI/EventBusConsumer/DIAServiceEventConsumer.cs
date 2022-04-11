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

        private readonly ILogger<DIAServiceEventConsumer> _logger;
        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
        private readonly ServerConfiguration _config;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly bool _useHardcodedAddress = true;
        private readonly string _localAddress = "https://mam1.salestreamsoft.com/api/rest";
        public DIAServiceEventConsumer(ServiceAvailabilityRepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
             IPublishEndpoint publishEndpoint,
            ILogger<DIAServiceEventConsumer> logger)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
            _publishEndpoint = publishEndpoint ?? throw new ArgumentNullException(nameof(publishEndpoint));
        }

        public async Task Consume(ConsumeContext<ServiceAvailabilityDIARequestEvent> context)
        {
            var returnEventData = new ServiceAvailabilityDIAResponseEvent()
            {
                QuoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId,
                QuoteRequesttId = context.Message.QuoteRequesttId,
                QuoteRequestLocationId = context.Message.QuoteRequestLocationId,
            };

            //try
            //{
            int _quoteRequestLocationProductID = context.Message.QuoteRequestLocationProductId;
            QE.Business.Entities.MSRequest msRequest = context.Message._msDiaRquest;

            #region Call MasterStream [POST Call] & Request and Response
            
            //1. Create a Request and Save Request
            ServiceAvailabilityRequest _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = _quoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.RFQEasyQuote)
            };

            var requestId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, msRequest.config).Result;


            var requestBodyJson = JsonConvert.SerializeObject(msRequest);
            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;
      
            var client = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };
            var request = new RestRequest("v2/rfqeasyquote", Method.Post);
            //var request = new RestRequest("ms1", Method.Post);
            request.AddJsonBody(requestBodyJsonElement);
            _logger.LogInformation("calling: {0}", _config.MasterStreamAPIUrl + "/v2/rfqeasyquote  " + requestBodyJson);
            var response = client.ExecuteAsync(request);
            var result = response.Result;


            JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.Content.ToString());

            if (resultObj.ContainsKey("error"))
            {
                var _error = ((Newtonsoft.Json.Linq.JValue)resultObj["error"]).Value.ToString();
                //3 Save Response Error
                var responseErrorPartnerId = _serviceAvailabilityRepository.SaveRFQEasyQuoteResponse(requestId, null, null, null, null, _error).Result;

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
            var responsePartnerId = _serviceAvailabilityRepository.SaveRFQEasyQuoteResponse(requestId, _rfqTrackNum, _rfqId, _rfqNote, _callRemaining).Result;
            #endregion

            #region // CALL Master stream with msRequest[GET CALL]
            //1. Save Request
            _serviceRequest = new ServiceAvailabilityRequest()
            {
                QuoteRequestLocationProductID = _quoteRequestLocationProductID,
                RequestTypeID = Convert.ToInt32(ServiceRequestType.AllQuoteDetailsPlus)
            };

            var getRequestId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(_serviceRequest, "", _rfqTrackNum.ToString()).Result;


            //2. Get Response from MasterStream (via PartnerApi)
            //WAIT FOR A 1.5 second.
            int returnPartnerResponseId = -1;

            //TODO: implement retry logic - polling if needed.
            //wait 5 seconds then retry
            //WAIT FOR A 1.5 second.
            var clientGetCall = new RestClient(_useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };
            
            var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            

            //var requestGetCall = new RestRequest("ms2/" + _rfqTrackNum + "/", Method.Get);
        reTryIT:
            _logger.LogInformation("starting call to GET MS - DIA - before 20000 ms delay");
            _logger.LogInformation("calling: {0}", _useHardcodedAddress ? _localAddress : _config.MasterStreamAPIUrl + "/v2/allquotedetailsplus/" + _rfqTrackNum);
            Thread.Sleep(20000);


            var responseGetCall = clientGetCall.ExecuteAsync(requestGetCall);
            var resultGetCall = responseGetCall.Result;
            var strContent = resultGetCall.Content;//.Replace("\\\"class", "\\\"_class");

            returnPartnerResponseId = -1;
            if (strContent.Contains("error"))
            {
                //dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strContent);
                // JObject obj = JObject.Parse(dobj);
                _logger.LogInformation("starting call to GET MS - DIA - Error. Response --> " + strContent);
                goto reTryIT;
                ////var _error = "Unauthorized Access";// (string)obj["error"];

                //////3 Save Response- Error
                ////returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, _quoteRequestLocationProductID , _rfqTrackNum.ToString(), null, _error).Result;

                ////returnEventData._msResponse = null;
                ////returnEventData.comment = "MS Get" + _error;
                ////await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);

                ////return;
            }

            dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strContent);
            _logger.LogInformation("Response: " + strContent);
            if(dobj == null)
            {
                _logger.LogInformation("Invalid Response - null return");

                returnEventData._msResponse = null;
                returnEventData.comment = "MS Get" + "Invalid Response -null return ";
                await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);

                return;
            }
            if ((string)dobj["rfqStatus"] == "Executing") //strContent.Contains("Executing"))
            {
                _logger.LogInformation("Retry call to GET MS - DIA : rfqNum: "+ _rfqTrackNum);
                goto reTryIT;
            }
            //else if (strContent.Contains("error"))
            //{
            //    JObject obj = JObject.Parse(dobj);
            //    _logger.LogInformation("starting call to GET MS - DIA - Error");
            //    var _error = (string)obj["error"];

            //    //3 Save Response- Error
            //    returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId,_quoteRequestLocationID,_rfqTrackNum.ToString(), null, _error).Result;
            //}
            else if ((string)dobj["rfqStatus"] == "Completed")
            {
                if (strContent.Contains("No quotes returned."))
                {
                    var _error = "No quotes returned.";
                    _logger.LogInformation("Completed call to GET MS DIA - No quotes Returned");
                    //3 Save Response- Error
                    returnPartnerResponseId = _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, _quoteRequestLocationProductID , _rfqTrackNum.ToString(), null, _error).Result;
                   

                    returnEventData._msResponse = null;
                    returnEventData.comment = "MS Get" + _error;

                    await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);
                    return;
                }
                else
                {
                    strContent = strContent.Replace("\"class", "\"_class");
                    var rootobject = JsonConvert.DeserializeObject<MSResponse>(strContent);

                    _logger.LogInformation("Completed call to GET MS DIA - Success");

                    (returnPartnerResponseId )= _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(getRequestId, _quoteRequestLocationProductID, _rfqTrackNum.ToString(), rootobject).Result;

                    returnEventData._msResponse = rootobject;

                    #region PIM Call
                    PimResponse pimResponse = null;
                    _logger.LogInformation("Start Pim call - PartnerResponseID " + returnPartnerResponseId);
                    //(int count, IEnumerable<dynamic>  _searchList, List<GraniteDefaultRateAndCost> graniteDefaultRateAndCost) = _serviceAvailabilityRepository.GetServiceabilityResponse(returnPartnerResponseId).Result;
                    //List<PimSearch> _pimSearchList= GetPIMSearchRecord_DIA(_searchList);

                    (int count, IEnumerable<dynamic> _searchList, List<GraniteDefaultRateAndCost> graniteDefaultRateAndCostList) = _serviceAvailabilityRepository.GetServiceabilityResponse(returnPartnerResponseId).Result;

                    //Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
                    (List<PimSearch> _pimSearchList, GraniteDefaultRateAndCost _graniteDefaultRateAndCost) = GetPIMSearchRecord_DIA(_searchList, ref graniteDefaultRateAndCostList);


                    List<int> _quoteRequestLocationProductIDs = _pimSearchList.Select(i =>  int.Parse( i.CallerQueryId.Split('-')[0])).ToList();
                    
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

                        if (pimResponse.status=="success")// && pimResponse.data.Length>0)
                        {
                            int ResponseDbId = _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, pimResponse.data.ToList(), _graniteDefaultRateAndCost).Result;
                            returnEventData._pimResponse = pimResponse;
                        }
                        else
                        {
                            returnEventData._pimResponse = null;
                            returnEventData.comment = "PIM " + "Failed";
                            int ResponseDbId = _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, null, null,"Bad Request Error").Result;
                        
                        }


                    }
                    catch(Exception e)
                    {
                        _logger.LogInformation("Exception thrown - PIM API call "+ e.Message.ToString());
                        returnEventData.comment = "PIM " + "Failed";
                    }
                    #endregion


                    //publish the response.
                    //TODO: normalize data into event structure.
                    //var returnData = new ServiceAvailabilityDIAResponseEvent();

                   // returnEventData._msResponse = rootobject;
                    //returnEventData._pimResponse = pimResponse;
                    await _publishEndpoint.Publish<ServiceAvailabilityDIAResponseEvent>(returnEventData);
                }


            }

            #endregion

           

            await context.RespondAsync<MessageAccepted>(new
            {
                Value = $"Received: {context.Message.Id}"
            });

            //}
            //catch (Exception ex)
            //{
            //    _logger.LogError("ProductChangedConsumerError", ex.Message.ToString());
            //}

        }

        /// <summary>
        /// Return Search request resultset with addition records and Also return GraniteDefaultRateAndCost to overwrite PartnerResponse cost
        /// //Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
        /// </summary>
        /// <param name="_searchList"></param>
        /// <param name="graniteDefaultRateAndCost"></param>
        /// <returns></returns>
        public (List<PimSearch>, GraniteDefaultRateAndCost) GetPIMSearchRecord_DIA(IEnumerable<dynamic> _searchList, ref List<GraniteDefaultRateAndCost> graniteDefaultRateAndCost)
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();
            int countMrc = 0;
            foreach (var item in _searchList)
            {
                //string _statecode = string.IsNullOrEmpty(item.State) ? string.Empty : item.State;
                //_statecode = item.GraniteProductDescription.ToString().Equals("DIA") ? null : _statecode;

                //Product descp= "DIA" : 
                if(item.AmountType=="NRC")  //NRC Installation
                {
                    listPimSearch.Add( 
                        new PimSearch()
                        {
                            CallerQueryId = item.PartnerResponseLocationProductID.ToString(),
                            ProductFamily = "ACCESS",
                            ProductType = "SERVICE",
                            ProductGroup = "LAYER 3",
                            AccessType = item.GraniteAccessType,
                            ProductDetail1 = "SERVICE ACTIVATION",
                            ProductCodeDesc = "ACTIVATION",
                            ContractTerm = string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                        });

                }
                else if(item.AmountType == "MRC")
                {
                    //1.Circuit
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format("{0}-{1}",item.PartnerResponseLocationProductID.ToString(),(++countMrc)),
                            ProductFamily = "ACCESS",
                            ProductType = "SERVICE",
                            ProductGroup = "LAYER 3",
                            AccessType = item.GraniteAccessType,
                            ProductDetail1 = "MONTHLY SERVICE",
                            VendorName = item.GraniteVendor,
                            ContractTerm = string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                            DownloadSpeedInKbps = (Convert.ToInt32(item.GraniteSpeed) * 1024),
                            UploadSpeedInKbps = (Convert.ToInt32(item.GraniteSpeed) * 1024)

                        });

                    //2. DIA IP Block
                    if (item.A3IpQuantity >= 4)
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                ProductFamily = "ACCESS",
                                ProductType = "FEATURE",
                                ProductGroup = "LAYER 3",
                                //AccessType = N/A 
                                ProductDetail1 = "STATIC",  // IP type = "STATIC" / dynamic
                                ProductDetail2 = "IP BLOCK",
                                ProductAlias = "WAN",
                                VendorName = item.GraniteVendor,
                                ContractTerm= string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                                IpQuantity = item.A3IpQuantity,
                                //or productcodedesctiption= /24 - 256 IP Addresses
                            });
                    }

                    //3. Router/Equipment
                    if (Convert.ToBoolean(item.RouterRequested))
                    {
                        listPimSearch.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                    ProductFamily = "ACCESS",
                                    ProductType = "EQUIPMENT",
                                    ProductGroup = "RENTAL",
                                    //AccessType = N/A 
                                    ProductDesc = "UCPE",
                                    ProductDetail1 = "DEVICE", //ACCESSORY
                                    ProductCode=item.RouterPartNumber
                                });
                    }
                }


                
            }

            var IpQty = listPimSearch.Where(s => s.IpQuantity > 0).FirstOrDefault<PimSearch>().IpQuantity;
            GraniteDefaultRateAndCost selGraniteCost = graniteDefaultRateAndCost.Where(r => r.IPBlock.Contains(string.Format(" - {0} IP Addresses", IpQty))).FirstOrDefault();

            return (listPimSearch, selGraniteCost);

        }
    }
}
