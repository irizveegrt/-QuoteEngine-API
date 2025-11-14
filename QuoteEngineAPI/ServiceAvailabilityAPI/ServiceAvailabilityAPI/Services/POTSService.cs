using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Domain.Configuration;
using Domain.Model;
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QE.Business.Entities;
using RestSharp;
using RestSharp.Authenticators;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services.PIM;

namespace ServiceAvailabilityAPI.Services
{
    /// <summary>
    /// The POTSService class provides methods to interact with the POTS (Plain Old Telephone Service) system.
    /// It includes methods to call the NPANXX information, save internal POTS response, call the PIM API for POTS service availability, and set up a timer for observability.
    /// </summary>
    /// <remarks>
    /// The class contains the following fields:
    /// - ILogger&lt;POTSService&gt; _logger: A logger instance for logging messages.
    /// - ServerConfiguration _config: A configuration object containing server settings.
    /// - QuoteRepository _quoteRepository: A repository for managing quote data.
    /// - POTSRepository _potsRepository: A repository for managing POTS data.
    /// - PimService _pimService: A service for interacting with the PIM (Product Information Management) system.
    /// - Stopwatch _operationStopWatch: A stopwatch for measuring the duration of operations.
    /// - bool _stopCurrentProcess: A flag to indicate whether the current process should be stopped.
    /// - System.Timers.Timer aTimer: A timer for triggering events at regular intervals.
    /// </remarks>
    public class POTSService
    {
        #region Fields
        /// <summary>
        /// The logger used to log all events in the POTSService.
        /// </summary>
        private readonly ILogger<POTSService> _logger;

        /// <summary>
        /// The configuration settings for the server.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The repository where all the quotes are stored.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// The repository where all the POTS (Plain Old Telephone Service) are stored.
        /// </summary>
        private readonly POTSRepository _potsRepository;

        /// <summary>
        /// The service used to interact with the Product Information Management (PIM) system.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// Stopwatch to measure the time taken by operations.
        /// </summary>
        private Stopwatch _operationStopWatch;

        /// <summary>
        /// Flag to indicate whether the current process should be stopped.
        /// </summary>
        private bool _stopCurrentProcess;

        /// <summary>
        /// Timer to schedule tasks.
        /// </summary>
        private System.Timers.Timer aTimer = null;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="POTSService"/> class.
        /// </summary>
        /// <param name="logger">The logger to use.</param>
        /// <param name="config">The configuration settings for the server.</param>
        /// <param name="quoteRepository">The repository where all the quotes are stored.</param>
        /// <param name="networkIntelligenceRepository">The repository where all the network intelligence data is stored.</param>
        /// <param name="potsRepository">The repository where all the POTS (Plain Old Telephone Service) are stored.</param>
        /// <param name="pimService">The service used to interact with the Product Information Management (PIM) system.</param>
        public POTSService(ILogger<POTSService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, BroadbandRepository networkIntelligenceRepository,
            POTSRepository potsRepository, PimService pimService)
        {
            _logger = logger;
            _config = config.CurrentValue;
            _quoteRepository = quoteRepository;
            _potsRepository = potsRepository;
            _pimService = pimService;
            _stopCurrentProcess = false;
        }

        /// <summary>
        /// Asynchronously calls and retrieves NPANXX information for a given ServiceAvailabilityPOTSResponseEvent.
        /// </summary>
        /// <param name="returnEventData">The ServiceAvailabilityPOTSResponseEvent containing the necessary data for the NPANXX lookup.</param>
        /// <param name="operationStopWatch">A Stopwatch instance to measure the duration of the operation.</param>
        /// <param name="IsCanada">Default = false tells state is USA and true is for Canada</param>
        /// <returns>A Task that represents the asynchronous operation, containing the NPANXXResponse with the retrieved NPANXX information.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Sets the _operationStopWatch field to the provided operationStopWatch.
        /// 2. Calls the setupObservability() method.
        /// 3. Updates the QuoteDetailStatus to PendingNPANXX in the _quoteRepository.
        /// 4. Calls the GetNPANXXInfo method from the _potsRepository with the provided returnEventData.
        /// 5. Returns the NPANXXResponse with the retrieved NPANXX information.
        /// </remarks>
        public async Task<NPANXXResponse> CallNPANXXInfo(ServiceAvailabilityPOTSResponseEvent returnEventData, Stopwatch operationStopWatch, bool IsCanada = false)
        {
            _operationStopWatch = operationStopWatch;
            setupObservability();

            NPANXXResponse NPANXX = new NPANXXResponse();

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductId, QuoteDetailStatus.PendingNPANXX.ToString());

            var result = await _potsRepository.GetNPANXXInfo(returnEventData, IsCanada);
            NPANXX = result;

            return NPANXX;
        }

