using ServiceAvailabilityAPI.Model;
using static DomainQE.Models.Shared;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NetworkIntelligence.Services;
using System;
using ServiceAvailabilityAPI.Repositories;
using Domain.Model;
using Elastic.Apm.Api;
using System.Linq;

namespace ServiceAvailabilityAPI.Services
{
    /// <summary>
    /// The BBProductRankingService class provides methods finding Cheapest Preferred broadband products.
    /// </summary>
    /// <remarks>
    /// Retrieves broadband products for a given location and selects the most suitable product based on Business logic
    public class BBProductRankingService
    {
        #region Fields
        private readonly ILogger<NetworkIntelligenceService> _logger;
        private readonly BroadbandRepository _broadbandRepository;

        #endregion
        /// <summary>
        /// Initializes a new instance of the <see cref="BBProductRankingService"/> class.
        /// </summary>
        /// <param name="logger"></param>      
        /// <param name="broadbandRepository">The repository used to manage broadband data.</param>
        /// <remarks>
        /// This constructor is used to initialize the BBProductRankingService with necessary dependencies.
        /// </remarks>
        public BBProductRankingService(
            ILogger<NetworkIntelligenceService> logger,
            BroadbandRepository broadbandRepository
        )
        {
            _logger = logger;
            _broadbandRepository = broadbandRepository;
        }

        /// <summary>
        /// Asynchronously finds Product Ranking for the given quote request location product ID and updates the default flag accordingly.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID of the quote request location product.</param>
        /// <returns>A boolean value indicating whether the operation was successful or not.</returns>
        public async Task<bool> UpdateProductRankings(int quoteRequestLocationProductId)
        {
            ISpan span = APM.getSpan("BBProductRankingService", "UpdateProductRankings");

            _logger.LogInformation("BBProductRankingService:UpdateProductRankings - QuoteRequestLocationId {0}", quoteRequestLocationProductId);

            try
            {
                var listOfProducts = await _broadbandRepository.GetBroadbandResponseProductsForProductRanking(quoteRequestLocationProductId);

                PreferredProductDtos selectedCheapestPreferredProduct = await CheapestPreferredProduct(
                    quoteRequestLocationProductId,
                    (List<PreferredProductDtos>)listOfProducts
                );

                if (selectedCheapestPreferredProduct != null)
                {
                    await _broadbandRepository.UpdateProductRankingFlag(
                        selectedCheapestPreferredProduct.PartnerResponseLocationProductID,
                        selectedCheapestPreferredProduct.PimResponseID,
                        "CheapestPreferredFlag"
                    );
                }

                PreferredProductDtos selectedFastestPreferredProduct = await FastestPreferredProduct(
                    quoteRequestLocationProductId,
                    (List<PreferredProductDtos>)listOfProducts
                );

                if (selectedFastestPreferredProduct != null)
                {
                    await _broadbandRepository.UpdateProductRankingFlag(
                        selectedFastestPreferredProduct.PartnerResponseLocationProductID,
                        selectedFastestPreferredProduct.PimResponseID,
                        "FastestPreferredFlag"
                    );
                }

                if (selectedFastestPreferredProduct != null)
                {
                    await _broadbandRepository.UpdateProductRankingFlag(
                     selectedFastestPreferredProduct.PartnerResponseLocationProductID,
                     selectedFastestPreferredProduct.PimResponseID,
                     "AccessPreferredFlag"
                 );
                }

                _logger.LogInformation("BBProductRankingService:UpdateProductRankings - Completed for - QuoteRequestLocationId {0}", quoteRequestLocationProductId);
            }
            catch (Exception ex)
            {
                APM.spanCaptureException(span, ex);
                _logger.LogError(
                   $"{LoggingUtils.GetCallerName()} (e753aad6-5410-4fa7-9a02-071789032704) Exception: {ex.Message}"
               );
                throw;
            }
            finally
            {
                APM.endSpan(span);
            }

            return true;
        }

        /// <summary>
        /// Retrieves broadband products for a given location and selects the most suitable product based on requested download speed,
        /// price, building status (preferring "OnNet"), and preferred access types.
        /// The selection prioritizes products that meet or exceed the requested speed, are OnNet, and fall within a $5 range of the cheapest option.
        /// If multiple OnNet products are available at the same price, preferred access types are used to break ties.
        /// Falls back to the cheapest product if no OnNet match is found.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">The ID used to fetch broadband products for a specific location.</param>
        /// <param name="listProduct"></param>
        /// <returns>
        /// PreferredProductDtos representing the selected product, or <c>null</c> if no suitable product is found.
        /// </returns>

