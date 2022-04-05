using System;
using System.Collections.Generic;

namespace DomainQE.Models
{

    public class QuoteResponse
    {
        public QuoteResponse()
        {
            ProductLocation = new List<ProductLocationResponse>();
        }
        public string QuoteID { get; set; }

        public string QuoteStatus { get; set; }

        public List<ProductLocationResponse> ProductLocation { get; set; }
    }

    //public class QuoteProductLocation
    //{
    //    public string QuoteRequestLocationProductId { get; set; }
    //    public string QuoteRequestLocationID { get; set; }
    //    public string QuoteLocationProductStatusId { get; set; }
    //    public string ProductFamily { get; set; }
    //    public string ProductType { get; set; }
    //    public string AccessType { get; set; }
    //    public string CircuitSpeed { get; set; }
    //    public string CircuitSpeedUnit { get; set; }
    //    public string IpQuantity { get; set; }
    //    public string IpType { get; set; }
    //    public string Term { get; set; }

    //    public bool IsRouterRequested { get; set; }
    //    public string CreatedBy { get; set; }
    //    public string CreatedDate { get; set; }
    //    public string UpdatedDate { get; set; }
    //    public string ExternalQuoteLocationProductID { get; set; }
    //}
    public class ProductLocationResponse
    {
        public string RecordStatus { get; set; }

        public string RecordErrorInfo { get; set; }

        public string CheapestProductFlag { get; set; }
        public string ProductType { get; set; }
        public string AccessType { get; set; }
        public string ProdutDescription { get; set; }
        public string Vendor { get; set; }
        public string IPType { get; set; }
        public string NumberOfIPs { get; set; }
        public string IPPIMProductPricing { get; set; }
        public string IPMRCRate { get; set; }
        public string IPCost { get; set; }
        public string DownloadSpeed { get; set; }
        public string UploadSpeed { get; set; }
        public string ProductTerm { get; set; }
        public string CircuitPIMProductPricing { get; set; }
        public string CircuitMRCRate { get; set; }
        public string CircuitProductCost { get; set; }
        public string ActivationPIMProductPricingID { get; set; }
        public string ActivationNRCRate { get; set; }
        public string ActivationCost { get; set; }
        public string BuildingStatus { get; set; }

    }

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
        public QuoteRequest()
        {
            quoteLocationProducts = new List<Location>();
        }
        public string CustomerName { get; set; }
        //public string OpportunityName { get; set; }
        public string ContactName { get; set; }
        public string Email { get; set; }
        public string phone { get; set; }
        public List<Location> quoteLocationProducts { get;set;}
    }

    public class Location
    {
        public Location()
        {
            graniteQuoteLocationProducts = new List<Product>();
        }
        public string Name { get;set;}
        public string Phone { get;set;}
        public string Address { get;set;}
        public string City { get;set;}
        public string State { get;set;}
        public string Zip { get;set;}
        public string Notes { get;set;}
        public List<Product> Products { get;set;}
    }

    public class Product
    {
        public string graniteQuoteLocationProductID { get; set; }
        public string ProductFamily { get; set; }
        public string ProductType { get;set;}
        public string AccessType { get;set;}
        public string AccessType2 { get; set; }
        public string minSpeed { get;set;}
        public string IpType { get; set; }
        public string IpBlock { get; set; } //IPQuantity
        public string Term { get; set; }
        
        public Router RouterInfo { get; set; }

    }

    public class Router
    {
        // public bool IsRouterRequested { get; set; }
        public string RouterPartNumber { get; set; }
        public string RouterModelNumber { get; set; }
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
