using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using ServiceAvailabilityAPI.Repositories;

namespace ServiceAvailabilityAPI.Services
{
    public class DIAService
    {
        #region Fields
        private readonly ILogger<DIAService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
       
        #endregion
        public DIAService(ILogger<DIAService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, NetworkIntelligenceRepository networkIntelligenceRepository)
        {
            _logger = logger; _config = config.CurrentValue; _quoteRepository = quoteRepository; 
        }

        /// <summary>
        /// Return Search request resultset with addition records and Also return GraniteDefaultRateAndCost to overwrite PartnerResponse cost
        /// //Return IP Block Selected Granite Cost and Rate in __graniteDefaultRateAndCost, to apply after receiving PIM response
        /// </summary>
        /// <param name="_searchList"></param>
        /// <param name="graniteDefaultRateAndCost"></param>
        /// <returns></returns>
        public async Task<(List<PimSearch>, GraniteDefaultRateAndCost)> GetPIMSearchRecord_DIA(IEnumerable<dynamic> _searchList,  List<GraniteDefaultRateAndCost> graniteDefaultRateAndCost)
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

        
    }
}
