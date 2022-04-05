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
      
        public List<ProductLocationResponse> ProductLocation{ get; set; }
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
        public string quoteLocationID { get; set; }
        public string quoteLocationName { get;set;}
        public string quoteTelephone { get;set;}
        public string quoteAddress1 { get;set;}
        public string quoteAddress2 { get; set; }
        public string quoteCity { get;set;}
        public string quoteState { get;set;}
        public string quoteZipCode { get;set;}

        public string quoteGLCode { get; set; }
        public string quoteLocationStoreNumber { get; set; }
        //public string Notes { get;set;}
        public List<Product> graniteQuoteLocationProducts { get;set;}
    }

    public class Product
    {
        public string graniteQuoteLocationProductID { get; set; }
        public string productFamily { get; set; }
        public string productType { get;set;}
        public string accessType { get;set;}
        public string accessType2 { get; set; }
        public string minSpeed { get;set;}
        public string ipType { get; set; }
        public string ipBlock { get; set; } //IPQuantity / 24 - 256 IP Addresses
        public string term { get; set; }
        public Router RouterInfo { get; set; }

    }

    public class Router
    {
       // public bool IsRouterRequested { get; set; }
        public string RouterPartNumber { get; set; }
        public string RouterModelNumber { get; set; }
    }
}
