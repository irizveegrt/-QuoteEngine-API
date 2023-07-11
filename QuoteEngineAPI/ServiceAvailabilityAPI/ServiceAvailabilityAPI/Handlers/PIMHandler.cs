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
    /// <summary>
    /// PIMHandler is a static class responsible for handling access tokens and their expiration times.
    /// </summary>
    public static class PIMHandler
    {
        /// <summary>
        /// Gets or sets the expiration date and time of the access token.
        /// </summary>
        /// <value>
        /// The expiration date and time of the access token.
        /// </value>
        public static DateTime expiration { get; set; }

        /// <summary>
        /// Gets or sets the access token.
        /// </summary>
        /// <value>
        /// The access token.
        /// </value>
        public static string accesstoken { get; set; }

        /// <summary>
        /// Retrieves an access token from the specified authentication URL using the provided client ID and client secret.
        /// </summary>
        /// <param name="authUrl">The authentication URL to request the access token from.</param>
        /// <param name="clientID">The client ID to be used for authentication.</param>
        /// <param name="clientSecret">The client secret to be used for authentication.</param>
        /// <returns>Returns the access token as a string.</returns>
        /// <remarks>
        /// This method checks if the current access token is expired. If it is expired, it sends a POST request to the authentication URL
        /// with the client ID, client secret, and grant type as form data. The response is then deserialized into a TokenResponse object,
        /// and the access token and expiration time are updated accordingly.
        /// </remarks>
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
