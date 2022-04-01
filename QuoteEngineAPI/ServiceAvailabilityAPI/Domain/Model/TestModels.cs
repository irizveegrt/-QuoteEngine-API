using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    public partial class RequestTestMSGET
    {
        public string pathForRawForwarding { get; set; }
        public bool FollowRedirects { get; set; }
        public bool ThrowOnAnyError { get; set; }
        public string Timeout { get; set; }
        public string proxyUrl { get; set; }
        public string masterStreamURL { get; set; }
        public string requestReference { get; set; }
        public string RFQNum{ get; set; }
        
    }
}
