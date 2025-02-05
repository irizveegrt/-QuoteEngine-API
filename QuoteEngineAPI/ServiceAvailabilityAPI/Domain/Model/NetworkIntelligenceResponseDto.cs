#region Using
using System;
using Newtonsoft.Json;
using Location = EventBus.Messages.Events.NetworkIntelligenceApiV6Location;
#endregion

namespace ServiceAvailabilityAPI.Models
{
    /// <summary>
    /// The NetworkIntelligenceResponseDto class is a Data Transfer Object (DTO) that represents the response from the Network Intelligence API.
    /// </summary>
    public class NetworkIntelligenceResponseDto
    {
        /// <summary>
        /// Default constructor for the NetworkIntelligenceResponseDto class.
        /// </summary>
        public NetworkIntelligenceResponseDto()
        { /* NOP */
        }

        /// <summary>
        /// Overloaded constructor for the NetworkIntelligenceResponseDto class.
        /// </summary>
        /// <param name="requestId">The unique identifier for the request.</param>
        /// <param name="quoteRequestId">The unique identifier for the quote request.</param>
        /// <param name="quoteRequestLocationId">The unique identifier for the location of the quote request.</param>
        /// <param name="location">The location object containing the address details.</param>
        /// <param name="productType">The type of product for which the quote is requested.</param>
        public NetworkIntelligenceResponseDto(
            int requestId,
            int quoteRequestId,
            int quoteRequestLocationId,
            Location location,
            string productType
        )
        {
            RequestId = requestId;
            QuoteRequestId = quoteRequestId;
            QuoteRequestLocationId = quoteRequestLocationId;

            Body.Location.Street = location.Street;
            Body.Location.City = location.City;
            Body.Location.State = location.State;
            Body.Location.Country = location.Country;

            ProductCallType = productType;

            Status = "PendingQuery";
        }

