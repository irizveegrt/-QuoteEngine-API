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

        public async Task<bool> QueryNoMatchVendor(int quoteRequestLocationProductId)
        {
           
            _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal -", quoteRequestLocationProductId);

            //Update status: PendingDirectCarrier
            await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.NoEbondedCarrierFound.ToString());

            return true;

        }
                
        public async Task<EbondedCarrierResponse> QueryComcastPrequal(Location location,int quoteRequestLocationProductId)
        {
            EbondedCarrierResponse dto = null;

            _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal -", quoteRequestLocationProductId);

            try
            {
                //Update status: PendingDirectCarrier
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.PendingDirectCarrier.ToString());

                int requestId = await _quoteRepository.SaveQueryRequest(Convert.ToInt32(Domain.Model.ServiceRequestType.NationalAccountPrequal),
                    quoteRequestLocationProductId);

                PrequalifyOrderRequestType comcastRequest = new PrequalifyOrderRequestType();

                //Add AuthToken and URL
                comcastRequest.authToken = _config.ComastAPIConfig.ComcastAuthToken;

                //Add Location to Request
                comcastRequest.siteDetails = new SiteDetails();

                comcastRequest.siteDetails.address1 = location.Street;
                comcastRequest.siteDetails.address2 = "";
                comcastRequest.siteDetails.city = location.City;
                comcastRequest.siteDetails.state = location.State;
                comcastRequest.siteDetails.zipCode = location.Zip;

                var binding = new BasicHttpsBinding();
                var endpoint = new EndpointAddress(new Uri(_config.ComastAPIConfig.ComastURL));
                dynamic channelFactory = new ChannelFactory<NAPServicePort>(binding, endpoint);
                var serviceClient = channelFactory.CreateChannel();
                PrequalifyOrderResponseType result = await serviceClient.prequalifyOrderAsync(comcastRequest);
                channelFactory.Close();

                //Save Concast Response
                if (await _ebondedCarrierRepository.SaveComcastRepsonse(
                        ComcastMapper(result, requestId, quoteRequestLocationProductId),
                        quoteRequestLocationProductId))
                {
                    dto = new();
                    //dto.QuoteRequestId = requestId;
                    dto.QuoteRequestLocationProductId = quoteRequestLocationProductId;
                    dto.RequestId = requestId;
                    dto.PrequalResponse = result;
                    dto.Status = "success";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("EbondedCarrierService Failed QueryComcastPrequal", ex.Message);

                //Update status: FootprintFailed
                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.FootprintFailed.ToString());
            }
            return dto;
        }
        
        public async Task<EbondedCarrierResponse> QueryComcastPrequal(ConnectedToFiberBroadbandEvent ebondedCarrierEvent)
        {
            EbondedCarrierResponse dto = null;
            int quoteRequestLocationProductId = 0;
            try
            {
                _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal", ebondedCarrierEvent);
                if(ebondedCarrierEvent == null || ebondedCarrierEvent.QuoteRequestLocationProductIds==null)
                {
                    _logger.LogInformation("EbondedCarrierService:QueryComcastPrequal - IS NULL");
                    return dto;
                }
                if (ebondedCarrierEvent.Locations == null)
                {
                    _logger.LogInformation("EbondedCarrierService:Location - IS MISSING");
                    return dto;
                }
                if (ebondedCarrierEvent.QuoteRequestLocationProductIds == null)
                {
                    _logger.LogInformation("EbondedCarrierService:QuoteRequestLocationProductIds - 1 quoteRequestLocationProductId IS REQUIRED");
                    return dto;
                }

                quoteRequestLocationProductId = ebondedCarrierEvent.QuoteRequestLocationProductIds[0];

                dto = await QueryComcastPrequal(ebondedCarrierEvent.Locations,quoteRequestLocationProductId);

               
            }
            catch (Exception ex)
            {
                _logger.LogError("EbondedCarrierService Failed QueryComcastPrequal", ex.Message);
            }
            return dto;
        }
        private DataTable ComcastMapper(PrequalifyOrderResponseType comcastResponse, int RequestID, int QuoteLocationProductID)
        {
            DataTable dt = _ebondedCarrierRepository.ComcastTable();
            DataRow dr = dt.NewRow();


                dr["RequestID"] = RequestID;
                dr["QuoteLocationProductID"] = QuoteLocationProductID;
                dr["ErrorMessage"] = "No Message From Cash ";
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
    }
}
