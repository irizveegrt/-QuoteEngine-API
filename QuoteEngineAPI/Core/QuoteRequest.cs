using System;
using System.Collections.Generic;

namespace Core
{

    public class QuoteResponse
    {
        public QuoteResponse()
        {
            Locations = new List<LocationResponse>();
        }
        public string CustomerName { get; set; }

        public string OpportunityName { get; set; }

        public List<LocationResponse> Locations{ get; set; }
    }

    public class LocationResponse
    {
        public LocationResponse()
        {
            Providers = new List<Provider>();
        }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Zip { get; set; }
        public string Notes { get; set; }
        public List<Provider> Providers { get; set; }
    }


    public class Provider
    {
        public string Name { get; set; }
        public string Term { get; set; }
        public string MRCPrice { get; set; }
        public string Activation { get; set; }
        public string MRC_G { get; set; }
        public string NRC_G{ get; set; }
        public string Show { get; set; }
        public string ProductType { get; set; }
        public string AccessType { get; set; }
        public string LengthOfTerm { get; set; }
        public string Speed { get; set; }
        public string Comments { get; set; }
        public string Markup { get; set; }
        public string Total { get; set; }
        public string Discount { get; set; }
        public string Vendor { get; set; }

    }

    public class QuoteProductLocation
    {
        public string QuoteRequestLocationProductId { get; set; } 
      public string QuoteRequestLocationID { get; set; } 
      public string QuoteLocationProductStatusId { get; set; } 
      public string ProductFamily { get; set; } 
      public string ProductType { get; set; } 
      public string AccessType { get; set; } 
      public string CircuitSpeed { get; set; } 
      public string CircuitSpeedUnit { get; set; } 
      public string IpQuantity { get; set; } 
      public string IpType { get; set; } 
      public string Term { get; set; } 
      public string CreatedBy { get; set; } 
      public string CreatedDate { get; set; } 
      public string UpdatedDate { get; set; } 
      public string ExternalQuoteLocationProductID { get; set; } 
    }


    public class QuoteRequest
    {
        public int quoteRequestID { get; set; }
        public string quoteRequestStatus { get; set; }
        public QuoteRequest()
        {
            Locations = new List<Location>();
        }
        public string CustomerName { get; set; }
        //public string OpportunityName { get; set; }
        public string ContactName { get; set; }
        public string Email { get; set; }
        public string phone { get; set; }
        public List<Location> Locations { get;set;}
    }

    public class Location
    {
        public Location()
        {
            Products = new List<Product>();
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

    }
}