        /// <summary>
        /// Gets or sets the unique identifier for the request.
        /// </summary>
        public int RequestId { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the quote request.
        /// </summary>
        public int QuoteRequestId { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the location of the quote request.
        /// </summary>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the type of product for which the quote is requested.
        /// </summary>
        public string ProductCallType { get; set; }

        /// <summary>
        /// Gets or sets the message returned by the Network Intelligence API.
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Gets or sets the status of the request.
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Gets or sets the body of the response from the Network Intelligence API.
        /// </summary>
        public NetworkIntelligenceResponseBody Body { get; set; } =
            new NetworkIntelligenceResponseBody();

        /// <summary>
        /// Gets a value indicating whether the request was successful.
        /// </summary>
        /// <returns>True if the request was successful; otherwise, false.</returns>
        public bool IsSuccessful =>
            !string.IsNullOrWhiteSpace(Status)
            && Status.Equals("success")
            && string.IsNullOrWhiteSpace(Message);

        /// <summary>
        /// The NetworkIntelligenceResponseBody class represents the body of the response from the Network Intelligence API.
        /// </summary>
        public class NetworkIntelligenceResponseBody
        {
            /// <summary>
            /// Gets or sets the location details in the response body.
            /// </summary>
            public NetworkIntelligenceResponseLocation Location { get; set; } =
                new NetworkIntelligenceResponseLocation();

            /// <summary>
            /// Gets or sets the data in the response body.
            /// </summary>
            public NetworkIntelligenceResponseData Data { get; set; } =
                new NetworkIntelligenceResponseData();

            /// <summary>
            /// The NetworkIntelligenceResponseLocation class represents the location details in the response from the Network Intelligence API.
            /// </summary>
            public class NetworkIntelligenceResponseLocation
            {
                /// <summary>
                /// Gets or sets the street name in the location details.
                /// </summary>
                public string Street { get; set; }

                /// <summary>
                /// Gets or sets the city name in the location details.
                /// </summary>
                public string City { get; set; }

                /// <summary>
                /// Gets or sets the state name in the location details.
                /// </summary>
                public string State { get; set; }

                /// <summary>
                /// Gets or sets the country name in the location details.
                /// </summary>
                public string Country { get; set; }

                /// <summary>
                /// Gets or sets the postal code in the location details.
                /// </summary>
                public string Postal { get; set; }

                /// <summary>
                /// Gets or sets the latitude coordinate of the location.
                /// </summary>
                public decimal Latitude { get; set; }

                /// <summary>
                /// Gets or sets the longitude coordinate of the location.
                /// </summary>
                public decimal Longitude { get; set; }
            }

            /// <summary>
            /// The NetworkIntelligenceResponseData class represents the data in the response from the Network Intelligence API.
            /// </summary>
            public class NetworkIntelligenceResponseData
            {
                /// <summary>
                /// Gets or sets the Telco details in the response data.
                /// </summary>
                public NetworkIntelligenceResponseTelco Telco { get; set; } =
                    new NetworkIntelligenceResponseTelco();

                /// <summary>
                /// Gets or sets the CableCo details in the response data.
                /// </summary>
                public NetworkIntelligenceResponseCableCo CableCo { get; set; } =
                    new NetworkIntelligenceResponseCableCo();

                /// <summary>
                /// Gets or sets the Wisp details in the response data.
                /// </summary>
                public NetworkIntelligenceResponseWisp Wisp { get; set; } =
                    new NetworkIntelligenceResponseWisp();

                /// <summary>
                /// Gets or sets the Broadband details in the response data.
                /// </summary>
                public NetworkIntelligenceResponseBroadband Broadband { get; set; } =
                    new NetworkIntelligenceResponseBroadband();

                /// <summary>
                /// Gets or sets the Onnet details in the response data.
                /// </summary>
                public NetworkIntelligenceResponseOnnet Onnet { get; set; } =
                    new NetworkIntelligenceResponseOnnet();

                /// <summary>
                /// Gets or sets the Nearnet details in the response data.
                /// </summary>
                public NetworkIntelligenceResponseNearnet Nearnet { get; set; } =
                    new NetworkIntelligenceResponseNearnet();

                /// <summary>
                /// The NetworkIntelligenceResponseTelco class represents the Telco details in the response data.
                /// </summary>
                public class NetworkIntelligenceResponseTelco
                {
                    /// <summary>
                    /// Gets or sets the type of the Telco.
                    /// </summary>
                    public string Type { get; set; }

                    /// <summary>
                    /// Gets or sets the building CLLI (Common Language Location Identifier) of the Telco.
                    /// </summary>
                    [JsonProperty(PropertyName = "building_clli")]
                    public string BuildingClli { get; set; }

                    /// <summary>
                    /// Gets or sets the SWC (Switching Control Center) CLLI of the Telco.
                    /// </summary>
                    [JsonProperty(PropertyName = "swc_clli")]
                    public string SwcClli { get; set; }

                    /// <summary>
                    /// Gets or sets the LATA (Local Access and Transport Area) of the Telco.
                    /// </summary>
                    public string Lata { get; set; }

                    /// <summary>
                    /// Gets or sets the name of the LATA.
                    /// </summary>
                    [JsonProperty(PropertyName = "lata_nm")]
                    public string LataName { get; set; }

                    /// <summary>
                    /// Gets or sets the OCN (Operating Company Number) of the Telco.
                    /// </summary>
                    public string Ocn { get; set; }

                    /// <summary>
                    /// Gets or sets the name of the OCN.
                    /// </summary>
                    [JsonProperty(PropertyName = "ocn_name")]
                    public string OcnName { get; set; }

                    /// <summary>
                    /// Gets or sets the state of the Telco.
                    /// </summary>
                    public string State { get; set; }

                    /// <summary>
                    /// Gets or sets the NPA (Numbering Plan Area) of the Telco.
                    /// </summary>
                    public string Npa { get; set; }

                    /// <summary>
                    /// Gets or sets the NXX (Central Office Code) of the Telco.
                    /// </summary>
                    public string Nxx { get; set; }

                    /// <summary>
                    /// Gets or sets the rate center of the Telco.
                    /// </summary>
                    [JsonProperty(PropertyName = "rate_center")]
                    public string RateCenter { get; set; }

                    /// <summary>
                    /// Gets or sets the LEC (Local Exchange Carrier) of the Telco.
                    /// </summary>
                    public string Lec { get; set; }

                    /// <summary>
                    /// Gets or sets the central office details of the Telco.
                    /// </summary>
                    [JsonProperty(PropertyName = "central_office_address")]
                    public NetworkIntelligenceResponseCentralOffice CentralOffice { get; set; } =
                        new NetworkIntelligenceResponseCentralOffice();

                    /// <summary>
                    /// The NetworkIntelligenceResponseCentralOffice class represents the central office details of the Telco.
                    /// </summary>
                    public class NetworkIntelligenceResponseCentralOffice
                    {
                        /// <summary>
                        /// Gets or sets the status of the central office details.
                        /// </summary>
                        public string Status { get; set; }

                        /// <summary>
                        /// Gets or sets the message of the central office details.
                        /// </summary>
                        public string Message { get; set; }

                        /// <summary>
                        /// Gets or sets the address of the central office.
                        /// </summary>
                        public string Address { get; set; }

                        /// <summary>
                        /// Gets or sets the city of the central office.
                        /// </summary>
                        public string City { get; set; }

                        /// <summary>
                        /// Gets or sets the state of the central office.
                        /// </summary>
                        public string State { get; set; }

                        /// <summary>
                        /// Gets or sets the zip code of the central office.
                        /// </summary>
                        public string Zip { get; set; }

                        /// <summary>
                        /// Gets a value indicating whether the central office details were successfully retrieved.
                        /// </summary>
                        public bool IsSuccessful =>
                            !string.IsNullOrWhiteSpace(Status) && Status.Equals("success");
                    }
                }

                /// <summary>
                /// The NetworkIntelligenceResponseCableCo class represents the CableCo details in the response data.
                /// </summary>
                public class NetworkIntelligenceResponseCableCo
                {
                    /// <summary>
                    /// Gets or sets the type of the CableCo.
                    /// </summary>
                    public string Type { get; set; }

                    /// <summary>
                    /// Gets or sets the provider of the CableCo.
                    /// </summary>
                    [JsonProperty(PropertyName = "cable_provider")]
                    public string CableProvider { get; set; }

                    /// <summary>
                    /// Gets or sets the phone number of the CableCo.
                    /// </summary>
                    public string Phone { get; set; }

                    /// <summary>
                    /// Gets or sets the website of the CableCo.
                    /// </summary>
                    public string Website { get; set; }
                }

                /// <summary>
                /// The NetworkIntelligenceResponseWisp class represents the Wisp details in the response data.
                /// </summary>
                public class NetworkIntelligenceResponseWisp
                {
                    /// <summary>
                    /// Gets or sets the count of the Wisp providers.
                    /// </summary>
                    public int Count { get; set; }

                    /// <summary>
                    /// Gets or sets the type of the Wisp.
                    /// </summary>
                    public string Type { get; set; }

                    /// <summary>
                    /// Gets or sets the providers of the Wisp.
                    /// </summary>
                    public string[] Providers { get; set; }
                }

                /// <summary>
                /// The NetworkIntelligenceResponseBroadband class represents the Broadband details in the response data.
                /// </summary>
                public class NetworkIntelligenceResponseBroadband
                {
                    /// <summary>
                    /// Gets or sets the type of the Broadband.
                    /// </summary>
                    public string Type { get; set; }

                    /// <summary>
                    /// Gets or sets the count of the Broadband results.
                    /// </summary>
                    public int Count { get; set; }

                    /// <summary>
                    /// Gets or sets the results of the Broadband.
                    /// </summary>
                    public NetworkIntelligenceResponseBroadbandResult[] Result { get; set; } =
                        { new NetworkIntelligenceResponseBroadbandResult() };

                    /// <summary>
                    /// The NetworkIntelligenceResponseBroadbandResult class represents the result details of the Broadband.
                    /// </summary>
                    public class NetworkIntelligenceResponseBroadbandResult
                    {
                        /// <summary>
                        /// Gets or sets the access media of the Broadband result.
                        /// </summary>
                        [JsonProperty(PropertyName = "access_media")]
                        public string AccessMedia { get; set; }

                        /// <summary>
                        /// Gets or sets the technology of the Broadband result.
                        /// </summary>
                        public string Tech { get; set; }

                        /// <summary>
                        /// Gets or sets the maximum advertised download speed of the Broadband result.
                        /// </summary>
                        [JsonProperty(PropertyName = "max_ad_down")]
                        public decimal MaxAdDown { get; set; } = 0;

                        /// <summary>
                        /// Gets or sets the maximum advertised upload speed of the Broadband result.
                        /// </summary>
                        [JsonProperty(PropertyName = "max_ad_up")]
                        public decimal MaxAdUp { get; set; } = 0;

                        /// <summary>
                        /// Gets or sets the maximum Committed Information Rate (CIR) download speed of the Broadband result.
                        /// </summary>
                        [JsonProperty(PropertyName = "max_cir_down")]
                        public decimal MaxCirDown { get; set; } = 0;

                        /// <summary>
                        /// Gets or sets the maximum Committed Information Rate (CIR) upload speed of the Broadband result.
                        /// </summary>
                        public decimal MaxCirUp { get; set; } = 0;

                        /// <summary>
                        /// Gets or sets the name of the provider of the Broadband result.
                        /// </summary>
                        [JsonProperty(PropertyName = "provider_name")]
                        public string ProviderName { get; set; }
                    }
                }

                /// <summary>
                /// The NetworkIntelligenceResponseOnnet class represents the Onnet details in the response data.
                /// </summary>
                public class NetworkIntelligenceResponseOnnet
                {
                    /// <summary>
                    /// Gets or sets the type of the Onnet.
                    /// </summary>
                    public string Type { get; set; }

                    /// <summary>
                    /// Gets or sets the count of the Onnet providers.
                    /// </summary>
                    public int Count { get; set; }

                    /// <summary>
                    /// Gets or sets the providers of the Onnet.
                    /// </summary>
                    public string[] Providers { get; set; }
                }

                /// <summary>
                /// The NetworkIntelligenceResponseNearnet class represents the Nearnet details in the response data.
                /// </summary>
                public class NetworkIntelligenceResponseNearnet
                {
                    /// <summary>
                    /// Gets or sets the type of the Nearnet.
                    /// </summary>
                    public string Type { get; set; }

                    /// <summary>
                    /// Gets or sets the count of the Nearnet providers.
                    /// </summary>
                    public int Count { get; set; }

                    /// <summary>
                    /// Gets or sets the providers of the Nearnet.
                    /// </summary>
                    public string[] Providers { get; set; }
                }
            }
        }
    }
}
