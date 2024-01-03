using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Net.Http;
using System.Net.Http.Headers;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using Microsoft.Extensions.Logging;
using Domain.Model;
using RestSharp;
using Newtonsoft.Json.Linq;
using System.Net.Http.Json;

namespace ServiceAvailabilityAPI.Handlers
{
    /// <summary>
    /// The EbondedCarrierHandlers class provides methods for generating OAuth 2.0 tokens for various APIs by making HTTP POST requests with the provided parameters.
    /// It contains three methods, each with a unique set of parameters for generating OAuth 2.0 tokens for different scenarios.
    /// </summary>
    /// <remarks>
    /// This class utilizes the ILogger interface for logging purposes and handles NullReferenceException and general Exception scenarios.
    /// </remarks>
    public class EbondedCarrierHandlers
    {
        /// <summary>
        /// Represents an instance of the ILogger interface used for logging.
        /// </summary>
        private ILogger _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="EbondedCarrierHandlers"/> class.
        /// </summary>
        /// <param name="loggerFactory">The factory used to create instances of the ILogger interface.</param>
        public EbondedCarrierHandlers(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<EbondedCarrierHandlers>();
        }

        /// <summary>
        /// Generates an OAuth 2.0 access token asynchronously by making an HTTP POST request to the specified token URL with the provided client ID, client secret, and grant type.
        /// </summary>
        /// <param name="tokenURL">The URL to the token endpoint.</param>
        /// <param name="clientID">The client ID provided by the OAuth 2.0 server.</param>
        /// <param name="clientSecret">The client secret provided by the OAuth 2.0 server.</param>
        /// <param name="scope">The scope of the access request. This is optional and can be an empty string.</param>
        /// <param name="grant">The grant type of the access request.</param>
        /// <returns>Returns the generated OAuth 2.0 token as a string. If an error occurs, an empty string is returned.</returns>
        /// <remarks>
        /// This method uses the HttpClient class to send a POST request to the token endpoint. The request includes the client ID, client secret, scope (if provided), and grant type.
        /// The response from the server is expected to be a JSON object that includes an access token. This token is extracted and returned by the method.
        /// If a NullReferenceException is caught, it is logged with a specific error code (3631490e-40e6-4dd6-a17e-a4944f7d5b09) and the method returns an empty string.
        /// If any other exception is caught, it is logged with a different error code (de68d10a-a3b3-41cc-b45f-dab1ce0d0d19) and the method also returns an empty string.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when the server's response does not include an access token.</exception>
        /// <exception cref="Exception">Thrown when an error occurs while sending the request or processing the response.</exception>
        public string GenerateOAuth2TokenAsync(string tokenURL, string clientID, string clientSecret, string scope, string grant)
        {
            string returnToken = string.Empty;
            try
            {
                using (var client = new HttpClient())
                {

                    var settings = new List<KeyValuePair<string, string>>();
                    settings.Add(new KeyValuePair<string, string>("client_id", clientID));
                    settings.Add(new KeyValuePair<string, string>("client_secret", clientSecret));
                    if (scope != "") settings.Add(new KeyValuePair<string, string>("scope", scope));
                    settings.Add(new KeyValuePair<string, string>("grant_type", grant));

                    HttpContent httpContent = new FormUrlEncodedContent(settings);

                    httpContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

                    var jsonResult = client.PostAsync(tokenURL, httpContent).Result.Content.ReadAsStringAsync().Result;

                    var token = JsonConvert.DeserializeObject<TokenResponse>(jsonResult);

                    //expiration = DateTime.Now.AddSeconds(Convert.ToInt32((token?.expires_in)));
                    returnToken = token?.Access_token;

                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (3631490e-40e6-4dd6-a17e-a4944f7d5b09) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (de68d10a-a3b3-41cc-b45f-dab1ce0d0d19) Exception: {ex.Message}");
            }
            return returnToken;
        }

        /// <summary>
        /// Generates an OAuth 2.0 token for the Spectrum API by making an HTTP POST request with the provided parameters.
        /// </summary>
        /// <param name="tokenURL">The URL to request the OAuth 2.0 token from.</param>
        /// <param name="clientID">The client ID for the API.</param>
        /// <param name="clientSecret">The client password for the API.</param>
        /// <param name="grant">The grant type for the API access.</param>
        /// <returns>Returns the generated OAuth 2.0 token as a string. If an exception occurs, an empty string is returned.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during token generation.</exception>
        /// <exception cref="Exception">Thrown when any other exception occurs during token generation.</exception>
        public string GenerateOAuth2TokenAsync(string tokenURL, string clientID, string clientSecret, string grant)
        {
            string returnToken = string.Empty;
            try
            {
                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                using (var client = new HttpClient())
                {           
               
                        var postData = new List<KeyValuePair<string, string>>();
                        postData.Add(new KeyValuePair<string, string>("client_id", clientID));
                        postData.Add(new KeyValuePair<string, string>("client_secret", clientSecret));
                        postData.Add(new KeyValuePair<string, string>("grant_type", grant));


                        HttpContent content = new FormUrlEncodedContent(postData);
                        content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

                        var jsonResult = client.PostAsync(tokenURL, content).Result.Content.ReadAsStringAsync().Result;

                          var token = JsonConvert.DeserializeObject<TokenResponse>(jsonResult);
         
                        //expiration = DateTime.Now.AddSeconds(Convert.ToInt32((token?.expires_in)));
                        returnToken = token?.Access_token;
                    
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (2a12e81d-74d3-45cd-92a4-90cf0846f4ae) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (3b915eab-6a0e-4a54-9344-5ea6f38255c0) Exception: {ex.Message}");
            }
            return returnToken;
        }

        /// <summary>
        /// Generates an OAuth 2.0 token for the specified client and scope using the provided token URL, client ID, client password, and grant type.
        /// </summary>
        /// <param name="tokenURL">The URL to request the OAuth 2.0 token from.</param>
        /// <param name="clientID">The client ID for the application requesting the token.</param>
        /// <param name="clientPassword">The client password for the application requesting the token.</param>
        /// <param name="scope">The scope of the requested token.</param>
        /// <param name="grant">The grant type for the token request.</param>
        /// <returns>A string containing the generated OAuth 2.0 token, or an empty string if an error occurs.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during token generation.</exception>
        /// <exception cref="Exception">Thrown when an unspecified error occurs during token generation.</exception>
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
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (5837232a-185e-4e36-b2da-49f3b9714a66) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (3a21da77-b558-44ff-9d4a-7cf86db84b1d) Exception: {ex.Message}");
            }
            return verizonToken;
        }

