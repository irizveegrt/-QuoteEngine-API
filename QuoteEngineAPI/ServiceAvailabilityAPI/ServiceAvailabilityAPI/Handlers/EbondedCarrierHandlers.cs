using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Net.Http;
using System.Net.Http.Headers;


namespace ServiceAvailabilityAPI.Handlers
{
    public class EbondedCarrierHandlers
    {
        public string GenerateOAuth2TokenAsync(string tokenURL, string clientID, string clientSecret, string scope, string grant)
        {
            string verizonToken = string.Empty;
            try
            {
                using (var client = new HttpClient())
                {

                    var settings = new List<KeyValuePair<string, string>>();
                    settings.Add(new KeyValuePair<string, string>("client_id", clientID));
                    settings.Add(new KeyValuePair<string, string>("client_secret", clientSecret));
                    if (scope != "" ) settings.Add(new KeyValuePair<string, string>("scope", scope));
                    settings.Add(new KeyValuePair<string, string>("grant_type", grant));

                    HttpContent httpContent = new FormUrlEncodedContent(settings);

                    httpContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

                    var jsonResult = client.PostAsync(tokenURL, httpContent).Result.Content.ReadAsStringAsync().Result;           

                    var token = JsonConvert.DeserializeObject<TokenResponse>(jsonResult);

                    //expiration = DateTime.Now.AddSeconds(Convert.ToInt32((token?.expires_in)));
                    verizonToken = token?.Access_token;

                }
            }
            catch (Exception ex)
            {
               
            }
            return verizonToken;
        }
        public string GenerateOAuth2TokenAsync(string tokenURL, string clientID, string clientSecret, string grant)
        {
            string returnToken = string.Empty;
            try
            {
                using (var client = new HttpClient())
                {

                    var settings = new List<KeyValuePair<string, string>>();                   
                    settings.Add(new KeyValuePair<string, string>("client_id", clientID));
                    settings.Add(new KeyValuePair<string, string>("client_secret", clientSecret));
                    //var header = new List<KeyValuePair<string, string>>();
                    //header.Add(new KeyValuePair<string, string>("grant_type", grant));

                    client.DefaultRequestHeaders.Accept.Clear();
                    var httpRequestMessage = new HttpRequestMessage
                    {
                        Method = HttpMethod.Post,
                        RequestUri = new Uri(tokenURL),
                        Headers = {
                            { "grant_type", grant }
                        },
                        Content = new StringContent(JsonConvert.SerializeObject(settings, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }), Encoding.UTF8, "application/x-www-form-urlencoded")
                    };
                  
                    httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

                    //ServicePointManager.Expect100Continue = true;
                    //ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    var responseAtt = client.SendAsync(httpRequestMessage).Result.Content.ReadAsStringAsync().Result;

                    var token = JsonConvert.DeserializeObject<TokenResponse>(responseAtt);

                    //expiration = DateTime.Now.AddSeconds(Convert.ToInt32((token?.expires_in)));
                    returnToken = token?.Access_token;

                }
            }
            catch (Exception ex)
            {

            }
            return returnToken;
        }
        public string GenerateOAuth2TokenSpectrum(string tokenURL, string clientID, string clientPassword, string scope, string grant)
        {
            string verizonToken = string.Empty;
            try
            {
                using (var client = new HttpClient())
                {

                    var settings = new List<KeyValuePair<string, string>>();
                    settings.Add(new KeyValuePair<string, string>("client_id", clientID));
                    settings.Add(new KeyValuePair<string, string>("client_password", clientPassword));
                    settings.Add(new KeyValuePair<string, string>("scope", scope));
                    settings.Add(new KeyValuePair<string, string>("grant_type", grant));

                    HttpContent httpContent = new FormUrlEncodedContent(settings);

                    httpContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

                    var jsonResult = client.PostAsync(tokenURL, httpContent).Result.Content.ReadAsStringAsync().Result;

                    var token = JsonConvert.DeserializeObject<TokenResponse>(jsonResult);

                    //expiration = DateTime.Now.AddSeconds(Convert.ToInt32((token?.expires_in)));
                    verizonToken = token?.Access_token;

                }
            }
            catch (Exception ex)
            {

            }
            return verizonToken;
        }

    }
}
