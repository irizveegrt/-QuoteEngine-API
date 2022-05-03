using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
   public class ComcastResponse
    {
        public object error { get; set; }
        public string status { get; set; }
        public DateTime timestamp { get; set; }
        public ComcastResponse[] data { get; set; }

    }

    public class ComcastPrequalResponse
    {
        public int? index { get; set; }
        public int? serviceabilityIdField { get; set; }
        public string prequalResultsField { get; set; } 
    }
}
