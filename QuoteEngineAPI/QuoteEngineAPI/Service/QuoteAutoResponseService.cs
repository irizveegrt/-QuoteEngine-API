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
    /// <summary>
    /// The QuoteAutoResponseService class is responsible for handling the automatic response of quotes. It checks the status of a quote and sends a response based on the status.
    /// </summary>
    public class QuoteAutoResponseService
    {
        /// <summary>
        /// A logger instance used to log events or issues at different levels of the application.
        /// </summary>
        private readonly ILogger<QuoteAutoResponseService> _logger;

        /// <summary>
        /// An instance of the QuoteRepository class used to interact with the quote database.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// An instance of the ServerConfiguration class used to get the server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The environment in which the application is running.
        /// </summary>
        private string _environment;

        /// <summary>
        /// A boolean value indicating whether the application is running in the SIT environment.
        /// </summary>
        private bool _isSIT = false;

        /// <summary>
        /// A boolean value indicating whether to use a custom environment.
        /// </summary>
        private bool _useCustomEnv = false;

        /// <summary>
        /// The base URL of the environment.
        /// </summary>
        private string Env_BaseUrl = "";

        /// <summary>
        /// The username used to authenticate with the environment.
        /// </summary>
        private string Env_Username = "";

        /// <summary>
        /// The password used to authenticate with the environment.
        /// </summary>
        private string Env_Password = "";

        /// <summary>
        /// The client ID used to authenticate with the environment.
        /// </summary>
        private string Env_ClientID = "";

        /// <summary>
        /// The client secret used to authenticate with the environment.
        /// </summary>
        private string Env_ClientSecret = "";

        /// <summary>
        /// Initializes a new instance of the QuoteAutoResponseService class with the specified logger, configuration, and quote repository.
        /// </summary>
        /// <param name="logger">The logger to be used by the service.</param>
        /// <param name="config">The configuration to be used by the service.</param>
        /// <param name="quoteRepository">The quote repository to be used by the service.</param>
        public QuoteAutoResponseService(ILogger<QuoteAutoResponseService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository)
        {
            _logger = logger;
            _config = config.CurrentValue;
            _quoteRepository = quoteRepository;
            _isSIT = _config?.AddressUrl == "https://qeadsvsit.granitenet.com";
            _useCustomEnv = false;
        }

        /// <summary>
        /// This asynchronous method checks the status of a quote and sends a response based on the status.
        /// </summary>
        /// <param name="quoteId">The unique identifier of the quote to be checked.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a string that indicates the status of the quote:
        /// "SentToA3" if the quote has been sent to A3,
        /// "SendingtoA3Error" if there was an error while sending the quote to A3,
        /// "ReadyButError" if the quote is ready but an error occurred,
        /// "NotReadyYet" if the quote is not ready yet.
        /// </returns>
        /// <remarks>
        /// This method first retrieves the quote from the database using the provided quoteId. It then checks if all products associated with the quote have a status of "CompletedPIM". 
        /// If not, it checks if any product has a status that indicates it is pending. If all products are "CompletedPIM" or none are pending, the quote is added to the QuoteEngineAPI service.
        /// If the quote is successfully added, the method updates the quote status based on the product statuses. If all products are "CompletedPIM", the quote status is updated to "CompletedPricing".
        /// If not, the method removes all products of type "VOC" from the quote and checks if there are any products left. If there are no products left, the quote status is updated to "CompletedPricing".
        /// If there are products left, the quote status is updated to "ManualReviewNeeded". The method then attempts to get a response from A3 for the quote. If a response is received, the quote status is updated to "SentToA3" and "SentToA3" is returned.
        /// If no response is received, "SendingtoA3Error" is returned. If an error occurs at any point during this process, "ReadyButError" is returned. If the quote is not ready to be added to the QuoteEngineAPI service, "NotReadyYet" is returned.
        /// </remarks>
        /// <exception cref="Exception">Thrown when an error occurs during the process of checking the quote status and sending a response.</exception>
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

        /// <summary>
        /// This asynchronous method is used to get the A3 response for a given quote. It first logs the request, then attempts to retrieve the quote output from the repository.
        /// If the quote output is found, it builds a list of A3 requests from the quote output and retrieves an A3 token.
        /// If the token is not null or empty, it serializes each A3 request to JSON, logs the payload, and sends a POST request to the A3 service with the serialized request in the body.
        /// It then deserializes the response, logs the response content, and adds the response content to a list.
        /// If any A3 responses were received, it returns the list of response contents; otherwise, it returns null.
        /// If an exception is thrown at any point, it logs the error and returns null.
        /// </summary>
        /// <param name="quoteId">The ID of the quote for which to get the A3 response.</param>
        /// <returns>A task that represents the asynchronous operation. The task result is a list of A3 response contents if any were received, or null otherwise.</returns>
        /// <remarks>
        /// This method uses the Newtonsoft.Json library to serialize and deserialize JSON, and the RestSharp library to send HTTP requests.
        /// It also uses the Microsoft.Extensions.Logging library to log information and errors.
        /// </remarks>
        /// <exception cref="Exception">Thrown when an error occurs while retrieving the quote output, building the A3 request list, retrieving the A3 token, serializing the A3 request, sending the POST request, or deserializing the response.</exception>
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

        /// <summary>
        /// This method is used to get an A3 token from a remote server. It sends a POST request to the server with necessary parameters and retrieves the token.
        /// </summary>
        /// <returns>
        /// Returns a string that represents the A3 token. If the request fails or an exception occurs, it returns an empty string.
        /// </returns>
        /// <remarks>
        /// The method uses RestSharp library to send HTTP requests and Newtonsoft.Json library to parse the JSON response. 
        /// The necessary parameters for the request are taken from the _config object. 
        /// The method is asynchronous and uses the async/await pattern.
        /// </remarks>
        /// <exception cref="Exception">
        /// Logs any exception that occurs during the execution of the method and returns an empty string.
        /// </exception>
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

        /// <summary>
        /// This method is used to build a list of A3Request objects from a given list of dynamic objects (_quoteList). 
        /// Each dynamic object in the list is converted into an A3Record object and added to a temporary list (_request). 
        /// Once the temporary list reaches a size of 200, it is converted into an A3Request object and added to the final list (a3RequestBatch). 
        /// This process is repeated until all dynamic objects in the input list have been processed. 
        /// Any remaining A3Record objects in the temporary list are also converted into an A3Request object and added to the final list.
        /// </summary>
        /// <param name="_quoteList">An IEnumerable of dynamic objects to be converted into A3Request objects.</param>
        /// <returns>A list of A3Request objects built from the input list of dynamic objects.</returns>
        /// <remarks>
        /// The method assumes that the dynamic objects in the input list have all the necessary properties to create an A3Record object. 
        /// If a property is missing or null, the corresponding property in the A3Record object will be set to null.
        /// The method uses the RandomString function to generate a random string for the referenceId property of the A3Attributes object in each A3Record.
        /// The method batches the A3Record objects into groups of 200 before converting them into A3Request objects. 
        /// This is done to limit the size of each A3Request object and improve performance.
        /// </remarks>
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
                        CMS_Vendor_Term__c = o.CMSVendorTerm,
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

                        Address_House_Number__c = o.AddressHouseNumber,
                        Address_Street_Name__c = o.AddressStreetName,
                        Address_Street_Suffix__c = o.AddressStreetSuffix,
                        Address_Suite_Name__c = o.AddressSuiteName,
                        Address_Suite_Number__c = o.AddressSuiteNumber,
                        Address_Pre_Direction__c = o.AddressPreDirection,
                        Address_Post_Direction__c = o.AddressPostDirection,
                        Address_Extras__c = o.AddressExtras,
                        Error_Code__c = o.ErrorCode,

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

        /// <summary>
        /// Generates a random string of a specified length.
        /// </summary>
        /// <param name="size">The length of the string to be generated.</param>
        /// <returns>A random string of the specified length.</returns>
        /// <remarks>
        /// The generated string can contain any character from the following pool: "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".
        /// The method uses the System.Random class to generate random indexes for selecting characters from the pool.
        /// The System.Text.StringBuilder class is used for efficient string concatenation.
        /// </remarks>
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

    /// <summary>
    /// The tempQuote class is a static class that manages a list of quote IDs. It provides a method to add a quote ID to the list.
    /// </summary>
    /// <remarks>
    /// This class is static and cannot be instantiated. All members of the class are also static.
    /// </remarks>
    public static class tempQuote
    {
        /// <summary>
        /// A private static list of integers that holds the quote IDs.
        /// </summary>
        private static List<int> ListQuoteID = new List<int>();

        /// <summary>
        /// Adds a quote ID to the ListQuoteID list.
        /// </summary>
        /// <param name="quoteid">The quote ID to be added to the list.</param>
        /// <returns>
        /// Returns true if the quote ID was successfully added to the list, false if the quote ID already exists in the list.
        /// </returns>
        /// <remarks>
        /// This method first checks if the quote ID already exists in the list. If it does, it returns false. If it doesn't, it adds the quote ID to the list and returns true.
        /// </remarks>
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
