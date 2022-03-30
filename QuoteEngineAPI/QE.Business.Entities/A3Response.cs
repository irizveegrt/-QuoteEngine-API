using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    class A3Response
    {
        public bool hasErrors { get; set; }
    }

    //public class Rootobject
    //{
    //    public bool hasErrors { get; set; }
    //    public Result[] results { get; set; }
    //}

    public class Result
    {
        public string referenceId { get; set; }
        public string id { get; set; }
    }

}
