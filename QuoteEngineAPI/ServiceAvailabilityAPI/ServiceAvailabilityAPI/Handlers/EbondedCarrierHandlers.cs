using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System.Net.Http;
using Domain.Configuration;


namespace ServiceAvailabilityAPI.Handlers
{
    public class EbondedCarrierHandlers
    {
        public async Task<string> GenerateVerizonOAuth2TokenAsync(ServerConfiguration.VerizonAPI verizonConfig)
        {
            string verizonToken = string.Empty;
            try
            {
                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                var client = new HttpClient()
                {
                    BaseAddress = new Uri(verizonConfig.TokenUrl)
                };
                var verizonRequest = new HttpRequestMessage
                {
                    Method = HttpMethod.Post,
                    Headers =
                        {
                            {  "ClientID", verizonConfig.ClientId},
                            {  "ClientSecret", verizonConfig.ClientSecret }                       
                        }                   
                };

                var verizonSettings = new Dictionary<string, string>();
                verizonSettings.Add("scope", verizonConfig.Scope);
                verizonSettings.Add("grant_type", verizonConfig.GrantType);


                HttpResponseMessage response = await client.PostAsync(string.Empty, new FormUrlEncodedContent(verizonSettings), default).ConfigureAwait(false);

                if (response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);                   
                }
                else
                {
                   
                }
                // var responseToken = client.RequestAsync(verizonSettings).Results;
                //verizonToken = JObject.Parse(responseToken);
            }
            catch (Exception ex)
            {
               
            }
            return verizonToken;
        }


    }
}
