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
        private readonly DIARepository _diaRepository;
        private readonly BroadbandRepository _broadbandRepository;
        #endregion

        public PimService(ILogger<PimService> logger, IOptionsMonitor<ServerConfiguration> config,
            QuoteRepository quoteRepository, DIARepository diaRepository, BroadbandRepository broadbandRepository)
        {
            _logger = logger; _config = config.CurrentValue; 
            _quoteRepository = quoteRepository;
            _diaRepository = diaRepository;
            _broadbandRepository = broadbandRepository;
        }

        protected async Task<PimResponse> ConnectPIMApi(List<PimSearch> _pimSearchList)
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

        #region DIA Access
        //public async Task<PimResponse>  QueryPIMApi(int quoteRequestLocationProductID,
        //                List<PimSearch> _pimSearchList )
        //{
        //    PimResponse pimResponse = null; int RequestDbId = -1;

        //    try
        //    {
        //        // Request Saving
        //        List<int> _partnerResponseLocationProductID = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();

        //        RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_partnerResponseLocationProductID, Convert.ToInt32(InternalSourceType.PIM));

        //        _logger.LogInformation("Pim Request JSON of {0}", quoteRequestLocationProductID.ToString());
        //         pimResponse = await ConnectPIMApi(_pimSearchList);

        //        //PIM API Response
        //        if (pimResponse.status == "success")
        //        {

        //            List<PimProduct> pimResponseData = pimResponse.data.ToList();

        //            int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(RequestDbId, pimResponseData, null);

        //            //Update status
        //            await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductID, QuoteDetailStatus.CompletedPIM.ToString());

        //        }
        //        else
        //        {
        //            pimResponse = null;
        //            int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(RequestDbId, null, null, "Bad Request Error");

        //            //Update status
        //            await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductID, QuoteDetailStatus.ErrorPIM.ToString());
        //        }


        //    }
        //    catch (Exception e)
        //    {
        //        _logger.LogError("Exception thrown - PIM API call " + e.Message.ToString());

        //    }
            

        //    return pimResponse;
        //}

        public async Task<PimResponse> QueryPIMApiForDIA(int quoteRequestLocationProductId, int partnerResponseId, bool IsCallFromController=false)
        {
            _logger.LogInformation("QueryPIMApiBB for BroabBand QuoteRequestLocationProductId- ", quoteRequestLocationProductId);

            PimResponse _pimResponse = null;

            //Update status: ProductandPricingPending
            if(!IsCallFromController) await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.ProductandPricingPending.ToString());

            (int count, IEnumerable<dynamic> _searchList, List<GraniteDefaultRateAndCost> graniteDefaultRateAndCostList) 
                = await _diaRepository.GetServiceabilityResponse(partnerResponseId);

            //Todo: CMS calls: Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
            (List<PimSearch> _pimSearchList, GraniteDefaultRateAndCost _graniteDefaultRateAndCost) 
                = await GetPIMSearchRecord_DIA(_searchList, graniteDefaultRateAndCostList);

            List<int> _quoteRequestLocationProductIDs = _pimSearchList.Select(i => int.Parse(i.CallerQueryId.Split('-')[0])).ToList();

            int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_quoteRequestLocationProductIDs, Convert.ToInt32(InternalSourceType.PIM));

            _logger.LogInformation("Pim Request JSON of QuoteRequestLocationProductID {0}",quoteRequestLocationProductId.ToString());


            _pimResponse = await ConnectPIMApi(_pimSearchList); 


            _logger.LogInformation("Received PIM Response ");

            if (_pimResponse.status == "success")// && pimResponse.data.Length>0)
            {
                int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(RequestDbId, _pimResponse.data.ToList(), _graniteDefaultRateAndCost);

                //Update status
                if (!IsCallFromController) await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.CompletedPIM.ToString());

            }
            else
            {
                //Update status
                if (!IsCallFromController) await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.ErrorPIM.ToString());

                _pimResponse = null;
                //comment = "PIM " + "Failed";
                int ResponseDbId = await _quoteRepository.SaveInternalServiceResponseDB(RequestDbId, null, null, "Bad Request Error");

            }

            return _pimResponse;
        }

        /// <summary>
        /// Return Search request resultset with addition records and Also return GraniteDefaultRateAndCost to overwrite PartnerResponse cost
        /// //Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
        /// </summary>
        /// <param name="_searchList"></param>
        /// <param name="graniteDefaultRateAndCost"></param>
        /// <returns></returns>
        public async Task<(List<PimSearch>, GraniteDefaultRateAndCost)> GetPIMSearchRecord_DIA(IEnumerable<dynamic> _searchList, List<GraniteDefaultRateAndCost> graniteDefaultRateAndCost)
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();
            GraniteDefaultRateAndCost selGraniteCost = new GraniteDefaultRateAndCost();
            await Task.Run(() =>
            {

                int countMrc = 0;
                foreach (var item in _searchList)
                {
                    //string _statecode = string.IsNullOrEmpty(item.State) ? string.Empty : item.State;
                    //_statecode = item.GraniteProductDescription.ToString().Equals("DIA") ? null : _statecode;

                    //Product descp= "DIA" : 
                    if (item.AmountType == "NRC")  //NRC Installation
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = item.PartnerResponseLocationProductID.ToString(),
                                ProductFamily = "ACCESS",
                                ProductType = "SERVICE",
                                ProductGroup = "LAYER 3",
                                AccessType = item.GraniteAccessType,
                                ProductDetail1 = "SERVICE ACTIVATION",
                                ProductCodeDesc = "ACTIVATION",
                                ContractTerm = string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                            });

                    }
                    else if (item.AmountType == "MRC")
                    {
                        //1.Circuit
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                ProductFamily = "ACCESS",
                                ProductType = "SERVICE",
                                ProductGroup = "LAYER 3",
                                AccessType = item.GraniteAccessType,
                                ProductDetail1 = "MONTHLY SERVICE",
                                VendorName = item.GraniteVendor,
                                ContractTerm = string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                                DownloadSpeedInKbps = (Convert.ToInt32(item.GraniteSpeed) * 1024),
                                UploadSpeedInKbps = (Convert.ToInt32(item.GraniteSpeed) * 1024)

                            });

                        //2. DIA IP Block
                        if (item.A3IpQuantity >= 4)
                        {
                            listPimSearch.Add(
                                new PimSearch()
                                {
                                    CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                    ProductFamily = "ACCESS",
                                    ProductType = "FEATURE",
                                    ProductGroup = "LAYER 3",
                                    //AccessType = N/A 
                                    ProductDetail1 = "STATIC",  // IP type = "STATIC" / dynamic
                                    ProductDetail2 = "IP BLOCK",
                                    ProductAlias = "WAN",
                                    VendorName = item.GraniteVendor,
                                    ContractTerm = string.Concat(Convert.ToInt32(item.TermMonth) / 12, " YR"),
                                    IpQuantity = item.A3IpQuantity,
                                    //or productcodedesctiption= /24 - 256 IP Addresses
                                });
                        }

                        //3. Router/Equipment
                        if (Convert.ToBoolean(item.RouterRequested))
                        {
                            listPimSearch.Add(
                                    new PimSearch()
                                    {
                                        CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countMrc)),
                                        ProductFamily = "ACCESS",
                                        ProductType = "EQUIPMENT",
                                        ProductGroup = "RENTAL",
                                        //AccessType = N/A 
                                        ProductDesc = "UCPE",
                                        ProductDetail1 = "DEVICE", //ACCESSORY
                                        ProductCode = item.RouterPartNumber
                                    });
                        }
                    }



                }

                var IpQty = listPimSearch.Where(s => s.IpQuantity > 0).FirstOrDefault<PimSearch>().IpQuantity;
                selGraniteCost = graniteDefaultRateAndCost.Where(r => r.IPBlock.Contains(string.Format(" - {0} IP Addresses", IpQty))).FirstOrDefault();

            });

            return (listPimSearch, selGraniteCost);

        }

        #endregion

        #region BroadBand
        public async Task<PimResponse> QueryPIMApi(int quoteRequestLocationProductID,
                        List<Connected2FiberResponseDto> _connectFiberResponseList,
                        List<PimSearch> _pimSearchList)
        {
            PimResponse pimResponse = null; int RequestDbId;
            decimal? A3DownloadSpeedInKbps = null; decimal? A3UploadSpeedInKbps = null;
            int? A3ipQuantity = null;
            string grtVendorDecidedWhenMultipleVendorExist = string.Empty;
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

                    //4.1 MRC: Filter multiple Service records by Greater and Equal to speed
                    #region RuleNo_BB001 Find Right min speed - MRC
                    var _multipleRecords = pimResponseData.Where(r => r.productType.ToUpper() == "SERVICE" && r.productDetail2 == "MONTHLY SERVICE" && r.hasErrors == false).ToList();
                    if (_multipleRecords != null)
                    {
                        var _recordFilteredBySpeed = _multipleRecords
                            .Where(r => r.downloadSpeedInKbps >= A3DownloadSpeedInKbps && r.uploadSpeedInKbps >= A3UploadSpeedInKbps)
                            .OrderBy(dw => dw.downloadSpeedInKbps).ThenBy(up => up.uploadSpeedInKbps)
                            .GroupBy(data => data.callerQueryId)
                            .Select(x => x.FirstOrDefault()).ToList().FirstOrDefault();

                        grtVendorDecidedWhenMultipleVendorExist = _recordFilteredBySpeed.vendorName;

                        pimResponseData.RemoveAll(s => s.productType.ToUpper() == "SERVICE" && s.productDetail2 == "MONTHLY SERVICE" && s.vendorName == grtVendorDecidedWhenMultipleVendorExist 
                                && s.hasErrors == false 
                                && s.index != _recordFilteredBySpeed.index);

                        pimResponseData.RemoveAll(s => //s.productType == "Service" && s.productDetail2 == "MONTHLY SERVICE" &&
                                 s.vendorName != grtVendorDecidedWhenMultipleVendorExist //&& s.hasErrors == true
                                );
                    }

                    //Find IP Block IPQuantity 
                    var _multipleRecordsIPqty = pimResponseData
                                                    .Where(r => r.productType.ToUpper() == "FEATURE" && r.productDetail2 == "IP BLOCK" && r.vendorName == grtVendorDecidedWhenMultipleVendorExist 
                                                        && r.hasErrors == false).ToList();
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

                        pimResponseData.RemoveAll(s => s.productType.ToUpper() == "FEATURE" && s.productDetail2 == "IP BLOCK" && s.vendorName == grtVendorDecidedWhenMultipleVendorExist 
                                    && s.hasErrors == false
                                    && s.index != _recordFilteredByIpQty.index);

                        //pimResponseData.RemoveAll(s => s.productType.ToUpper() == "FEATURE" && s.productDetail2 == "IP BLOCK" 
                        //        && s.vendorName != grtVendorDecidedWhenMultipleVendorExist //&& s.hasErrors == true
                        //        );
                    }

                    //Find Installation ProductAlias=null
                    var _multipleRecordsIPBlock = pimResponseData
                                                    .Where(r => r.productType.ToUpper() == "SERVICE" && r.productDetail2 == "INSTALLATION" && r.vendorName == grtVendorDecidedWhenMultipleVendorExist  && r.hasErrors == false).ToList();
                    if (_multipleRecordsIPBlock != null)
                    {
                        var _recordFilteredByProductAlias = _multipleRecordsIPBlock
                            .Where(p => p.productAlias == "N/A")
                            .FirstOrDefault();

                        pimResponseData.RemoveAll(s => s.productType.ToUpper() == "SERVICE" && s.productDetail2 == "INSTALLATION" && s.vendorName == grtVendorDecidedWhenMultipleVendorExist && s.hasErrors == false
                                && s.index != _recordFilteredByProductAlias.index);

                        //pimResponseData.RemoveAll(s => s.productType == "Service" && s.productDetail2 == "INSTALLATION" 
                        //        && s.vendorName != grtVendorDecidedWhenMultipleVendorExist //&& s.hasErrors == true
                        //);

                    }

                    //Find MODEM 
                    var _multipleRecordsModem = pimResponseData
                                                    .Where(r => r.productType.ToUpper() == "EQUIPMENT" && r.productDesc == "MODEM" && r.vendorName == grtVendorDecidedWhenMultipleVendorExist && r.hasErrors == false).ToList();
                    if (_multipleRecordsModem != null)
                    {
                        var _recordFilteredByProductModem = _multipleRecordsModem
                            .FirstOrDefault();

                        pimResponseData.RemoveAll(s => s.productType.ToUpper() == "EQUIPMENT" && s.productDesc == "MODEM" 
                                && s.vendorName == grtVendorDecidedWhenMultipleVendorExist && s.hasErrors == false
                                && s.index != _recordFilteredByProductModem.index);

                        //pimResponseData.RemoveAll(s => s.productType.ToUpper() == "EQUIPMENT" && s.productDesc == "MODEM"
                        //&& s.vendorName != grtVendorDecidedWhenMultipleVendorExist //&& s.hasErrors == true
                        //);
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

        public async Task<PimResponse> QueryPIMApiForBB(int quoteRequestLocationProductId)
        {
            _logger.LogInformation("QueryPIMApiBB for BroabBand QuoteRequestLocationProductId- ", quoteRequestLocationProductId);

            PimResponse _pimResponse = null;

            //Update status: ProductandPricingPending
            await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.ProductandPricingPending.ToString());

            var _connectFiberResponseList = await _broadbandRepository.GetConnected2FiberResponse(quoteRequestLocationProductId);

            if (_connectFiberResponseList != null && _connectFiberResponseList.Count > 0)
            {
                foreach (Connected2FiberResponseDto dto in _connectFiberResponseList)
                {
                    List<Connected2FiberResponseDto> dtos = new();
                    dtos.Add(dto);
                    //List<PimSearch> _listPimSearchRecord = await GetPIMSearchRecord_BB(_connectFiberResponseList);
                    List<PimSearch> _listPimSearchRecord = await GetPIMSearchRecord_BB(dtos);
                    _pimResponse = await QueryPIMApi(quoteRequestLocationProductId, _connectFiberResponseList, _listPimSearchRecord);
                }
            }
            return _pimResponse;
        }

        protected async Task<List<PimSearch>> GetPIMSearchRecord_BB(List<Connected2FiberResponseDto> _connectFiberResponseList)
        {
            List<PimSearch> listPimSearch = new List<PimSearch>();

            await Task.Run(() =>
            {

                int countPimCall = 0;

                Connected2FiberResponseDto item = _connectFiberResponseList.FirstOrDefault(); //Supposed to return 1 record for 1 carrier
                var _term = item.Term.ToLower().Contains("mtm") ? item.Term.ToUpper() : string.Concat(item.Term.Trim(), " YR");
                
                string[] grtVendors = item.GraniteVendor.Split('/'); // Implemented for carrier like Alice- that has Granite Mapping vendors as Altice - Suddenlink/ Altice - Cablevision 

                //iterate by Vendor
                foreach (var itemGrtVendor in grtVendors)
                {

                    //1.Circuit
                    listPimSearch.Add(
                        new PimSearch()
                        {
                            CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countPimCall)),
                            ProductFamily = item.ProductFamily.ToUpper(),
                            ProductType = "SERVICE",
                            ProductGroup = item.GraniteProductGroup,
                            AccessType = item.GraniteAccessType,//cable
                            ProductDesc = "INTERNET ACCESS",
                            ProductDetail1 = item.IpType, //static or dynamic
                            ProductDetail2 = "MONTHLY SERVICE",
                            StateCode = item.State,
                            VendorName = itemGrtVendor,// item.GraniteVendor,
                            ContractTerm = _term
                        });

                    //2. BB IP Block
                    if (item.A3IpQuantity >= 1 && item.IpType.ToUpper().Equals("STATIC"))
                    {
                        listPimSearch.Add(
                            new PimSearch()
                            {
                                CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countPimCall)),
                                ProductFamily = item.ProductFamily,
                                ProductType = "FEATURE",
                                ProductGroup = item.GraniteProductGroup,
                                AccessType = item.GraniteAccessType,
                                ProductDesc = "INTERNET ACCESS",
                                ProductDetail1 = item.IpType,
                                ProductDetail2 = "IP BLOCK",

                                VendorName = itemGrtVendor, //item.GraniteVendor,
                                ContractTerm = _term,
                                //Get IpQuantity = item.A3IpQuantity or higher than this

                                StateCode = item.State
                                //ProductCode = string.Format("BB-CC-IP{0}-001", item.A3IpQuantity)//todo: remove later after Jillian remove duplicate

                            });
                    }

                    //3. Installation: 
                    if (item.Term.ToLower().Contains("mtm") || Convert.ToInt32(item.Term) < 3)
                    {
                        listPimSearch.Add(
                                  new PimSearch()
                                  {
                                      CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countPimCall)),
                                      ProductFamily = item.ProductFamily,
                                      ProductType = "SERVICE",
                                      ProductGroup = item.GraniteProductGroup,
                                      AccessType = item.GraniteAccessType,
                                      ProductDetail1 = item.IpType,
                                      ProductDetail2 = "INSTALLATION",
                                      VendorName = itemGrtVendor, //item.GraniteVendor,
                                      ContractTerm = _term,
                                      ProductAlias = null
                                  });


                    }

                    //4: Modem : Always Added
                    listPimSearch.Add(
                                  new PimSearch()
                                  {
                                      CallerQueryId = string.Format("{0}-{1}", item.PartnerResponseLocationProductID.ToString(), (++countPimCall)),
                                      ProductFamily = item.ProductFamily,
                                      ProductType = "EQUIPMENT",
                                      ProductDesc = "MODEM",
                                      ProductDetail1 = "DEVICE",
                                      VendorName = itemGrtVendor, //item.GraniteVendor,
                                      ContractTerm = _term,
                                      ProductCode = "BB-MO-001"
                                  });
                }




            });

            return listPimSearch;
        }

        #endregion
    }
}
