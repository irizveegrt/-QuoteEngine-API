using Domain.Model;
using Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QuoteEngineMonitor.Controllers
{
    [Authorize, Route("api/cache-management")]
    [ApiController]
    public class CacheManagementController : ControllerBase
    {
        private readonly CarrierCachingRepository _carrierCachingRepository;

        public CacheManagementController(
            CarrierCachingRepository carrierCachingRepository
        ) { 
            _carrierCachingRepository = carrierCachingRepository;
        }

        /// <summary>
        /// Gets the API Carrier Cache
        /// </summary>
        /// <returns></returns>
        [HttpGet("getCache")]
        public async Task<bool> GetCache()
        {
            bool result = false;

            // TODO
            var dbCache = await _carrierCachingRepository.RetrieveDatabaseCache();
            List<List<CarrierDatabaseCacheRecord>> apiResponses =
                    new List<List<CarrierDatabaseCacheRecord>>();
            var distinctCarriers = dbCache.Select(x => x.API).Distinct().ToList();

            return result;
        }
    }
}
