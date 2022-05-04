using System;
using Newtonsoft.Json;

namespace ServiceAvailabilityAPI.Models
{
   public class EbondedCarrierResponse
    {
        public int RequestId { get; set; }
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationProductId { get; set; }
        public string Message { get; set; }
        public string Status { get; set; }

        public bool IsSuccessful => !string.IsNullOrWhiteSpace(Status) && Status.Equals("success") && string.IsNullOrWhiteSpace(Message);

        public object PrequalResponse { get; set; }
        public class ComcastResponse
        {
            



        }
    }


}
