using System;
using System.Collections.Generic;

namespace DomainQE.Models
{

    /// <summary>
    /// The QuoteRequestResult class represents the result of a quote request operation.
    /// </summary>
    /// <remarks>
    /// This class is used to encapsulate the result of a quote request operation, including the unique identifier of the request, the status of the request, and any error messages that may have occurred during the request.
    /// </remarks>
    public class QuoteRequestResult
    {
        /// <summary>
        /// Gets or sets the unique identifier of the quote request.
        /// </summary>
        /// <value>
        /// The unique identifier of the quote request.
        /// </value>
        public int QuoteRequestId { get; set; }

        /// <summary>
        /// Gets or sets the status of the quote request.
        /// </summary>
        /// <value>
        /// The status of the quote request. This is typically a string indicating whether the request was successful or not.
        /// </value>
        public string Status { get; set; }

        /// <summary>
        /// Gets or sets the error message associated with the quote request.
        /// </summary>
        /// <value>
        /// The error message associated with the quote request. This is typically a string containing a description of any errors that occurred during the request. If no errors occurred, this value is typically null or an empty string.
        /// </value>
        public string ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets the Company ID associated with the quote request.
        /// </summary>
        /// <value>
        /// The value of the Company ID are generally formatted by a URN: urn:company:application. IE: urn:grt:g360
        /// </value>
        public string CompanyID { get; set; }
    }

    /// <summary>
    /// The QuoteRequest class represents a request for a quote in a business context. It contains various properties that provide information about the quote request.
    /// </summary>
    /// <remarks>
    /// This class is typically used in scenarios where a customer or client is requesting a quote for a product or service.
    /// </remarks>
    public class QuoteRequest
    {
        /// <summary>
        /// Gets or sets the unique identifier for the quote request.
        /// </summary>
        public string quoteRequestID { get; set; }

        /// <summary>
        /// Gets or sets the Company ID associated with the quote request.
        /// </summary>
        public string CompanyID { get; set; }

        /// <summary>
        /// Gets or sets the status of the quote request.
        /// </summary>
        public string quoteRequestStatus { get; set; }

        /// <summary>
        /// Gets or sets the external quote request number.
        /// </summary>
        public string ExternalQRNumber { get; set; }

        /// <summary>
        /// Gets or sets the name of the customer making the quote request.
        /// </summary>
        public string CustomerName { get; set; }

        /// <summary>
        /// Gets or sets the parent Macnum.
        /// </summary>
        public string ParentMacnum { get; set; }

        /// <summary>
        /// Gets or sets the grandparent Macnum.
        /// </summary>
        public string GrandParentMacnum { get; set; }

        /// <summary>
        /// Gets or sets the name of the contact person for the quote request.
        /// </summary>
        public string ContactName { get; set; }

        /// <summary>
        /// Gets or sets the email address of the contact person for the quote request.
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the contact person for the quote request.
        /// </summary>
        public string phone { get; set; }

        /// <summary>
        /// Gets or sets the email address of the user making the quote request.
        /// </summary>
        public string UserEmail { get; set; }

        /// <summary>
        /// Gets or sets the environment in which the quote request is being made.
        /// </summary>
        public string Environment { get; set; }

        /// <summary>
        /// Gets or sets the business unit associated with the quote request.
        /// </summary>
        public string businessUnit { get; set; }

        /// <summary>
        /// Gets or sets the currencyType associated with the quote request. Is Nullable and default is USD
        /// </summary>
        //public CurrencyType currencyType { get; set; }
        public CurrencyTypeEnum currencyType { get; set; }

        /// <summary>
        /// Gets or sets the list of locations associated with the products in the quote request.
        /// </summary>
        public List<Location> quoteLocationProducts { get; set; }

