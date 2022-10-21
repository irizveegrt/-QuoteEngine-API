using System;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
  public class QuotePOTSService
        {
        }

        public class NPANXXResponse
        {
            public int QuotelocationProductId { get; set; }
            public string Carrier { get; set; }
            public string TN { get; set; }
            public int CarrierId { get; set; }
            public string StateCode { get; set; }
            public string RateGroup { get; set; }
            public string UsageGroup { get; set; }
            public string DensityZone { get; set; }
            public string  OCN { get; set; }

        public static implicit operator NPANXXResponse(Task<NPANXXResponse> v)
        {
            throw new NotImplementedException();
        }
    }
    
}
