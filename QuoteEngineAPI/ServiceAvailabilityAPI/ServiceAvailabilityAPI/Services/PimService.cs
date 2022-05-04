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

        public async Task<PimResponse> ConnectPIMApi(List<PimSearch> _pimSearchList)
        {   
            PimResponse pimResponse = null;

            // PIM API call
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

            _logger.LogInformation("Pim Request JSON  {0}", _pimRequestBodyJsonElement.ToString());

            return pimResponse;
        }

        public async Task<PimResponse>  QueryPIMApi(int quoteRequestLocationProductID,
                        List<PimSearch> _pimSearchList )
        {
            PimResponse pimResponse = null; int RequestDbId ;

            try
            {
                // Request Saving
                List<int> _partnerResponseLocationProductID = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();

                RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_partnerResponseLocationProductID, Convert.ToInt32(InternalSourceType.PIM));

                _logger.LogInformation("Pim Request JSON of {0}", quoteRequestLocationProductID.ToString());
                 pimResponse = await ConnectPIMApi(_pimSearchList);

                //PIM API Response
                if (pimResponse.status == "success")
                {

                    List<PimProduct> pimResponseData = pimResponse.data.ToList();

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

        public async Task<PimResponse> QueryPIMApi(int quoteRequestLocationProductID,
                        List<Connected2FiberResponseDto> _connectFiberResponseList,
                        List<PimSearch> _pimSearchList)
        {
            PimResponse pimResponse = null; int RequestDbId;
            decimal? A3DownloadSpeedInKbps = null; decimal? A3UploadSpeedInKbps = null;
            int? A3ipQuantity = null;
            try
            {
                //1. Get A4 Speeds, IpQuantity
                Connected2FiberResponseDto connectedResponse = _connectFiberResponseList.FirstOrDefault(); //Supposed to be single record like Comcast/ Verizon etc
                A3DownloadSpeedInKbps = connectedResponse.DownloadCircuitSpeedinMbps * 1024;
                A3UploadSpeedInKbps = connectedResponse.UploadCircuitSpeedinMbps * 1024;
                A3ipQuantity = connectedResponse.A3IpQuantity;

                //2.Request Saving
                List<int> _partnerResponseLocationProductID = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();

                //2.1Request is saving for only unique locationProductId
                RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_partnerResponseLocationProductID, Convert.ToInt32(InternalSourceType.PIM));

                _logger.LogInformation("Pim Request JSON of {0}", quoteRequestLocationProductID.ToString());
                pimResponse = await ConnectPIMApi(_pimSearchList);

                //4 PIM API Response
                if (pimResponse.status == "success")
                {

                    List<PimProduct> pimResponseData = pimResponse.data.ToList();

                    //4.1 Filter multiple Service records by Greater and Equal to speed
                    #region RuleNo_BB001 Find Right min speed - MRC
                    var _multipleRecords = pimResponseData.Where(r => r.productType == "Service" && r.productDetail2 == "MONTHLY SERVICE" && r.hasErrors == false).ToList();
                    if (_multipleRecords != null)
                    {
                        var _recordFilteredBySpeed = _multipleRecords
                            .Where(r => r.downloadSpeedInKbps >= A3DownloadSpeedInKbps && r.uploadSpeedInKbps >= A3UploadSpeedInKbps)
                            .OrderBy(dw => dw.downloadSpeedInKbps).ThenBy(up => up.uploadSpeedInKbps)
                            .GroupBy(data => data.callerQueryId)
                            .Select(x => x.FirstOrDefault()).ToList().FirstOrDefault();

                        pimResponseData.RemoveAll(s => s.productType == "Service" && s.productDetail2 == "MONTHLY SERVICE" && s.hasErrors == false 
                                && s.index != _recordFilteredBySpeed.index);
                    }

                    //Find IP Block IPQuantity 
                    var _multipleRecordsIPqty = pimResponseData.Where(r => r.productType.ToUpper() == "FEATURE" && r.productDetail2 == "IP BLOCK" && r.hasErrors == false).ToList();
                    if (_multipleRecordsIPqty != null)
                    {
                        var _recordFilteredByIpQty = _multipleRecordsIPqty
                            .Where(i => i.ipQuantity >=A3ipQuantity)
                            .OrderBy(or=>or.ipQuantity)
                            .FirstOrDefault();
                        if (_recordFilteredByIpQty==null)
                        {
                            _recordFilteredByIpQty = _multipleRecordsIPqty
                           .OrderByDescending(or => or.ipQuantity)
                           .FirstOrDefault();
                        }

                        pimResponseData.RemoveAll(s => s.productType.ToUpper() == "FEATURE" && s.productDetail2 == "IP BLOCK" && s.hasErrors == false
                                && s.index != _recordFilteredByIpQty.index);
                    }

                    //Find Installation ProductAlias=null
                    var _multipleRecordsIPBlock = pimResponseData.Where(r => r.productType == "Service" && r.productDetail2 == "INSTALLATION" && r.hasErrors == false).ToList();
                    if (_multipleRecords != null)
                    {
                        var _recordFilteredByProductAlias = _multipleRecordsIPBlock
                            .Where(p => p.productAlias == "N/A")
                            .FirstOrDefault();

                        pimResponseData.RemoveAll(s => s.productType == "Service" && s.productDetail2 == "INSTALLATION" && s.hasErrors == false
                                && s.index != _recordFilteredByProductAlias.index);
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
