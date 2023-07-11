namespace ServiceAvailabilityAPI.Models
{
    /// <summary>
    /// Represents a quote request for a specific location and product.
    /// </summary>
    public class QuoteRequestLocationProduct
    {
        /// <summary>
        /// Gets or sets the unique identifier for the quote request.
        /// </summary>
        public int QuoteRequestId { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the quote request location.
        /// </summary>
        public int QuoteRequestLocationId { get; set; }

        /// <summary>
        /// Gets or sets the external quote identifier from Salesforce/A3.
        /// </summary>
        public string ExternalQuoteId { get; set; }

        /// <summary>
        /// Gets or sets the parent MAC number.
        /// </summary>
        public string ParentMacnum { get; set; }

        /// <summary>
        /// Gets or sets the status identifier for the quote request.
        /// </summary>
        public int QuoteRequestStatusId { get; set; }

        /// <summary>
        /// Gets or sets the status of the quote request.
        /// </summary>
        public string QuoteRequestStatus { get; set; }

        /// <summary>
        /// Gets or sets the customer name for the quote request.
        /// </summary>
        public string QuoteCustomerName { get; set; }

        /// <summary>
        /// Gets or sets the contact name for the quote request.
        /// </summary>
        public string QuoteContactName { get; set; }

        /// <summary>
        /// Gets or sets the contact number for the quote request.
        /// </summary>
        public string QuoteContactNumber { get; set; }

        /// <summary>
        /// Gets or sets the contact email for the quote request.
        /// </summary>
        public string QuoteContactEmail { get; set; }

        /// <summary>
        /// Gets or sets the name of the location for the quote request.
        /// </summary>
        public string LocationName { get; set; }

        /// <summary>
        /// Gets or sets the address of the location for the quote request.
        /// </summary>
        public string LocationAddress { get; set; }

        /// <summary>
        /// Gets or sets the city of the location for the quote request.
        /// </summary>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the state of the location for the quote request.
        /// </summary>
        public string State { get; set; }

        /// <summary>
        /// Gets or sets the zip code of the location for the quote request.
        /// </summary>
        public string ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the building or apartment number for the location of the quote request.
        /// </summary>
        public string BuildingApt { get; set; }

        /// <summary>
        /// Gets or sets the floor or suite number for the location of the quote request.
        /// </summary>
        public string FloorSuite { get; set; }

        /// <summary>
        /// Gets or sets the phone number for the location of the quote request.
        /// </summary>
        public string PhoneNumber { get; set; }

        /// <summary>
        /// Gets or sets the standardized address line 1 for the location of the quote request.
        /// </summary>
        public string StandardizedAddress1 { get; set; }

        /// <summary>
        /// Gets or sets the standardized address line 2 for the location of the quote request.
        /// </summary>
        public string StandardizedAddress2 { get; set; }

        /// <summary>
        /// Gets or sets the standardized city for the location of the quote request.
        /// </summary>
        public string StandardizedCity { get; set; }

        /// <summary>
        /// Gets or sets the standardized state for the location of the quote request.
        /// </summary>
        public string StandardizedState { get; set; }

        /// <summary>
        /// Gets or sets the standardized zip code for the location of the quote request.
        /// </summary>
        public string StandardizedZipCode { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the quote request location product.
        /// </summary>
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the status identifier for the quote location product.
        /// </summary>
        public int QuoteLocationProductStatusId { get; set; }

        /// <summary>
        /// Gets or sets the status of the quote location product.
        /// </summary>
        public string QuoteLocationProductStatus { get; set; }

        /// <summary>
        /// Gets or sets the product family for the quote request.
        /// </summary>
        public string ProductFamily { get; set; }

        /// <summary>
        /// Gets or sets the product type for the quote request.
        /// </summary>
        public string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the access type for the quote request.
        /// </summary>
        public string AccessType2 { get; set; }

        /// <summary>
        /// Gets or sets the download circuit speed in Mbps for the quote request.
        /// </summary>
        public decimal DownloadCircuitSpeedinMbps { get; set; }

        /// <summary>
        /// Gets or sets the unit of the circuit speed for the quote request.
        /// </summary>
        public string CircuitSpeedUnit { get; set; }

        /// <summary>
        /// Gets or sets the upload circuit speed in Mbps for the quote request.
        /// </summary>
        public decimal UploadCircuitSpeedinMbps { get; set; }

        /// <summary>
        /// Gets or sets the display speed for the quote request.
        /// </summary>
        public string DisplaySpeed { get; set; }

        /// <summary>
        /// Gets or sets the IP type for the quote request.
        /// </summary>
        public string IpType { get; set; }

        /// <summary>
        /// Gets or sets the quantity of IP addresses for the quote request.
        /// </summary>
        public int IpQuantity { get; set; }

        /// <summary>
        /// Gets or sets the term for the quote request.
        /// </summary>
        public string Term { get; set; }
    }
}
