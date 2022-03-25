#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using RestSharp;
using Domain.Configuration;
using Domain.SARepositories;
using EventBus.Messages.Events;
using StreetAddress = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Address;
#endregion

namespace ServiceAvailabilityAPI.Services
{
    public class NetworkIntelligenceService
    {
        public NetworkIntelligenceService(ILogger<NetworkIntelligenceService> logger, IOptionsMonitor<ServerConfiguration> config, NetworkIntelligenceRepository networkIntelligenceRepository)
        {
            _logger = logger; _config = config.CurrentValue; _networkIntelligenceRepository = networkIntelligenceRepository;
        }

        public async Task<string> QueryNetworkIntelligenceApi(ConnectedToFiberBroadbandEvent connectedToFiberBroadbandEvent)
        {
            _logger.LogInformation("NetworkIntelligenceService:QueryNetworkIntelligenceApi", connectedToFiberBroadbandEvent); string response = string.Empty;

            foreach (StreetAddress streetAddress in connectedToFiberBroadbandEvent.Addresses)
            {
                try
                {
                    var requestUrl = StreetAddressToUrl(_config.NetworkIntelligenceApiV6Config.BaseUrl, streetAddress);

                    _logger.LogDebug("QueryNetworkIntelligenceApi URL ["+ requestUrl +"]");

                    var client = new RestClient();
                    client.AddDefaultHeader("Ocp-Apim-Subscription-Key", _config.NetworkIntelligenceApiV6Config.PrimaryKey);

                    RestRequest request = new RestRequest(requestUrl, Method.Get);
                    request.AddHeader("Accept", "application/json;odata=verbose");
                    request.AddHeader("Body", "");
                    response = (await client.ExecuteAsync(request)).Content;
                } 
                catch (Exception ex) { _logger.LogError("QueryNetworkIntelligenceApi", ex); response = "{ 'status':'failed', 'error':'"+ ex.Message +"'}"; }
            }

            return response; // TBD.
        }

        #region Helpers
        protected string StreetAddressToUrl(string baseUrl, StreetAddress streetAddress) => baseUrl + "&address=" + streetAddress.Address + "," + streetAddress.City + "," + streetAddress.State +","+ streetAddress.Country;
        #endregion


        #region Fields
        private readonly ILogger<NetworkIntelligenceService> _logger;
        private readonly ServerConfiguration _config;
        private readonly NetworkIntelligenceRepository _networkIntelligenceRepository;
        #endregion
    }

    #region Procy Models
    public class NetworkIntelligenceRequest : ConnectedToFiberBroadbandEvent
    {
        // Hide IntegrationBaseEvent memebers
        protected new Guid Id;
        protected new DateTime CreationDate;
    }
    #endregion
}
