using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model
{
    /// <summary>
    /// Represents a currency exchange information.
    /// </summary>
    public class CurrencyExchange
    {
        /// <summary>
        /// Gets or sets the base currency.
        /// </summary>
        public string Base { get; set; }

        /// <summary>
        /// Gets or sets the currency to which the base currency is being exchanged.
        /// </summary>
        public string Currency { get; set; }

        /// <summary>
        /// Gets or sets the exchange value between the base currency and the currency being exchanged.
        /// </summary>
        public decimal ExchangeValue { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the exchange value was last updated.
        /// </summary>
        public DateTime LastUpdated { get; set; }
    }

    /// <summary>
    /// Represents the results from the exchange API.
    /// </summary>
    public class ExchangeAPIResults
    {
        /// <summary>
        /// Gets or sets the metadata for the API results.
        /// </summary>
        public Meta meta { get; set; }

        /// <summary>
        /// Gets or sets the data for the API results, which is a dictionary where the key is the currency code and the value is the currency information.
        /// </summary>
        public Dictionary<string, Currency> data { get; set; }
    }

    /// <summary>
    /// Represents the metadata for the API results.
    /// </summary>
    public class Meta
    {
        /// <summary>
        /// Gets or sets the date and time when the API results were last updated.
        /// </summary>
        public string last_updated_at { get; set; }
    }

    /// <summary>
    /// Represents a currency.
    /// </summary>
    public class Currency
    {
        /// <summary>
        /// Gets or sets the currency code.
        /// </summary>
        public string code { get; set; }

        /// <summary>
        /// Gets or sets the value of the currency.
        /// </summary>
        public decimal value { get; set; }
    }
}
