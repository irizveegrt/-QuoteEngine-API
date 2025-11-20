using Domain.Model;
using Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QuoteEngineMonitor.Repository;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace QuoteEngineMonitor.Controllers
{
    [Authorize, Route("api/cache-management")]
    [ApiController]
    public class CacheManagementController : ControllerBase
    {
        private readonly BroadbandRepository _broadbandRepository;

        public CacheManagementController(
            BroadbandRepository carrierCachingRepository
        ) { 
            _broadbandRepository = carrierCachingRepository;
        }

        /// <summary>
        /// Gets the API Carrier Cache
        /// </summary>
        /// <returns></returns>
        [HttpGet("getCache")]
        public async Task<string> GetCache()
        {
            var dbCacheTask = _broadbandRepository.RetrieveDatabaseCache();
            
            var niCacheTask = _broadbandRepository.RetrieveNIAndBSCache("NetworkIntelligence");
            var bsCacheTask = _broadbandRepository.RetrieveNIAndBSCache("BuildingSilver");

            // Await all in parallel
            await Task.WhenAll(dbCacheTask, niCacheTask, bsCacheTask);

            // Retrieve results
            var dbCache = dbCacheTask.Result;
            var niCache = niCacheTask.Result;
            var bsCache = bsCacheTask.Result;

            dbCache.AddRange(niCache);
            dbCache.AddRange(bsCache);            

            var distinctAddress = dbCache.DistinctBy(x =>
                (
                    x.Address1,
                    x.Address2,
                    x.City,
                    x.State,
                    x.ZipCode,
                    x.Country,
                    x.CountryName,
                    x.StreetName,
                    x.StreetSuffix,
                    x.SuiteName,
                    x.SuiteNumber,
                    x.PreDirection,
                    x.PostDirection,
                    x.AddressExtras
                )
            ).ToList();

            distinctAddress.ForEach(address => { 
                var cacheRecords = dbCache.Where(z =>
                    address.Address1 == z.Address1 &&
                    address.Address2 == z.Address2 &&
                    address.City == z.City &&
                    address.State == z.State &&
                    address.ZipCode == z.ZipCode &&
                    address.Country == z.Country &&
                    address.CountryName == z.CountryName &&
                    address.StreetName == z.StreetName &&
                    address.StreetSuffix == z.StreetSuffix &&
                    address.SuiteName == z.SuiteName &&
                    address.SuiteNumber == z.SuiteNumber &&
                    address.PreDirection == z.PreDirection &&
                    address.PostDirection == z.PostDirection &&
                    address.AddressExtras == z.AddressExtras
                ).DistinctBy(c => c.API).ToList();

                /*
                 * ATT -> ATT
                 * 
                 * ATT
                 * Verizon
                 * -> ATT, Verizon
                 *
                 * ATT
                 * Verizon
                 * Brightspeed
                 * 
                 * 
                 */
                if (cacheRecords.Count == 1)
                {
                    address.API = cacheRecords[0].API;
                }
                else if (cacheRecords.Count == 2)
                {
                    address.API = $"{cacheRecords[0].API}, {cacheRecords[1].API}";
                }
                else
                {
                    address.API = $"{cacheRecords[0].API}, ";

                    for (var i = 1; i < cacheRecords.Count; i++)
                    {
                        address.API += $"{cacheRecords[i].API}, ";
                    }

                    address.API = address.API.Remove(address.API.Length - 2, 2);
                }
            });

            return JsonSerializer.Serialize(distinctAddress);
        }

        [HttpPost("clearSelectedAddresses")]
        public async Task<bool> ClearSelectedAddresses(List<CarrierDatabaseCacheRecord> updates)
        {
            return await _broadbandRepository.UpdateDatabeCache(updates);
        }

        [HttpGet("clearAllAddresses")]
        public async Task<bool> ClearAllAddresses()
        {
            return await _broadbandRepository.ClearDatabaseCache();
        }
    }
}
