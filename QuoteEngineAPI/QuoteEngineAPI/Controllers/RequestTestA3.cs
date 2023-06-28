
namespace QuoteEngineAPI.Controllers
{
    /// <summary>
    /// The RequestTestA3 class is a model that represents a request to test the A3 quoting system. It contains properties for the proxy URL, the A3 URL, and the quote ID.
    /// </summary>
    public class RequestTestA3
    {
        /// <summary>
        /// Gets or sets the URL of the proxy server that is used to make requests to the A3 system.
        /// </summary>
        /// <value>
        /// A string representing the URL of the proxy server.
        /// </value>
        public string proxyUrl { get; set; }

        /// <summary>
        /// Gets or sets the URL of the A3 system. This is the endpoint that the request will be sent to.
        /// </summary>
        /// <value>
        /// A string representing the URL of the A3 system.
        /// </value>
        public string A3URL { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote that is being requested. This is used to identify the specific quote in the A3 system.
        /// </summary>
        /// <value>
        /// An integer representing the ID of the quote.
        /// </value>
        public int QuoteID { get; set; }
    }
}