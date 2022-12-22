using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI
{
    public static class PIMHandler
    {
        
        public static DateTime expiration { get; set; }
        public static string accesstoken { get; set; }

        public static string GetToken(string authUrl, string clientID, string clientSecret)
        {
            
            if (DateTime.Compare(DateTime.Now, expiration) >= 0)
            {
                using (var client = new HttpClient())
                {
                  
                    var postData = new List<KeyValuePair<string, string>>();
                    postData.Add(new KeyValuePair<string, string>("client_id",clientID));// "0oagv0welkXDtCzAM696"));
                    postData.Add(new KeyValuePair<string, string>("client_secret",clientSecret));// "936FJxL9flT7mGOCz9PIWKoGXPJ00E9JziDeW7wV"));
                    postData.Add(new KeyValuePair<string, string>("grant_type", "client_credentials"));

                    HttpContent httpContent = new FormUrlEncodedContent(postData);

                    httpContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

                    var jsonResult = client.PostAsync(authUrl, httpContent).Result.Content.ReadAsStringAsync().Result;
                    //client.PostAsync("https://granitedev.okta.com/oauth2/ausgv74ct9eOLlUYf696/v1/token", httpContent).Result.Content.ReadAsStringAsync().Result;

                    var token = JsonConvert.DeserializeObject<TokenResponse>(jsonResult);

                    expiration = DateTime.Now.AddSeconds(Convert.ToInt32((token?.expires_in)));
                    accesstoken = token?.Access_token;

                }
            }

            return accesstoken;


        }


    }

    record TokenResponse
    {
        public string Token_Type { get; init; }
        public string Access_token { get; init; }
        public string expires_in { get; set; }
        public string status { get; set; }
    }


}
