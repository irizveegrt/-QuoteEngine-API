using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    public partial class RequestTestMSGET
    {
        public string proxyUrl { get; set; }
        public string masterStreamURL { get; set; }
        public string requestReference { get; set; }
        public string RFQNum{ get; set; }
        
    }
    public partial class RequestTestMSPOST
    {
        public string proxyUrl { get; set; }
        public string masterStreamURL { get; set; }
        public string jsonPayload { get; set; }

    }
}
