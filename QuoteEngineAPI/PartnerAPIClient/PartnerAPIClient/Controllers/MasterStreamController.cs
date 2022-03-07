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
        public IActionResult Post([FromBody] MSRequest msRequest)
        {
            try
            {
                var requestBodyJson = JsonConvert.SerializeObject(msRequest);

            var client = new RestClient(_config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token1, _config.tokenSecret1)
            };

            var request = new RestRequest("v2/rfqeasyquote",Method.Post);

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

            request.AddJsonBody(requestBodyJsonElement);

            var response = client.ExecuteAsync(request);
           
            var result = response.Result;
            //response.IsCompletedSuccessfully
           
                if (result.StatusCode == System.Net.HttpStatusCode.OK)
                {
                    //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.Content.ToString());
                    //string rfqId = ((Newtonsoft.Json.Linq.JValue)resultObj["rfqId"]).Value.ToString();
                    return Ok(result.Content);// Ok(rfqId);
                }
                else if(result.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    _logger.Log(LogLevel.Error, result.Content.ToString());
                    var _ret = new CreatedAtActionResult("createdobjectresult", "statuscodeobjects", "", new { message = result.Content.ToString(), messageType="404 Bad Request", currentDate = DateTime.Now });

                    // var _ret= ( new CreatedAtActionResult(new { messageType = "400 Bad Request", message=result.Content.ToString() , currentDate = DateTime.Now }) );
                    //return _ret;
                    return Ok(result.Content);
                }
                else
                {
                    _logger.Log(LogLevel.Error, result.Content.ToString());
                    var _ret = (new UnauthorizedObjectResult(new { messageType = result.StatusCode, message = result.Content.ToString(), currentDate = DateTime.Now }));
                    return _ret;
                }
               
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Error, ex.Message.ToString());
            }
           
            return BadRequest();
        }

        [HttpGet]////("{rfq_num}")]
        public object Get(string rfq_num)
        {
            var client = new RestClient(_config.MasterStreamAPIUrl)
            {
                Authenticator = new HttpBasicAuthenticator(_config.token2, _config.tokenSecret2)
            };

            var request = new RestRequest("v2/allquotedetailsplus/" + rfq_num, Method.Get);

            var response =  client.ExecuteAsync(request);

            var result = response.Result;
            //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());
            //return result;
            return result.Content; //rtn.Content;
        }
    }
}
