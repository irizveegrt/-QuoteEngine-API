#region Using
using System.Linq;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using EbondedCarrier.Services;
using EventBus.Messages.Events;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ServiceAvailabilityAPI.NAPService;
using ServiceAvailabilityAPI.Handlers;
using ServiceAvailabilityAPI.Models;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
#endregion

namespace ServiceAvailabilityAPI.Controllers
{
    /// <summary>
    /// The EbondedCarrierController is a class that handles API requests related to carriers Granite is directly ebonded with.
    /// It is responsible for managing and coordinating the services and repositories related to bonded carriers.
    /// </summary>
    [ApiController]
    [Route("api/ebondedcarriers")]
    public class EbondedCarrierController : ControllerBase
    {
        /// <summary>
        /// The logger service for logging information related to the operations of the EbondedCarrierController.
        /// </summary>
        private readonly ILogger<EbondedCarrierController> _logger;

        /// <summary>
        /// The server configuration settings.
        /// </summary>
        private readonly ServerConfiguration _config;

        /// <summary>
        /// The service responsible for managing bonded carriers.
        /// </summary>
        private readonly EbondedCarrierService _ebondedCarrierService;

        /// <summary>
        /// The repository for accessing and managing data related to bonded carriers.
        /// </summary>
        private readonly EbondedCarrierRepository _ebondedCarrierRepository;

        private readonly BroadbandRepository _broadbandRepository;

        /// <summary>
        /// The service responsible for managing product information.
        /// </summary>
        private readonly PimService _pimService;

        /// <summary>
        /// The repository for accessing and managing data related to quotes.
        /// </summary>
        private readonly QuoteRepository _quoteRepository;

        /// <summary>
        /// The service responsible for managing network access points.
        /// </summary>
        private readonly NAPServicePort _napServicePort;

        /// <summary>
        /// The service responsible for managing bonded carrier handlers.
        /// </summary>
        private readonly EbondedCarrierHandlers _EbondedCarrierHandlers;