        public Task<PreferredProductDtos> CheapestPreferredProduct(int quoteRequestLocationProductId, List<PreferredProductDtos> listProduct)
        {
            try
            {
                _logger.LogInformation("BBProductRankingService:CheapestPreferredProduct - QuoteRequestLocationId {0}", quoteRequestLocationProductId);

                if (listProduct.Count() == 0)
                    return Task.FromResult<PreferredProductDtos>(null);

                var givenProductInfo = listProduct.FirstOrDefault();

                // Convert requested speeds to Kbps for comparison
                decimal requestedDownspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;
                decimal requestedUploadspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;


                if (listProduct.Any(v => StringHelper.CompareString(v.VendorName, "Walmart ISP", StringHelper.ComparisonType.Equals)))
                {
                    var WalmartList = listProduct.Where(p => StringHelper.CompareString(p.VendorName, "Walmart ISP", StringHelper.ComparisonType.Equals)).ToList();

                    var matchingSpeed = WalmartList
                        .Where(p => p.DownloadSpeedInKbps >= requestedDownspeed)
                        .OrderBy(p => p.DownloadSpeedInKbps)
                        .FirstOrDefault();

                    return Task.FromResult(matchingSpeed ?? WalmartList
                        .Where(p => p.DownloadSpeedInKbps < requestedDownspeed)
                        .OrderByDescending(p => p.DownloadSpeedInKbps)
                        .FirstOrDefault());
                }

                if (listProduct.Any(v => StringHelper.CompareString(v.VendorName, "GRANITE", StringHelper.ComparisonType.Equals) &&
                   (StringHelper.CompareString(v.ProductAlias, "GRID", StringHelper.ComparisonType.Contains) ||
                    StringHelper.CompareString(v.ProductAlias, "TENANT", StringHelper.ComparisonType.Contains))))
                {
                    return Task.FromResult(listProduct.FirstOrDefault(v => StringHelper.CompareString(v.VendorName, "GRANITE", StringHelper.ComparisonType.Equals) &&
                    (StringHelper.CompareString(v.ProductAlias, "GRID", StringHelper.ComparisonType.Contains) ||
                    StringHelper.CompareString(v.ProductAlias, "TENANT", StringHelper.ComparisonType.Contains))));
                }
                else if (listProduct.Any(v => StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)))
                {
                    var GraniteList = listProduct.Where(p => StringHelper.CompareString(p.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)).ToList();

                    if (listProduct.Any(v => !StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)))
                    {
                        // Exclude GRANITE RURAL BROADBAND if other vendors are available
                        listProduct = (List<PreferredProductDtos>)listProduct.Where(v => !StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals));
                    }
                    else
                    {                     
                        if (GraniteList.Count() == 1)
                            return Task.FromResult(GraniteList.FirstOrDefault());
                        else
                        {
                            var matchingSpeed = GraniteList
                                                .Where(p => p.DownloadSpeedInKbps >= requestedDownspeed)
                                                .OrderBy(p => p.DownloadSpeedInKbps).OrderBy(p => p.Price)
                                                .FirstOrDefault();

                            return Task.FromResult(matchingSpeed ?? GraniteList
                                .Where(p => p.DownloadSpeedInKbps < requestedDownspeed)
                                .OrderByDescending(p => p.DownloadSpeedInKbps)
                                .FirstOrDefault());
                        }
                    }

                }

                // Step 1: Find all products at or above requested speed
                var productsMeetingRequestedSpeed = listProduct
                    .Where(p =>
                        p.DownloadSpeedInKbps >= requestedDownspeed)
                    .ToList();

                List<PreferredProductDtos> speedQualifiedProducts;

                if (productsMeetingRequestedSpeed.Any())
                {
                    speedQualifiedProducts = productsMeetingRequestedSpeed;
                }
                else
                {
                    speedQualifiedProducts = listProduct
                                                 .Where(p => p.DownloadSpeedInKbps < requestedDownspeed)
                                                 .OrderByDescending(p => p.DownloadSpeedInKbps).ToList();

                    return Task.FromResult(speedQualifiedProducts.FirstOrDefault());
                }

                // Step 2: Sort by MRC (Price), cheapest first
                speedQualifiedProducts = speedQualifiedProducts.OrderBy(p => p.Price).ToList();
                if (!speedQualifiedProducts.Any())
                    return Task.FromResult<PreferredProductDtos>(null);

                var cheapest = speedQualifiedProducts.FirstOrDefault();
                var cheapestMrc = cheapest.Price;

