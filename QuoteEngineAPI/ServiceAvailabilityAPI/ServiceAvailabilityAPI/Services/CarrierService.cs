using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using EbondedCarrier.Services;
using Elastic.Apm.Api;
using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetworkIntelligence.Services;
using QE.Business.Entities;
using ServiceAvailabilityAPI.Model;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using static DomainQE.Models.Shared;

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
        public CarriersService(
            ILogger<CarriersService> logger,
            IOptionsMonitor<ServerConfiguration> config,
            EbondedCarrierService ebondedCarrierService,
            QuoteRepository quoteRepository,
            IPublishEndpoint publishEndpoint
        )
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
        public async Task<bool> QueryMobilityPrequal(
            List<int> quoteRequestLocationProductIds,
            NetworkIntelligenceApiV6Location location
        )
        {
            bool result = true;
            List<string> carriers = new List<string> { "TMO", "VZW" };

            try
            {
                var tasks = carriers.Select(carrier =>
                    _ebondedCarrierService.QueryMobilityGateway(
                        location,
                        quoteRequestLocationProductIds.FirstOrDefault(),
                        carrier
                    )
                );

                var responses = await Task.WhenAll(tasks);

                foreach (var response in responses)
                {
                    if (
                        response.IsSuccessful
                        && response.Status.Equals(
                            "succes",
                            StringComparison.InvariantCultureIgnoreCase
                        )
                        && response.PrequalResponse != null
                    )
                    {
                        MobilityGatewayResponse mobilityResponse = response.PrequalResponse;
                    }
                }
            }
            catch (NullReferenceException ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (a2d92485-1ad2-4391-9149-4b837a7347f3) Null Reference Exception: {ex.Message} | Stack trace: {ex.StackTrace}"
                );
                result = false;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    $"{LoggingUtils.GetCallerName()} (094e4236-fd75-4e62-a30e-c0f8c37d28ce) Exception: {ex.Message}"
                );
                result = false;
            }

            return result;
        }

        /// <summary>
        /// Queries the availability of various broadband vendors for a given location by making asynchronous calls to their respective prequalification APIs.
        /// </summary>
        /// <param name="quoteRequestLocationId">The Quote Request Location ID</param>
        /// <param name="location">The location/address</param>
        /// <param name="SourceType"> Represents ProductType </param>
        /// <returns>A Task&lt;bool&gt; representing the asynchronous operation, with a boolean value indicating the success of the operation.</returns>
        /// <remarks>
        /// This method performs the following steps:
        /// 1. Logs the QuoteRequestLocationId for the given location.
        /// 2. Truncates the Zip code to its standard 5-digit format.
        /// 3. Retrieves the list of broadband vendors for the given location.
        /// 4. Iterates through the list of vendors and makes asynchronous calls to their respective prequalification APIs.
        /// 5. Logs the success or failure of each API call.
        /// </remarks>
        public async Task<bool> QueryEbondedVendors(
            int quoteRequestLocationId,
            NetworkIntelligenceApiV6Location location,
            string SourceType
        )
        {
            _logger.LogInformation(
                "EbondedCarrierService for QuoteLocationID: {0}",
                quoteRequestLocationId
            );
            ISpan span = APM.getSpan($"BroadbandPartners-{SourceType}", "EbondedCarrier");
            bool result = false;

            try
            {
                location.Zip = location.Zip.Split('-')[0]; //StandardZipcode truncate

                var VendorMapping = await _quoteRepository.GetBroadbandVendorsByLocation(
                    quoteRequestLocationId
                );
                var standardizedAddress = await _quoteRepository.GetStandardizedAddressByLocationID(
                    quoteRequestLocationId
                );

                List<Task<EbondedCarrierResponse>> carrierTasks =
                    new List<Task<EbondedCarrierResponse>>();

                if (StringHelper.CompareString(SourceType, "Epik", StringHelper.ComparisonType.Contains))
                {
                    VendorMapping = VendorMapping.Where(x =>  
                        StringHelper.CompareString(x.ProductType, "Epik", StringHelper.ComparisonType.Equals)
                        && 
                        (
                            StringHelper.CompareString(x.GraniteVendor, "Comcast", StringHelper.ComparisonType.Equals)
                            || StringHelper.CompareString(x.GraniteVendor, "Spectrum", StringHelper.ComparisonType.Equals)
                        )
                    ).ToList();
                }

                #region Build Requests
                // Parallelized calls first
                foreach (
                    var vendor in VendorMapping.Where(v =>
                        v.ProductType.Equals(
                            SourceType,
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                )
                {
                    int productId = vendor.QuoteRequestLocationProductId;
                    switch (vendor.GraniteVendor.ToUpper())
                    {
                        case "COMCAST":
                            carrierTasks.Add(
                                Task.Run(
                                    () =>
                                        _ebondedCarrierService.QueryComcastPrequal(
                                            location,
                                            standardizedAddress,
                                            productId,
                                            SourceType
                                        )
                                )
                            );
                            break;

                        case string GraniteVendor
                            when GraniteVendor.Contains("SPECTRUM")
                                && _config.SpectrumAPIConfig.Enabled:
                            carrierTasks.Add(
                                Task.Run(async () =>
                                {
                                    EbondedCarrierResponse cc_result = null;

                                    cc_result = await _ebondedCarrierService.QuerySpectrumPrequal(
                                        location,
                                        standardizedAddress,
                                        productId
                                    );

                                    if (cc_result != null && cc_result?.Status != "failed")
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Spectrum call was SUCCESS result: {0} ",
                                            cc_result.Status
                                        );
                                        cc_result.Carrier = EbondedCarriersEnum.SPECTRUM.ToString();
                                    }
                                    else
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Calling Spectrum Failed"
                                        );
                                    }

                                    return cc_result;
                                })
                            );
                            break;

                        case "VERIZON":
                            carrierTasks.Add(
                                Task.Run(async () =>
                                {
                                    EbondedCarrierResponse cc_result = null;

                                    cc_result = await _ebondedCarrierService.QueryVerizonV2Prequal(
                                        productId,
                                        standardizedAddress
                                    );

                                    if (cc_result != null)
                                    {
                                        cc_result.Carrier = EbondedCarriersEnum.VERIZON.ToString();
                                    }
                                    else
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Calling Verizon Failed"
                                        );
                                    }

                                    return cc_result;
                                })
                            );

                            carrierTasks.Add(
                                Task.Run(async () =>
                                {
                                    EbondedCarrierResponse cc_result = null;

                                    cc_result = await _ebondedCarrierService.QueryVerizonPrequal(
                                        standardizedAddress,
                                        productId
                                    );

                                    if (cc_result != null)
                                    {
                                        cc_result.Carrier = EbondedCarriersEnum.VERIZON.ToString();
                                    }
                                    else
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Calling Verizon Failed"
                                        );
                                    }

                                    return cc_result;
                                })
                            );
                            break;

                        case "ATT":
                            carrierTasks.Add(
                                Task.Run(async () =>
                                {
                                    EbondedCarrierResponse cc_result = null;

                                    cc_result = await _ebondedCarrierService.QueryATTV2Prequal(
                                        productId,
                                        standardizedAddress
                                    );

                                    if (cc_result != null)
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume ATT call was SUCCESS result: {0} ",
                                            cc_result.Status
                                        );
                                        cc_result.Carrier = EbondedCarriersEnum.ATT.ToString();
                                    }
                                    else
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Calling ATT Failed"
                                        );
                                    }

                                    return cc_result;
                                })
                            );
                            break;
                        case string carrier when carrier.Contains("LUMEN"):
                        case string carrier2 when carrier2.Contains("CENTURYLINK"):
                            carrierTasks.Add(
                                Task.Run(async () =>
                                {
                                    EbondedCarrierResponse cc_result = null;

                                    cc_result = await _ebondedCarrierService.QueryLumenPrequal(
                                        location,
                                        standardizedAddress,
                                        productId
                                    );

                                    if (cc_result != null)
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Lumen call was  SUCCESS result: {0} ",
                                            cc_result.Status
                                        );
                                        //cc_result.Carrier = carrier.Contains("LUMEN") ? EbondedCarriersEnum.LUMEN.ToString() : EbondedCarriersEnum.CENTURYLINK.ToString();
                                    }
                                    else
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Calling Lumen Failed"
                                        );
                                    }

                                    return cc_result;
                                })
                            );
                            break;
                        case string carrier when carrier.Contains("BRIGHTSPEED"):
                            carrierTasks.Add(
                                Task.Run(async () =>
                                {
                                    EbondedCarrierResponse cc_result = null;

                                    cc_result = await _ebondedCarrierService.QueryBrightspeedPrequal(
                                        location,
                                        standardizedAddress,
                                        productId
                                    );

                                    if (cc_result != null)
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Brightspeed call was  SUCCESS result: {0} ",
                                            cc_result.Status
                                        );
                                    }
                                    else
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Calling Brightspeed Failed"
                                        );
                                    }

                                    return cc_result;
                                })
                            );
                            break;
                        case string carrier when carrier.Contains("FRONTIER"):
                            carrierTasks.Add(
                                Task.Run(async () =>
                                {
                                    EbondedCarrierResponse cc_result = null;

                                    if (vendor.GraniteProductGroup.ToUpper() != "FIBER")
                                    {
                                        cc_result =
                                            await _ebondedCarrierService.QueryFrontierPrequal(
                                                standardizedAddress,
                                                productId
                                            );

                                        if (cc_result != null)
                                        {
                                            _logger.LogInformation(
                                                "BroadbandServiceConsumer.Consume Frontier call was  SUCCESS result: {0} ",
                                                cc_result.Status
                                            );
                                            cc_result.Carrier =
                                                EbondedCarriersEnum.FRONTIER.ToString();
                                        }
                                        else
                                        {
                                            _logger.LogInformation(
                                                "BroadbandServiceConsumer.Consume Calling Frontier Failed"
                                            );
                                        }
                                    }

                                    return cc_result;
                                })
                            );
                            break;
                        case string carrier when carrier.Contains("WINDSTREAM"):
                            carrierTasks.Add(
                                Task.Run(async () =>
                                {
                                    EbondedCarrierResponse cc_result = null;

                                    cc_result = await _ebondedCarrierService.QueryWindstreamPrequal(
                                        location,
                                        standardizedAddress,
                                        productId
                                    );

                                    if (cc_result != null)
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Windstream call was  SUCCESS result: {0} ",
                                            cc_result.Status
                                        );
                                        cc_result.Carrier =
                                            EbondedCarriersEnum.WINDSTREAM.ToString();
                                    }
                                    else
                                    {
                                        _logger.LogInformation(
                                            "BroadbandServiceConsumer.Consume Calling Windstream Failed"
                                        );
                                    }

                                    return cc_result;
                                })
                            );
                            break;
                        default:
                            break;
                    }
                }

                // Sequential calls second, eventually be converted to parallel
                foreach (
                    var vendor in VendorMapping.Where(v =>
                        v.ProductType.Equals(
                            SourceType,
                            StringComparison.InvariantCultureIgnoreCase
                        )
                    )
                )
                {
                    int productId = vendor.QuoteRequestLocationProductId;
                    EbondedCarrierResponse cc_result = null;

                    //Ebonded Carrier Call
                    switch (vendor.GraniteVendor.ToUpper())
                    {
                        case string carrier when carrier.Contains("TELUS"):
                            cc_result = await _ebondedCarrierService.QueryTelusPrequal(
                                location,
                                productId
                            );

                            if (cc_result != null)
                            {
                                _logger.LogInformation(
                                    "BroadbandServiceConsumer.Consume TELUS call was  SUCCESS result: {0} ",
                                    cc_result.Status
                                );
                                cc_result.Carrier = EbondedCarriersEnum.TELUS.ToString();
                            }
                            else
                            {
                                _logger.LogInformation(
                                    "BroadbandServiceConsumer.Consume Calling TELUS Failed"
                                );
                            }
                            break;
                        default:
                            break;
                    }
                }
                #endregion

                // Await all parallel calls
                await Task.WhenAll(carrierTasks);

                result = true;
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);

                result = false;
                throw;
            }
            finally
            {
                APM.endSpan(span);
            }

            return result;
        }
    }
}
