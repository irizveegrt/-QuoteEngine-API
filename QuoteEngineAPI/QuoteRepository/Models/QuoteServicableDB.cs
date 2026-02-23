using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DomainQE.Models
{
    /// <summary>
    /// Represents a quote request in the database.
    /// </summary>
    /// <remarks>
    /// This class is used to map the database table of quote requests to an object in the application.
    /// </remarks>
    public class QuoteServicableDB
    {
        /// <summary>
        /// Gets or sets the ID of the quote request.
        /// </summary>
        public int QuoteRequestID { get; set; }

        /// <summary>
        /// Gets or sets the status of the quote request.
        /// </summary>
        public string QuoteRequestStatus { get; set; }

        /// <summary>
        /// Gets or sets the Company ID property. This property represents the unique identifier of the company associated with the quote request
        /// </summary>
        /// <returns>
        /// The unique company identifier for the quote request.
        /// </returns>
        public string CompanyID { get; set; }

        /// <summary>
        /// Flag for OneIntake quotes to use a different queue/process than other quotes
        /// </summary>
        public bool OneIntake { get; set; }

        /// <summary>
        /// Gets or sets the customer information associated with the quote request.
        /// </summary>
        public customerInfo_DB customerInfo { get; set; }

        /// <summary>
        /// Gets or sets the business unit associated with the quote request.
        /// </summary>
        public string QuoteBusinessUnit { get; set; }

        /// <summary>
        /// Gets or sets the QuoteCurrencyType property. This property represents the currency Type of the quote.
        /// </summary>
        public string QuoteCurrencyType { get; set; }

        /// <summary>
        /// Gets or sets the location associated with the quote request.
        /// </summary>
        public Location_DB location { get; set; }

        /// <summary>
        /// Gets or sets the product associated with the quote request.
        /// </summary>
        public Product_DB product { get; set; }
    }

    /// <summary>
    /// Represents the customer information associated with a quote request in the database.
    /// </summary>
    /// <remarks>
    /// This class is used to map the database table of customer information to an object in the application.
    /// </remarks>
    public class customerInfo_DB
    {
        /// <summary>
        /// Gets or sets the company name of the customer.
        /// </summary>
        public string company { get; set; }

        /// <summary>
        /// Gets or sets the contact name of the customer.
        /// </summary>
        public string contact { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the customer.
        /// </summary>
        public string phone { get; set; }

        /// <summary>
        /// Gets or sets the email of the customer.
        /// </summary>
        public string email { get; set; }
    }

    /// <summary>
    /// Represents the location associated with a quote request in the database.
    /// </summary>
    /// <remarks>
    /// This class is used to map the database table of locations to an object in the application.
    /// </remarks>
    public class Location_DB
    {
        /// <summary>
        /// Gets or sets the ID of the location.
        /// </summary>
        public int QuoteRequestLocationID { get; set; }

        /// <summary>
        /// Gets or sets the name of the location.
        /// </summary>
        public string location_name { get; set; }

        /// <summary>
        /// Gets or sets the NPANXX code of the location.
        /// </summary>
        public string npanxx { get; set; }

        /// <summary>
        /// Gets or sets the street address of the location, e.g. Address Line 1.
        /// </summary>
        public string street { get; set; }

        /// <summary>
        /// Gets or sets the street 2 address of the location, e.g. Address Line 2.
        /// </summary>
        public string street2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the location.
        /// </summary>
        public string city { get; set; }

        /// <summary>
        /// Gets or sets the state of the location.
        /// </summary>
        public string state { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the location.
        /// </summary>
        public string zip { get; set; }

        /// <summary>
        /// Gets or sets the Country Code of the address, IE: USA, CA
        /// </summary>
        public string country { get; set; }

        /// <summary>
        /// Gets or sets the Country Name of the address, IE: United States of America, Canada
        /// </summary>
        public string countryName { get; set; }

        /// <summary>
        /// Gets or sets GridConfirmed boolean flag for Standalone Grid
        /// </summary>
        public bool GridConfirmed { get; set; }
    }

    /// <summary>
    /// Represents the product associated with a quote request in the database.
    /// </summary>
    /// <remarks>
    /// This class is used to map the database table of products to an object in the application.
    /// </remarks>
    public class Product_DB
    {
        /// <summary>
        /// Gets or sets the ID of the product.
        /// </summary>
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the status of the product.
        /// </summary>
        public string QuoteLocationProductStatus { get; set; }

        /// <summary>
        /// Gets or sets the family of the product.
        /// </summary>
        public string ProductFamily { get; set; }

        /// <summary>
        /// Gets or sets the type of the product.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the access type of the product.
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the access type of the product.
        /// </summary>
        public string AccessType2 { get; set; }

        /// <summary>
        /// Gets or sets the download speed of the product in Mbps.
        /// </summary>
        public string DownloadCircuitSpeedinMbps { get; set; }

        /// <summary>
        /// Gets or sets the upload speed of the product in Mbps.
        /// </summary>
        public string UploadCircuitSpeedinMbps { get; set; }

        /// <summary>
        /// Gets or sets the display speed of the product.
        /// </summary>
        public string DisplaySpeed { get; set; }

        /// <summary>
        /// Gets or sets the IP type of the product.
        /// </summary>
        public string IpType { get; set; }

        /// <summary>
        /// Gets or sets the quantity of IP addresses for the product.
        /// </summary>
        public string IpQuantity { get; set; }

        /// <summary>
        /// Gets or sets the term of the product.
        /// </summary>
        public string Term { get; set; }

        /// <summary>
        /// Gets or sets the description of the product.
        /// </summary>
        public string ProductDesc { get; set; }

        /// <summary>
        /// Gets or sets the vendor of the product.
        /// </summary>
        public string ProductVendor { get; set; }

        /// <summary>
        /// Gets or sets the billing type of the product.
        /// </summary>
        public string ProductBillingType { get; set; }

        /// <summary>
        /// Gets or sets the code description of the product.
        /// </summary>
        public string ProductCodeDesc { get; set; }

        /// <summary>
        /// Gets or sets the detailed information of the product.
        /// </summary>
        public string ProductDetail { get; set; }

        /// <summary>
        /// Gets or sets the information if a router is requested for the product.
        /// </summary>
        public string RouterRequested { get; set; }

        /// <summary>
        /// Gets or sets the part number of the router for the product.
        /// </summary>
        public string RouterPartNumber { get; set; }

        /// <summary>
        /// Gets or sets the model of the router for the product.
        /// </summary>
        public string RouterModel { get; set; }

         /// <summary>
        /// Gets or sets the conversion type for the product.
        /// </summary>
        public string ConversionType { get; set; }

        /// <summary>
        /// Gets or sets the mobility device for the product.
        /// </summary>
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

        public string MobilityPlan {  get; set; }

        public string MobilityPlan2 { get; set; }



        /// <summary>
        /// Gets or sets the name of the SIM carrier for the product.
        /// </summary>
        public string SimCarrierName { get; set; }

        public string SecondarySIMCarrierName { get; set; }

        /// <summary>
        /// Gets or sets the information if a secondary SIM is available for the product.
        /// </summary>
        public string SecondarySIM { get; set; }

        /// <summary>
        /// Gets or sets the optional services for the product.
        /// </summary>
        public string OptionalServices { get; set; }

        public string MobilityAccessories { get; set; }

        /// <summary>
        /// Gets or sets the service level tier for the product.
        /// </summary>
        public string ServiceLevelTier { get; set; }

        /// <summary>
        /// The tier related to Grid BB quotes - Tier 1 or Tier 2 to use when querying PIM
        /// </summary>
        public string GridLevelTier { get; set; }

        /// <summary>
        /// Grid Type - Proper or Expansion
        /// </summary>
        public string ProductClass { get; set; }

        /// <summary>
        /// The Mobility Global Zone, mapped from Country for International Multi Sim
        /// </summary>
        public string GlobalZone { get; set; }
    }
}
