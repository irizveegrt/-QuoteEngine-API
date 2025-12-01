using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Domain.Model;
using DomainQE.Models;
using Elastic.Apm.Api;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using StandardAddress.Model;
using StandardAddressAPI.Models;
using StandardAddressDataAccess;

namespace StandardAddressAPI.EventBusConsumer
{
    /// <summary>
    /// The AddressEventConsumer class is responsible for consuming events related to address standardization.
    /// It implements the IConsumer interface for the AddressStandardizeEventList type.
    /// </summary>
    public class AddressEventConsumer : IConsumer<AddressStandardizeEventList>
    {
        /// <summary>
        /// The IMapper instance used to map between different object types.
        /// </summary>
        private readonly IMapper _mapper;

        /// <summary>
        /// The ILogger instance used for logging.
        /// </summary>
        private readonly ILogger<AddressEventConsumer> _logger;

        /// <summary>
        /// The ISendEndpointProvider instance used to send messages to the message bus.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// The StandardAddressRepository instance used to interact with the address data store.
        /// </summary>
        private readonly StandardAddressRepository _repository;

        /// <summary>
        /// The ServerConfiguration instance used to access server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The Stopwatch instance used to measure elapsed time.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// The last call timestamp.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// The dictionary of dependencies.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();

        /// <summary>
        /// Initializes a new instance of the AddressEventConsumer class.
        /// </summary>
        /// <param name="mapper">The IMapper instance.</param>
        /// <param name="logger">The ILogger instance.</param>
        /// <param name="repository">The StandardAddressRepository instance.</param>
        /// <param name="sendEndpointProvider">The ISendEndpointProvider instance.</param>
        /// <param name="config">The IOptionsMonitor instance for ServerConfiguration.</param>
        /// <exception cref="ArgumentNullException">Thrown when any of the parameters are null.</exception>
        public AddressEventConsumer(
            IMapper mapper,
            ILogger<AddressEventConsumer> logger,
            StandardAddressRepository repository,
            ISendEndpointProvider sendEndpointProvider,
            IOptionsMonitor<ServerConfiguration> config
        )
        {
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _sendEndpointProvider =
                sendEndpointProvider
                ?? throw new ArgumentNullException(nameof(sendEndpointProvider));
            _repository = repository;
            _config = config.CurrentValue;
            Dependencies = new Dictionary<string, string>()
            {
                { "QE_Service", _config.QEUrl },
                { "Service_Availability_Service", _config.ServiceAvailabilityUrl },
            };
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// This asynchronous method is used to consume the context of AddressStandardizeEventList. It processes the list of addresses, standardizes them using Melissa Data Client, saves the response to the database, and sends the response back to the queue.
        /// </summary>
        /// <param name="context">The context of AddressStandardizeEventList that needs to be consumed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This method performs several operations:
        /// 1. Maps the list of AddressStandardizeEvent to a list of Address.
        /// 2. Saves the request to the repository and gets the RequestID.
        /// 3. Sends a request to Melissa Data Client with the list of addresses and gets the standardized addresses.
        /// 4. Saves the response to the repository.
        /// 5. Maps the list of StandardAddressResponse to a list of AddressStandardizeResponseEvent.
        /// 6. Sends the list of AddressStandardizeResponseEvent back to the queue.
        /// 7. Logs information about the request and response, and any exceptions that occur during the process.
        /// </remarks>
        /// <exception cref="Exception">Thrown when there is a failure in getting the RequestID or when an unhandled exception occurs.</exception>
        public async Task Consume(ConsumeContext<AddressStandardizeEventList> context)
        {
            ITransaction transaction = APM.getTransaction(
                "AddressStandardization",
                ApiConstants.TypeRequest
            );

            AddressStandardizeResponseEventList addressResponses = null;
            int maxRetries = 5;
            int retryCount = 0;
            try
            {
                if (string.IsNullOrEmpty(_config.MelissaDataCustomerID))
                {
                    throw new Exception(
                        "Melissa Data Customer ID not found - cannot authenticate with Melissa Data"
                    );
                }

                var _list = context.Message.eventlist;
                string companyID = string.Empty;
                string salesforceCompanyID = string.Empty;

                transaction.SetLabel("QE-ID", context.Message.QuoteRequestID);

                if (Shared.IsA3OrDev(context.Message.CompanyID))//if (string.IsNullOrEmpty(context.Message.CompanyID))
                {
                    companyID = "A3";
                    salesforceCompanyID = context.Message.SalesforceCompanyID;

                    transaction.SetLabel("Company", companyID);
                }
                else
                {
                    companyID = Shared.StringHelper.CompareString(
                        context.Message.CompanyID,
                        "g360",
                        Shared.StringHelper.ComparisonType.Contains
                    )
                        ? "G360"
                        : context.Message.CompanyID;

                    transaction.SetLabel("Company", companyID);
                }

                RequestAddress requestAddress = new RequestAddress();
                requestAddress.Addresses = new List<Address>();

                _list.ForEach(addressEventItem =>
                {
                    requestAddress.Addresses.Add(new Address(addressEventItem));
                });

                var suitRegex = new Regex(@"\bsuit\b", RegexOptions.IgnoreCase);
                foreach (Address address in requestAddress.Addresses)
                {
                    if (
                        string.IsNullOrEmpty(address.AddressLine2)
                        || string.IsNullOrWhiteSpace(address.AddressLine2)
                    )
                    {
                        address.AddressLine2 = null;
                    }
                    else
                    {
                        address.AddressLine2 = suitRegex.Replace(address.AddressLine2, "STE");
                    }
                }
                #region Get RequestID
                int requestID;
                try
                {
                    requestID = await _repository.SaveRequest(requestAddress.Addresses);
                    requestAddress.requestRefernce = requestID.ToString();
                }
                catch (Exception)
                {
                    _logger.LogInformation("Failed to get RequestID", context.Message.ToString());
                    throw;
                }

                #endregion

                #region Process to get StandardAddress- Direct MD
                MelisaDataRequest melissaDataRequest = new MelisaDataRequest();
                melissaDataRequest.CustomerID = _config.MelissaDataCustomerID;
                melissaDataRequest.TransmissionReference = string.IsNullOrEmpty(
                    requestAddress.requestRefernce
                )
                    ? ""
                    : requestAddress.requestRefernce;
                melissaDataRequest.Records = requestAddress.Addresses.ToArray();

                var requestBodyJson = JsonConvert.SerializeObject(melissaDataRequest);

                using JsonDocument requestJsonDoc = JsonDocument.Parse(requestBodyJson);
                var requestBodyJsonElement = requestJsonDoc;

                var client = new RestClient();
                var request = new RestRequest(_config.MelissaDataClientBaseUrl, Method.Post);
                request.AddJsonBody(requestBodyJsonElement);

                _logger.LogInformation("Address Request : " + requestBodyJsonElement.ToString());

                while (retryCount < maxRetries)
                {
                    var cancellationTokenSource = new CancellationTokenSource();
                    var response = await client.ExecuteAsync(
                        request,
                        cancellationTokenSource.Token
                    );
                    var result = response.Content;

                    _logger.LogInformation($"Address Response: {result}");

                    if (
                        response.StatusCode != HttpStatusCode.OK
                        || result == null
                        || string.IsNullOrEmpty(result.ToString())
                        || !HelperClass.IsValidJson(result)
                    )
                    {
                        _logger.LogInformation("Address Response Invalid");

                        //Retry logic
                        retryCount++;
                        if (retryCount >= maxRetries)
                        {
                            throw new Exception(
                                $"All {maxRetries} retry attempts failed Address Call."
                            );
                        }
                        continue; //Go for next try
                    }

                    MelissaDataAddressResponse resultObj =
                        JsonConvert.DeserializeObject<MelissaDataAddressResponse>(result);

                    foreach (var addressResponse in resultObj.Records)
                    {
                        var properties = addressResponse
                            .GetType()
                            .GetProperties(BindingFlags.Public | BindingFlags.Instance);

                        foreach (var property in properties)
                        {
                            if (
                                property.CanRead
                                && property.CanWrite
                                && property.PropertyType == typeof(string)
                            )
                            {
                                var stringValue = (string)property.GetValue(addressResponse);

                                if (
                                    stringValue != null
                                    && (
                                        string.IsNullOrEmpty(stringValue)
                                        || string.IsNullOrWhiteSpace(stringValue)
                                    )
                                )
                                {
                                    property.SetValue(addressResponse, string.Empty);
                                }
                            }
                        }
                    }

                    //Write to database
                    var returned = await _repository.SaveResponse(
                        resultObj.Records,
                        requestID,
                        companyID
                    );
                #endregion

                    //send response back to Queue to QuoteEngineAPI
                    // SEND a request to process response to rabbit mq
                    addressResponses = new AddressStandardizeResponseEventList();

                    foreach (var add in resultObj.Records)
                    {
                        addressResponses.eventlist.Add(
                            new AddressStandardizeResponseEvent(
                                add.RecordID,
                                add.AddressLine1,
                                add.AddressLine2,
                                add.City,
                                add.State,
                                add.PostalCode,
                                add.CountryCode,
                                add.CountryName,
                                add.MelissaAddressKey,
                                companyID,
                                salesforceCompanyID,
                                add.Results
                            )
                        );
                    }

                    _logger.LogInformation(
                        "Address Standardize Event consumed successfully. {0}",
                        returned.ToString()
                    );
                    break;
                } //End While Loop
            }
            catch (Exception ex)
            {
                APM.transactionCaptureException(transaction, ex);
                // unhandled exception.
                if (ex.GetType() == typeof(OperationCanceledException))
                {
                    _logger.LogCritical(
                        "HTTP Request Operation Was Cancelled Exception: Address Event Consumer : {0} | {1} ",
                        ex.Message,
                        ex.StackTrace
                    );
                }
                else
                {
                    _logger.LogCritical(
                        "Unhandled Exception: Address Event Consumer : {0} | {1} ",
                        ex.Message,
                        ex.StackTrace
                    );
                }

                #region Prepare Response Object
                addressResponses = new AddressStandardizeResponseEventList();

                try
                {
                    var _listRequestAdd = context.Message.eventlist;
                    RequestAddress requestAddress = new RequestAddress();

                    foreach (var add in _listRequestAdd)
                    {
                        var addressEvent = new AddressStandardizeResponseEvent(
                            add.QuoteRequestLocationID,
                            add.AddressLine1,
                            add.AddressLine2,
                            add.City,
                            add.State,
                            add.PostalCode
                        );
                        addressEvent.Results = "AddressAPIResponseError";
                        addressResponses.eventlist.Add(addressEvent);
                    }
                }
                catch (Exception e)
                {
                    _logger.LogCritical("Unhandled");
                    APM.transactionCaptureException(transaction, e);
                }

                #endregion
            }
            finally
            {
                //check and wake up downstream APIs if not already awake.
                AwakeDownstreamAPIs(_logger);

                //Send response back to ResponseEvent
                var provider = await _sendEndpointProvider.GetSendEndpoint(
                    new Uri("queue:" + EventBusConstants.AddressResponseQueue)
                );
                await provider.Send<AddressStandardizeResponseEventList>(addressResponses);

                APM.endTransaction(transaction);
            }
        }

        /// <summary>
        /// This static method is used to awaken downstream APIs if they have been idle for more than 20 minutes.
        /// </summary>
        /// <param name="_logger">An instance of ILogger used for logging any information or exceptions that occur during the execution of this method.</param>
        /// <remarks>
        /// The method first checks if the last call timestamp is null, if it is, it sets the last call timestamp to the current time and calls the health check APIs.
        /// If the last call timestamp is not null, it checks if the elapsed time since the last call is greater than 20 minutes. If it is, it resets the last call timestamp to the current time, restarts the stopwatch and calls the health check APIs.
        /// </remarks>
        public static void AwakeDownstreamAPIs(ILogger<AddressEventConsumer> _logger)
        {
            if (lastCallTimeStamp == null)
            {
                lastCallTimeStamp = DateTime.Now;
                callHealthCheckAPIS(_logger);
            }
            // great than 20 min  awaken APIs
            // _logger.LogInformation("Stop Watch Elapsed MS - " + stopWatch.ElapsedMilliseconds);
            // 60*1000 = 60000 ms = 1 min * 20 = 20 minutes.
            if (stopWatch.ElapsedMilliseconds > ((20) * (1000) * (60)))
            {
                lastCallTimeStamp = DateTime.Now;
                stopWatch.Restart();
                callHealthCheckAPIS(_logger);
            }
        }

        /// <summary>
        /// This method is used to call the health check APIs for all dependencies. It logs the start of the call, makes a GET request to the health check endpoint of each dependency, and logs the result of the call.
        /// </summary>
        /// <param name="_logger">An instance of ILogger&lt;AddressResponseEventConsumer&gt; used for logging information and critical errors.</param>
        /// <remarks>
        /// This method iterates over all the keys in the Dependencies dictionary. For each key, it logs the start of the call, creates a RestClient with the URL of the dependency, and makes a GET request to the "hc" endpoint of the dependency. If the status code of the response is OK, it logs a success message. Otherwise, it logs an error message. If an exception is thrown during the process, it logs a critical error message with the exception message.
        /// </remarks>
        /// <exception cref="Exception">Thrown when there is an error making the GET request to the health check endpoint of a dependency.</exception>
        static void callHealthCheckAPIS(ILogger<AddressEventConsumer> _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation(
                        "Starting call to awaken- " + key + " " + Dependencies[key]
                    );

                    var client = new RestClient(Dependencies[key]);
                    var restRequest = new RestRequest("hc", Method.Get);

                    var restResponse = client.ExecuteAsync(restRequest);
                    var restResult = restResponse.Result;

                    if (restResult.StatusCode == System.Net.HttpStatusCode.OK)
                    {
                        //success waking worked
                        _logger.LogInformation("Success awaken - " + key + " " + Dependencies[key]);
                    }
                    else
                    {
                        _logger.LogInformation(
                            "error calling awaken - " + key + " " + Dependencies[key]
                        );
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogCritical("Error with awaken call ", e.Message.ToString());
            }
        }
    }
}