        /// <summary>
        /// Initializes a new instance of the QuoteRequest class.
        /// </summary>
        /// <remarks>
        /// This constructor initializes the quoteLocationProducts property to a new list of Location objects.
        /// </remarks>
        public QuoteRequest()
        {
            quoteLocationProducts = new List<Location>();
        }
    }

    /// <summary>
    /// The Location class represents a location where a quote can be generated. It contains information about the location such as its ID, name, telephone number, address, city, state, zip code, GL code, store number, and a list of products available at the location.
    /// </summary>
    /// <remarks>
    /// This class is used to store and manage information about a specific location.
    /// </remarks>
    public class Location
    {
        /// <summary>
        /// Initializes a new instance of the Location class. It also initializes the graniteQuoteLocationProducts list.
        /// </summary>
        public Location()
        {
            graniteQuoteLocationProducts = new List<Product>();
        }

        /// <summary>
        /// Gets or sets the ID of the quote location.
        /// </summary>
        public string quoteLocationID { get; set; }

        /// <summary>
        /// Gets or sets the name of the quote location.
        /// </summary>
        public string quoteLocationName { get; set; }

        /// <summary>
        /// Gets or sets the telephone number of the quote location.
        /// </summary>
        public string quoteTelephone { get; set; }

        /// <summary>
        /// Gets or sets the first line of the address of the quote location.
        /// </summary>
        public string quoteAddress1 { get; set; }

        /// <summary>
        /// Gets or sets the second line of the address of the quote location.
        /// </summary>
        public string quoteAddress2 { get; set; }

        /// <summary>
        /// Gets or sets the city of the quote location.
        /// </summary>
        public string quoteCity { get; set; }

