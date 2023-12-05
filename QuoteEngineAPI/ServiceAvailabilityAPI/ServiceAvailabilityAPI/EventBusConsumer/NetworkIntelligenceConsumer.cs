#region Using
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MassTransit;
using Domain.Configuration;
using EventBus.Messages.Events;
using NetworkIntelligence.Services;
using ServiceAvailabilityAPI.Repositories;
using QE.Business.Entities;
using Newtonsoft.Json;
using EbondedCarrier.Services;
using System.Linq;
using ServiceAvailabilityAPI.Services;
using System.Diagnostics;
using System;
using RestSharp;
using EventBus.Messages.Core;
using Domain.Model;
using Polly;
#endregion

namespace ServiceAvailabilityAPI.EventBusConsumer
{
    /// <summary>
    /// NetworkIntelligenceConsumer class implements IConsumer interfaces for ConnectedToFiberBroadbandEvent and ConnectedToFiberBroadbandHPEvent.
    /// It is responsible for consuming and processing ConnectedToFiberBroadbandEvent and ConnectedToFiberBroadbandHPEvent messages, and interacting with various services such as NetworkIntelligenceService, CarriersService, PimService, and CmsService.
    /// </summary>
    /// <remarks>
    /// The class contains the following methods:
    /// - Consume(ConsumeContext&lt;ConnectedToFiberBroadbandHPEvent&gt; context): Asynchronously consumes ConnectedToFiberBroadbandHPEvent messages, logs information about the event, processes the BroadBand, and sends a MessageAccepted response.
    /// - Consume(ConsumeContext&lt;ConnectedToFiberBroadbandEvent&gt; context): Asynchronously consumes and processes a ConnectedToFiberBroadbandEvent message, logs the entering and response of the function, and handles exceptions (NullReferenceException and generic Exception).
    /// - ProcessBroadBand(IBBRequest connectedToFiberBroadbandEvent): Processes the broadband event by location for NI, BS, and CarrierService. Once NI with carrier is there, PIM and CMS calls are performed by product-wise of that location. It also includes setting the ReadFlag (aka Default flag) to 't' among multiple existence of carriers.
    /// - AwakeDownstreamAPIs(ILogger&lt;NetworkIntelligenceConsumer&gt; _logger): Awakens and checks the health of downstream APIs if the last call timestamp is not set or if it has been more than 20 minutes since the last call.
    /// - callHealthCheckAPIS(ILogger&lt;NetworkIntelligenceConsumer&gt; _logger): Iteratively checks the health of specified API endpoints by calling their designated health check path and logs the results.
    /// </remarks>
    public class NetworkIntelligenceConsumer : IConsumer<ConnectedToFiberBroadbandEvent>, IConsumer<ConnectedToFiberBroadbandHPEvent>, IConsumer<ConnectedToFiberBroadbandG360Event>
    {
        #region Fields
        /// <summary>
        /// The logger used for logging events in this class.
        /// </summary>
        private readonly ILogger _logger;

        /// <summary>
        /// The server configuration used to configure the server.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The send endpoint provider used to send messages to the message bus.
        /// </summary>
        private readonly ISendEndpointProvider _sendEndpointProvider;

        /// <summary>
        /// The network intelligence service used to gather network intelligence data.
        /// </summary>
        private readonly NetworkIntelligenceService _networkIntelligenceService;

        /// <summary>
        /// The carriers service used to interact with the carriers.
        /// </summary>
        private readonly CarriersService _carrierService;

        /// <summary>
        /// The PIM service used to interact with the Product Information Management system.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// The CMS service used to interact with the Content Management System.
        /// </summary>
        private readonly CmsService _cmsService;

        /// <summary>
        /// The stopwatch used to measure the time taken for operations.
        /// </summary>
        private static Stopwatch stopWatch;

        /// <summary>
        /// The timestamp of the last call made.
        /// </summary>
        private static DateTime? lastCallTimeStamp = null;

        /// <summary>
        /// The dependencies used in this class.
        /// </summary>
        private static Dictionary<string, string> Dependencies = new Dictionary<string, string>();
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkIntelligenceConsumer"/> class.
        /// </summary>
        /// <param name="logger">The logger.</param>
        /// <param name="config">The server configuration.</param>
        /// <param name="sendEndpointProvider">The send endpoint provider.</param>
        /// <param name="networkIntelligenceService">The network intelligence service.</param>
        /// <param name="carrierService">The carriers service.</param>
        /// <param name="pimService">The PIM service.</param>
        /// <param name="cmsService">The CMS service.</param>
        public NetworkIntelligenceConsumer(ILogger<NetworkIntelligenceConsumer> logger, IOptionsMonitor<ServerConfiguration> config, ISendEndpointProvider sendEndpointProvider,
            NetworkIntelligenceService networkIntelligenceService, CarriersService carrierService, PimService pimService, CmsService cmsService)
        {
            _logger = logger;
            _config = config.CurrentValue;
            _sendEndpointProvider = sendEndpointProvider;
            _networkIntelligenceService = networkIntelligenceService;
            _carrierService = carrierService;
            _pimService = pimService;
            _cmsService = cmsService;

            // Initialize the dependencies.
            Dependencies = new Dictionary<string, string>(){
                { "QE_Service", _config.QEUrl},
            };
            // Initialize the stopwatch.
            if (stopWatch == null)
            {
                stopWatch = new Stopwatch();
                stopWatch.Start();
            }
        }

