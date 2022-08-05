using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using QEDataServiceRepository;
using QEDataServiceRepository.Models;

namespace QEDataService.Controllers
{
    [ApiController]
    [Route("GetAltAddressByQuoteRequestID")]
    public class QEDataService : ControllerBase
    {
        private readonly ILogger<QEDataService> _logger;
        private readonly DataRepository _dataRepository;

        public QEDataService(ILogger<QEDataService> logger, DataRepository dataRepository)
        {
            _logger = logger; _dataRepository = dataRepository;
        }

        [HttpPost]
        public List<AltAddressModel> GetAltAddresses(AltAddressRequest request)
        {
            List<AltAddressModel> altAddresses = new List<AltAddressModel>();
            //int QuoteRequestLocationID = 0;
            try
            {
                if (request != null)
                {                   
                    altAddresses = _dataRepository.GetAltAddresses(request.ExternalQuoteLocationProductID);
                }
            }
            catch (Exception ex)
            {
                if (ex != null) _logger.LogError(ex, "GetAltAddresses(" + request.ExternalQuoteLocationProductID + ")");
            }

            return altAddresses;

        }
    }
}