                // Step 3: If cheapest is ON NET, select it
                if (StringHelper.CompareString(cheapest.BuildingStatus.Replace("-", "").Replace(" ", ""), "OnNet", StringHelper.ComparisonType.Contains))
                    return Task.FromResult(cheapest);

                // Step 4: Look for ON NET circuit within $5 of cheapest MRC

                var onNetMrcThreshold = 5;

                var onNetWithinMinimumDollarValue = speedQualifiedProducts
                    .Where(p =>
                        StringHelper.CompareString(p.BuildingStatus.Replace("-", "").Replace(" ", ""), "OnNet", StringHelper.ComparisonType.Contains) &&
                        Math.Abs(p.Price - cheapestMrc) <= onNetMrcThreshold)
                    .ToList();

                if (onNetWithinMinimumDollarValue.Any())
                {
                    // Step 5: If multiple ON NET at same cheapest rate, use preferred access type
                    var minOnNetPrice = onNetWithinMinimumDollarValue.Min(p => p.Price);
                    var onNetCheapest = onNetWithinMinimumDollarValue.Where(p => p.Price == minOnNetPrice).ToList();

                    if (onNetCheapest.Count == 1)
                        return Task.FromResult(onNetCheapest.FirstOrDefault());

                    // Use preferred access type for deciding among tied On Net products. First 2 in list are from submitted Quote. 
                    // If submitted Quote is having Preferred Types as empty then following list is used.
                    var preferredAccessTypesList = new[] {
                    givenProductInfo.PerferredProduct1,
                    givenProductInfo.PerferredProduct2,
                    "FIBER",            // 1st Preference
                    "CABLE",            // 2nd Preference
                    "COPPER-DRY-LOOP",  // 3rd Preference
                    "COPPER-LINE-SHARE" // 4th Preference
                };

                    foreach (var preferredAccessType in preferredAccessTypesList)
                    {
                        string productGroup = null;
                        string accessType = null;

                        if (!string.IsNullOrEmpty(preferredAccessType) && StringHelper.CompareString(preferredAccessType, "FIBER", StringHelper.ComparisonType.Contains))
                        {
                            productGroup = "FIBER";
                            accessType = "DRY LOOP";
                        }
                        else if (!string.IsNullOrEmpty(preferredAccessType) && StringHelper.CompareString(preferredAccessType, "CABLE", StringHelper.ComparisonType.Contains))
                        {
                            productGroup = "COAX";
                            accessType = "CABLE";
                        }
                        else if (!string.IsNullOrEmpty(preferredAccessType) && StringHelper.CompareString(preferredAccessType, "COPPER-DRY-LOOP", StringHelper.ComparisonType.Equals))
                        {
                            productGroup = "COPPER";
                            accessType = "DRY LOOP";
                        }
                        else if (!string.IsNullOrEmpty(preferredAccessType) && StringHelper.CompareString(preferredAccessType, "COPPER-LINE-SHARE", StringHelper.ComparisonType.Equals))
                        {
                            productGroup = "COPPER";
                            accessType = "LINE SHARE";
                        }

                        if (productGroup != null && accessType != null)
                        {
                            var preferred = onNetCheapest
                                .Where(p => StringHelper.CompareString(p.ProductGroup, productGroup, StringHelper.ComparisonType.Contains) &&
                                            StringHelper.CompareString(p.AccessType, accessType, StringHelper.ComparisonType.Contains))
                                .ToList();

                            if (preferred.Count == 1)
                                return Task.FromResult(preferred.FirstOrDefault());

                            if (preferred.Count > 1)
                                return Task.FromResult(preferred.OrderBy(p => p.VendorName).FirstOrDefault());
                        }
                    }
                }

