//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Extensions.Logging;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Threading.Tasks;
//using Domain.SARepositories;
//using Core;
//using RestSharp;
//using Newtonsoft.Json.Linq;
//using Newtonsoft.Json;
//using Microsoft.Extensions.Options;
//using Domain.Configuration;
//using QE.Business.Entities;
//using Domain.SAModel;

//namespace ServiceAvailabilityAPI.Controllers
//{
//    [ApiController]
//    [Route("ServiceAvailability")]
//    public class ServiceAvailabilityController : ControllerBase
//    {
//        private readonly ILogger<ServiceAvailabilityController> _logger;
//        private readonly ServiceAvailabilityRepository _serviceAvailabilityRepository;
//        private readonly ServerConfiguration _config;


//        public ServiceAvailabilityController(ServiceAvailabilityRepository serviceAvailabilityRepository,
//            IOptionsMonitor<ServerConfiguration> config,
//            ILogger<ServiceAvailabilityController> logger)
//        {
//            _config = config.CurrentValue;
//            _logger = logger;
//            _serviceAvailabilityRepository = serviceAvailabilityRepository;
//        }

//        [HttpPost]
//        public Int32 ServiceAvailability(ServiceAvailabilityRequest request)
//        {
//            _logger.LogInformation("request received", request);
//            var qId = _serviceAvailabilityRepository.SaveServiceAvailabilityRequest(request).Result;


//            //CALL Master stream.
//            var client = new RestClient(_config.PartnerAPILinkUrl);
//            MSRequest requestMS = new MSRequest();
//            var partnerRequest = new RestRequest()
//                .AddJsonBody(requestMS);

//            var response = client.PostAsync<object>(partnerRequest);
//            var result = response.Result;

//            var rfqId = result.ToString();
//            //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

//            //var items = (resultObj["Records"]);
//            //var lstResponse = items.ToObject<List<StandardAddressResponse>>();

//            //Write to database
//            // var returned = await _serviceAvailabilityRepository.SaveResponse(lstResponse);

//            //write to RabbitMQ queue


//            //return result;

//            return qId;
//        }


//        //  1. Add a new controller for method
//        //  2. add a new model for network intelligence request
//        //      I don't know input  - build a type with QuoteRequestID, Address info (street, city, state, zip, etc) - new type "BroadBandRequest"
//        //    first thing - in controller is we save this requeset into DB - > as a new request -
//        //    two sprocs - one to get location data - one to get product data from a quotelocationproductid - >
//        //    then build up request to network intelligence using data (get location data from db)
//        //    call network intelligence 
//        //    get response from network intelligence - save it to database
//        //    return data to API/Query.
        

//        [HttpGet("{ServiceAvailabilityRfqNum}/status")]
//        public String ServiceAvailability_RFQStatus(Int32 ServiceAvailabilityRfqNum)
//        {
//            _logger.LogInformation("status request - received", ServiceAvailabilityRfqNum);
//            int returnPartnerResponseId = -99;

//            string _rfqTrackNum = ServiceAvailabilityRfqNum.ToString();  // "0884409850";// "18051481461";


//            var client = new RestClient(_config.PartnerAPILinkUrl);// + "?rfq_num=" + _rfqTrackNum);
//            var partnerGetRequest = new RestRequest()
//                    .AddParameter("rfq_num", _rfqTrackNum.ToString());


//            var responseGet = client.ExecuteAsync(partnerGetRequest);


//            var resultGet = responseGet.Result;

//            string strContent = resultGet.Content.Replace("\\\"class", "\\\"_class");

//            dynamic dobj = JsonConvert.DeserializeObject<dynamic>(strContent);
//            if (strContent.Contains("error"))
//            {
//                JObject obj = JObject.Parse(dobj);

//                var _error = (string)obj["error"];
//                return "Response Error , ResponseID: " + _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(-1, null, _error).Result;
//            }
//            else
//            {
//                Rootobject rootobject = JsonConvert.DeserializeObject<Rootobject>(dobj);
//                //3 Save Response
//                if (rootobject.rfqStatus == "Completed")
//                    return "Response Completed Status, ResponseID" + _serviceAvailabilityRepository.SaveAllQuoteDetailsPlusResponse(-1, rootobject).Result;
//            }


//            return returnPartnerResponseId.ToString();
//        }

//        [HttpGet("{ServiceAvailabilityId}")]
//        public ServiceAvailabilityResponse ServiceAvailabilityResponse(Int32 ServiceAvailabilityId)
//        {
//            _logger.LogInformation("get ServiceAvailability request - received", ServiceAvailabilityId);
//            return new ServiceAvailabilityResponse();
//        }
//    }
//}
