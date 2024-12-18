namespace ServiceAvailabilityAPI.Models
{
    /// <summary>
    /// The ProviderMappingDto class is a Data Transfer Object (DTO) that is used to map the provider and product information from the A3/Salesforce system to the Granite system. 
    /// This class is part of the Quoting Engine API, which is used to provide the best quote and product information to the customer.
    /// </summary>
    public class ProviderMappingDto
    {
        /// <summary>
        /// Gets or sets the name of the provider from the A3/Salesforce system.
        /// </summary>
        /// <value>
        /// The name of the provider.
        /// </value>
        public string ProviderName { get; set; }

        /// <summary>
        /// Gets or sets the name of the product from the A3/Salesforce system.
        /// </summary>
        /// <value>
        /// The name of the product.
        /// </value>
        public string ProductName { get; set; }

        /// <summary>
        /// Gets or sets the technology of the product from the A3/Salesforce system.
        /// </summary>
        /// <value>
        /// The technology of the product.
        /// </value>
        public string ProductTech { get; set; }

        /// <summary>
        /// Gets or sets the name of the provider in the Granite system.
        /// </summary>
        /// <value>
        /// The name of the provider in the Granite system.
        /// </value>
        public string GraniteProvider { get; set; }

        /// <summary>
        /// Gets or sets the product group in the Granite system.
        /// </summary>
        /// <value>
        /// The product group in the Granite system.
        /// </value>
        public string GraniteProductGroup { get; set; }

        /// <summary>
        /// Gets or sets the access type of the product in the Granite system.
        /// </summary>
        /// <value>
        /// The access type of the product in the Granite system.
        /// </value>
        public string GraniteAccessType { get; set; }

        /// <summary>
        /// Gets or sets the custom products in the Granite system.
        /// </summary>
        /// <value>
        /// The custom products in the Granite system.
        /// </value>
        public string CustomProducts { get; set; }

        /// <summary>
        /// Gets or sets the EbondedCarrier.
        /// </summary>
        /// <value>
        /// EbondedCarrier.
        /// </value>
        public bool EbondedCarrier { get; set; }
    }
}