                // Step 6: If no ON NET within $5, return the #1 cheapest circuit
                return Task.FromResult(cheapest);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in BBProductRankingService:CheapestPreferredProduct for QuoteRequestLocationProductId : {quoteRequestLocationProductId}. Error : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Retrieves broadband products for a given quote request location and selects the most preferred product
        /// based on business rules (favoring "OnNet" first), and preferred access types. 
        /// If multiple products are tied on price in the highest tier, preferred access types and product groups (Fiber, Cable, Copper)
        /// are used to break ties, with a final fallback to alphabetical vendor name selection if needed.
        /// Returns <c>null</c> if no suitable product is found.
        /// </summary>
        /// <param name="quoteRequestLocationProductId">
        /// The ID used to fetch broadband products for a specific quote request location.
        /// </param>
        /// <param name="listProduct"></param>
        /// <returns>
        /// PreferredProductDtos representing the selected product, or <c>null</c> if no suitable match is found.
        /// </returns>
        public Task<PreferredProductDtos> FastestPreferredProduct(int quoteRequestLocationProductId, List<PreferredProductDtos> listProduct)
        {
            try
            {
                _logger.LogInformation("BBProductRankingService:FastestPreferredProduct - QuoteRequestLocationId {0}", quoteRequestLocationProductId);

                if (listProduct.Count() == 0)
                    return Task.FromResult<PreferredProductDtos>(null);

                var givenProductInfo = listProduct.FirstOrDefault();

                // Convert requested speeds to Kbps for comparison
                decimal requestedDownspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;
                decimal requestedUploadspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;


                if (listProduct.Any(v => StringHelper.CompareString(v.VendorName, "Walmart ISP", StringHelper.ComparisonType.Equals)))
                {
                    var WalmartList = listProduct.Where(p => StringHelper.CompareString(p.VendorName, "Walmart ISP", StringHelper.ComparisonType.Equals)).ToList();

                    var matchingSpeed = WalmartList
                        .Where(p => p.DownloadSpeedInKbps >= requestedDownspeed)
                        .OrderBy(p => p.DownloadSpeedInKbps)
                        .FirstOrDefault();

                    return Task.FromResult(matchingSpeed ?? WalmartList
                        .Where(p => p.DownloadSpeedInKbps < requestedDownspeed)
                        .OrderByDescending(p => p.DownloadSpeedInKbps)
                        .FirstOrDefault());
                }

                if (listProduct.Any(v => StringHelper.CompareString(v.VendorName, "GRANITE", StringHelper.ComparisonType.Equals) &&
                   (StringHelper.CompareString(v.ProductAlias, "GRID", StringHelper.ComparisonType.Contains) ||
                    StringHelper.CompareString(v.ProductAlias, "TENANT", StringHelper.ComparisonType.Contains))))
                {
                    return Task.FromResult(listProduct.FirstOrDefault(v => StringHelper.CompareString(v.VendorName, "GRANITE", StringHelper.ComparisonType.Equals) &&
                    (StringHelper.CompareString(v.ProductAlias, "GRID", StringHelper.ComparisonType.Contains) ||
                    StringHelper.CompareString(v.ProductAlias, "TENANT", StringHelper.ComparisonType.Contains))));
                }
                else if (listProduct.Any(v => StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)))
                {
                    var GraniteList = listProduct.Where(p => StringHelper.CompareString(p.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)).ToList();

                    if (listProduct.Any(v => !StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)))
                    {
                        // Exclude GRANITE RURAL BROADBAND if other vendors are available
                        listProduct = (List<PreferredProductDtos>)listProduct.Where(v => !StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals));
                    }
                    else
                    {
                        if (GraniteList.Count() == 1)
                            return Task.FromResult(GraniteList.FirstOrDefault());
                        else
                        {
                            var matchingSpeed = GraniteList
                                                .Where(p => p.DownloadSpeedInKbps >= requestedDownspeed)
                                                .OrderBy(p => p.DownloadSpeedInKbps).OrderBy(p => p.Price)
                                                .FirstOrDefault();

                            return Task.FromResult(matchingSpeed ?? GraniteList
                                .Where(p => p.DownloadSpeedInKbps < requestedDownspeed)
                                .OrderByDescending(p => p.DownloadSpeedInKbps)
                                .FirstOrDefault());
                        }
                    }
                }

                // STEP 1: Get products meeting or exceeding requested speed
                var productsMeetingRequestedSpeed = listProduct
                    .Where(p => p.DownloadSpeedInKbps >= requestedDownspeed)
                    .ToList();

                List<PreferredProductDtos> speedQualifiedProducts;

                if (productsMeetingRequestedSpeed.Any())
                {
                    speedQualifiedProducts = productsMeetingRequestedSpeed;
                }
                else
                {
                    // Fallback — fastest below requested
                    speedQualifiedProducts = listProduct
                        .Where(p => p.DownloadSpeedInKbps < requestedDownspeed)
                        .OrderByDescending(p => p.DownloadSpeedInKbps)
                        .ToList();

                    if (!speedQualifiedProducts.Any())
                        return Task.FromResult<PreferredProductDtos>(null);
                }

                // Classify OnNet/NearNet/OffNet
                Func<PreferredProductDtos, string> normalizeStatus = (p) =>
                    (p.BuildingStatus ?? "").Replace("-", "").Replace(" ", "").Trim().ToUpperInvariant();

                Func<PreferredProductDtos, int> netRank = (p) =>
                {
                    var status = normalizeStatus(p);
                    if (status.Contains("ONNET")) return 3;
                    if (status.Contains("NEARNET")) return 2;
                    return 1; // OFFNET or others
                };

                // STEP 2: Rank Products by Location Service Status
                var onNetList = speedQualifiedProducts.Where(p => netRank(p) == 3).ToList();
                var nearNetList = speedQualifiedProducts.Where(p => netRank(p) == 2).ToList();
                var offNetList = speedQualifiedProducts.Where(p => netRank(p) == 1).ToList();

                List<PreferredProductDtos> productsListForRanking = null;
                string buildingStatusSelected = "";

                if (onNetList.Any())
                {
                    productsListForRanking = onNetList;
                    buildingStatusSelected = "OnNet";
                }
                else if (nearNetList.Any())
                {
                    productsListForRanking = nearNetList;
                    buildingStatusSelected = "NearNet";
                }
                else if (offNetList.Any())
                {
                    productsListForRanking = offNetList;
                    buildingStatusSelected = "OffNet";
                }

                if (productsListForRanking == null || !productsListForRanking.Any())
                {
                    _logger.LogInformation("FastestPreferredProduct: No products found for QuoteRequestLocationProductId {0}", quoteRequestLocationProductId);
                    return Task.FromResult<PreferredProductDtos>(null);
                }               

                _logger.LogInformation("FastestPreferredProduct: Selecting from {0} products for QuoteRequestLocationProductId {1}", buildingStatusSelected, quoteRequestLocationProductId);

                // STEP 3: Select cheapest from selected Building Status
                var cheapestMrc = productsListForRanking.Min(p => p.Price);
                var cheapestList = productsListForRanking.Where(p => p.Price == cheapestMrc).ToList();

                if (cheapestList.Count == 1)
                    return Task.FromResult(cheapestList.First());

                // STEP 4: Tie-breaker — use preferred access type
                var preferredAccessTypesList = new[]
                {
                    givenProductInfo.PerferredProduct1,
                    givenProductInfo.PerferredProduct2,
                    "FIBER",
                    "CABLE",
                    "COPPER-DRY-LOOP",
                    "COPPER-LINE-SHARE"
                };

                foreach (var preferredAccessType in preferredAccessTypesList)
                {
                    string productGroup = null;
                    string accessType = null;

                    if (!string.IsNullOrEmpty(preferredAccessType) &&
                        StringHelper.CompareString(preferredAccessType, "FIBER", StringHelper.ComparisonType.Contains))
                    {
                        productGroup = "FIBER";
                        accessType = "DRY LOOP";
                    }
                    else if (!string.IsNullOrEmpty(preferredAccessType) &&
                             StringHelper.CompareString(preferredAccessType, "CABLE", StringHelper.ComparisonType.Contains))
                    {
                        productGroup = "COAX";
                        accessType = "CABLE";
                    }
                    else if (!string.IsNullOrEmpty(preferredAccessType) &&
                             StringHelper.CompareString(preferredAccessType, "COPPER-DRY-LOOP", StringHelper.ComparisonType.Equals))
                    {
                        productGroup = "COPPER";
                        accessType = "DRY LOOP";
                    }
                    else if (!string.IsNullOrEmpty(preferredAccessType) &&
                             StringHelper.CompareString(preferredAccessType, "COPPER-LINE-SHARE", StringHelper.ComparisonType.Equals))
                    {
                        productGroup = "COPPER";
                        accessType = "LINE SHARE";
                    }

                    if (productGroup != null && accessType != null)
                    {
                        var preferred = cheapestList
                            .Where(p => StringHelper.CompareString(p.ProductGroup, productGroup, StringHelper.ComparisonType.Contains)
                                     && StringHelper.CompareString(p.AccessType, accessType, StringHelper.ComparisonType.Contains))
                            .ToList();

                        if (preferred.Count == 1)
                            return Task.FromResult(preferred.First());

                        if (preferred.Count > 1)
                            return Task.FromResult(preferred.OrderBy(p => p.VendorName).First());
                    }
                }

                // STEP 5: Still tied — select first alphabetically by vendor
                return Task.FromResult(cheapestList.OrderBy(p => p.VendorName).First());
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in BBProductRankingService:FastestPreferredProduct for QuoteRequestLocationProductId : {quoteRequestLocationProductId}. Error : {ex.Message}");
                throw;
            }
        }
      
    }
}
