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

namespace ServiceAvailabilityAPI.Services
{
    public class POTSService
    {
        #region Fields
        private readonly ILogger<POTSService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly POTSRepository _potsRepository;
        private readonly PimService _pimService;
        private Stopwatch _operationStopWatch;
        private bool _stopCurrentProcess;
        private System.Timers.Timer aTimer = null;
        #endregion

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

        public async Task<NPANXXResponse> CallNPANXXInfo(ServiceAvailabilityPOTSResponseEvent returnEventData, Stopwatch operationStopWatch)
        {
            _operationStopWatch = operationStopWatch;
            setupObservability();

            NPANXXResponse NPANXX = new NPANXXResponse();

            //Update status
            await _quoteRepository.UpdateQuoteDetailStatus(returnEventData.QuoteRequestLocationProductId, QuoteDetailStatus.PendingNPANXX.ToString());

            var result = await _potsRepository.GetNPANXXInfo(returnEventData);
            NPANXX = result;

            return NPANXX;
        }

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

        public async Task<ServiceAvailabilityPOTSResponseEvent> CallPIMAPI(string quoteBusinessUnit, ServiceAvailabilityPOTSResponseEvent returnEventData, PotsResponse pots)
        {
            PimResponse pimResponse = null;

            _logger.LogInformation("Start Pim call - PartnerResponseID " + returnEventData.QuoteRequestId);

            try
            {
                pimResponse = await _pimService.QueryPIMApiForPOTS(quoteBusinessUnit, returnEventData.QuoteRequestLocationProductId, pots);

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
