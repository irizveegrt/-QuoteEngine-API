using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    /// <summary>
    /// Represents the external output class and inherits properties and methods from the base output class of type ExternalRecord.
    /// </summary>
    public class ExternalOutput : BaseOutput<ExternalRecord>
    {
    }

    /// <summary>
    /// Represents a record that stores metadata for an external service or resource. Inherits properties and methods from the base record class.
    /// </summary>
    public class ExternalRecord : BaseRecord
    {
        /// <summary>
        /// Gets or sets the Company ID property. This property represents the unique identifier of the company associated with the quote request
        /// </summary>
        /// <returns>
        /// The unique company identifier for the quote request.
        /// </returns>
        public string CompanyID { get; set; }

        /// <summary>
        /// Gets or sets the Currency Type property. This property represents the currency for the quote, IE: USD or CAD
        /// </summary>
        /// <returns>
        /// The currency of the quote request
        /// </returns>
        public string CurrencyType { get; set; }
    }
}
