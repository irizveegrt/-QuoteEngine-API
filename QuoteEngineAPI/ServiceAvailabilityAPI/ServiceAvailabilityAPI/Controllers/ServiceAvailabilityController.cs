using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.SARepositories;
using RestSharp;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using Microsoft.Extensions.Options;
using Domain.Configuration;
using QE.Business.Entities;
using Domain.SAModel;
using System.Text.Json;
using Domain.Model;
using RestSharp.Authenticators;
using ServiceAvailabilityAPI.Services;

namespace ServiceAvailabilityAPI.Controllers
{
    [ApiController]
    [Route("ServiceAvailability")]
    public class ServiceAvailabilityController : ControllerBase
    {
        private readonly ILogger<ServiceAvailabilityController> _logger;
        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
        private readonly ServerConfiguration _config;
        private readonly DIAService _diaService;

        public ServiceAvailabilityController(ServiceAvailabilityRepository serviceAvailabilityRepository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<ServiceAvailabilityController> logger, DIAService diaService)
        {
            _config = config.CurrentValue;
            _logger = logger;
            _serviceAvailabilityRepository = serviceAvailabilityRepository;
            _diaService=diaService;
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
        [HttpPost]
        [Route("CallMSPOSTViaProxy")]
        public async Task<object> CallMSPOSTViaProxy([FromBody] RequestTestMSPOST requestTestMSPOST)
        {
            //var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            var options = new RestClientOptions(requestTestMSPOST.proxyUrl + "/api/rest")
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000
            };

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestTestMSPOST.jsonPayload);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;
            var client = new RestClient(options)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };
         
            var request = new RestRequest("v2/rfqeasyquote", Method.Post).AddJsonBody(requestBodyJsonElement);

            var responseMSPost = await client.ExecuteAsync(request);

            return responseMSPost.Content;

        }

        [HttpPost]
        [Route("CallMSGETViaProxy")]
        public async Task<object> CallMSGETViaProxy([FromBody] RequestTestMSGET requestTestMSGET)
        {
            //var requestGetCall = new RestRequest("v2/allquotedetailsplus/" + _rfqTrackNum, Method.Get);
            var options = new RestClientOptions(requestTestMSGET.proxyUrl + "/api/rest")
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout = 15000
            };

            var client = new RestClient(options)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };
            
            var request = new RestRequest("v2/allquotedetailsplus/" + requestTestMSGET.RFQNum, Method.Get);

            var response = await client.GetAsync<object>(request);

            return response;

        }

        [HttpGet("ServiceAvailabilityPimLookup/{partnerResponseId}")]
        public async Task<PimResponse> ServiceAvailabilityPimLookup(Int32 partnerResponseId)
        {
            _logger.LogInformation("get ServiceAvailability request - received", partnerResponseId);

            (int count, IEnumerable<dynamic> _searchList, List<GraniteDefaultRateAndCost> graniteDefaultRateAndCostList) = _serviceAvailabilityRepository.GetServiceabilityResponse(partnerResponseId).Result;

            (List<PimSearch> _pimSearchList, GraniteDefaultRateAndCost _graniteDefaultRateAndCost )= await _diaService.GetPIMSearchRecord_DIA(_searchList, graniteDefaultRateAndCostList);
            


            List<int> _quoteRequestLocationProductIDs = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();


            int RequestDbId = _serviceAvailabilityRepository.SaveInternalServiceRequestDB(_quoteRequestLocationProductIDs, Convert.ToInt32(InternalSourceType.PIM)).Result;


            var access_token = PIMHandler.GetToken(_config.PIMAPIConfig.PimAuthUrl,_config.PIMAPIConfig.PimClientID,_config.PIMAPIConfig.PimClientSecret);
           
            var _pimRequestBodyJson = JsonConvert.SerializeObject(_pimSearchList.ToArray());
            using JsonDocument _pimRequestJsonDoc = JsonDocument.Parse(_pimRequestBodyJson);
            JsonElement _pimRequestBodyJsonElement = _pimRequestJsonDoc.RootElement;


            var pimClient = new RestClient(_config.PIMAPIConfig.PimBaseUrl);// "https://pimapisit.granitenet.com/api/productprice/broadbandquery");
            var pimRequest = new RestRequest()
                .AddHeader("Authorization", "Bearer " + access_token)
                .AddHeader("Content-Type", "application/json")
                .AddJsonBody(_pimRequestBodyJsonElement);
            //var pimResponse =  pimClient.PostAsync<PimResponse>(pimRequest).Result;
            var pimResponse1 = pimClient.PostAsync(pimRequest);
            PimResponse pimResponse = JsonConvert.DeserializeObject<PimResponse>(pimResponse1.Result.Content);

            if (pimResponse.status == "success")// && pimResponse.data.Length>0)
            {

                int ResponseDbId = _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, pimResponse.data.ToList(), _graniteDefaultRateAndCost).Result;
            }
            else
            {
                int ResponseDbId = _serviceAvailabilityRepository.SaveInternalServiceResponseDB(RequestDbId, null,null, "Bad Request Error").Result;
            }

            return pimResponse;
            
        }

        

    }
}
