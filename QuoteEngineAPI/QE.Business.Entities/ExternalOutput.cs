using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    public class ExternalOutput : BaseOutput<ExternalRecord>
    {
    }

    public class ExternalRecord : BaseRecord
    {
        public string CompanyID { get; set; }
    }
}
