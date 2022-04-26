using Domain.Configuration;
using Domain.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using QE.Business.Entities;
using RestSharp;
using ServiceAvailabilityAPI.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace ServiceAvailabilityAPI.Services
{
    public class PimService
    {
        int _quoteRequestLocationProductIDs;

        #region Fields
        private readonly ILogger<PimService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
       
        #endregion

        public PimService(ILogger<PimService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository)
        {
            _logger = logger; _config = config.CurrentValue; _quoteRepository = quoteRepository; 
           
        }

        public async Task<PimResponse>  QueryPIMApi(List<PimSearch> _pimSearchList, int quoteRequestLocationProductID)
        {
            PimResponse pimResponse = null;

            List<int> _partnerResponseLocationProductID = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();

            int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_partnerResponseLocationProductID, Convert.ToInt32(InternalSourceType.PIM));
            try
            {
                _logger.LogInformation("Get PIM Token");
                var access_token = PIMHandler.GetToken(_config.PIMAPIConfig.PimAuthUrl, _config.PIMAPIConfig.PimClientID, _config.PIMAPIConfig.PimClientSecret);

                _logger.LogInformation("Received PIM Token And Do Batch productlocations");
                var _pimRequestBodyJson = JsonConvert.SerializeObject(_pimSearchList.ToArray());
                using JsonDocument _pimRequestJsonDoc = JsonDocument.Parse(_pimRequestBodyJson);
                JsonElement _pimRequestBodyJsonElement = _pimRequestJsonDoc.RootElement;

                var pimClient = new RestClient(_config.PIMAPIConfig.PimBaseUrl);
                var pimRequest = new RestRequest()
                    .AddHeader("Authorization", "Bearer " + access_token)
                    .AddHeader("Content-Type", "application/json")
                    .AddJsonBody(_pimRequestBodyJsonElement);
                pimResponse = await pimClient.PostAsync<PimResponse>(pimRequest);

                _logger.LogInformation("Received PIM Response ");

                if (pimResponse.status == "success")
                {
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(RequestDbId, pimResponse.data.ToList(), null);

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductID, QuoteDetailStatus.CompletedPIM.ToString());
                    
                }
                else
                {
                    pimResponse = null;
                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(RequestDbId, null, null, "Bad Request Error");

                    //Update status
                    await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductID, QuoteDetailStatus.ErrorPIM.ToString());
                }


            }
            catch (Exception e)
            {
                _logger.LogError("Exception thrown - PIM API call " + e.Message.ToString());
               
            }
            

            return pimResponse;
        }
    }
}
