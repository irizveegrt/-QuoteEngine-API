//using Microsoft.AspNetCore.Mvc;
//using Newtonsoft.Json;
//using RestSharp;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Net.Http;
//using System.Threading.Tasks;
//using System.Text.Json;
//using Newtonsoft.Json.Linq;
//using StandardAddress.Model;
//using StandardAddressDataAccess;
//using System.Collections.ObjectModel;
//using StandardAddressDataAccess.Configuration;
//using Microsoft.Extensions.Logging;
//using StandardAddressAPI.Models;
//using Microsoft.Extensions.Options;

//namespace StandardAddressAPI.Controllers
//{
//    [Route("api/[controller]")]
//    [ApiController]
//    public class StandardAddressController : ControllerBase
//    {
//        private readonly ILogger<StandardAddressController> _logger;
//        private readonly StandardAddressRepository _repository;

//        private readonly ServerConfiguration _config;

//        private readonly 
//        static string _address = "http://localhost:60945/api/MelissaAddress";


//        public StandardAddressController(StandardAddressRepository repository,
//            IOptionsMonitor<ServerConfiguration> config, 
//            ILogger<StandardAddressController> logger)
//        {
//            _repository = repository;
//            _config = config.CurrentValue;
//            _logger = logger;
//        }

//        [HttpPost]
//        public async Task<object> Post([FromBody] RequestAddress requestAddress)
//        {
//            var client = new RestClient(_config.MelissaDataClientBaseUrl);
            
//            var request = new RestRequest()
//                .AddJsonBody(requestAddress);

//            var response = client.PostAsync<object>(request);
//            var result = response.Result;

//            JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());
           
//            var items = (resultObj["Records"]);
//            var lstResponse= items.ToObject<List<StandardAddressResponse>>();
           
//            //Write to database
//          //  var returned= await _repository.SaveResponse(lstResponse);

//            //write to RabbitMQ queue
             

//            return result;


//        }

//    }
//}
