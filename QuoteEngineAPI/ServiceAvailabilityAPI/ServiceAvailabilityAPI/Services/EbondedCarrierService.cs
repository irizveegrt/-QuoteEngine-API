using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Domain.Configuration;
using ServiceAvailabilityAPI.Repositories;
using EventBus.Messages.Events;
using ServiceAvailabilityAPI.Models;
using QE.Business.Entities;
using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;
using NAPService;
using System.ServiceModel;
using System.Data;
using Newtonsoft.Json;
using RestSharp;

namespace EbondedCarrier.Services
{
    public class EbondedCarrierService
    {
        private readonly ILogger<EbondedCarrierService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly EbondedCarrierRepository _ebondedCarrierRepository;
        private readonly NAPServicePort _napServicePort;

        //private readonly NAPServicePortChannel _napPort;

        public EbondedCarrierService(ILogger<EbondedCarrierService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, EbondedCarrierRepository ebondedCarrierRepository, NAPServicePort napServicePort )
        {
            _logger = logger; _config = config.CurrentValue; _quoteRepository = quoteRepository; _ebondedCarrierRepository = ebondedCarrierRepository; _napServicePort = napServicePort;

        }

        public async Task<EbondedCarrierResponse> QueryComcastPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;

            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal", ebondedCarrierEvent);
                if(ebondedCarrierEvent == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal - IS NULL");
                    return dto;
                }
                //Update status: PendingDirectCarrier :todo by locationProductID for single product
                foreach (int productId in ebondedCarrierEvent.QuoteRequestLocationProductIds)
                    await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.NationalAccountPrequal),
                    ebondedCarrierEvent.QuoteRequestLocationId);


                Location location = ebondedCarrierEvent.Locations[0];
                PrequalifyOrderRequestType comcastRequest = new PrequalifyOrderRequestType();

                //Add AuthToken and URL
                comcastRequest.authToken = _config.ComastAPIConfig.AuthToken;

                //Add Location to Request
                comcastRequest.siteDetails = new SiteDetails();

                comcastRequest.siteDetails.address1 = location.Street;
                comcastRequest.siteDetails.address2 = "";
                comcastRequest.siteDetails.city = location.City;
                comcastRequest.siteDetails.state = location.State;
                comcastRequest.siteDetails.zipCode = location.Zip;

                var binding = new BasicHttpsBinding();
                var endpoint = new EndpointAddress(new Uri(_config.ComastAPIConfig.AuthUrl));
                dynamic channelFactory = new ChannelFactory<NAPServicePort>(binding, endpoint);
                var serviceClient = channelFactory.CreateChannel();
                PrequalifyOrderResponseType result = await serviceClient.prequalifyOrderAsync(comcastRequest);
                channelFactory.Close();

                //Save Comcast Response
                var _productId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];
                if (await _ebondedCarrierRepository.SaveComcastRepsonse(ComcastMapper(result, requestId, _productId), ebondedCarrierEvent.QuoteRequestId, ebondedCarrierEvent.QuoteRequestLocationId))
                {
                    dto = new();
                    dto.QuoteRequestId = requestId;
                    dto.QuoteRequestLocationId = _productId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = result;
                    dto.Status = "success";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("EbondedCarrierService Failed QueryComcastPrequal", ex.Message);

                if (ebondedCarrierEvent != null)
                {
                    //Update status: PendingDirectCarrier :todo by locationProductID for single product
                    foreach (int productId in ebondedCarrierEvent.QuoteRequestLocationProductIds)
                        await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.FootprintFailed.ToString());
                }

            }
            return dto;
        }

        public async Task<EbondedCarrierResponse> QueryVerziontPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;

            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryVerziontPrequal", ebondedCarrierEvent);
                if (ebondedCarrierEvent == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryVerziontPrequal - IS NULL");
                    return dto;
                }

                //Update status: PendingDirectCarrier :todo by locationProductID for single product
                foreach (int productId in ebondedCarrierEvent.QuoteRequestLocationProductIds)
                    await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.NationalAccountPrequal),
                    ebondedCarrierEvent.QuoteRequestLocationId);


                Location location = ebondedCarrierEvent.Locations[0];

                //get Access Token
                var access_token = ServiceAvailabilityAPI.PIMHandler.GetToken(_config.VerizonAPIConfig.TokenUrl, _config.VerizonAPIConfig.ClientId, _config.VerizonAPIConfig.ClientSecret);

                //get Rest Clients
                //var verizonTokenClient = new RestClient(_config.VerizonAPIConfig.TokenUrl);
                var verizonClient = new RestClient(_config.VerizonAPIConfig.TokenUrl);

         



                var result = new DataTable();
                //Save Verizon Response
                var _productId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];
                if (await _ebondedCarrierRepository.SaveVerizonRepsonse(VerizonMapper(result, requestId, _productId), ebondedCarrierEvent.QuoteRequestId, ebondedCarrierEvent.QuoteRequestLocationId))
                {
                    dto = new();
                    dto.QuoteRequestId = requestId;
                    dto.QuoteRequestLocationId = _productId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = result;
                    dto.Status = "success";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("EbondedCarrierService Failed QueryVerziontPrequal", ex.Message);

                if (ebondedCarrierEvent != null)
                {
                    //Update status: PendingDirectCarrier :todo by locationProductID for single product
                    foreach (int productId in ebondedCarrierEvent.QuoteRequestLocationProductIds)
                        await _quoteRepository.UpdateQuoteDetailStatus(productId, QuoteDetailStatus.FootprintFailed.ToString());
                }

            }
            return dto;
        }

        #region mappers
        #region Comcast
        private DataTable ComcastMapper(PrequalifyOrderResponseType comcastResponse, int RequestID, int QuoteLocationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.ComcastTable();
            DataRow dr = dt.NewRow();


                dr["RequestID"] = RequestID;
                dr["QuoteLocationProductID"] = QuoteLocationProductID;
                dr["ErrorMessage"] = comcastResponse.orderDetails.message;
                dr["ServiceabilityId"] = comcastResponse.orderDetails.serviceabilityId;
                dr["Address1"] = comcastResponse.orderDetails.siteDetails.address1;
                dr["Address2"] = comcastResponse.orderDetails.siteDetails.address2;
                dr["City"] = comcastResponse.orderDetails.siteDetails.city;
                dr["State"] = comcastResponse.orderDetails.siteDetails.state;
                dr["ZipCode"] = comcastResponse.orderDetails.siteDetails.zipCode;

                dr["PrequalResults"] = comcastResponse.orderDetails.siteDetails.prequalResults;
                dr["PrequalMappedStatus"] = comcastMappedStatus(comcastResponse.orderDetails.siteDetails.prequalResults);


                //dr["GraniteProductFamily"] = "Broadband";
                //dr["GraniteProductType"] = "";
                //dr["GraniteProductDescription"] = "INTERNET ACCESS";
                //dr["GraniteProductGroup"] = "";
                //dr["GraniteProductDetail1"] = "";
                //dr["GraniteProductDetail2"] = "";
                //dr["GraniteProductDetail3"] = "";
                //dr["GraniteAccessType"] = "CABLE";
                //dr["GraniteVendor"] = "";
                //dr["GraniteSpeed"] = "";
                //dr["GraniteSpeedUnit"] = "";

            dt.Rows.Add(dr);
         
            return dt;
        }
        private string comcastMappedStatus(string requalResponse)
        {
            return requalResponse switch
            {
                "Existing Comcast Network at Address" => "Passed",
                "Comcast Network in Close Proximity" => "Passed",
                "Comcast Service Nearby" => "Passed",
                "Comcast Services Identified at address" => "Passed",
                "In Comcast Territory" => "Passed",
                "Invalid Address - Zip Code in Comcast Territory" => "Passed",
                "Invalid Address - Zip Code not in Comcast Territory" => "Failed",
                "Not in Comcast Territory" => "Failed",
                _ => "Failed",
            };
        }
        #endregion
        #region Verzion
        private DataTable VerizonMapper(DataTable verizonReposne, int RequestID, int QuoteLocationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.ComcastTable();
            DataRow dr = dt.NewRow();



            return dt;
        }


        private string verisonMappedStatus(string requalResponse)
        {
            return requalResponse switch
            {
                "Existing Comcast Network at Address" => "Passed",
                "Comcast Network in Close Proximity" => "Passed",
                "Comcast Service Nearby" => "Passed",
                "Comcast Services Identified at address" => "Passed",
                "In Comcast Territory" => "Passed",
                "Invalid Address - Zip Code in Comcast Territory" => "Passed",
                "Invalid Address - Zip Code not in Comcast Territory" => "Failed",
                "Not in Comcast Territory" => "Failed",
                _ => "Failed",
            };
        }

        #endregion
        #endregion
    }
}
