using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.Json;
using Newtonsoft.Json.Linq;
using StandardAddress.Model;
using StandardAddressDataAccess;
using System.Collections.ObjectModel;
using StandardAddressDataAccess.Configuration;
using Microsoft.Extensions.Logging;
using StandardAddressAPI.Models;
using Microsoft.Extensions.Options;
using System.Net;

namespace StandardAddressAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StandardAddressController : ControllerBase
    {
        private readonly ILogger<StandardAddressController> _logger;
        private readonly StandardAddressRepository _repository;

        private readonly ServerConfiguration _config;

      /* private readonly
        static string _address = "http://localhost:60945/api/MelissaAddress";
private readonly
        static string _addressm = "https://personator.melissadata.net/v3/WEB/ContactVerify/doContactVerify";
        //static string _proxyUrl = "https://qefwdproxysit.granitenet.com:6443";
      */

        public StandardAddressController(StandardAddressRepository repository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<StandardAddressController> logger)
        {
            _repository = repository;
            _config = config.CurrentValue;
            _logger = logger;
        }

        [HttpPost]
        [Route("CallViaProxy")]
        public async Task<object> CallViaProxy([FromBody] RequestTestAddress requestAddress)
        {
            MelisaDataRequest melissaDataRequest = new MelisaDataRequest();
            melissaDataRequest.TransmissionReference = string.IsNullOrEmpty(requestAddress.requestRefernce) ? "" : requestAddress.requestRefernce;
            melissaDataRequest.Records = requestAddress.Addresses.ToArray();
            var requestBodyJson = JsonConvert.SerializeObject(melissaDataRequest);

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

            var proxy = new WebProxy()
            {
                Address = new Uri(requestAddress.proxyUrl),
                BypassProxyOnLocal = false,
                //UseDefaultCredentials = true, // This uses: Credentials = CredentialCache.DefaultCredentials
                //*** These creds are given to the proxy server, not the web server ***
                // Credentials = CredentialCache.DefaultNetworkCredentials
                //Credentials = new NetworkCredential("proxyUserName", "proxyPassword")
            };

            var options = new RestClientOptions(requestAddress.melissaDataUrl)
            {
                Proxy = proxy, // <-- Right here.
                FollowRedirects = requestAddress.FollowRedirects,
                ThrowOnAnyError = requestAddress.ThrowOnAnyError,
                Timeout = Int32.Parse(requestAddress.Timeout)
            };
            var client = new RestClient(options);
            // var client = new RestClient(_config.MelissaDataClientBaseUrl);

            var request = new RestRequest()
               .AddJsonBody(requestBodyJsonElement);

            var response = client.PostAsync<object>(request);
            var result = response.Result;

            //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

            //var items = (resultObj["Records"]);
            //var lstResponse = items.ToObject<List<StandardAddressResponse>>();

            //Write to database
            //  var returned= await _repository.SaveResponse(lstResponse);

            //write to RabbitMQ queue


            return result;


        }

        [HttpPost]
        [Route("CallViaProxyRaw")]
        public async Task<object> CallViaProxyRaw([FromBody] RequestTestAddress requestAddress)
        {
            MelisaDataRequest melissaDataRequest = new MelisaDataRequest();
            melissaDataRequest.TransmissionReference = string.IsNullOrEmpty(requestAddress.requestRefernce) ? "" : requestAddress.requestRefernce;
            melissaDataRequest.Records = requestAddress.Addresses.ToArray();
            var requestBodyJson = JsonConvert.SerializeObject(melissaDataRequest);

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

            var options = new RestClientOptions(requestAddress.proxyUrl + requestAddress.pathForRawForwarding)
            {
                FollowRedirects = requestAddress.FollowRedirects,
                ThrowOnAnyError = requestAddress.ThrowOnAnyError,
                Timeout = Int32.Parse(requestAddress.Timeout)
            };
            var client = new RestClient(options);
            // var client = new RestClient(_config.MelissaDataClientBaseUrl);

            var request = new RestRequest()
               .AddJsonBody(requestBodyJsonElement);

            var response = client.PostAsync<object>(request);
            var result = response.Result;

            //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

            //var items = (resultObj["Records"]);
            //var lstResponse = items.ToObject<List<StandardAddressResponse>>();

            //Write to database
            //  var returned= await _repository.SaveResponse(lstResponse);

            //write to RabbitMQ queue


            return result;


        }
        [HttpPost]
        [Route("CallDirect")]
        public async Task<object> CallDirect([FromBody] RequestTestAddress requestAddress)
        {
            MelisaDataRequest melissaDataRequest = new MelisaDataRequest();
            melissaDataRequest.TransmissionReference = string.IsNullOrEmpty(requestAddress.requestRefernce) ? "" : requestAddress.requestRefernce;
            melissaDataRequest.Records = requestAddress.Addresses.ToArray();
            var requestBodyJson = JsonConvert.SerializeObject(melissaDataRequest);

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

            var client = new RestClient(requestAddress.melissaDataUrl);

            var request = new RestRequest()
                .AddJsonBody(requestBodyJsonElement);

            var result = await client.PostAsync<object>(request);


            //JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

            //var items = (resultObj["Records"]);
            //var lstResponse = items.ToObject<List<StandardAddressResponse>>();

            //Write to database
            //  var returned= await _repository.SaveResponse(lstResponse);

            //write to RabbitMQ queue


            return result;


        }

        [HttpPost]
        [Route("CallStandard")]
        public async Task<object> CallStandard([FromBody] RequestAddress requestAddress)
        {
            var client = new RestClient(_config.MelissaDataClientBaseUrl);

            MelisaDataRequest melissaDataRequest = new MelisaDataRequest();
            melissaDataRequest.TransmissionReference = string.IsNullOrEmpty(requestAddress.requestRefernce) ? "" : requestAddress.requestRefernce;
            melissaDataRequest.Records = requestAddress.Addresses.ToArray();
            var requestBodyJson = JsonConvert.SerializeObject(melissaDataRequest);

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;


            var request = new RestRequest()
                .AddJsonBody(requestBodyJsonElement);

            var response = client.PostAsync<object>(request);
            var result = response.Result;

            JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());

            var items = (resultObj["Records"]);
            var lstResponse = items.ToObject<List<StandardAddressResponse>>();

            //Write to database
            //  var returned= await _repository.SaveResponse(lstResponse);

            //write to RabbitMQ queue


            return result;


        }

    }
}
