using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;


// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace MelissaDataClient.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MelissaAddressController : ControllerBase
    {
        static string _address = "https://personator.melissadata.net/v3/WEB/ContactVerify/doContactVerify";


       // POST api/<MelissaAddressController> WORKING
        [HttpPost]
        public object Post([FromBody] RequestAddress requestAddress)
        {
            MelisaDataRequest melissaDataRequest = new MelisaDataRequest();
            melissaDataRequest.TransmissionReference = string.IsNullOrEmpty(requestAddress.requestRefernce) ? "": requestAddress.requestRefernce;
            melissaDataRequest.Records = requestAddress.addresses;

            var requestBodyJson = JsonConvert.SerializeObject(melissaDataRequest);

            using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
            JsonElement requestBodyJsonElement = requestJsonDoc.RootElement;

            var client = new RestClient(_address);
            var request = new RestRequest();
            request.AddJsonBody(requestBodyJsonElement);

            var response = client.PostAsync<object>(request);
            var result = response.Result;

            return result;

        }



        //// POST api/<MelissaAddressController>
        //[HttpPost]
        //public string Post2([FromBody] object value)
        //{


        //    System.Text.Json.JsonElement jsonElement = (System.Text.Json.JsonElement)value;
        //    new System.Text.Json.JsonElement().;


        //    var client = new RestClient(_address);

        //    //var newmainJson= mainJson.ToString().Replace("\\r\\n", "");
        //    // var stringmainJson = mainJson.ToString();


        //    var request = new RestRequest()
        //       .AddJsonBody(value, "application/json");


        //    var response = client.PostAsync<object>(request);
        //    var result = response.Result;

        //    return result.ToString();

        //}

    }
}
