using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.SARepositories;
using Core;
using RestSharp;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using Microsoft.Extensions.Options;
using Domain.Configuration;
using QE.Business.Entities;
using Domain.SAModel;
using System.Text.Json;

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("ServiceAvailability")]
    public class ServiceAvailabilityController : ControllerBase
    {
        private readonly ILogger<ServiceAvailabilityController> _logger;
        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
        private readonly ServerConfiguration _config;


        public ServiceAvailabilityController(ServiceAvailabilityRepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityController> logger)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
        }

        //[HttpPost]
        //public Int32 ServiceAvailability(ServiceAvailabilityRequest request)
        //{
        //    _logger.LogInformation("request received", request);
        //    var qId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(request).Result;


        //    //CALL Master stream.
        //    var client = new RestClient(_config.PartnerAPILinkUrl);
        //    MSRequest requestMS = new MSRequest();
        //    var partnerRequest = new RestRequest()
        //        .AddJsonBody(requestMS);

        //    var response = client.PostAsync<object>(partnerRequest);
        //    var result = response.Result;

        //    var rfqId = result.ToString();
        //    //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

        //    //var items = (resultObj["Records"]);
        //    //var lstResponse = items.ToObject<List<StandardAddressResponse>>();

        //    //Write to database
        //    // var returned = await _serviceAvailabilityRepository.SaveResponse(lstResponse);

        //    //write to RabbitMQ queue


        //    //return result;

        //    return qId;
        //}

        //[HttpGet("{ServiceAvailabilityRfqNum}/status")]
        //public String ServiceAvailability_RFQStatus(Int32 ServiceAvailabilityRfqNum)
        //{
        //    _logger.LogInformation("status request - received", ServiceAvailabilityRfqNum);
        //    int returnPartnerResponseId = -99;

        //    string _rfqTrackNum = ServiceAvailabilityRfqNum.ToString();  // "0884409850";// "18051481461";


        //    var client = new RestClient(_config.PartnerAPILinkUrl);// + "?rfq_num=" + _rfqTrackNum);
        //    var partnerGetRequest = new RestRequest()
        //            .AddParameter("rfq_num", _rfqTrackNum.ToString());


        //    var responseGet = client.ExecuteAsync(partnerGetRequest);


        //    var resultGet = responseGet.Result;

        //    string strContent = resultGet.Content.Replace("\\\"class", "\\\"_class");

        //    dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strContent);
        //    if (strContent.Contains("error"))
        //    {
        //        JObject obj = JObject.Parse(dobj);

        //        var _error = (string)obj["error"];
        //        return "Response Error , ResponseID: " + _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(-1, null, _error).Result;
        //    }
        //    else
        //    {
        //        Rootobject rootobject = JsonConvert.DeserializeObject<Rootobject>(dobj);
        //        //3 Save Response
        //        if (rootobject.rfqStatus == "Completed")
        //            return "Response Completed Status, ResponseID" + _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(-1, rootobject).Result;
        //    }


        //    return returnPartnerResponseId.ToString();
        //}

        [HttpGet("ServiceAvailabilityPimLookup/{partnerResponseId}")]
        public  PimResponse ServiceAvailabilityPimLookup(Int32 partnerResponseId)
        {
            _logger.LogInformation("get ServiceAvailability request - received", partnerResponseId);

            // (int count, List<PimSearch> _searchList) = _serviceAvailabilityRepository.GetServiceabilityResponse_inline(partnerResponseId).Result;


            //List<int> _quoteRequestLocationProductIDs = _searchList.Select(i => int.Parse(i.CallerQueryId)).ToList();
            (int count, IEnumerable<dynamic> _searchList) = _serviceAvailabilityRepository.GetServiceabilityResponse(partnerResponseId).Result;
            List<PimSearch> _pimSearchList = GetPIMSearchRecord_DIA1(_searchList);

            List<int> _quoteRequestLocationProductIDs = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();


            int RequestDbId = _serviceAvailabilityRepository.SaveInternalServiceRequestDB(_quoteRequestLocationProductIDs, Convert.ToInt32(SourceType.PIM)).Result;


            var access_token = PIMHandler.GetToken(_config.PimAuthUrl,_config.PimClientID,_config.PimClientSecret);
           
            var _pimRequestBodyJson = JsonConvert.SerializeObject(_searchList.ToArray());
            using JsonDocument _pimRequestJsonDoc = JsonDocument.Parse(_pimRequestBodyJson);
            JsonElement _pimRequestBodyJsonElement = _pimRequestJsonDoc.RootElement;


            var pimClient = new RestClient(_config.PimBaseUrl);// "https://pimapisit.granitenet.com/api/productprice/broadbandquery");
            var pimRequest = new RestRequest()
                .AddHeader("Authorization", "Bearer " + access_token)
                .AddHeader("Content-Type", "application/json")
                .AddJsonBody(_pimRequestBodyJsonElement);
            var pimResponse =  pimClient.PostAsync<PimResponse>(pimRequest).Result;
            //var pimResponse1 = pimClient.PostAsync(pimRequest);
            //PimResponse pimResponse = JsonConvert.DeserializeObject<PimResponse>(pimResponse1.Result.Content);

            if (pimResponse.status == "success")// && pimResponse.data.Length>0)
            {
                int ResponseDbId = _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, pimResponse.data.ToList()).Result;
            }
            else
            {
                int ResponseDbId = _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, null, "Bad Request Error").Result;
            }

            return pimResponse;
            
        }

        public List<PimSearch> GetPIMSearchRecord_DIA1(IEnumerable<dynamic> _searchList)
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();
            int countMrc = 0;
            foreach (var item in _searchList)
            {
                //string _statecode = string.IsNullOrEmpty(item.State) ? string.Empty : item.State;
                //_statecode = item.GraniteProductDescription.ToString().Equals("DIA") ? null : _statecode;

                //Product descp= "DIA" : 
                if (item.AmountType == "NRC")  //NRC Installation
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
                else if (item.AmountType == "MRC")
                {
                    //1.Circuit
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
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
                    if (item.A3IpQuantity > 1)
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                ProductFamily = "ACCESS",
                                ProductType = "FEATURE",
                                ProductGroup = "LAYER 3",
                                //AccessType = null 
                                ProductDetail1 = "STATIC",
                                ProductDetail2 = "IP BLOCK",
                                ProductAlias = "WAN",
                                VendorName = item.GraniteVendor,
                                ContractTerm = string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                                IpQuantity = item.A3IpQuantity,
                                //productcodedesctiption= /24 - 256 IP Addresses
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
                                    //AccessType = item.GraniteAccessType,
                                    ProductDesc = "UCPE",
                                    ProductDetail1 = "DEVICE", //ACCESSORY




                                });
                    }
                }



            }

            return listPimSearch;
        }

    }
}
