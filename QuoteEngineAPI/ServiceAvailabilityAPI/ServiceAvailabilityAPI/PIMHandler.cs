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

        public static string GetToken()
        {

            if (DateTime.Compare(DateTime.Now, expiration) >= 0)
            {
                using (var client = new HttpClient())
                {
                    var postData = new List<KeyValuePair<string, string>>();
                    postData.Add(new KeyValuePair<string, string>("client_id", "0oagv0welkXDtCzAM696"));
                    postData.Add(new KeyValuePair<string, string>("client_secret", "936FJxL9flT7mGOCz9PIWKoGXPJ00E9JziDeW7wV"));
                    postData.Add(new KeyValuePair<string, string>("grant_type", "client_credentials"));

                    HttpContent httpContent = new FormUrlEncodedContent(postData);

                    httpContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

                    var jsonResult = client.PostAsync("https://granitedev.okta.com/oauth2/ausgv74ct9eOLlUYf696/v1/token", httpContent).Result.Content.ReadAsStringAsync().Result;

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

    //public class PimRequest
    //{
    //    public PimSearch[] pimSearch = new PimSearch[] { new PimSearch() };
    //}
    //public class PimSearch
    //{
    //    public string CallerQueryId { get; set; }
    //    public string ProductFamily { get; set; }
    //    public string ProductType { get; set; }
    //    public string ProductGroup { get; set; }
    //    public string AccessType { get; set; }
    //    public string ProductDetail1 { get; set; }
    //    public string ProductDetail2 { get; set; }
    //    public string VendorName { get; set; }
    //    public string StateCode { get; set; }
    //    public string CostLevelTier { get; set; }
    //    public string ContractTerm { get; set; }
    //    public int DownloadSpeedInKbps { get; set; }
    //    public int UploadSpeedInKbps { get; set; }
    //}


    //public class PimResponse
    //{
    //    public object error { get; set; }
    //    public string status { get; set; }
    //    public DateTime timestamp { get; set; }
    //    public PimProduct[] data { get; set; }
    //}

    //public class PimProduct
    //{
    //    public int index { get; set; }
    //    public string currency { get; set; }
    //    public int pricingId { get; set; }
    //    public float price { get; set; }
    //    public object[] errors { get; set; }
    //    public bool hasErrors { get; set; }
    //    public string callerQueryId { get; set; }
    //    public string productFamily { get; set; }
    //    public string productType { get; set; }
    //    public string accessType { get; set; }
    //    public string productGroup { get; set; }
    //    public string productDesc { get; set; }
    //    public string productDetail1 { get; set; }
    //    public string productDetail2 { get; set; }
    //    public string productDetail3 { get; set; }
    //    public string vendorName { get; set; }
    //    public string stateCode { get; set; }
    //    public string productCode { get; set; }
    //    public string productAlias { get; set; }
    //    public string country { get; set; }
    //    public int ipQuantity { get; set; }
    //    public int downloadSpeedInKbps { get; set; }
    //    public int uploadSpeedInKbps { get; set; }
    //    public string contractTerm { get; set; }
    //    public string serviceLevelTier { get; set; }
    //    public string costLevelTier { get; set; }
    //    public string volumeTier { get; set; }
    //    public string market { get; set; }
    //    public string dataPlan { get; set; }
    //    public string rateGroup { get; set; }
    //    public string usageGroup { get; set; }
    //    public string Fixed { get; set; }


    //}

}