        /// <summary>
        /// Asynchronously consumes ConnectedToFiberBroadbandG360Event messages from ConsumeContext, logs information about the event, processes the BroadBand and sends a MessageAccepted response.
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ConnectedToFiberBroadbandG360Event message to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <exception cref="NullReferenceException">Thrown if a null reference is encountered while consuming the event.</exception>
        /// <exception cref="Exception">Thrown if any other unhandled exception occurs while consuming the event.</exception>
        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandG360Event> context)
        {
            try
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

                await ProcessBroadBand(context.Message);

                await context.RespondAsync<MessageAccepted>(new { Value = $"Received: {context.Message.Id}" });
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (bce715a6-1859-40ec-862f-7b1d4672d8d3) Unhandled Null Reference Exception: {ex.Message} | Stack tace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (3449e0e3-04da-45e9-bf5d-4312fb536a29) Unhandled Exception: {ex.Message}");
            }
        }

        /// <summary>
        /// Asynchronously consumes ConnectedToFiberBroadbandHPEvent messages from ConsumeContext, logs information about the event, processes the BroadBand and sends a MessageAccepted response.
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ConnectedToFiberBroadbandHPEvent message to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <exception cref="NullReferenceException">Thrown if a null reference is encountered while consuming the event.</exception>
        /// <exception cref="Exception">Thrown if any other unhandled exception occurs while consuming the event.</exception>
        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandHPEvent> context)
        {
            try
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));
                
                await ProcessBroadBand( context.Message);

                await context.RespondAsync<MessageAccepted>(new { Value = $"Received: {context.Message.Id}" });
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (2f5dd8d9-58e8-44d5-8786-baac5a60daa9) Unhandled Null Reference Exception: {ex.Message} | Stack tace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (debcaeeb-c979-4bf1-955d-9822cc6541e4) Unhandled Exception: {ex.Message}");
            }
        }

        /// <summary>
        /// Asynchronously consumes and processes a ConnectedToFiberBroadbandEvent message.
        /// Logs the entering and response of the function, and handles exceptions (NullReferenceException and generic Exception).
        /// </summary>
        /// <param name="context">The ConsumeContext containing the ConnectedToFiberBroadbandEvent message to be processed.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// The function logs an "Enter" message and performs the following steps:
        /// 1. Calls ProcessBroadBand with the event message.
        /// 2. Sends a response with the MessageAccepted event and the consumed message's Id.
        /// If a NullReferenceException occurs, logs a critical message with a specific error code and exception details.
        /// If any other exception occurs, logs a critical message with a different error code and the exception message.
        /// </remarks>
        public async Task Consume(ConsumeContext<ConnectedToFiberBroadbandEvent> context)
        {
            try
            {
                _logger.LogInformation("BroadbandServiceConsumer.Consume ENTER {0}", JsonConvert.SerializeObject(context));

                await ProcessBroadBand(context.Message);

                await context.RespondAsync<MessageAccepted>(new { Value = $"Received: {context.Message.Id}" });
            }
            catch (NullReferenceException ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (6661ffd5-f495-41f9-aa24-b8f41e56c97d) Unhandled Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                // unhandled exception.
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (639c23a3-2f4a-47af-b4f8-609dccca06d2) Broadnad Unhanlded Exception: {ex.Message}");
            }
        }

        /// <summary>
        /// Processes the broadband request by querying various APIs, finding the cheapest product, and invoking CMS API for each product in NI, BS and CarrierService.
        /// Once NI with carrier is there; PIM and CMS call is performed by productwise of that location. 
        /// It also includes to set ReadFlag (aka Default flag) to set to 't' among multiple existence of carriers
        /// </summary>
        /// <param name="connectedToFiberBroadbandEvent">An object implementing the IBBRequest interface, containing information about the broadband request.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        /// <remarks>
        /// This function performs the following steps:
        /// 1. Creates a ConnectedToFiberBroadbandResponseEvent object and populates it with data from the input IBBRequest object.
        /// 2. Queries the Network Intelligence API for broadband information.
        /// 3. Queries the BB Market Type based on the location's zip code.
        /// 4. If the Network Intelligence API query is successful, queries the Building Silver API for broadband information.
        /// 5. If the Building Silver API query is successful, queries the Ebonded Vendors.
        /// 6. For each product ID in the QuoteRequestLocationProductIds, queries the PIM service for broadband information and finds the cheapest product.
        /// 7. Invokes the CMS API for each product ID with the cheapest product flag set to true.
        /// 8. Logs the exit information.
        /// 9. Sends the ConnectedToFiberBroadbandResponseEvent object to the ServiceResponseBBQueue.
        /// </remarks>
        public async Task ProcessBroadBand(IBBRequest connectedToFiberBroadbandEvent )
        {
            var SAresponse = new ConnectedToFiberBroadbandResponseEvent()
            {
                QuoteRequestId = connectedToFiberBroadbandEvent.QuoteRequestId,
                CompanyID = connectedToFiberBroadbandEvent.CompanyID,
                QuoteRequestLocationID = connectedToFiberBroadbandEvent.QuoteRequestLocationId
            };

            var resultsNI = await _networkIntelligenceService.QueryNetworkIntelligenceApi(connectedToFiberBroadbandEvent, productType :"Broadband");
            SAresponse._networkIntelligenceResponse = resultsNI;

            var marketType = await _networkIntelligenceService.QueryBBMarketType(connectedToFiberBroadbandEvent.Locations.Zip);

            if (resultsNI.Status == "success")
            {
                var resultsBS = await _networkIntelligenceService.QueryBuildingSilverApi(connectedToFiberBroadbandEvent, "BROADBAND");
                SAresponse._buildingSilverResponse = resultsBS;

                // No BS mapped still continue with ebonded carrier if (resultsBS.Status == "success")
                {

                    await _carrierService.QueryEbondedVendors(connectedToFiberBroadbandEvent, "Broadband");

                    #region pim - FindCheapeastProduct and cms invocation

                    //PIM Call invocation: with Default Flag set with Cheapest product and CMS API call
                    foreach (int productId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                    {
                        var _pimResponse = await _pimService.QueryForBB(connectedToFiberBroadbandEvent, productId, marketType);
                        if (_pimResponse != null)
                        {
                            await _networkIntelligenceService.FindCheapestProduct(productId);

                            // CMS API invocation :
                            await _cmsService.QueryCmsApiForBroadBandByProduct(productId, connectedToFiberBroadbandEvent.QuoteCurrencyType, true);
                        }
                    }

                    #endregion


                }
            }
            _logger.LogInformation("BroadbandServiceConsumer.Consume EXIT {0}", JsonConvert.SerializeObject(connectedToFiberBroadbandEvent));


            // return data- but mostly for status changes.
            var provider = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:" + EventBusConstants.ServiceResponseBBQueue));
            await provider.Send<ConnectedToFiberBroadbandResponseEvent>(SAresponse);
        }

        /// <summary>
        /// Awakens and checks the health of downstream APIs if last call timestamp is not set or if it has been more than 20 minutes since the last call.
        /// </summary>
        /// <param name="_logger">An ILogger instance for logging information related to MobilityEventServiceConsumer.</param>
        /// <remarks>
        /// This function serves to keep the downstream APIs alive and check their health regularly.
        /// If the last call timestamp is not set, it calls the health checking API.
        /// If more than 20 minutes have passed since the last API call, it resets the last call timestamp and restarts the stopwatch, then calls the health checking API.
        /// </remarks>
        public static void AwakeDownstreamAPIs(ILogger<NetworkIntelligenceConsumer> _logger)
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
        /// Iteratively checks the health of specified API endpoints by calling their designated health check path and logs the results.
        /// </summary>
        /// <param name="_logger">An instance of ILogger used to log information, success or error messages.</param>
        /// <remarks>
        /// This method iterates through the dependencies stored in the Dependencies dictionary, which contains the API name as the key and the base URL as the value.
        /// For each dependency, it calls the "hc" health check path using a GET request and evaluates the RestResponse.
        /// If the response has a status code of OK (200), it logs a success message, indicating the dependency was successfully awakened.
        /// If not, it logs an error message with the respective dependency details.
        /// In case of a NullReferenceException or any other unhandled exception, it logs a critical error message with the exception details.
        /// </remarks>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the health check process.</exception>
        /// <exception cref="Exception">Thrown when any unhandled exception occurs during the health check process.</exception>
        static void callHealthCheckAPIS(ILogger<NetworkIntelligenceConsumer> _logger)
        {
            try
            {
                foreach (var key in Dependencies.Keys)
                {
                    _logger.LogInformation("Starting call to awaken - " + key + " " + Dependencies[key]);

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
                        _logger.LogInformation("Error calling awaken - " + key + " " + Dependencies[key]);
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (9ed5b25c-305f-4aca-bf47-1cc4354b6460) Awaken Call Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogCritical($"{LoggingUtils.GetCallerName()} (eb8650e8-3903-47d8-b791-953735441547) Awaken Call Exception: {ex.Message}");
            }
        }
    }
}
