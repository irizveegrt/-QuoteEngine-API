using System;
using System.Collections.Generic;

namespace DomainQE.Models
{

    public class QuoteRequestResult
    {
        public int QuoteRequestId { get; set; }
        public string Status { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class QuoteRequest
    {
        public string quoteRequestID { get; set; }
        public string quoteRequestStatus { get; set; }
        public string ExternalQRNumber { get; set; }
        public string CustomerName { get; set; }
        public string ParentMacnum { get; set; }
        public string GrandParentMacnum { get; set; }
        public string ContactName { get; set; }
        public string Email { get; set; }
        public string phone { get; set; }
        public string UserEmail { get; set; }
        public string Environment { get; set; }
        public string businessUnit { get; set; }
        public List<Location> quoteLocationProducts { get; set; }
        public QuoteRequest()
        {
            quoteLocationProducts = new List<Location>();
        }
    }

    public class Location
    {
        public Location()
        {
            graniteQuoteLocationProducts = new List<Product>();
        }
        public string quoteLocationID { get; set; }
        public string quoteLocationName { get; set; }
        public string quoteTelephone { get; set; }
        public string quoteAddress1 { get; set; }
        public string quoteAddress2 { get; set; }
        public string quoteCity { get; set; }
        public string quoteState { get; set; }
        public string quoteZipCode { get; set; }
        public string quoteGLCode { get; set; }
        public string quoteLocationStoreNumber { get; set; }
        // public string Notes { get; set; }
        public List<Product> graniteQuoteLocationProducts { get; set; }
    }

    public class Product
    {
        public string graniteQuoteLocationProductID { get; set; }
        public string productFamily { get; set; }
        public string productType { get; set; }
        public string accessType { get; set; }  //use for Access, Broaband
        public string accessType2 { get; set; }

        public string productDesc { get; set; }
        public string productVendor { get; set; }
        public string ProductCodeDesc { get; set; } //use: Guardian, Equipment[PartNumber]
        public string productBillingType { get; set; } //use: Access Equipment
        public string serviceLevelTier { get; set; }  //use: Access Equipment

        public string minSpeed { get; set; }
        public string ipType { get; set; }
        public string ipBlock { get; set; } //IPQuantity
        public string term { get; set; }

        public string ProductDetail { get; set; }

        public Boolean isSurcharge { get; set; } = false;

        public Router RouterInfo { get; set; }

        public MobilityProduct MobilityProduct { get; set; }


    }

    public class Router
    {
        public string RouterPartNumber { get; set; }
        public string RouterModelNumber { get; set; }
    }

    public class MobilityProduct
    {
        public string MobilityDevice { get; set; }
        public List<MobilityPlan> mobilityPlan { get; set; }

        //public string SimCarrierName { get; set; }
         public string ConversionType { get; set; }
        //public string MobilityPlan { get; set; }
        
        //public string SecondarySIM { get; set; }
        //public string SecondarySIMCarrierName { get; set; }
        //public string CompatibleServiceProviderName { get; set; }

        public List<MobilityOptionService> MobilityOptionServices { get; set; }
    }
    public class MobilityPlan
    {   public string DataPlan { get; set; }
        public string SimCarrierName { get; set; }
        //public bool IsSecondary { get; set; }
    }
    public class MobilityOptionService
    {
        public string quoteOptionId { get; set; }
        public string serviceDesc { get; set; }
    }

    

    public class QuoteRequestUI
    {

        public string quoteRequestID { get; set; }
        public string QuoteRequestStatus { get; set; }

        public QuoteRequestUI()
        {
            Locations = new List<LocationUI>();
        }
        public string CustomerName { get; set; }
        //public string OpportunityName { get; set; }
        public string ContactName { get; set; }
        public string Email { get; set; }
        public string phone { get; set; }

        public string ExternalQuoteId { get; set; }
        public string QuoteRequestSourceId { get; set; }
        public List<LocationUI> Locations { get; set; }
        public string CreatedBy { get; set; }
        public string CreatedDate { get; set; }
        public string UpdatedDate { get; set; }
    }

    public class LocationUI
    {
        public LocationUI()
        {
            Products = new List<ProductUI>();
        }
        public string QuoteRequestDetailStatus { get; set; }
        public int QuoteLocationID { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Zip { get; set; }
        public string Notes { get; set; }
        public string Status { get; set; }
        public string Response { get; set; }
        public List<ProductUI> Products { get; set; }
        public string CreatedBy { get; set; }
        public string CreatedDate { get; set; }
        public string UpdatedDate { get; set; }
    }

    public class ProductUI
    {
        public string graniteQuoteLocationProductID { get; set; }
        public string ProductFamily { get; set; }
        public string ProductType { get; set; }
        public string AccessType { get; set; }
        public string AccessType2 { get; set; }
        public string minSpeed { get; set; }
        public string IpType { get; set; }
        public string IpBlock { get; set; } //IPQuantity
        public string Term { get; set; }
        public string Status { get; set; }
        public string Response { get; set; }
        public RouterUI RouterInfo { get; set; }
        public string CreatedBy { get; set; }
        public string CreatedDate { get; set; }
        public string UpdatedDate { get; set; }

    }

    public class QuoteRequestUIMap
    {
        public string QuoteRequestStatus { get; set; }
        public string QuoteDetailStatus { get; set; }
        public int quoteRequestID { get; set; }
        public int quoteRequestStatusId { get; set; }
        public string QuoteCustomerName { get; set; }
        //public string OpportunityName { get; set; }
        public string QuoteContactName { get; set; }
        public string QuoteContactEmail { get; set; }
        public string QuoteContactNumber { get; set; }
        public string CreatedBy { get; set; }
        public string CreatedDate { get; set; }
        public string UpdatedDate { get; set; }
        public string ExternalQuoteId { get; set; }
        public string QuoteRequestSourceId { get; set; }
        public string QuoteStatus { get; set; }

        public int QuoteRequestLocationID { get; set; }
        public string LocationName { get; set; }
        public string PhoneNumber { get; set; }
        public string LocationAddress { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string ZipCode { get; set; }
        public string Notes { get; set; }
        public string LocationStatus { get; set; }
        public string LocationResponse { get; set; }
        public string LocationCreatedBy { get; set; }
        public string LocationCreatedDate { get; set; }
        public string LocationUpdatedDate { get; set; }
        public string graniteQuoteLocationProductID { get; set; }
        public string ProductFamily { get; set; }
        public string ProductType { get; set; }
        public string AccessType { get; set; }
        public string AccessType2 { get; set; }
        public string downloadCircuitSpeed { get; set; }
        public string circuitSpeedUnit { get; set; }
        public string IpType { get; set; }
        public string IpQuantity { get; set; } //IPQuantity
        public string Term { get; set; }
        public string RouterRequested { get; set; }
        public string RouterPartNum { get; set; }
        public string RouterModel { get; set; }
        public string UploadCirSpeed { get; set; }
        public string DisplaySpeed { get; set; }
        public string ProductStatus { get; set; }
        public string ProductResponse { get; set; }
        public string ProductLocationCreatedBy { get; set; }
        public string ProductLocationCreatedDate { get; set; }
        public string ProductLocationUpdatedDate { get; set; }
    }

    public class RouterUI
    {
        // public bool IsRouterRequested { get; set; }
        public string RouterPartNumber { get; set; }
        public string RouterModelNumber { get; set; }
    }
}
