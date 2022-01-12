using System;
using System.Generics;

namespace QuoteEngineAPI
{
    public class QuoteRequest
    {
        public DateTime Date { get; set; }

        public string CustomerName { get; set; }

        public string OpportunityName { get; set; }

        public string CustomerName { get; set; }

        public List<Location> Locations { get;set;}
    }

    public class Location
    {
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
        public string ProductType { get;set;}
        public string Term { get;set;}
        public string AccessType { get;set;}
        public string LengthOfTerm { get;set;}
        public string Speed { get;set;}
    }
}
