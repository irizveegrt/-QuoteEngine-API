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
using DomainQE.Models;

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

                PreferredProductDtos selectedAccessPreferredProduct = await AccessPreferredProduct(
                   quoteRequestLocationProductId,
                   (List<PreferredProductDtos>)listOfProducts
               );

                if (selectedAccessPreferredProduct != null)
                {
                    await _broadbandRepository.UpdateProductRankingFlag(
                     selectedAccessPreferredProduct.PartnerResponseLocationProductID,
                     selectedAccessPreferredProduct.PimResponseID,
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
        /// General Logic: Circuits are ranked by closest speed (at or above requested), 
        /// then the Cheapest MRC, and finally for On Net status (within a $5 rate tolerance of the cheapest).
        /// Tie-Breakers: If rates are tied, the preferred access type is used for final selection; if still tied, 
        /// the circuit is chosen alphabetically by vendor name.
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
                if (listProduct.Count() == 0)
                    return Task.FromResult<PreferredProductDtos>(null);

                var selectedSpecialVendorProduct = FetchSpecialVendorProductMatch(quoteRequestLocationProductId, listProduct);

                if (selectedSpecialVendorProduct != null)
                {
                    return selectedSpecialVendorProduct;
                }

                var graniteRuralBBVendorList = CheckifGraniteRuralBB(quoteRequestLocationProductId, listProduct);
                if (graniteRuralBBVendorList != null)
                {
                    if (graniteRuralBBVendorList.Any(v => StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)))
                    {
                        return Task.FromResult(graniteRuralBBVendorList.FirstOrDefault());
                    }
                    else
                    {
                        listProduct = graniteRuralBBVendorList;
                    }
                }

                var givenProductInfo = listProduct.FirstOrDefault();

                // Convert requested speeds to Kbps for comparison
                decimal requestedDownspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;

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
                    // Fallback — Speeds below requested
                    speedQualifiedProducts = listProduct.Where(p => p.DownloadSpeedInKbps < requestedDownspeed).ToList();

                    if (!speedQualifiedProducts.Any())
                        return Task.FromResult<PreferredProductDtos>(null);
                }

                // Step 2: Sort by MRC (Price), cheapest first
                speedQualifiedProducts = speedQualifiedProducts.OrderBy(p => p.Price).ThenBy(p => p.VendorName).ThenBy(p => p.DownloadSpeedInKbps).ThenBy(p => p.UploadSpeedInKbps).ToList();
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
                                return Task.FromResult(preferred.OrderBy(p => p.VendorName).ThenBy(p => p.DownloadSpeedInKbps).ThenBy(p => p.UploadSpeedInKbps).FirstOrDefault());
                        }
                    }
                }

                // Step 6: If no ON NET within $5, return the #1 cheapest circuit
                return Task.FromResult(cheapest);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in BBProductRankingService:CheapestPreferredProduct (3f9c1a2e-7b4f-4d9e-9c3a-2e8f7b6a1d2c) for QuoteRequestLocationProductId : {quoteRequestLocationProductId}. Error : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// General Logic: Ranking prioritizes closest speed (at or above requested),
        /// then the best On Net status (On Net > Near Net > Off Net), and finally the Cheapest price.
        /// Tie-Breakers: If circuits have the same rate, the tie is broken first by the requested preferred access type(e.g., Fiber/Coax), 
        /// then alphabetically by vendor name.      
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
                if (listProduct.Count() == 0)
                    return Task.FromResult<PreferredProductDtos>(null);

                var selectedSpecialVendorProduct = FetchSpecialVendorProductMatch(quoteRequestLocationProductId, listProduct);

                if (selectedSpecialVendorProduct != null)
                {
                    return selectedSpecialVendorProduct;
                }

                var graniteRuralBBVendorList = CheckifGraniteRuralBB(quoteRequestLocationProductId, listProduct);
                if (graniteRuralBBVendorList != null)
                {
                    if (graniteRuralBBVendorList.Any(v => StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)))
                    {
                        return Task.FromResult(graniteRuralBBVendorList.FirstOrDefault());
                    }
                    else
                    {
                        listProduct = graniteRuralBBVendorList;
                    }
                }

                var givenProductInfo = listProduct.FirstOrDefault();

                // Convert requested speeds to Kbps for comparison
                decimal requestedDownspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;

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
                    // Fallback — Speeds below requested
                    speedQualifiedProducts = listProduct.Where(p => p.DownloadSpeedInKbps < requestedDownspeed).ToList();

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
                    "FIBER",            // 1st Preference
                    "CABLE",            // 2nd Preference
                    "COPPER-DRY-LOOP",  // 3rd Preference
                    "COPPER-LINE-SHARE" // 4th Preference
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
                            return Task.FromResult(preferred.OrderBy(p => p.VendorName).ThenBy(p => p.DownloadSpeedInKbps).ThenBy(p => p.UploadSpeedInKbps).First());
                    }
                }
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in BBProductRankingService:FastestPreferredProduct(b7e2c4d1-8a3f-4e6b-9f2d-1c3e7a9b4f6e) for QuoteRequestLocationProductId : {quoteRequestLocationProductId}. Error : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Circuits are ranked by Speed (closest/higher to request), then Preferred Access Medium (Fiber/Coax/DSL fallback), 
        /// then On Net Status, and finally the Cheapest price.
        /// </summary>
        /// <param name="quoteRequestLocationProductId"></param>
        /// <param name="listProduct"></param>
        /// <returns></returns>
        public Task<PreferredProductDtos> AccessPreferredProduct(int quoteRequestLocationProductId, List<PreferredProductDtos> listProduct)
        {
            try
            {
                if (listProduct.Count() == 0)
                    return Task.FromResult<PreferredProductDtos>(null);

                var selectedSpecialVendorProduct = FetchSpecialVendorProductMatch(quoteRequestLocationProductId, listProduct);

                if (selectedSpecialVendorProduct != null)
                {
                    return selectedSpecialVendorProduct;
                }

                var graniteRuralBBVendorList = CheckifGraniteRuralBB(quoteRequestLocationProductId, listProduct);
                if (graniteRuralBBVendorList != null)
                {
                    if (graniteRuralBBVendorList.Any(v => StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)))
                    {
                        return Task.FromResult(graniteRuralBBVendorList.FirstOrDefault());
                    }
                    else
                    {
                        listProduct = graniteRuralBBVendorList;
                    }
                }

                var givenProductInfo = listProduct.FirstOrDefault();

                // Convert requested speeds to Kbps for comparison
                decimal requestedDownspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;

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
                    // Fallback — Speeds below requested
                    speedQualifiedProducts = listProduct.Where(p => p.DownloadSpeedInKbps < requestedDownspeed).ToList();

                    if (!speedQualifiedProducts.Any())
                        return Task.FromResult<PreferredProductDtos>(null);
                }

                // 2. Access medium preference logic

                /* US# 185834 - Fiber Preferred initially -> use a Cable(COAX) circuit when no Fiber is found
                   Cable(COAX) preferred initially -> use a Fiber circuit when no Cable(COAX) is found
                   DSL will not be requested as preferred, only use DSL if no fiber or coax is found */

                var preferredAccessTypesList = new[]
                {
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
                        var qualifiedAccessTypeCircuits = speedQualifiedProducts
                            .Where(p => StringHelper.CompareString(p.ProductGroup, productGroup, StringHelper.ComparisonType.Contains)
                                     && StringHelper.CompareString(p.AccessType, accessType, StringHelper.ComparisonType.Contains))
                            .ToList();

                        if (qualifiedAccessTypeCircuits.Count == 1)
                            return Task.FromResult(qualifiedAccessTypeCircuits.First());

                        if (qualifiedAccessTypeCircuits.Count > 1)
                        {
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
                             
                            // STEP 3: Rank Products by Location Service Status
                            var onNetList = qualifiedAccessTypeCircuits.Where(p => netRank(p) == 3).ToList();
                            var nearNetList = qualifiedAccessTypeCircuits.Where(p => netRank(p) == 2).ToList();
                            var offNetList = qualifiedAccessTypeCircuits.Where(p => netRank(p) == 1).ToList();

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
                                _logger.LogInformation("AccessPreferredProduct: No products found for QuoteRequestLocationProductId {0}", quoteRequestLocationProductId);
                                return Task.FromResult<PreferredProductDtos>(null);
                            }

                            _logger.LogInformation("AccessPreferredProduct: Selecting from {0} products for QuoteRequestLocationProductId {1}", buildingStatusSelected, quoteRequestLocationProductId);


                            if (productsListForRanking.Count == 1)
                                return Task.FromResult(productsListForRanking.First());

                            // STEP 4: Select Cheapest then Alhpabeticallly sorted as per Vendor Name from selected Building Status  

                            if (productsListForRanking.Count > 1)
                                return Task.FromResult(productsListForRanking.OrderBy(p => p.Price).ThenBy(p => p.VendorName).ThenBy(p => p.DownloadSpeedInKbps).ThenBy(p => p.UploadSpeedInKbps).First());
                        }

                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in BBProductRankingService:AccessPreferredProduct (3a7d5e91-2c4b-4f8a-9e3f-1b6c2d7a8f9e) for QuoteRequestLocationProductId : {quoteRequestLocationProductId}. Error : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Checks for special vendors in the product list:
        /// If "Walmart ISP" exists, returns the best match based on requested speed.
        /// If "GRANITE" with alias "GRID" or "TENANT" exists, returns that product.
        /// Returns null if no special vendor is found.
        /// </summary> 
        /// <param name="quoteRequestLocationProductId"></param>
        /// <param name="listProduct"></param>
        /// <returns></returns>
        public Task<PreferredProductDtos> FetchSpecialVendorProductMatch(int quoteRequestLocationProductId, List<PreferredProductDtos> listProduct)
        {
            try
            {
                if (listProduct.Count() == 0)
                    return Task.FromResult<PreferredProductDtos>(null);

                var givenProductInfo = listProduct.FirstOrDefault();

                // Convert requested speeds to Kbps for comparison (check if always correct)
                GraniteSpeedAndUnit graniteSpeed = new GraniteSpeedAndUnit(givenProductInfo.RequestedDownloadSpeed.ToString(), "M");
                decimal requestedDownspeed = graniteSpeed.getSpeedInKbps();

                if (listProduct.Any(v => v.EpikBB && StringHelper.CompareString(v.ProductAlias, "Epik Wireline Access", StringHelper.ComparisonType.Equals)))
                {
                    //Find exact speed first if available
                    var exactWirelineSpeed = listProduct.Where(item =>
                        StringHelper.CompareString(item.ProductAlias, "Epik Wireline Access", StringHelper.ComparisonType.Equals)
                        && item.DownloadSpeedInKbps == requestedDownspeed
                    ).FirstOrDefault();

                    if (exactWirelineSpeed != null)
                    {
                        return Task.FromResult(exactWirelineSpeed);
                    }
                    else
                    {
                        /*var sortedWirelineAccessSpeeds = listProduct.Where(item =>
                            StringHelper.CompareString(item.ProductAlias, "Epik Wireline Access", StringHelper.ComparisonType.Equals)
                            && item.DownloadSpeedInKbps > 0
                        ).OrderBy(odb => odb.RequestedDownloadSpeed).ToList();*/

                        var closestWirelineSpeed = listProduct.Where(item =>
                            StringHelper.CompareString(item.ProductAlias, "Epik Wireline Access", StringHelper.ComparisonType.Equals)
                            && requestedDownspeed >= item.DownloadSpeedInKbps
                        ).OrderBy(odb => odb.RequestedDownloadSpeed).FirstOrDefault();

                        return Task.FromResult(closestWirelineSpeed);
                    }
                }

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

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in BBProductRankingService:FetchSpecialVendorProductMatch (43514fd0-8ee5-47e3-95a9-9ce9a9a65e78) for QuoteRequestLocationProductId : {quoteRequestLocationProductId}. Error : {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Returns a filtered list of preferred products :
        /// If other vendors exist, exclude Granite Rural Broadband.
        /// If only Granite Rural Broadband exists, return the best match based on requested speed and price.
        /// </summary>
        /// <param name="quoteRequestLocationProductId"></param>
        /// <param name="listProduct"></param>
        /// <returns></returns>
        public List<PreferredProductDtos> CheckifGraniteRuralBB(int quoteRequestLocationProductId, List<PreferredProductDtos> listProduct)
        {
            try
            {
                if (listProduct.Any(v => StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)))
                {
                    var GraniteList = listProduct.Where(p => StringHelper.CompareString(p.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)).ToList();

                    if (listProduct.Any(v => !StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)))
                    {
                        // Exclude GRANITE RURAL BROADBAND if other vendors are available
                        listProduct = listProduct.Where(v => !StringHelper.CompareString(v.VendorName, "GRANITE RURAL BROADBAND", StringHelper.ComparisonType.Equals)).ToList();
                        return listProduct;
                    }
                    else
                    {
                        if (GraniteList.Count() == 1)
                            return new List<PreferredProductDtos> { GraniteList.FirstOrDefault() };
                        else
                        {
                            var givenProductInfo = listProduct.FirstOrDefault();
                            // Convert requested speeds to Kbps for comparison
                            decimal requestedDownspeed = (givenProductInfo.RequestedDownloadSpeed ?? 0) * 1024;

                            var matchingSpeed = GraniteList
                                                .Where(p => p.DownloadSpeedInKbps >= requestedDownspeed)
                                                .OrderBy(p => p.DownloadSpeedInKbps).ThenBy(p => p.Price)
                                                .FirstOrDefault();

                            var fallbackItem = GraniteList
                                .Where(p => p.DownloadSpeedInKbps < requestedDownspeed)
                                .OrderByDescending(p => p.DownloadSpeedInKbps)
                                .FirstOrDefault();

                            return new List<PreferredProductDtos> { matchingSpeed ?? fallbackItem };

                        }
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error in BBProductRankingService:CheckifGraniteRuralBB (3caf24db-7d0d-4330-a053-8478f2c9c569) for QuoteRequestLocationProductId : {quoteRequestLocationProductId}. Error : {ex.Message}");
                throw;
            }
        }
    }
}
