using Domain.Configuration;
using EbondedCarrier.Services;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NetworkIntelligence.Services;
using ServiceAvailabilityAPI.Model;
using ServiceAvailabilityAPI.Models;
using Domain.Model;
using Elastic.Apm.Api;

namespace ServiceAvailabilityAPI.Services
{
    /// <summary>
    /// The CarriersService class is responsible for querying the availability of various broadband vendors for a given location by making asynchronous calls to their respective prequalification APIs.
    /// </summary>
    /// <remarks>
    /// This class contains the following dependencies:
    /// - ILogger: For logging information.
    /// - ServerConfiguration: For accessing server configuration settings.
    /// - IPublishEndpoint: For publishing messages to a message broker.
    /// - EbondedCarrierService: For making asynchronous calls to broadband vendor prequalification APIs.
    /// - QuoteRepository: For retrieving broadband vendor information based on location.
    /// - PimService: For managing product information.
    /// - NetworkIntelligenceService: For managing network intelligence data.
    /// - CmsService: For managing content management system data.
    /// </remarks>
    public class CarriersService
    {
        #region Fields
        /// <summary>
        /// Represents a mechanism for logging. This field is read-only.
        /// </summary>
        private readonly ILogger _logger;

        /// <summary>
        /// Represents the server configuration settings. This field is read-only.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// Represents the endpoint to publish messages. This field is read-only.
        /// </summary>
        private readonly IPublishEndpoint _publishEndpoint;

        /// <summary>
        /// Represents the service for bonded carriers. This field is read-only.
        /// </summary>
        private readonly EbondedCarrierService _ebondedCarrierService;

        /// <summary>
        /// Represents the repository for quotes. This field is read-only.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CarriersService"/> class.
        /// </summary>
        /// <param name="logger">The logger.</param>
        /// <param name="config">The server configuration.</param>
        /// <param name="ebondedCarrierService">The bonded carrier service.</param>
        /// <param name="quoteRepository">The quote repository.</param>
        /// <param name="publishEndpoint">The publish endpoint.</param>
        public CarriersService(ILogger<CarriersService> logger, IOptionsMonitor<ServerConfiguration> config,
            EbondedCarrierService ebondedCarrierService,
            QuoteRepository quoteRepository,
            IPublishEndpoint publishEndpoint)
        {
            _logger = logger;
            _config = config.CurrentValue;
            _ebondedCarrierService = ebondedCarrierService;
            _quoteRepository = quoteRepository;
            _publishEndpoint = publishEndpoint;
        }

        /// <summary>
        /// Queries the Mobility Gateway API for Mobility Coverage Check
        /// </summary>
        /// <param name="quoteRequestLocationProductIds"></param>
        /// <param name="location"></param>
        /// <returns></returns>
        public async Task<bool> QueryMobilityPrequal(List<int> quoteRequestLocationProductIds, NetworkIntelligenceApiV6Location location)
        {
            bool result = true;
            List<string> carriers = new List<string> { "TMO", "VZW" };

            try
            {
                var tasks = carriers.Select(carrier =>
                    _ebondedCarrierService.QueryMobilityGateway(location, quoteRequestLocationProductIds.FirstOrDefault(), carrier)
                );

                var responses = await Task.WhenAll(tasks);

                foreach ( var response in responses )
                { 
                    if (response.IsSuccessful && response.Status.Equals("succes", StringComparison.InvariantCultureIgnoreCase) && response.PrequalResponse != null)
                    {
                        MobilityGatewayResponse mobilityResponse = response.PrequalResponse;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (a2d92485-1ad2-4391-9149-4b837a7347f3) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}");
                result = false;
            }
            catch (Exception ex)
            {
                _logger.LogError($"{LoggingUtils.GetCallerName()} (094e4236-fd75-4e62-a30e-c0f8c37d28ce) Exception: {ex.Message}");
                result = false;
            }

            return result;
        }

        /// <summary>
        /// Queries the availability of various broadband vendors for a given location by making asynchronous calls to their respective prequalification APIs.
        /// </summary>
        /// <param name="ebondedCarrierEvent">An IBBRequest object containing the location information and QuoteRequestLocationId for the query.</param>
        /// <param name="SourcType"> Represents ProductType </param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the QuoteRequestLocationId for the given location.
        /// 2. Truncates the Zip code to its standard 5-digit format.
        /// 3. Retrieves the list of broadband vendors for the given location.
        /// 4. Iterates through the list of vendors and makes asynchronous calls to their respective prequalification APIs.
        /// 5. Logs the success or failure of each API call.
        /// </remarks>
        public async Task<List<EbondedCarrierResponse>> QueryEbondedVendors(int quoteRequestLocationId, NetworkIntelligenceApiV6Location locations, string SourcType)
        {
            _logger.LogInformation("EbondedCarrierService for QuoteLocationID: {0}", quoteRequestLocationId);

            var curTrans = Elastic.Apm.Agent.Tracer.CurrentTransaction;
            ISpan span = null;

            if (curTrans != null)
            {
                span = curTrans.StartSpan("BroadbandPartners", "custom");
            }

            try
            {
                locations.Zip = locations.Zip.Split('-')[0]; //StandardZipcode truncate

                var VendorMapping = await _quoteRepository.GetBroadbandVendorsByLocation(quoteRequestLocationId);
                List<EbondedCarrierResponse> carrierResponses = new List<EbondedCarrierResponse>();

                foreach (var vendor in VendorMapping.Where(v => v.ProductType.Equals(SourcType, StringComparison.InvariantCultureIgnoreCase)))
                {
                    int productId = vendor.QuoteRequestLocationProductId;
                    EbondedCarrierResponse cc_result = null;

                    //Ebonded Carrier Call
                    switch (vendor.GraniteVendor.ToUpper())
                    {
                        case "COMCAST":
                            cc_result = await _ebondedCarrierService.QueryComcastPrequal(locations, productId, SourcType);

                            if (cc_result != null)
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume  Comcast call was  SUCCESS result: {0} ", cc_result.Status);
                                cc_result.Carrier = EbondedCarriersEnum.COMCAST.ToString();
                                carrierResponses.Add(cc_result);
                            }
                            else
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Comcast Failed");
                            }

                            break;
                        case "VERIZON":
                            cc_result = await _ebondedCarrierService.QueryVerizonPrequal(locations, productId);

                            if (cc_result != null)
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume  Verizon call was  SUCCESS result: {0} ", cc_result.Status);
                                cc_result.Carrier = EbondedCarriersEnum.VERIZON.ToString();
                                carrierResponses.Add(cc_result);
                            }
                            else
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Verizon Failed");
                            }

                            break;
                        case "ATT":
                            cc_result = await _ebondedCarrierService.QueryATTPrequal(locations, productId);

                            if (cc_result != null)
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume  ATT call was  SUCCESS result: {0} ", cc_result.Status);
                                cc_result.Carrier = EbondedCarriersEnum.ATT.ToString();
                                carrierResponses.Add(cc_result);
                            }
                            else
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Calling ATT Failed");
                            }
                            break;
                        case string carrier when carrier.Contains("SPECTRUM") && _config.SpectrumAPIConfig.Enabled:
                            cc_result = await _ebondedCarrierService.QuerySpectrumPrequal(locations, productId);