        /// <summary>
        /// Gets or sets the state of the quote location.
        /// </summary>
        public string quoteState { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the quote location.
        /// </summary>
        public string quoteZipCode { get; set; }

        /// <summary>
        /// Gets or sets the GL code of the quote location.
        /// </summary>
        public string quoteGLCode { get; set; }

        /// <summary>
        /// Gets or sets the store number of the quote location.
        /// </summary>
        public string quoteLocationStoreNumber { get; set; }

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

        /// <summary>
        /// Gets or sets the mobility plan.
        /// </summary>
        /// <value>
        /// The mobility plan.
        /// </value>
        public string MobilityPlan { get; set; }

        /// <summary>
        /// Gets or sets the name of the SIM carrier.
        /// </summary>
        /// <value>
        /// The name of the SIM carrier.
        /// </value>
        public string SimCarrierName { get; set; }

        /// <summary>
        /// Gets or sets the secondary mobility plan.
        /// </summary>
        /// <value>
        /// The secondary mobility plan.
        /// </value>
        public string MobilityPlan2 { get; set; }

        /// <summary>
        /// Gets or sets the name of the secondary SIM carrier.
        /// </summary>
        /// <value>
        /// The name of the secondary SIM carrier.
        /// </value>
        public string SecondarySIMCarrierName { get; set; }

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
    /// Currency Type
    /// </summary>
    //public  class CurrencyType : System.IO.EnumerationOptions
    //{
    //    /// <remarks>US Dollar</remarks> 
    //    public static readonly string USD = "USD";

    //    /// <remarks>Canadian Dollar</remarks>
    //    public static readonly string CAD = "CAD";
    //}

    public enum CurrencyTypeEnum
    {
        /// <remarks>US Dollar</remarks> 
       USD,
        /// <remarks>Canadian Dollar</remarks> 
        CAD
    }

    /// <summary>
    /// The QuoteRequestUI class is a model that represents a quote request in the user interface. It contains properties that define the details of a quote request.
    /// </summary>
    /// <remarks>
    /// This class is used to transfer data between the user interface and the business logic layer in the application.
    /// </remarks>
    public class QuoteRequestUI
    {
        /// <summary>
        /// Gets or sets the unique identifier for the quote request.
        /// </summary>
        public string quoteRequestID { get; set; }

        /// <summary>
        /// Gets or sets the status of the quote request.
        /// </summary>
        public string QuoteRequestStatus { get; set; }

        /// <summary>
        /// Initializes a new instance of the QuoteRequestUI class and initializes the Locations list.
        /// </summary>
        public QuoteRequestUI()
        {
            Locations = new List<LocationUI>();
        }

        /// <summary>
        /// Gets or sets the name of the customer who made the quote request.
        /// </summary>
        public string CustomerName { get; set; }

        /// <summary>
        /// Gets or sets the name of the contact person for the quote request.
        /// </summary>
        public string ContactName { get; set; }

        /// <summary>
        /// Gets or sets the email address of the contact person for the quote request.
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the contact person for the quote request.
        /// </summary>
        public string phone { get; set; }

        /// <summary>
        /// Gets or sets the external identifier for the quote request.
        /// </summary>
        public string ExternalQuoteId { get; set; }

        /// <summary>
        /// Gets or sets the source identifier for the quote request.
        /// </summary>
        public string QuoteRequestSourceId { get; set; }

        /// <summary>
        /// Gets or sets the list of locations associated with the quote request.
        /// </summary>
        public List<LocationUI> Locations { get; set; }

        /// <summary>
        /// Gets or sets the name of the user who created the quote request.
        /// </summary>
        public string CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the date when the quote request was created.
        /// </summary>
        public string CreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the date when the quote request was last updated.
        /// </summary>
        public string UpdatedDate { get; set; }
    }

    /// <summary>
    /// The LocationUI class is a model that represents a location with various properties such as Name, Phone, Address, City, State, Zip, Notes, Status, Response, Products, CreatedBy, CreatedDate, and UpdatedDate.
    /// </summary>
    /// <remarks>
    /// This class is typically used to store and manipulate data related to a specific location.
    /// </remarks>
    public class LocationUI
    {
        /// <summary>
        /// Initializes a new instance of the LocationUI class and instantiates the Products list.
        /// </summary>
        public LocationUI()
        {
            Products = new List<ProductUI>();
        }

        /// <summary>
        /// Gets or sets the status of the quote request detail.
        /// </summary>
        public string QuoteRequestDetailStatus { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote location.
        /// </summary>
        public int QuoteLocationID { get; set; }

        /// <summary>
        /// Gets or sets the name of the location.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the location.
        /// </summary>
        public string Phone { get; set; }

        /// <summary>
        /// Gets or sets the address of the location.
        /// </summary>
        public string Address { get; set; }

        /// <summary>
        /// Gets or sets the city of the location.
        /// </summary>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the state of the location.
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the location.
        /// </summary>
        public string Zip { get; set; }

        /// <summary>
        /// Gets or sets any notes related to the location.
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// Gets or sets the status of the location.
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Gets or sets the response related to the location.
        /// </summary>
        public string Response { get; set; }

        /// <summary>
        /// Gets or sets the list of products associated with the location.
        /// </summary>
        public List<ProductUI> Products { get; set; }

        /// <summary>
        /// Gets or sets the user who created the location.
        /// </summary>
        public string CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the date when the location was created.
        /// </summary>
        public string CreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the date when the location was last updated.
        /// </summary>
        public string UpdatedDate { get; set; }
    }

    /// <summary>
    /// The ProductUI class is a model that represents a product in the user interface. It contains properties that define the product's characteristics and status.
    /// </summary>
    /// <remarks>
    /// This class is used to map the product data from the user interface to the business logic layer.
    /// </remarks>
    public class ProductUI
    {
        /// <summary>
        /// Gets or sets the granite quote location product ID.
        /// </summary>
        public string graniteQuoteLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the product family.
        /// </summary>
        public string ProductFamily { get; set; }

        /// <summary>
        /// Gets or sets the product type.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the access type.
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the secondary access type.
        /// </summary>
        public string AccessType2 { get; set; }

        /// <summary>
        /// Gets or sets the minimum speed of the product.
        /// </summary>
        public string minSpeed { get; set; }

        /// <summary>
        /// Gets or sets the IP type.
        /// </summary>
        public string IpType { get; set; }

        /// <summary>
        /// Gets or sets the IP block quantity.
        /// </summary>
        public string IpBlock { get; set; }

        /// <summary>
        /// Gets or sets the term of the product.
        /// </summary>
        public string Term { get; set; }

        /// <summary>
        /// Gets or sets the status of the product.
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Gets or sets the response related to the product.
        /// </summary>
        public string Response { get; set; }

        /// <summary>
        /// Gets or sets the router information associated with the product.
        /// </summary>
        public RouterUI RouterInfo { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the user who created the product.
        /// </summary>
        public string CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the date when the product was created.
        /// </summary>
        public string CreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the date when the product was last updated.
        /// </summary>
        public string UpdatedDate { get; set; }
    }

    /// <summary>
    /// The QuoteRequestUIMap class is a model that represents the structure of a quote request in the application. 
    /// It includes properties related to the quote request, the customer, the location, and the product.
    /// </summary>
    /// <remarks>
    /// This class is used to map the data from the user interface to the application logic.
    /// </remarks>
    public class QuoteRequestUIMap
    {
        /// <summary>
        /// Gets or sets the status of the quote request.
        /// </summary>
        public string QuoteRequestStatus { get; set; }

        /// <summary>
        /// Gets or sets the status of the quote detail.
        /// </summary>
        public string QuoteDetailStatus { get; set; }

        /// <summary>
        /// Gets or sets the ID of the quote request.
        /// </summary>
        public int quoteRequestID { get; set; }

        /// <summary>
        /// Gets or sets the status ID of the quote request.
        /// </summary>
        public int quoteRequestStatusId { get; set; }

        /// <summary>
        /// Gets or sets the name of the customer who made the quote request.
        /// </summary>
        public string QuoteCustomerName { get; set; }

        /// <summary>
        /// Gets or sets the name of the contact person for the quote.
        /// </summary>
        public string QuoteContactName { get; set; }

        /// <summary>
        /// Gets or sets the email of the contact person for the quote.
        /// </summary>
        public string QuoteContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the contact person for the quote.
        /// </summary>
        public string QuoteContactNumber { get; set; }

        /// <summary>
        /// Gets or sets the name of the user who created the quote request.
        /// </summary>
        public string CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the date when the quote request was created.
        /// </summary>
        public string CreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the date when the quote request was last updated.
        /// </summary>
        public string UpdatedDate { get; set; }

        /// <summary>
        /// Gets or sets the external ID of the quote.
        /// </summary>
        public string ExternalQuoteId { get; set; }

        /// <summary>
        /// Gets or sets the source ID of the quote request.
        /// </summary>
        public string QuoteRequestSourceId { get; set; }

        /// <summary>
        /// Gets or sets the status of the quote.
        /// </summary>
        public string QuoteStatus { get; set; }

        /// <summary>
        /// Gets or sets the ID of the location associated with the quote request.
        /// </summary>
        public int QuoteRequestLocationID { get; set; }

        /// <summary>
        /// Gets or sets the name of the location associated with the quote request.
        /// </summary>
        public string LocationName { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the location associated with the quote request.
        /// </summary>
        public string PhoneNumber { get; set; }

        /// <summary>
        /// Gets or sets the address of the location associated with the quote request.
        /// </summary>
        public string LocationAddress { get; set; }

        /// <summary>
        /// Gets or sets the city of the location associated with the quote request.
        /// </summary>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the state of the location associated with the quote request.
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the location associated with the quote request.
        /// </summary>
        public string ZipCode { get; set; }

        /// <summary>
        /// Gets or sets any notes related to the quote request.
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// Gets or sets the status of the location associated with the quote request.
        /// </summary>
        public string LocationStatus { get; set; }

        /// <summary>
        /// Gets or sets the response related to the location associated with the quote request.
        /// </summary>
        public string LocationResponse { get; set; }

        /// <summary>
        /// Gets or sets the name of the user who created the location associated with the quote request.
        /// </summary>
        public string LocationCreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the date when the location associated with the quote request was created.
        /// </summary>
        public string LocationCreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the date when the location associated with the quote request was last updated.
        /// </summary>
        public string LocationUpdatedDate { get; set; }

        /// <summary>
        /// Gets or sets the product ID of the granite quote location.
        /// </summary>
        public string graniteQuoteLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the family of the product associated with the quote request.
        /// </summary>
        public string ProductFamily { get; set; }

        /// <summary>
        /// Gets or sets the type of the product associated with the quote request.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the type of access associated with the product in the quote request.
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the secondary type of access associated with the product in the quote request.
        /// </summary>
        public string AccessType2 { get; set; }

        /// <summary>
        /// Gets or sets the download speed of the circuit associated with the product in the quote request.
        /// </summary>
        public string downloadCircuitSpeed { get; set; }

        /// <summary>
        /// Gets or sets the unit of the circuit speed associated with the product in the quote request.
        /// </summary>
        public string circuitSpeedUnit { get; set; }

        /// <summary>
        /// Gets or sets the type of IP associated with the product in the quote request.
        /// </summary>
        public string IpType { get; set; }

        /// <summary>
        /// Gets or sets the quantity of IP associated with the product in the quote request.
        /// </summary>
        public string IpQuantity { get; set; }

        /// <summary>
        /// Gets or sets the term associated with the product in the quote request.
        /// </summary>
        public string Term { get; set; }

        /// <summary>
        /// Gets or sets whether a router is requested with the product in the quote request.
        /// </summary>
        public string RouterRequested { get; set; }

        /// <summary>
        /// Gets or sets the part number of the router associated with the product in the quote request.
        /// </summary>
        public string RouterPartNum { get; set; }

        /// <summary>
        /// Gets or sets the model of the router associated with the product in the quote request.
        /// </summary>
        public string RouterModel { get; set; }

        /// <summary>
        /// Gets or sets the upload speed of the circuit associated with the product in the quote request.
        /// </summary>
        public string UploadCirSpeed { get; set; }

        /// <summary>
        /// Gets or sets the display speed associated with the product in the quote request.
        /// </summary>
        public string DisplaySpeed { get; set; }

        /// <summary>
        /// Gets or sets the status of the product associated with the quote request.
        /// </summary>
        public string ProductStatus { get; set; }

        /// <summary>
        /// Gets or sets the response related to the product associated with the quote request.
        /// </summary>
        public string ProductResponse { get; set; }

        /// <summary>
        /// Gets or sets the name of the user who created the product location associated with the quote request.
        /// </summary>
        public string ProductLocationCreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the date when the product location associated with the quote request was created.
        /// </summary>
        public string ProductLocationCreatedDate { get; set; }

        /// <summary>
        /// Gets or sets the date when the product location associated with the quote request was last updated.
        /// </summary>
        public string ProductLocationUpdatedDate { get; set; }
    }

    /// <summary>
    /// The RouterUI class is a model class that represents the user interface for a router. 
    /// It contains properties for the router's part number and model number.
    /// </summary>
    /// <remarks>
    /// This class is typically used to store and retrieve router information in a user interface context.
    /// </remarks>
    public class RouterUI
    {
        /// <summary>
        /// Gets or sets the router's part number.
        /// </summary>
        /// <value>
        /// A string representing the router's part number.
        /// </value>
        public string RouterPartNumber { get; set; }

        /// <summary>
        /// Gets or sets the router's model number.
        /// </summary>
        /// <value>
        /// A string representing the router's model number.
        /// </value>
        public string RouterModelNumber { get; set; }
    }
}
