using AutoMapper;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using QE.Business.Entities;
using DomainQE.Configuration;
using System;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.Extensions.Options;
using System.Text;
using System.Collections.Generic;
using RestSharp;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text.Json;

namespace QuoteEngineAPI.Service
{
    public class QuoteAutoResponseService
    {
        private readonly ILogger<QuoteAutoResponseService> _logger;
        private readonly QuoteRepository _quoteRepository;
        private readonly ServerConfiguration _config;
        private string _environment;
        private bool _isSIT = false;
        private bool _useCustomEnv = false;
        private string Env_BaseUrl = "";
        private string Env_Username = "";
        private string Env_Password = "";
        private string Env_ClientID = "";
        private string Env_ClientSecret = "";








        public QuoteAutoResponseService(ILogger<QuoteAutoResponseService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository)
        {
            _logger = logger; 
            _config = config.CurrentValue; 
            _quoteRepository = quoteRepository;
            _isSIT = _config?.AddressUrl == "https://qeadsvsit.granitenet.com";
            _useCustomEnv = false;
        }


        public async Task<string> CheckAndSendQuoteResponse(int quoteId)
        {
            
                var quoteDbContext = _quoteRepository.GetQuoteService(quoteId).Result.ToList();
                bool IsAllPimCallDone = quoteDbContext.All(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.CompletedPIM.ToString());

                bool IsAnyPending =
                    (
                    quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.Initiated.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.AddressStdPending.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.AddressStdSuccess.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingRFQ.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingGetQuoteDetails.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.ProductandPricingPending.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingNetworkIntelligence.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingBuildingSilver.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.NoProviderMappingFound.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingDirectCarrier.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.FootprintFailed.ToString()) //ebonded carriers
                //    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.NotGridEligibleLocation.ToString()) //GRID response
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.EbondedCarrierFailed.ToString())
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.PendingNPANXX.ToString()) //POTS
                    || quoteDbContext.Any(lp => lp.product.QuoteLocationProductStatus == QuoteDetailStatus.SaveInternalPOTSResponse.ToString())
                    );


            if (IsAllPimCallDone || IsAnyPending == false)
            {
                 bool isAdded = QuoteEngineAPI.Service.tempQuote.AddQuote(quoteId);
                if (isAdded) //Queue Replicate Issue: If newlyAdded then only send to A3: This is to send Only one time
                    try
                    {
                        if (IsAllPimCallDone)
                            await _quoteRepository.UpdateQuoteStatus(quoteId, QuoteLevelStatus.CompletedPricing.ToString());
                        else
                        {
                            #region Considering VOC NOT to count for ManualReview and Mark it as CompletedPricing (clean)
                            quoteDbContext.RemoveAll(lp => lp.product.ProductType == "VOC");
                            if (quoteDbContext.Count() == 0)
                            {
                                await _quoteRepository.UpdateQuoteStatus(quoteId, QuoteLevelStatus.CompletedPricing.ToString());
                            }
                            #endregion
                            else
                                await _quoteRepository.UpdateQuoteStatus(quoteId, QuoteLevelStatus.ManualReviewNeeded.ToString());
                        }

                        #region Auto Push to A3
                        try {
                            if (_isSIT)  // if SIT env
                            {
                                //get environment
                                var quoteRequest = await _quoteRepository.GetQuoteRequest(quoteId.ToString());
                                if(quoteRequest != null) { 
                                    _environment = quoteRequest.Environment;
                                    if (!string.IsNullOrEmpty(_environment))
                                    {
                                        if (_environment.Contains("vishnu"))
                                        {
                                            _useCustomEnv = true;
                                        }
                                        //if (_config.Env1_BaseUrl.StartsWith(_environment))
                                        //{
                                        //    _logger.LogInformation("QE- A3 Data Submission to use dyn env quoteId:{0} env:{1} ", quoteId, _environment);
                                        //    _useCustomEnv = true;
                                        //    Env_BaseUrl = _config.Env1_BaseUrl;
                                        //    Env_ClientID = _config.Env1_ClientID;
                                        //    Env_ClientSecret = _config.Env1_ClientSecret;
                                        //    Env_Username = _config.Env1_Username;
                                        //    Env_Password = _config.Env1_Password;
                                        //}
                                        //else if (_config.Env2_BaseUrl.StartsWith(_environment))
                                        //{
                                        //    _logger.LogInformation("QE- A3 Data Submission to use dyn env quoteId:{0} env:{1} ", quoteId, _environment);

                                        //    _useCustomEnv = true;
                                        //    Env_BaseUrl = _config.Env2_BaseUrl;
                                        //    Env_ClientID = _config.Env2_ClientID;
                                        //    Env_ClientSecret = _config.Env2_ClientSecret;
                                        //    Env_Username = _config.Env2_Username;
                                        //    Env_Password = _config.Env2_Password;
                                        //}
                                        //else if (_config.Env3_BaseUrl.StartsWith(_environment))
                                        //{
                                        //    _logger.LogInformation("QE- A3 Data Submission to use dyn env quoteId:{0} env:{1} ", quoteId, _environment);

                                        //    _useCustomEnv = true;
                                        //    Env_BaseUrl = _config.Env3_BaseUrl;
                                        //    Env_ClientID = _config.Env3_ClientID;
                                        //    Env_ClientSecret = _config.Env3_ClientSecret;
                                        //    Env_Username = _config.Env3_Username;
                                        //    Env_Password = _config.Env3_Password;
                                        //}
                                        else
                                        {
                                            _logger.LogInformation("QE- A3 Data Submission invalid env  quoteId:{0} env:{1} ", quoteId, _environment);

                                            _useCustomEnv = false;
                                        }
                                    }
                                }
                                else
                                {
                                    _logger.LogInformation("QE- A3 Data Submission invalid quote Request lookup quoteId:{0} ", quoteId);

                                    _useCustomEnv = false;
                                }
                            }
                        }
                        catch(Exception ex)
                        {
                            _logger.LogInformation("QE- A3 Data Submission Error trying to use dyn env quoteId:{0} error:{1} stack:{2} ", quoteId,ex.Message, ex.StackTrace);
                        }
                    var result = await GetQuoteA3Response(quoteId);
                    if (result != null)
                    {
                        await _quoteRepository.UpdateQuoteStatus(quoteId, QuoteLevelStatus.SentToA3.ToString());
                        return "SentToA3";
                    }
                    else
                        return "SendingtoA3Error";
                    #endregion
                }
                catch (Exception)
                {
                    return "ReadyButError";
                }

            }
            return "NotReadyYet";
        }
        public async Task<object> GetQuoteA3Response(int quoteId)
        {
            _logger.LogInformation("QE- A3 Data Submission Requested quoteId:{0} ", quoteId);

            try
            {
                var result = await _quoteRepository.GetQuoteOutput(quoteId);//.Result;
                if (result != null)
                {
                  
                    List<string> contentReturned = new();
                    List<A3Request> a3RequestBatch = BuildQuoteResponseList(result);

                    var access_token = GetA3Token();

                    if (!string.IsNullOrEmpty(access_token))
                    {
                        foreach (A3Request a3Request in a3RequestBatch)
                        {
                            if (_isSIT && _useCustomEnv)
                            {
                                // hardcode to vishnu's config till we can find root cause environmental issues
                                var baseUrl = "https://granitenet--vishnubox.sandbox.my.salesforce.com/";
                                _logger.LogInformation("QE- A3 Data Submission using dyn env quoteId:{0} env:{1} baseUrl:{2}", quoteId, baseUrl, baseUrl);

                                var _a3RequestJson = JsonConvert.SerializeObject(a3Request);
                                _logger.LogInformation("QE- A3 Data Submission payload:{0} ", _a3RequestJson);
                                using JsonDocument _a3RequestJsonDoc = JsonDocument.Parse(_a3RequestJson);
                                JsonElement _a3RequestBodyJsonElement = _a3RequestJsonDoc.RootElement;

                                var client = new RestClient(baseUrl);
                                var a3RestRequest = new RestRequest(_config.ServiceRoute, Method.Post)
                                    .AddHeader("Authorization", "Bearer " + access_token)
                                    .AddHeader("Content-Type", "application/json")
                                    .AddHeader("Origin", _config.SFOrigin == null ? " " : _config.SFOrigin)
                                    .AddJsonBody(_a3RequestBodyJsonElement);
                                _logger.LogInformation("QE- A3 Data Submission calling: base:{0} service:{1} ", baseUrl, _config.ServiceRoute);
                                //var a3Response = await client.PostAsync<dynamic>(a3RestRequest);
                                var a3Response = await client.PostAsync(a3RestRequest);

                                var a3tmp = JsonConvert.DeserializeObject<dynamic>(a3Response.Content);
                                _logger.LogInformation("A3 Response Content: {0}", a3Response.Content.ToString());

                                contentReturned.Add(a3Response.Content);
                            }
                            else
                            {
                                var _a3RequestJson = JsonConvert.SerializeObject(a3Request);
                                _logger.LogInformation("QE- A3 Data Submission payload:{0} ", _a3RequestJson);
                                using JsonDocument _a3RequestJsonDoc = JsonDocument.Parse(_a3RequestJson);
                                JsonElement _a3RequestBodyJsonElement = _a3RequestJsonDoc.RootElement;

                                var client = new RestClient(_config.BaseUrl);
                                var a3RestRequest = new RestRequest(_config.ServiceRoute, Method.Post)
                                    .AddHeader("Authorization", "Bearer " + access_token)
                                    .AddHeader("Content-Type", "application/json")
                                    .AddHeader("Origin", _config.SFOrigin == null ? " " : _config.SFOrigin)
                                    .AddJsonBody(_a3RequestBodyJsonElement);
                                _logger.LogInformation("QE- A3 Data Submission calling: base:{0} service:{1} ", _config.BaseUrl, _config.ServiceRoute);
                                //var a3Response = await client.PostAsync<dynamic>(a3RestRequest);
                                var a3Response = await client.PostAsync(a3RestRequest);

                                var a3tmp = JsonConvert.DeserializeObject<dynamic>(a3Response.Content);
                                _logger.LogInformation("A3 Response Content: {0}", a3Response.Content.ToString());

                                contentReturned.Add(a3Response.Content);
                            }
                        }
                        return contentReturned.Count>0 ? contentReturned : null;
                    }
                    
                }

            }
            catch (Exception e )
            {
                _logger.LogError("Error Submitting Quote to A3 :" + quoteId + " Exception - "+  e.Message.ToString());
            }


            return null; // new { Error = "Requested Quote Response Failed", hasError = true };

        }

        #region Additional
        string GetA3Token()
        {
            try
            {
                if (_isSIT && _useCustomEnv)
                {
                    var baseUrl = "https://granitenet--vishnubox.sandbox.my.salesforce.com/";
                    var userName = "a3devteam@granitenet.com.vishnubox";
                    var password = "A3SFDC@2022gCS7LNtfPbtVaSytC36beGJhl";
                    var clientId = "3MVG93MGy9V8hF9P5tOvZXvSk6WK7j.6WGR.T6Op_EVkHNHMEPj6a8tCSlEZ7_gG1ppXPaPW62zp6jP17lyBp";
                    var clientSecret = "42796AC9D72B4DAFD96DF1FB4306352F6A17052BB8B2BB3B713C1E67A540E40A";


                    var client = new RestClient(baseUrl);

                    var restRequest = new RestRequest(_config.AuthRoute, Method.Post)
                        .AddParameter("grant_type", _config.GrantType)
                        .AddParameter("client_id", clientId)
                        .AddParameter("client_secret", clientSecret)
                        .AddParameter("username", userName)
                        .AddParameter("password", password);

                    var restResponse = client.ExecuteAsync(restRequest);
                    var restResult = restResponse.Result;

                    if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        var tokenResponse = JsonConvert.DeserializeObject<JObject>(restResult.Content.ToString());
                        var token = tokenResponse["access_token"].ToString();
                        return token;// tokenResponse["access_token"].toString();

                    }
                }
                else
                {
                    var client = new RestClient(_config.BaseUrl);

                    var restRequest = new RestRequest(_config.AuthRoute, Method.Post)
                        .AddParameter("grant_type", _config.GrantType)
                        .AddParameter("client_id", _config.ClientID)
                        .AddParameter("client_secret", _config.ClientSecret)
                        .AddParameter("username", _config.Username)
                        .AddParameter("password", _config.Password);

                    var restResponse = client.ExecuteAsync(restRequest);
                    var restResult = restResponse.Result;

                    if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        var tokenResponse = JsonConvert.DeserializeObject<JObject>(restResult.Content.ToString());
                        var token = tokenResponse["access_token"].ToString();
                        return token;// tokenResponse["access_token"].toString();

                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogInformation("Bad Connection A3 token access failed ", e.Message.ToString());

            }
            return string.Empty;
        }

        
        List<A3Request> BuildQuoteResponseList(IEnumerable<dynamic> _quoteList)
        {
            List<A3Request> a3RequestBatch = new();

            List<A3Record> _request = new List<A3Record>();
            foreach (dynamic o in _quoteList)
            {
                _request.Add(
                    new A3Record()
                    {
                        attributes = new A3Attributes()
                        {
                            type = "Quote_Request_Rates__c",
                            url = "/services/data/v53.0/sobjects/Quote_Request_Rates__c/a9D0m0000004jC8EAI",
                            referenceId = RandomString(5)
                        },
                        Quote_Location_Option__c = o.graniteQuoteLocationProductID.ToString(),//ExternalQuoteLocationProductID,
                        Quote_Option_Item__c = o.QuoteOptionItem,
                        Quote_Request_ID__c = o.QuoteRequestID.ToString(),
                        Quote_Request_Status__c = o.QuoteRequestStatus,
                        Quote_ID__c = o.A3QuoteID.ToString(),
                        Quote_Request_Location_ID__c = o.QuoteRequestLocationID.ToString(),
                        Standardized_Address__c = o.StandardizedAddress,
                        Standardized_Address2__c = o.StandardizedAddress2,
                        Standardized_City__c = o.StandardizedCity,
                        Standardized_State__c = o.StandardizedState,
                        Standardized_Zip__c = o.StandardizedZip,
                        Melissa_Data_Address_Key__c = o.MelissaDataAddressKey,
                        Granite_Quote_Location_Product_ID__c = o.graniteQuoteLocationProductID.ToString(),
                        Quote_Request_Location_Product_Id__c = o.QuoteRequestLocationProductId.ToString(),
                        Record_Status__c = o.QuoteRecordStatus,
                        Record_Error_Info__c = o.RecordErrorInfo,
                        Read_Flag__c = (o.ReadFlag == "t" ? true : false),
                        Cheapest_Product__c = (o.ReadFlag == "t" ? true : false),
                        RFQ_Number__c = o.RFQNumber,
                        Pim_Product_Pricing_ID__c = o.PimProductPricingID == null ? null : o.PimProductPricingID.ToString(),
                        CMS_Cost_Item_ID__c = o.CMSCostItemID == null ? null : o.CMSCostItemID.ToString(),
                        Product_Family__c = o.ProductFamily,
                        Product_Type__c = o.ProductType,
                        Access_Type__c = o.AccessType,
                        Product_Description__c = o.ProductDesc,
                        Product_Group__c = o.ProductGroup,
                        Vendor__c = o.VendorName,
                        Frequency__c = o.Frequency,

                        QE_Cost__c = o.Cost == null ? null : o.Cost.ToString(),
                        Product_Rate__c = o.Rate == null ? null : o.Rate.ToString(),

                        Product_Detail1__c = o.ProductDetail1,
                        Product_Detail2__c = o.ProductDetail2,
                        Product_Detail3__c = o.ProductDetail3,
                        ProductRateType__c = o.ProductRateType,
                        Product_Location_GroupID__c = o.ProductGrouping == null ? null : o.ProductGrouping.ToString(),
                        Download_Speed__c = o.DownloadSpeedInKbps == null || o.DownloadSpeedInKbps == "N/A" ? null : o.DownloadSpeedInKbps.ToString(),
                        Upload_Speed__c = o.UploadSpeedInKbps == null || o.UploadSpeedInKbps == "N/A" ? null : o.UploadSpeedInKbps.ToString(),
                        Ip_Quantity__c = o.IpQuantity == null ? null : Convert.ToInt32(o.IpQuantity),
                        Contract_Term__c = o.ContractTerm,
                        Carrier_Address__c = o.CarrierAddress,
                        Carrier_City__c = o.CarrierCity,
                        Carrier_State__c = o.CarrierState,
                        Carrier_Zip__c = o.CarrierZip,
                        Building_Status__c = o.BuildingStatus,
                        Prequal_Results__c = o.PrequalResults,
                        Prequal_Status__c = o.PrequalStatus,
                        Prequal_Service_Ability_ID__c = o.PrequalServiceAbilityID == null ? null : o.PrequalServiceAbilityID.ToString(),

                        House_Number__c = o.houseNumber,
                        House_Number_Suffix__c = o.houseNumberSuffix,
                        Street_Prefix__c = o.streetPrefix,
                        Street_Name__c = o.streetName__c,
                        Street_Suffix__c = o.streetSuffix,
                        Thorough_Fare__c = o.Thoroughfare,
                        Unit_Type__c = o.unitType,
                        Unit_Value__c = o.unitValue,
                        Elevation_Type__c = o.elevationType,
                        Elevation_Value__c = o.elevationValue,
                        Structure_Type__c = o.structureType,
                        Structure_Value__c = o.structureValue,
                        Range_Start_Number__c = o.rangeStartNumber,
                        Range_End_Number__c = o.rangeEndNumber,
                        Range_Side_Type__c = o.rangeSideType,
                        Surcharge_Percentage__c = o.SurchargePercentage,
                        Surcharge__c = o.SurchargeValue,
                        Carrier_Max_Download_Speed__c = o.CarrierMaxDownloadSpeed,
                        Carrier_Max_Upload_Speed__c = o.CarrierMaxUploadSpeed,
                        PropertyName__c = o.BuildingName

                    }
                );

                //Batch by 100
                if(_request.Count == 200)
                {
                    A3Request a3Request = new A3Request();
                    a3Request.records = _request.ToArray();
                    a3RequestBatch.Add(a3Request);

                    //clear for next batch
                    _request.Clear();
                }

            }

            //Batch remainings now
            if(_request.Any())
            {
                A3Request a3Request = new A3Request();
                a3Request.records = _request.ToArray();
                a3RequestBatch.Add(a3Request);
            }

            return a3RequestBatch;

        }

        #region Random Generate
        private static Random random = new Random((int)DateTime.Now.Ticks);
        private string RandomString(int size)
        {
            const string pool = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var builder = new StringBuilder();

            for (var i = 0; i < size; i++)
            {
                var c = pool[random.Next(0, pool.Length)];
                builder.Append(c);
            }

            return builder.ToString();
        }
        #endregion
        #endregion

    }

    public static class tempQuote
    {
        private static List<int> ListQuoteID = new List<int>();

        public static bool AddQuote(int quoteid)
        {
            if (ListQuoteID.Contains(quoteid))
                return false;
            else
            {
                ListQuoteID.Add(quoteid);
                return true;
            }
        }
    }
}