                            if (cc_result != null && cc_result?.Status != "failed")
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Spectrum call was SUCCESS result: {0} ", cc_result.Status);
                                cc_result.Carrier = EbondedCarriersEnum.SPECTRUM.ToString();
                                carrierResponses.Add(cc_result);
                            }
                            else
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Spectrum Failed");
                            }
                            break;
                        case string carrier when carrier.Contains("LUMEN"):
                        case string carrier2 when carrier2.Contains("CENTURYLINK"):
                            cc_result = await _ebondedCarrierService.QueryLumenPrequal(locations, productId);

                            if (cc_result != null)
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Lumen call was  SUCCESS result: {0} ", cc_result.Status);
                                //cc_result.Carrier = carrier.Contains("LUMEN") ? EbondedCarriersEnum.LUMEN.ToString() : EbondedCarriersEnum.CENTURYLINK.ToString();
                                carrierResponses.Add(cc_result);
                            }
                            else
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Lumen Failed");
                            }
                            break;
                        case string carrier3 when carrier3.Contains("BRIGHTSPEED"):
                            cc_result = await _ebondedCarrierService.QueryBrightspeedPrequal(locations, productId);

                            if (cc_result != null)
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Brightspeed call was  SUCCESS result: {0} ", cc_result.Status);
                                cc_result.Carrier = EbondedCarriersEnum.BRIGHTSPEED.ToString();
                                carrierResponses.Add(cc_result);
                            }
                            else
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Brightspeed Failed");
                            }
                            break;
                        case string carrier when carrier.Contains("FRONTIER"):
                            if (vendor.GraniteProductGroup.ToUpper() != "FIBER")
                            {
                                cc_result = await _ebondedCarrierService.QueryFrontierPrequal(locations, productId);

                                if (cc_result != null)
                                {
                                    _logger.LogInformation("BroadbandServiceConsumer.Consume Frontier call was  SUCCESS result: {0} ", cc_result.Status);
                                    cc_result.Carrier = EbondedCarriersEnum.FRONTIER.ToString();
                                    carrierResponses.Add(cc_result);
                                }
                                else
                                {
                                    _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Frontier Failed");
                                }
                            }
                            break;
                        case string carrier when carrier.Contains("WINDSTREAM"):
                            cc_result = await _ebondedCarrierService.QueryWindstreamPrequal(locations, productId);

                            if (cc_result != null)
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Windstream call was  SUCCESS result: {0} ", cc_result.Status);
                                cc_result.Carrier = EbondedCarriersEnum.WINDSTREAM.ToString();
                                carrierResponses.Add(cc_result);
                            }
                            else
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Calling Windstream Failed");
                            }
                            break;
                        case string carrier when carrier.Contains("TELUS"):
                            cc_result = await _ebondedCarrierService.QueryTelusPrequal(locations, productId);

                            if (cc_result != null)
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume TELUS call was  SUCCESS result: {0} ", cc_result.Status);
                                cc_result.Carrier = EbondedCarriersEnum.TELUS.ToString();
                                carrierResponses.Add(cc_result);
                            }
                            else
                            {
                                _logger.LogInformation("BroadbandServiceConsumer.Consume Calling TELUS Failed");
                            }
                            break;
                        default:
                            break;
                    }
                }

                return carrierResponses;
            }
            catch (Exception ex)
            {
                if (span != null)
                {
                    span.CaptureException(ex);
                }

                throw;
            }
            finally
            {
                if (span != null)
                {
                    span.End();
                }
            }            
        }
    }
}
