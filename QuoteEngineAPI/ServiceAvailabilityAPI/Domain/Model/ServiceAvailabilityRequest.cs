using System;
using System.Collections.Generic;

namespace Domain.SAModel
{

    /// <summary>
    /// The ServiceAvailabilityResponse class represents the response from the service availability check.
    /// </summary>
    public class ServiceAvailabilityResponse
    {
        /// <summary>
        /// Initializes a new instance of the ServiceAvailabilityResponse class.
        /// </summary>
        public ServiceAvailabilityResponse()
        {
            Locations = new List<LocationResponse>();
        }

        /// <summary>
        /// Gets or sets the request type ID.
        /// </summary>
        public int RequestTypeID { get; set; }

        /// <summary>
        /// Gets or sets the quote request location product ID.
        /// </summary>
        public int QuoteRequestLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the RFQ (Request for Quotation) ID.
        /// </summary>
        public string RFQID { get; set; }

        /// <summary>
        /// Gets or sets the list of location responses.
        /// </summary>
        public List<LocationResponse> Locations { get; set; }
    }

    /// <summary>
    /// The LocationResponse class represents the response for a specific location.
    /// </summary>
    public class LocationResponse
    {
        /// <summary>
        /// Initializes a new instance of the LocationResponse class.
        /// </summary>
        public LocationResponse()
        {
            Providers = new List<Provider>();
        }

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
        /// Gets or sets the list of providers available at the location.
        /// </summary>
        public List<Provider> Providers { get; set; }
    }

    /// <summary>
    /// The Provider class represents the details of a service provider.
    /// </summary>
    public class Provider
    {
        /// <summary>
        /// Gets or sets the name of the provider.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the term of the service.
        /// </summary>
        public string Term { get; set; }

        /// <summary>
        /// Gets or sets the monthly recurring charge (MRC) price.
        /// </summary>
        public string MRCPrice { get; set; }

        /// <summary>
        /// Gets or sets the activation details.
        /// </summary>
        public string Activation { get; set; }

        /// <summary>
        /// Gets or sets the MRC_G details.
        /// </summary>
        public string MRC_G { get; set; }

        /// <summary>
        /// Gets or sets the NRC_G details.
        /// </summary>
        public string NRC_G { get; set; }

        /// <summary>
        /// Gets or sets the show details.
        /// </summary>
        public string Show { get; set; }

        /// <summary>
        /// Gets or sets the type of the product.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the type of access.
        /// </summary>
        public string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the length of the term.
        /// </summary>
        public string LengthOfTerm { get; set; }

        /// <summary>
        /// Gets or sets the speed of the service.
        /// </summary>
        public string Speed { get; set; }

        /// <summary>
        /// Gets or sets any comments related to the provider.
        /// </summary>
        public string Comments { get; set; }

        /// <summary>
        /// Gets or sets the markup details.
        /// </summary>
        public string Markup { get; set; }

        /// <summary>
        /// Gets or sets the total cost.
        /// </summary>
        public string Total { get; set; }

        /// <summary>
        /// Gets or sets the discount details.
        /// </summary>
        public string Discount { get; set; }

        /// <summary>
        /// Gets or sets the vendor details.
        /// </summary>
        public string Vendor { get; set; }
    }
}
