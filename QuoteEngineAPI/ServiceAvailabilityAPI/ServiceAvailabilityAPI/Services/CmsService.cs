using Domain.Configuration;
using Domain.Model;
using DomainQE.Repositories;
using EventBus.Messages.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using QuoteRepository = ServiceAvailabilityAPI.Repositories.QuoteRepository;

namespace ServiceAvailabilityAPI.Services
{   
    public class CmsService
    {
        #region Fields
        private readonly ILogger<NetworkIntelligenceService> _logger;
        private readonly ServerConfiguration _config;
        private readonly QuoteRepository _quoteRepository;
        private readonly BroadbandRepository _broadbandRepository;
        private readonly CmsApiClient _cmsApiClient;
        #endregion

        public CmsService(ILogger<NetworkIntelligenceService> logger, IOptionsMonitor<ServerConfiguration> config, QuoteRepository quoteRepository, BroadbandRepository broadbandRepository, CmsApiClient cmsApiClient)
        {
            _logger = logger; _config = config.CurrentValue; _quoteRepository = quoteRepository; _broadbandRepository = broadbandRepository;
            _cmsApiClient = cmsApiClient;
        }

        public async Task<bool> QueryCmsApiForBroadBand(IBBRequest connectedToFiberBroadbandEvent, bool updateSql = true)
        {
            _logger.LogInformation("CMSService:QueryCmsApi LocationID- ", connectedToFiberBroadbandEvent.QuoteRequestLocationId);

            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>(); CmsApiResponseWrapper cmsApiResponseWrapper = null;

            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                foreach (int quoteRequestLocationProductId in connectedToFiberBroadbandEvent.QuoteRequestLocationProductIds)
                {
                    cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(quoteRequestLocationProductId);

                    if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                    {
                        foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                        {
                            cmsApiRequests.Add(new CmsApiRequest(cmsProductDetailsDto));
                        }

                        //RequestID
                        List<int> _PIMResponseIds = cmsApiRequests.Select(i => Convert.ToInt32(i.CallerQueryId)).ToList();
                        int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_PIMResponseIds, Convert.ToInt32(InternalSourceType.CMS));

                        cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests);

                        if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                        {
                            if (await _broadbandRepository.SaveCmsApiResponse(RequestDbId, cmsApiResponseWrapper))
                            {
                                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.CompletedCMS.ToString());
                                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.CompletedPIM.ToString());
                                continue;
                            }
                            else //saved failed
                            {

                            }

                        }
                        //else //No returned from CMS Api or save failed
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.ErrorCMS.ToString());

                        }

                    }
                    else
                    {
                        _logger.LogInformation("No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct](" + quoteRequestLocationProductId + "), skipping...");
                        //update status- Final 
                        await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.NoPIMProductFound.ToString());

                    }


                }//end for loop



            }
            catch (Exception ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message); _logger.LogError("NetworkIntelligenceService:QueryCmsApi", ex);
                return false;
            }

            return true;
        }

        public async Task<bool> QueryCmsApiForEquipment(int quoteRequestLocationProductId, bool updateSql = true)
        {
            _logger.LogInformation("CMSService:QueryCmsApi ProductLocationID - ", quoteRequestLocationProductId);

            var cmsProductDetailsDtos = new List<CmsProductDetailsDto>(); CmsApiResponseWrapper cmsApiResponseWrapper = null;

            var cmsApiRequests = new List<CmsApiRequest>();
            try
            {
                    cmsProductDetailsDtos = await _broadbandRepository.GetCmsProductDetails(quoteRequestLocationProductId);

                    if (cmsProductDetailsDtos != null && cmsProductDetailsDtos.Count > 0)
                    {
                        foreach (var cmsProductDetailsDto in cmsProductDetailsDtos)
                        {
                            cmsApiRequests.Add(new CmsApiRequest(cmsProductDetailsDto));
                        }

                        //RequestID
                        List<int> _PIMResponseIds = cmsApiRequests.Select(i => Convert.ToInt32(i.CallerQueryId)).ToList();
                        int RequestDbId = await _quoteRepository.SaveInternalServiceRequestDB(_PIMResponseIds, Convert.ToInt32(InternalSourceType.CMS));

                        cmsApiResponseWrapper = await _cmsApiClient.Query(cmsApiRequests);

                        if (RequestDbId != -1 || cmsApiResponseWrapper != null)
                        {
                            if (await _broadbandRepository.SaveCmsApiResponse(RequestDbId, cmsApiResponseWrapper))
                            {
                                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.CompletedCMS.ToString());
                                await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.CompletedPIM.ToString());
                                
                            }
                            else //saved failed
                            {

                            }

                        }
                        //else //No returned from CMS Api or save failed
                        {
                            await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.ErrorCMS.ToString());

                        }

                    }
                    else
                    {
                        _logger.LogInformation("No CMS Product Details found [InternalService].[GetCMSDetailsByLocationProduct](" + quoteRequestLocationProductId + "), skipping...");
                        //update status- Final 
                        await _quoteRepository.UpdateQuoteDetailStatus(quoteRequestLocationProductId, QuoteDetailStatus.NoPIMProductFound.ToString());

                    }


               



            }
            catch (Exception ex)
            {
                cmsApiResponseWrapper = new CmsApiResponseWrapper(cmsApiRequests, ex.Message); _logger.LogError("NetworkIntelligenceService:QueryCmsApi", ex);
                return false;
            }

            return true;
        }

    }
}
