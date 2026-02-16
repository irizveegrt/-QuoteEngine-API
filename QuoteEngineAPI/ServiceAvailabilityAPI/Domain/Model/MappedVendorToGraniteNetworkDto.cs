namespace ServiceAvailabilityAPI.Models
{
    /// <summary>
    /// Represents a mapped vendor entry that links a provider
    /// to its associated Granite network status and product type.
    /// </summary>
    public class MappedVendorToGraniteNetworkDto
    {
        /// <summary>
        /// Gets or sets the name of the provider or vendor.
        /// </summary>
        public string ProviderName { get; set; }

        /// <summary>
        /// Gets or sets the Id.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Gets or sets the type of product provider offers.        
        /// </summary>
        public string StandardizedName { get; set; }

        /// <summary>
        /// Gets or sets the current network status. 
        /// </summary>
        public string NetworkStatus { get; set; }

        /// <summary>
        /// Gets or sets the type of product provider offers.        
        /// </summary>
        public string ProductType { get; set; }     
    }
}