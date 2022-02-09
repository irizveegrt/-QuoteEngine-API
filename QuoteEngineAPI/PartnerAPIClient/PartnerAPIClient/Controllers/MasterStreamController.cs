using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using PartnerAPIClient.Models;
using RestSharp.Authenticators;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace PartnerAPIClient.Controllers
{
    //[Route("api/[controller]")]
    [Route("MasterStreamClient")]
    [ApiController]
    public class MasterStreamController : ControllerBase
    {
        private readonly ServerConfiguration _config;
        private readonly ILogger<MasterStreamController> _logger;

        public MasterStreamController(IOptionsMonitor<ServerConfiguration> config,
            ILogger<MasterStreamController> logger)
        {
            _config = config.CurrentValue;
            _logger = logger;
        }
       
       
        // POST api/<MasterStreamController>
        [HttpPost]
        public string Post([FromBody] MSRequest msRequest)
        {
          
            var requestBodyJson = JsonConvert.SerializeObject(msRequest);

            var client = new RestClient(_config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };

            var request = new RestRequest("v2/rfqeasyquote",Method.Post);
            
            request.AddJsonBody(requestBodyJson);

            var response = client.ExecuteAsync(request);
           // var response = client.PostAsync<object>(request);

            var result = response.Result;
            //response.IsCompletedSuccessfully
            //Note: error: {"error":"Term must be an allowed value: 1, 1 & 2, 1 & 2 & 3, 1 & 2 & 3 & 5, 1 & 3, 2, 2 & 3, 3, 5"}

            JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());
           //RestSharp.ResponseStatus.
            return (resultObj["rfqId"]).ToString();
        }

        [HttpGet("{rqf_id}")]
        public object Get(string rfq_id)
        {
            var client = new RestClient(_config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };

            var request = new RestRequest("v2/quotedetailsplus/"+rfq_id, Method.Get);

            var response =  client.ExecuteAsync(request);

            var result = response.Result;
            JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());
            //result.ResponseStatus
            return resultObj; //rtn.Content;
        }
    }
}
