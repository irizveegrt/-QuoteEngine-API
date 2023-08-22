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
using System.Text.RegularExpressions;

/* private readonly static string _address = "http://localhost:60945/api/MelissaAddress";
    private readonly static string _addressm = "https://personator.melissadata.net/v3/WEB/ContactVerify/doContactVerify";
    static string _proxyUrl = "https://qefwdproxysit.granitenet.com:6443";
*/

namespace StandardAddressAPI.Controllers
{
    /// <summary>
    /// The StandardAddressController class is a controller in the API that handles requests related to the  addresses standardization from Melissa Data.
    /// It uses the StandardAddressRepository to interact with the database and the ILogger interface for logging.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class StandardAddressController : ControllerBase
    {
        /// <summary>
        /// An instance of ILogger interface to enable logging in the StandardAddressController class.
        /// </summary>
        private readonly ILogger<StandardAddressController> _logger;

        /// <summary>
        /// An instance of the StandardAddressRepository class to interact with the database.
        /// </summary>
        private readonly StandardAddressRepository _repository;

        /// <summary>
        /// An instance of the ServerConfiguration class to access the server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Initializes a new instance of the StandardAddressController class.
        /// </summary>
        /// <param name="repository">An instance of the StandardAddressRepository class.</param>
        /// <param name="config">An instance of the IOptionsMonitor interface to monitor changes in the ServerConfiguration.</param>
        /// <param name="logger">An instance of the ILogger interface for logging.</param>
        public StandardAddressController(StandardAddressRepository repository,
            IOptionsMonitor<ServerConfiguration> config,
            ILogger<StandardAddressController> logger)
        {
            _repository = repository;
            _config = config.CurrentValue;
            _logger = logger;
        }

        /// <summary>
        /// This is an asynchronous method that makes a POST request to a specified proxy URL. It takes a RequestTestAddress object as input, converts it to a JSON object, and sends it to the proxy URL. The response from the proxy URL is then returned.
        /// </summary>
        /// <param name="requestAddress">This is an object of type RequestTestAddress. It contains the request reference and the addresses to be sent to the proxy URL.</param>
        /// <returns>
        /// This method returns an object that contains the response from the proxy URL.
        /// </returns>
        /// <remarks>
        /// This method uses the RestClient library to make the POST request. The RestClientOptions are set to follow redirects, throw on any error, and have a timeout of 15000 milliseconds. The request body is added as a JSON object to the RestRequest. The response from the proxy URL is awaited and the result is returned.
        /// </remarks>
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

            var options = new RestClientOptions(requestAddress.proxyUrl + "/v3/WEB/ContactVerify/doContactVerify")
            {
                FollowRedirects = true,
                ThrowOnAnyError = true,
                Timeout =15000
            };
            var client = new RestClient(options);

            var request = new RestRequest()
               .AddJsonBody(requestBodyJsonElement);

            var response = client.PostAsync<object>(request);
            var result = response.Result;

            return result;


        }

        /// <summary>
        /// This asynchronous method is used to make a direct call to a specified URL with a given request address.
        /// </summary>
        /// <param name="requestAddress">An instance of the RequestTestAddress class that contains the request reference and the addresses to be sent in the request.</param>
        /// <returns>
        /// This method returns a Task that represents the asynchronous operation. The Task's result is an object that contains the response from the direct call.
        /// </returns>
        /// <remarks>
        /// This method uses the POST HTTP method to send the request. The request body is serialized into JSON format before being sent. 
        /// The method also uses the RestClient and RestRequest classes from the RestSharp library to create and send the request.
        /// The response from the direct call is returned as an object.
        /// </remarks>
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

        /// <summary>
        /// This is an asynchronous method that makes a POST request to a specified endpoint with a given request body. The method takes a RequestAddress object as input, converts it into a JSON object, sends it to the endpoint, and returns the response.
        /// </summary>
        /// <param name="requestAddress">This is an object of type RequestAddress that contains the data to be sent in the request body.</param>
        /// <returns>Returns a Task that represents the asynchronous operation. The Task's result is an object that contains the response from the endpoint.</returns>
        /// <remarks>
        /// This method uses the RestClient class from the RestSharp library to make the HTTP request. It also uses the JsonConvert class from the Newtonsoft.Json library to convert the RequestAddress object into a JSON object.
        /// The method also deserializes the response into a JObject and extracts the "Records" property into a list of StandardAddressResponse objects.
        /// The method is decorated with the HttpPost attribute, indicating that it responds to HTTP POST requests. The Route attribute specifies the URL pattern for the endpoint.
        /// </remarks>
        [HttpPost]
        [Route("CallStandard")]
        public async Task<object> CallStandard([FromBody] RequestAddress requestAddress)
        {
            var client = new RestClient(_config.MelissaDataClientBaseUrl);

            MelisaDataRequest melissaDataRequest = new MelisaDataRequest();
            melissaDataRequest.TransmissionReference = string.IsNullOrEmpty(requestAddress.requestRefernce) ? "" : requestAddress.requestRefernce;
            var suitRegex = new Regex(@"\bsuit\b", RegexOptions.IgnoreCase);
            requestAddress.Addresses[0].AddressLine2 = suitRegex.Replace(requestAddress.Addresses[0].AddressLine2, " STE ");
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
