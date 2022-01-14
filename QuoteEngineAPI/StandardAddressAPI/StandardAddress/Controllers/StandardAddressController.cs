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
// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace StandardAddressAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StandardAddressController : ControllerBase
    {
        static string _address = "http://localhost:60945/api/MelissaAddress";
        
        // POST api/<StandardAddressController>
        [HttpPost]
        public async Task<object> Post([FromBody] RequestAddress requestAddress)
        {
            var client = new RestClient(_address);

            var request = new RestRequest()
                .AddJsonBody(requestAddress);

            var response = client.PostAsync<object>(request);
            var result = response.Result;

            JObject resultObj = JsonConvert.DeserializeObject<JObject>(result.ToString());
           
            var items = (resultObj["Records"]);
            var lstResponse= items.ToObject<List<StandardAddressResponse>>();
           
            //Write to database
            //StandardAddressRepository repository=new StandardAddressRepository();
            var returned= await repository.SaveResponse(lstResponse);

            //write to RabbitMQ queue



            return result;


        }

    }
}