        /// <summary>
        /// Asynchronously saves the internal POTS response and updates the quote detail status.
        /// </summary>
        /// <param name="potsResponse">The PotsResponse object containing the internal POTS response data.</param>
        /// <param name="operationStopWatch">A Stopwatch object used to measure the time taken for the operation.</param>
        /// <returns>A Task&lt;int&gt; representing the result of the save operation. The integer value indicates the number of records affected.</returns>
        /// <remarks>
        /// This method performs the following actions:
        /// 1. Sets up observability for the operation.
        /// 2. Calls the SavePOTSInternalResponse method of the _potsRepository to save the internal POTS response.
        /// 3. Updates the quote detail status to SaveInternalPOTSResponse and then to PendingNPANXX using the UpdateQuoteDetailStatus method of the _quoteRepository.
        /// </remarks>
        public async Task<int> SaveInternalPOTSResponse(PotsResponse potsResponse, Stopwatch operationStopWatch)
        {
            _operationStopWatch = operationStopWatch;
            setupObservability();

            var result = await _potsRepository.SavePOTSInternalResponse(potsResponse);

            //Update status : still keeping PendingNPANXX status
            await _quoteRepository.UpdateQuoteDetailStatus(potsResponse.QuoteRequestLocationProductID, QuoteDetailStatus.SaveInternalPOTSResponse.ToString());
            await _quoteRepository.UpdateQuoteDetailStatus(potsResponse.QuoteRequestLocationProductID, QuoteDetailStatus.PendingNPANXX.ToString());
            return result;
        }

        /// <summary>
        /// Calls the PIM API to query for POTS service availability and updates the return event data with the response.
        /// </summary>
        /// <param name="quoteBusinessUnit">The business unit for which the quote is being requested.</param>
        /// <param name="quoteCurrencyType">The Currency Type, CAD or USD, that the Quote requested</param>
        /// <param name="returnEventData">The event data containing the quote request information and the response from the PIM API.</param>
        /// <param name="pots">The POTS response object containing the service availability information.</param>
        /// <param name="callEpikPIM">This variable is for determining PIM call to be made to EPIK or POTs.</param>
        /// <returns>A Task&lt;ServiceAvailabilityPOTSResponseEvent&gt; representing the updated return event data with the PIM API response.</returns>
        /// <exception cref="NullReferenceException">Thrown when a null reference is encountered during the PIM API call.</exception>
        /// <exception cref="Exception">Thrown when any other exception occurs during the PIM API call.</exception>
        public async Task<ServiceAvailabilityPOTSResponseEvent> CallPIMAPI(string quoteBusinessUnit, string quoteCurrencyType, ServiceAvailabilityPOTSResponseEvent returnEventData, PotsResponse pots, string companyId = "", bool callEpikPIM = false)
        {
            PimResponse pimResponse = null;

            _logger.LogInformation("Start Pim call - PartnerResponseID " + returnEventData.QuoteRequestId);

            try
            {
                if (callEpikPIM)
                {
                    pimResponse = await _pimService.QueryForEpik(returnEventData.QuoteRequestLocationProductId, "3", quoteBusinessUnit, companyId: companyId);                   
                }
                else
                {
                    pimResponse = await _pimService.QueryPIMApiForPOTS(quoteBusinessUnit, quoteCurrencyType, returnEventData.QuoteRequestLocationProductId, pots, companyId: companyId);
                }

            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (4b562453-af85-45df-80f5-3698d86a1d14) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                returnEventData.comment = "PIM " + "Failed";
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (0d8c3edc-96cf-46bd-8c83-ce0bcfad53e0) Exception: {ex.Message}");
                returnEventData.comment = "PIM " + "Failed";
            }
            finally
            {

            }

            return returnEventData;
        }

        /// <summary>
        /// Sets up a timer to trigger a specified event at regular intervals.
        /// </summary>
        /// <remarks>
        /// This method initializes a timer with a 5-minute interval and associates it with the OnTimedEvent method.
        /// If the timer is already initialized but not running, it starts the timer.
        /// </remarks>
        private void setupObservability()
        {
            _logger.LogInformation("Setting up timers");
            if (aTimer == null)
            {
                aTimer = new System.Timers.Timer(5000 * 60); //Every 5 minute check 
                aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent);
                aTimer.Start();
            }
            else
            {
                //see if it is running
                if (!aTimer.Enabled)
                {
                    aTimer.Start();
                }
            }
        }

        /// <summary>
        /// Handles the event when the timer elapses a specified interval.
        /// </summary>
        /// <param name="source">The source of the event, typically the timer object.</param>
        /// <param name="e">The event data containing the elapsed time information.</param>
        /// <remarks>
        /// This method is called when the timer reaches the specified interval. It logs the elapsed time
        /// and checks if the elapsed time is greater than or equal to 2 hours (in milliseconds).
        /// If the condition is met, it sets the '_stopCurrentProcess' flag to true, logs the information,
        /// and closes the timer.
        /// </remarks>
        private void OnTimedEvent(object source, ElapsedEventArgs e)
        {
            _logger.LogInformation("Timer check - elapsed: " + _operationStopWatch.ElapsedMilliseconds);

            if (_operationStopWatch.ElapsedMilliseconds >= (2 * 60 * 60 * 100))
            {
                // close out current request - 
                _logger.LogInformation("Timer check - killing process time elapsed : " + _operationStopWatch.ElapsedMilliseconds + " and target: " + (2 * 60 * 60 * 100));
                _stopCurrentProcess = true;
                aTimer.Close();
            }
        }      
    }
}
