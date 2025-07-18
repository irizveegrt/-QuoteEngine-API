using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;

namespace QuoteEngineMonitor.Controllers
{
    [Authorize, Route("api/controller")]
    [ApiController]
    public class CacheManagementController : ControllerBase
    {
        /// <summary>
        /// Gets the API Carrier Cache
        /// </summary>
        /// <returns></returns>
        [HttpGet("getCache")]
        public async Task<bool> GetCache()
        {
            bool result = false;

            // TODO;

            return result;
        }
    }
}
