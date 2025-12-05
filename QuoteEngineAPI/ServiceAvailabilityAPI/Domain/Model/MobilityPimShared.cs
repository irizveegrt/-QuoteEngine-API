using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Model.MobilityShared
{
    public static class GraniteUnmatched
    {
        // <summary>
        /// Creates a new PimSearch object for a Granite Unmatched Router.
        /// </summary>
        /// <param name="term">The contract term for the product.</param>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="pimCallCount">The call count for the PIM search.</param>
        /// <returns>The result contains the PimSearch object for the Granite Unmatched Router.</returns>
        public static PimSearch AddRouterPlan(
            string term,
            int quoteRequestLocationProductId,
            int pimCallCount
        )
        {
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    quoteRequestLocationProductId.ToString(),
                    (pimCallCount)
                ), //e.g xxxxx-000
                ProductFamily = "Wireless Mobility",
                VendorName = "Granite",
                ContractTerm = term,
                ProductCodeDesc = "Granite Unmatched Router",
            };
        }

        /// <summary>
        /// Creates a new PimSearch object for a Granite Unmatched Device.
        /// </summary>
        /// <param name="term">The contract term for the product.</param>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="pimCallCount">The call count for the PIM search.</param>
        /// <param name="productCode">The product code for the device.</param>
        /// <param name="isRouter">Wether it is a router, which affects the term we use.</param>
        /// <returns>The result contains the PimSearch object for the Granite Unmatched Device.</returns>
        public static PimSearch AddDevice(
            string term,
            int quoteRequestLocationProductId,
            int pimCallCount,
            string productCode,
            bool isRouter
        )
        {
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    quoteRequestLocationProductId.ToString(),
                    (pimCallCount)
                ), //e.g xxxxx-000
                ProductFamily = "Wireless Mobility",
                ProductType = "Equipment",
                ProductCode = productCode, //product.MobilityDevice
                ContractTerm =
                    term.Equals("MTM", StringComparison.InvariantCultureIgnoreCase) && isRouter
                        ? "1 YR"
                        : term, // US# 95031
            };
        }

        /// <summary>
        /// Creates a new PimSearch object for a Granite Unmatched Tablet.
        /// </summary>
        /// <param name="term">The contract term for the product.</param>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <param name="pimCallCount">The call count for the PIM search.</param>
        /// <returns>The result contains the PimSearch object for the Granite Unmatched Tablet.</returns>
        public static PimSearch AddTabletPlan(
            string term,
            int quoteRequestLocationProductId,
            int pimCallCount
        )
        {
            return new PimSearch()
            {
                CallerQueryId = string.Format(
                    "{0}-{1}",
                    quoteRequestLocationProductId.ToString(),
                    (pimCallCount)
                ), //e.g xxxxx-000
                ProductFamily = "Wireless Mobility",
                VendorName = "Granite",
                ContractTerm = term,
                ProductCodeDesc = "Granite Unmatched Tablet",
            };
        }
    }
}