        /// <summary>
        /// Generate token using tokenUrl and clientid and clientSecret
        /// </summary>
        /// <param name="tokenURL"></param>
        /// <param name="clientID"></param>
        /// <param name="clientSecret"></param>
        /// <returns></returns>
        public async Task<string> GenerateTokenAsync(string tokenURL, string clientID, string clientSecret)
        {
            string returnToken = string.Empty;
            try
            {
                using (var client = new HttpClient())
                {
                    var request = new HttpRequestMessage(HttpMethod.Post, tokenURL);
                    //not worked-var content = new StringContent("{ email: "+ clientID +",password :" + clientSecret+ "}", null, "application/json");
                    //working var content = new StringContent("{\r\n   \"email\" : \"mnewa@granitenet.com\",\r\n   \"password\" : \"kqnNTMRZtNZp12£$\"\r\n}", null, "application/json");
                    //trying var content = new StringContent("{\r\n   \"email\" : \"+ +\",\r\n   \"password\" : \"kqnNTMRZtNZp12£$\"\r\n}", null, "application/json");

                   object body = new { email = clientID, password = clientSecret };
                    var bodyStr = JsonConvert.SerializeObject(body);
                    var content = new StringContent(bodyStr, null, "application/json");

                    request.Content = content;
                    
                    var response = await client.SendAsync(request);
                    response.EnsureSuccessStatusCode();
                    var result = await response.Content.ReadAsStringAsync();
                    var resultDeSerialize = JsonConvert.DeserializeObject(result);

                    

                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (3631490e-40e6-4dd6-a17e-a4944f7d5b09) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (de68d10a-a3b3-41cc-b45f-dab1ce0d0d19) Exception: {ex.Message}");
            }
            return returnToken;
        }
    }

    /// <summary>
    /// Serialize objects of different types to string.
    /// This method can be used for both localserviceporequest and localservicerequest serialization.
    /// </summary>
    public static class Serializer
    {
        /// <summary>
        /// Serialize objects of different types to string.
        /// This method can be used for both localserviceporequest and localservicerequest serialization.
        /// </summary>
        /// <param name="objInst">Object to seriatize.</param>
        /// <returns>XML formatted string.</returns>
        public static string SerializeToXmlString(object objInst)
        {

            using (TextWriter sw = new StringWriter())
            {
                using (var xw = XmlWriter.Create(sw, new XmlWriterSettings
                {
                    OmitXmlDeclaration = true,
                    ConformanceLevel = ConformanceLevel.Fragment
                }))
                {
                    xw.WriteString(""); //DO NOT remove this line.
                    (new XmlSerializer(objInst.GetType())).Serialize(xw, objInst);
                }

                return sw.ToString();
            }
        }

        /// <summary>
        /// Deserialize XML string to object.
        /// This method can be used for both order and preorder.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="xmlString">XML formatted string to serialize.</param>
        /// <returns>Domain Object.</returns>
        public static T DeserializeFromXmlString<T>(string xmlString)
        {
            return (T)DeserializeFromXmlString(xmlString, typeof(T));
        }

        /// <summary>
        /// Deserialize XML string to object.
        /// This method can be used for both order and preorder.
        /// </summary>
        /// <param name="xmlString">XML formatted string to serialize.</param>
        /// <param name="type">Type of resulting object.</param>
        /// <returns>Domain Object.</returns>
        private static object DeserializeFromXmlString(string xmlString, Type type)
        {
            using (TextReader reader = new StringReader(xmlString))
            {
                return (new XmlSerializer(type)).Deserialize(reader);
            }
        }

    }
}
