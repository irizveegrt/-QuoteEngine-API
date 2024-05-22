using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Models
{
    public class QuoteUpdate : QuoteBase
    {
        public new List<LocationUpdate> quoteLocationProducts { get; set; }
    }

    public class LocationUpdate : LocationBase
    {
        public new List<ProductUpdate> graniteQuoteLocationProducts { get; set; }
    }

    public class ProductUpdate : Product
    {
        public UpdatedVendor updatedVendor { get; set; }
    }

    public class UpdatedVendor
    {
        public string vendor { get; set; }
        public string downloadSpeed { get; set; }
        public string uploadSpeed { get; set; }
    }
}
