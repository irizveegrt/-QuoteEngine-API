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

namespace ServiceAvailabilityAPI.Handlers
{
    public class EbondedCarrierHandlers
    {
        private  ILogger _logger;

        public EbondedCarrierHandlers(ILoggerFactory loggerFactory)
        {           
            _logger = loggerFactory.CreateLogger<EbondedCarrierHandlers>();
        }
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

    }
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
