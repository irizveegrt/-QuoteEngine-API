using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Models
{
    public class QuoteBase
    {
        /// <summary>
        /// Gets or sets the unique identifier for the quote request.
        /// </summary>
        public string quoteRequestID { get; set; }

        /// <summary>
        /// Gets or sets the external quote request number.
        /// </summary>
        public string ExternalQRNumber { get; set; }

        /// <summary>
        /// Gets or sets the environment in which the quote request is being made.
        /// </summary>
        public string Environment { get; set; }

        /// <summary>
        /// Gets or sets the Address Validation flag for the quote request.
        /// </summary>
        public bool AddressValidation { get; set; }

        /// <summary>
        /// Gets or sets the list of locations associated with the products in the quote request.
        /// </summary>
        public List<LocationBase> quoteLocationProducts { get; set; }
    }

    /// <summary>
    /// The Location class represents a location where a quote can be generated. It contains information about the location such as its ID, name, telephone number, address, city, state, zip code, GL code, store number, and a list of products available at the location.
    /// </summary>
    /// <remarks>
    /// This class is used to store and manage information about a specific location.
    /// </remarks>
    public class LocationBase
    {
        /// <summary>
        /// Initializes a new instance of the Location class. It also initializes the graniteQuoteLocationProducts list.
        /// </summary>
        public LocationBase()
        {
            graniteQuoteLocationProducts = new List<Product>();
        }

        /// <summary>
        /// Gets or sets the ID of the quote location.
        /// </summary>
        public string quoteLocationID { get; set; }

        /// <summary>
        /// Gets or sets the list of products available at the quote location.
        /// </summary>
        public List<Product> graniteQuoteLocationProducts { get; set; }
    }

    /// <summary>
    /// The Product class represents a product with various properties such as product family, product type, access type, product description, product vendor, product code description, product billing type, service level tier, minimum speed, IP type, IP block, term, product detail, surcharge status, router information, and mobility product.
    /// </summary>
    /// <remarks>
    /// This class is used to store and retrieve product-related information.
    /// </remarks>
    public class Product
    {
        /// <summary>
        /// Gets or sets the granite quote location product ID.
        /// </summary>
        public string graniteQuoteLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the product family.
        /// </summary>
        public string productFamily { get; set; }

        /// <summary>
        /// Gets or sets the product type.
        /// </summary>
        public string productType { get; set; }

        /// <summary>
        /// Gets or sets the access type. This is used for Access, Broadband.
        /// </summary>
        public string accessType { get; set; }

        /// <summary>
        /// Gets or sets the secondary access type.
        /// </summary>
        public string accessType2 { get; set; }

        /// <summary>
        /// Gets or sets the product description.
        /// </summary>
        public string productDesc { get; set; }

        /// <summary>
        /// Gets or sets the product vendor.
        /// </summary>
        public string productVendor { get; set; }

        /// <summary>
        /// Gets or sets the product code description. This is used for Guardian, Equipment[PartNumber].
        /// </summary>
        public string ProductCodeDesc { get; set; }

        /// <summary>
        /// Gets or sets the product billing type. This is used for Access Equipment.
        /// </summary>
        public string productBillingType { get; set; }

        /// <summary>
        /// Gets or sets the service level tier. This is used for Access Equipment.
        /// </summary>
        public string serviceLevelTier { get; set; }

        /// <summary>
        /// Gets or sets the minimum speed.
        /// </summary>
        public string minSpeed { get; set; }

        /// <summary>
        /// Gets or sets the IP type.
        /// </summary>
        public string ipType { get; set; }

        /// <summary>
        /// Gets or sets the IP block. This represents the IP Quantity.
        /// </summary>
        public string ipBlock { get; set; }

        /// <summary>
        /// Gets or sets the term.
        /// </summary>
        public string term { get; set; }

        /// <summary>
        /// Gets or sets the product detail.
        /// </summary>
        public string ProductDetail { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this product has a surcharge. The default value is false.
        /// </summary>
        public Boolean isSurcharge { get; set; } = false;

        /// <summary>
        /// Gets or sets the router information.
        /// </summary>
        public Router RouterInfo { get; set; }

        /// <summary>
        /// Gets or sets the mobility product.
        /// </summary>
        public MobilityProduct MobilityProduct { get; set; }
    }

    /// <summary>
    /// The Router class represents a router with a part number and a model number.
    /// </summary>
    /// <remarks>
    /// This class is used to store and retrieve information about a router.
    /// </remarks>
    public class Router
    {
        /// <summary>
        /// Gets or sets the part number of the router.
        /// </summary>
        /// <value>
        /// The part number of the router.
        /// </value>
        public string RouterPartNumber { get; set; }

        /// <summary>
        /// Gets or sets the model number of the router.
        /// </summary>
        /// <value>
        /// The model number of the router.
        /// </value>
        public string RouterModelNumber { get; set; }
    }

    /// <summary>
    /// The MobilityProduct class represents a mobility product with its associated properties.
    /// </summary>
    /// <remarks>
    /// This class is used to store information about a mobility product such as the device, plan, SIM carrier name, secondary SIM carrier name, conversion type and a list of mobility option services.
    /// </remarks>
    public class MobilityProduct
    {
        /// <summary>
        /// Gets or sets the mobility device.
        /// </summary>
        /// <value>
        /// The mobility device.
        /// </value>
        public string MobilityDevice { get; set; }

        public string MobilityDeviceProductDesc { get; set; }

        public string MobilityDeviceGroupDesc { get; set; }

        public string MobilityDeviceSubsidy { get; set; }

        public string MobilityPrimaryDataPlan { get; set; }

        public string MobilityPrimaryPlanType { get; set; }

        public string MobilityPrimaryDataPlanVendor { get; set; }

        public string MobilityPrimaryCompatibleServiceProviderName { get; set; }

        public string MobilityPrimaryDataPlanProductCodeDesc { get; set; }

        public string MobilityPrimaryDataPlanAlias { get; set; }

        public string MobilityPrimaryProductDesc { get; set; }

        public string MobilitySecondaryDataPlan { get; set; }

        public string MobilitySecondaryPlanType { get; set; }

        public string MobilitySecondaryDataPlanVendor { get; set; }

        public string MobilitySecondaryCompatibleServiceProviderName { get; set; }

        public string MobilitySecondaryDataPlanProductCodeDesc { get; set; }

        public string MobilitySecondaryDataPlanAlias { get; set; }

        public string MobilitySecondaryProductDesc { get; set; }

        /// <summary>
        /// Gets or sets the mobility plan.
        /// </summary>
        /// <value>
        /// The mobility plan.
        /// </value>
        public string MobilityPlan { get; set; } // TO REMOVE

        /// <summary>
        /// Gets or sets the name of the SIM carrier.
        /// </summary>
        /// <value>
        /// The name of the SIM carrier.
        /// </value>
        public string SimCarrierName { get; set; } // TO REMOVE

        /// <summary>
        /// Gets or sets the secondary mobility plan.
        /// </summary>
        /// <value>
        /// The secondary mobility plan.
        /// </value>
        public string MobilityPlan2 { get; set; } // TO REMOVE

        /// <summary>
        /// Gets or sets the name of the secondary SIM carrier.
        /// </summary>
        /// <value>
        /// The name of the secondary SIM carrier.
        /// </value>
        public string SecondarySIMCarrierName { get; set; } // TO REMOVE

        /// <summary>
        /// Gets or sets the type of the conversion.
        /// </summary>
        /// <value>
        /// The type of the conversion.
        /// </value>
        public string ConversionType { get; set; }

        /// <summary>
        /// Gets or sets the mobility option services.
        /// </summary>
        /// <value>
        /// The mobility option services.
        /// </value>
        public List<MobilityOptionService> MobilityOptionServices { get; set; }

        /// <summary>
        /// The list of requested Mobility Accessories
        /// </summary>
        public List<MobilityAccessory> MobilityAccessories { get; set; }
    }

    /// <summary>
    /// The MobilityOptionService class is a model class that represents a mobility option service with its quote option ID and service description.
    /// </summary>
    /// <remarks>
    /// This class is used to hold the details of a mobility option service.
    /// </remarks>
    public class MobilityOptionService
    {
        /// <summary>
        /// Gets or sets the quote option ID of the mobility option service.
        /// </summary>
        /// <value>
        /// A string representing the quote option ID.
        /// </value>
        public string quoteOptionId { get; set; }

        /// <summary>
        /// Gets or sets the service description of the mobility option service.
        /// </summary>
        /// <value>
        /// A string representing the service description.
        /// </value>
        public string serviceDesc { get; set; }
    }

    /// <summary>
    /// Additional Mobility Accessories like Otter Boxes and additional Antennas etc.
    /// </summary>
    public class MobilityAccessory
    {
        /// <summary>
        /// Gets or sets the quote option ID of the mobility accessory.
        /// </summary>
        /// <value>
        /// A string representing the quote option ID.
        /// </value>
        public string quoteOptionId { get; set; }

        /// <summary>
        /// The Product Code or Part #
        /// </summary>
        public string productCode { get; set; }

        /// <summary>
        /// Wether it is Purchased or Financed
        /// </summary>
        public string productGroup { get; set; }
    }
}
