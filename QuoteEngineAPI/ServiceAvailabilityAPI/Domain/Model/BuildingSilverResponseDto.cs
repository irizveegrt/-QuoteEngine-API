using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
//using Location = EventBus.Messages.Events.ConnectedToFiberBroadbandEvent.NetworkIntelligenceApiV6Location;

namespace ServiceAvailabilityAPI.Models
{
    public class BuildingSilverResponseDto
    {
        public BuildingSilverResponseDto() { /* NOP */ }
        public BuildingSilverResponseDto(int requestId, int quoteRequestId, int quoteRequestLocationId)//, Location location)
        {
            RequestId = requestId;
            QuoteRequestId = quoteRequestId;
            QuoteRequestLocationId = quoteRequestLocationId;

            //Body.Location.Street = location.Street;
            //Body.Location.City = location.City;
            //Body.Location.State = location.State;
            //Body.Location.Country = location.Country;

            //Status = "PendingQuery";
        }

        public int RequestId { get; set; }
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public string Message { get; set; }
        public string Status { get; set; }
        public BuildingSilverApiResponseBody Body { get; set; } = new BuildingSilverApiResponseBody();

        public bool IsSuccessful => !string.IsNullOrWhiteSpace(Status) && Status.Equals("success") && string.IsNullOrWhiteSpace(Message);

    }
    public class BuildingSilverApiResponseBody
    {
        public int total { get; set; }
        public int page { get; set; }
        public BuildingSilverApiResponseResult[] results { get; set; }
    }

    public class BuildingSilverApiResponseResult
    {
        public string buildingname { get; set; }
        public string street { get; set; }
        public string country { get; set; }
        public string state { get; set; }
        public string city { get; set; }
        public string postal { get; set; }
        public string msaname { get; set; }
        public string latitude { get; set; }
        public string longitude { get; set; }
        public string building_notes { get; set; }
        public string[] buildingCategory { get; set; }
        public string networkBuildStatus { get; set; }
        public string buildingConnectionStatus { get; set; }
        public string cllicode { get; set; }
        public string lata { get; set; }
        public string[] accessMediums { get; set; }
        public float elevation { get; set; }
        public string provider { get; set; }
        public string npa { get; set; }
        public string nxx { get; set; }
        public string npanxx { get; set; }
        public int installIntervalValue { get; set; }
        public string uniqueKey { get; set; }
        public string globalLocationId { get; set; }
        public Customfield customField { get; set; }
        public Servicespeedlist[] serviceSpeedList { get; set; }
        public string primaryNumber { get; set; }
        public string streetName { get; set; }
        public string streetSuffix { get; set; }
        public string demarccode { get; set; }
        public string fiberOwnership { get; set; }
        public int minimumQuantity { get; set; }
        public string distanceBandValue { get; set; }
        public string plus4Code { get; set; }
        public string customerKey { get; set; }
        public string level3PricingZone { get; set; }
        public string sprintPricingZone { get; set; }
    }

    public class Customfield
    {
        public string customproducts { get; set; }
    }

    public class Servicespeedlist
    {
        public string serviceName { get; set; }
        public string speedName { get; set; }
        public string buildingSpeedOption { get; set; }
        public string pricingChannel { get; set; }
        public string networkConnectionStatus { get; set; }
        public string buildingConnectionStatus { get; set; }
        public string currencyType { get; set; }
    }

}