        /// <summary>
        /// Initializes a new instance of the EbondedCarrierController class.
        /// </summary>
        /// <param name="logger">The logger service.</param>
        /// <param name="config">The server configuration settings.</param>
        /// <param name="ebondedCarrierService">The service for managing bonded carriers.</param>
        /// <param name="ebondedCarrierRepository">The repository for bonded carriers data.</param>
        /// <param name="pimService">The service for managing product information.</param>
        /// <param name="quoteRepository">The repository for quotes data.</param>
        /// <param name="napServicePort">The service for managing network access points.</param>
        /// <param name="ebondedCarrierHandlers">The service for managing bonded carrier handlers.</param>
        /// <param name="networkIntelligenceService">The service for managing network intelligence.</param>
        /// <param name="broadbandRepository">The repository for broadband data.</param>
        public EbondedCarrierController(
            ILogger<EbondedCarrierController> logger,
            IOptionsMonitor<ServerConfiguration> config,
            EbondedCarrierService ebondedCarrierService,
            EbondedCarrierRepository ebondedCarrierRepository,
            PimService pimService,
            QuoteRepository quoteRepository,
            NAPServicePort napServicePort,
            EbondedCarrierHandlers ebondedCarrierHandlers,
            BroadbandRepository broadbandRepository
        )
        {
            _logger = logger;
            _config = config.CurrentValue;
            _ebondedCarrierService = ebondedCarrierService;
            _quoteRepository = quoteRepository;
            _ebondedCarrierRepository = ebondedCarrierRepository;
            _napServicePort = napServicePort;
            _EbondedCarrierHandlers = ebondedCarrierHandlers;
            _pimService = pimService;
            _broadbandRepository = broadbandRepository;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="request">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <param name="sourceType">Value should be passed as 'Epik' for prequal logic for COMCAST to only pass for the following results:
        /// "Existing Comcast Network at Address"
        /// "Comcast Services Identified at Address".
        /// This requirment is added as part of US # 116633.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Comcast")]
        public async Task<EbondedCarrierResponse> ComcastPrequalQuery(
            StandardizedAddress standardizedAddress,
            string sourceType = "Broadband"
        )
        {
            /*_logger.LogInformation(
                "EbondedCarrierController:Comcast ",
                request.QuoteRequestLocationProductIds.ToString()
            );
*/
            EbondedCarrierResponse result = await _ebondedCarrierService.QueryComcastPrequal(
                standardizedAddress,
                0,
                sourceType,
                isCallFromController: true
            );

            _logger.LogInformation("EbondedCarrierController:Comcast ", result);

            return result;
        }

        /// <summary>
        /// Processes a Telus prequalification query for broadband services based on the provided request.
        /// </summary>
        /// <param name="request">The event containing the locations and product IDs for which the prequalification is requested.</param>
        /// <returns>
        /// An asynchronous task that, when completed, returns an <see cref="EbondedCarrierResponse"/> object containing the prequalification results.
        /// </returns>
        /// <remarks>
        /// This method is an HTTP POST action that handles Telus prequalification queries. It logs the incoming request,
        /// invokes the <see cref="IEbondedCarrierService.QueryTelusPrequal"/> method to perform the actual query, logs the result,
        /// and then returns the result. The method expects a <see cref="ConnectedToFiberBroadbandEvent"/> object that includes
        /// the necessary information for the prequalification check.
        /// </remarks>
        [HttpPost("Telus")]
        public async Task<EbondedCarrierResponse> TelusPrequalQuery(
            ConnectedToFiberBroadbandEvent request
        )
        {
            _logger.LogInformation(
                "EbondedCarrierController:Telus ",
                request.QuoteRequestLocationProductIds.ToString()
            );

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryTelusPrequal(
                request.Locations,
                request.QuoteRequestLocationProductIds[0]
            );

            _logger.LogInformation("EbondedCarrierController:Telus ", result);

            return result;
        }

        /// <summary>
        /// Handles Verizon prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="VerizonPrequal">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Verizon")]
        public async Task<EbondedCarrierResponse> VerizonPrequalQuery(
            ConnectedToFiberBroadbandEvent VerizonPrequal
        )
        {
            _logger.LogInformation("EbondedCarrierController:Verizon ", VerizonPrequal);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryVerzionPrequal(
                VerizonPrequal
            );

            _logger.LogInformation("EbondedCarrierController:Verizon ", result);

            return result;
        }

        /// <summary>
        /// Handles Verizon V2 prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="quoteLocationProductID">quoteLocationProductID.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("VerizonV2")]
        public async Task<EbondedCarrierResponse> VerizonV2PrequalQuery(
            int quoteLocationProductID,
            StandardizedAddress standardizedAddress
        )
        {
            EbondedCarrierResponse result = await _ebondedCarrierService.QueryVerizonV2Prequal(
                quoteLocationProductID,
                standardizedAddress,
                isCallFromController: true
            );

            return result;
        }

        /// <summary>
        /// Handles AT&amp;T prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="AttPrequalRequest">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("ATT")]
        public async Task<EbondedCarrierResponse> ATTPrequalQuery(
            ConnectedToFiberBroadbandEvent AttPrequalRequest
        )
        {
            {
                _logger.LogInformation("EbondedCarrierController:Att ", AttPrequalRequest);

                EbondedCarrierResponse result = await _ebondedCarrierService.QueryATTPrequal(
                    AttPrequalRequest
                );

                _logger.LogInformation("EbondedCarrierController:Att:Result ", result);

                return result;
            }
        }

        /// <summary>
        /// For Dev Testing a specific ID - doesn't update the Database
        /// </summary>
        /// <param name="quoteLocationProductId"></param>
        /// <returns></returns>
        [HttpPost("ATTV2")]
        public async Task<EbondedCarrierResponse> ATTV2Wholesale(
            int quoteLocationProductId,
            StandardizedAddress standardizedAddress
        )
        {
            var response = await _ebondedCarrierService.QueryATTV2Prequal(quoteLocationProductId, standardizedAddress, isCallFromController: true);

            return response;
        }

        /// <summary>
        /// Handles Spectrum prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="SpectrumPrequalRequest">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Spectrum")]
        public async Task<EbondedCarrierResponse> SpectrumPrequalQuery(
            ConnectedToFiberBroadbandEvent SpectrumPrequalRequest
        )
        {
            _logger.LogInformation("EbondedCarrierController:Spectrum ", SpectrumPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QuerySpectrumPrequal(
                SpectrumPrequalRequest
            );

            _logger.LogInformation("EbondedCarrierController:Result ", result);

            return result;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="LumenPrequalRequest">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Lumen")]
        public async Task<EbondedCarrierResponse> lumenPrequalQuery(
            ConnectedToFiberBroadbandEvent LumenPrequalRequest
        )
        {
            _logger.LogInformation("EbondedCarrierController:Lumen ", LumenPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryLumenPrequal(
                LumenPrequalRequest
            );

            _logger.LogInformation("EbondedCarrierController:Result ", result);

            return result;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="LumenPrequalRequest">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Brightspeed")]
        public async Task<EbondedCarrierResponse> BrightspeedPrequalQuery(
            ConnectedToFiberBroadbandEvent LumenPrequalRequest
        )
        {
            _logger.LogInformation("EbondedCarrierController:Lumen ", LumenPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryBrightspeedPrequal(
                LumenPrequalRequest
            );

            _logger.LogInformation("EbondedCarrierController:Result ", result);

            return result;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="FrontierPrequalRequest">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Frontier")]
        public async Task<EbondedCarrierResponse> FrontierPrequalQuery(
            ConnectedToFiberBroadbandEvent FrontierPrequalRequest
        )
        {
            _logger.LogInformation("EbondedCarrierController:Frontier ", FrontierPrequalRequest);

            EbondedCarrierResponse result = await _ebondedCarrierService.QueryFrontierPrequal(
                FrontierPrequalRequest
            );

            _logger.LogInformation("EbondedCarrierController:Frontier ", result);

            return result;
        }

        /// <summary>
        /// Handles Comcast prequalification queries for connected to fiber broadband events.
        /// </summary>
        /// <param name="WindstreamPrequalRequest">A ConnectedToFiberBroadbandEvent object containing the necessary data for the prequalification query.</param>
        /// <returns>A Task that represents the asynchronous operation, containing an EbondedCarrierResponse object with the prequalification results.</returns>
        [HttpPost("Windstream")]
        public async Task<EbondedCarrierResponse> WindstreamPrequalQuery(
            ConnectedToFiberBroadbandEvent WindstreamPrequalRequest
        )
        {
            _logger.LogInformation(
                "EbondedCarrierController:Windstream ",
                WindstreamPrequalRequest
            );

            StandardizedAddress standardizedAddress = await _quoteRepository.GetStandardizedAddress(WindstreamPrequalRequest.QuoteRequestLocationProductIds.FirstOrDefault());
            EbondedCarrierResponse result = await _ebondedCarrierService.QueryWindstreamPrequal(
                WindstreamPrequalRequest,
                standardizedAddress
            );

            _logger.LogInformation("EbondedCarrierController:Windstream ", result);

            return result;
        }

        [HttpPost("MobilityGateway")]
        public async Task<MobilityEbondedResponse> MobilityGatewayAPIQuery(
            ConnectedToFiberBroadbandEvent request,
            string carrierKey
        )
        {
            _logger.LogInformation(
                "EbondedCarrierController: Mobility Gateway ",
                request.QuoteRequestLocationProductIds.ToString()
            );

            MobilityEbondedResponse result = await _ebondedCarrierService.QueryMobilityGateway(
                request.Locations,
                request.QuoteRequestLocationProductIds[0],
                carrierKey
            );

            _logger.LogInformation("EbondedCarrierController: Mobility Gateway ", result);

            return result;
        }

        /// <summary>
        /// Queries the Verizon FWA API for Wireless BB Prequal Check
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("VerizonFWA")]
        public async Task<VerizonFWAEbondedResponse> VerizonFWAQuery(
            ConnectedToFiberBroadbandEvent request
        )
        {
            _logger.LogInformation(
                "EbondedCarrierController: Verizon FWA  ",
                request.QuoteRequestLocationProductIds.ToString()
            );

            VerizonFWAEbondedResponse result = await _ebondedCarrierService.QueryVerizonFWA(
                request.QuoteRequestLocationProductIds[0]
            );

            _logger.LogInformation("EbondedCarrierController: Verizon FWA  ", result);

            return result;
        }

        /* [HttpPost("BB Pim Call")]
         public async Task<PimResponse> QueryPIMApiForBB(int quoteRequestLocationProductId, IEnumerable<MarketTypeDtos> marketType = null)
         {
             _logger.LogInformation("QueryPIMApiBB for BroabBand QuoteRequestLocationProductId -{0} ", quoteRequestLocationProductId);

             PimResponse _pimResponse = null;

             var _connectFiberResponseList = await _broadbandRepository.GetPIMDetails(quoteRequestLocationProductId);

             if (_connectFiberResponseList != null && _connectFiberResponseList.Count > 0)
             {
                 foreach (Connected2FiberResponseDto dto in _connectFiberResponseList)
                 {
                     if (dto.GraniteVendor.ToUpper() == "ATT")
                     {
                         List<PimSearch> _listPimSearchRecord = await _pimService.QueryForBB_GetPIMSearchRecord_BB_ATT(dto);
                         _pimResponse = await _pimService.QueryForBB_ProcessResponse_BB_ATT(
                             "Standard",
                             "USD",
                             quoteRequestLocationProductId,
                             dto,
                             _listPimSearchRecord,
                             false
                         );
                     }
                     else
                     {
                         List<PimSearch> _listPimSearchRecord = await _pimService.QueryForBB_GetPIMSearchRecord_BB(dto, marketType);
                         _pimResponse = await _pimService.QueryForBB_ProcessResponse_BB(
                             "Standard",
                             "USD",
                             quoteRequestLocationProductId,
                             dto,
                             _listPimSearchRecord
                         );
                     }
                 }
             }

             return _pimResponse;
         }*/
    }
}
