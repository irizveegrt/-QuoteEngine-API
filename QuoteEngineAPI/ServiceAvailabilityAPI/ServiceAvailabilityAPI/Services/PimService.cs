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

        public async Task<PimResponse>  QueryPIMApi(int quoteRequestLocationProductID,
                        List<Connected2FiberResponseDto> _connectFiberResponseList,
                        List<PimSearch> _pimSearchList )
        {
            PimResponse pimResponse = null;
            decimal? A3DownloadSpeedInKbps = null;  decimal? A3UploadSpeedInKbps = null;

            try
            {
                //1. Get Speeds
                Connected2FiberResponseDto connectedResponse = _connectFiberResponseList.FirstOrDefault(); //Supposed to be single record like Comcast/ Verizon etc
                A3DownloadSpeedInKbps = (Convert.ToInt32(connectedResponse.DownloadCircuitSpeedinMbps) * 1024);
                A3UploadSpeedInKbps = (Convert.ToInt32(connectedResponse.UploadCircuitSpeedinMbps) * 1024);

                //2.Request Saving
                List<int> _partnerResponseLocationProductID = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();

                //2.1Request is saving for only unique locationProductId
                int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_partnerResponseLocationProductID, Convert.ToInt32(InternalSourceType.PIM));

                //3. PIM API call
                _logger.LogInformation("Get PIM Token");
                var access_token = PIMHandler.GetToken(_config.PIMAPIConfig.PimAuthUrl, _config.PIMAPIConfig.PimClientID, _config.PIMAPIConfig.PimClientSecret);

                _logger.LogInformation("Received PIM Token And Do Batch productlocations");
                var _pimRequestBodyJson = JsonConvert.SerializeObject(_pimSearchList.ToArray());
                using JsonDocument _pimRequestJsonDoc = JsonDocument.Parse(_pimRequestBodyJson);
                JsonElement _pimRequestBodyJsonElement = _pimRequestJsonDoc.RootElement;

                _logger.LogInformation("Pim Request JSON of {0} - {1}", quoteRequestLocationProductID.ToString(), _pimRequestBodyJsonElement.ToString());

                var pimClient = new RestClient(_config.PIMAPIConfig.PimBaseUrl);
                var pimRequest = new RestRequest()
                    .AddHeader("Authorization", "Bearer " + access_token)
                    .AddHeader("Content-Type", "application/json")
                    .AddJsonBody(_pimRequestBodyJsonElement);
                pimResponse = await pimClient.PostAsync<PimResponse>(pimRequest);

                _logger.LogInformation("Received PIM Response ");

                //4 PIM API Response
                if (pimResponse.status == "success")
                {

                    List<PimProduct> pimResponseData = pimResponse.data.ToList();

                    //4.1 Filter multiple Service records by Greater and Equal to speed
                    #region Find Right min speed
                    var _multipleRecords = pimResponseData.Where(r => r.productType=="Service" && r.hasErrors==false).ToList();
                    if (_multipleRecords != null)
                    {
                        var _recordFilteredBySpeed = _multipleRecords
                            .Where(r => r.downloadSpeedInKbps >= A3DownloadSpeedInKbps && r.uploadSpeedInKbps >= A3UploadSpeedInKbps)
                            .OrderBy(dw => dw.downloadSpeedInKbps).ThenBy(up => up.uploadSpeedInKbps)
                            .GroupBy(data => data.callerQueryId)
                            .Select(x => x.FirstOrDefault()).ToList().FirstOrDefault();

                        pimResponseData.RemoveAll(s => s.productType == "Service" && s.index != _recordFilteredBySpeed.index);
                    }


                    #endregion

                    int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(RequestDbId, pimResponseData, null);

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
