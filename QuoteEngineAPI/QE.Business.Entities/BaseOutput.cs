using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace QE.Business.Entities
{
    /// <summary>
    /// Represents the base output class for Quotes in the Quoting Engine
    /// </summary>
    public class BaseOutput<T>
        where T : BaseRecord
    {
        /// <summary>
        /// Gets or sets the array of External Partners records associated with the request.
        /// </summary>
        public List<T> records { get; set; }
    }

    /// <summary>
    /// Represents a record in the External Partner Quote output, which includes various details about a quote.
    /// </summary>
    public class BaseRecord
    {
        /// <summary>
        /// Gets or sets the Quote Option Item.
        /// </summary>
        public virtual string QuoteOptionItem { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request ID.
        /// </summary>
        public virtual string QuoteRequestID { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request Status.
        /// </summary>
        public virtual string QuoteRequestStatus { get; set; }

        /// <summary>
        /// Gets or sets the Quote ID.
        /// </summary>
        public virtual string ExternalQuoteID { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request Location ID.
        /// </summary>
        public virtual string QuoteRequestLocationID { get; set; }

        /// <summary>
        /// Gets or sets the Standardized Address.
        /// </summary>
        public virtual string StandardizedAddress { get; set; }

        /// <summary>
        /// Gets or sets the Standardized Address2.
        /// </summary>
        public virtual string StandardizedAddress2 { get; set; }

        /// <summary>
        /// Gets or sets the Standardized City.
        /// </summary>
        public virtual string StandardizedCity { get; set; }

        /// <summary>
        /// Gets or sets the Standardized State.
        /// </summary>
        public virtual string StandardizedState { get; set; }

        /// <summary>
        /// Gets or sets the Standardized Zip.
        /// </summary>
        public virtual string StandardizedZip { get; set; }

        /// <summary>
        /// Gets or sets the Melissa Data Address Key.
        /// </summary>
        public virtual string MelissaDataAddressKey { get; set; }

        /// <summary>
        /// Gets or sets the Granite Quote Location Product ID.
        /// </summary>
        public virtual string GraniteQuoteLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request Location Product Id.
        /// </summary>
        public virtual string QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the Record Status.
        /// </summary>
        public virtual string QuoteRecordStatus { get; set; }

        /// <summary>
        /// Gets or sets the Record Error Info.
        /// </summary>
        public virtual string RecordErrorInfo { get; set; }

        /// <summary>
        /// Gets or sets the Read Flag.
        /// </summary>
        public virtual Boolean ReadFlag { get; set; }

        /// <summary>
        /// Gets or sets the FastestPreferredReadFlag Flag.
        /// </summary>
        public virtual Boolean FastestPreferredReadFlag { get; set; }

        /// <summary>
        /// Gets or sets the AccessPreferredReadFlag Flag.
        /// </summary>
        public virtual Boolean AccessPreferredReadFlag { get; set; }

        /// <summary>
        /// Gets or sets the RFQ Number.
        /// </summary>
        public virtual string RFQNumber { get; set; }

        /// <summary>
        /// Gets or sets the Pim Product Pricing ID.
        /// </summary>
        public virtual string PimProductPricingID { get; set; }

        /// <summary>
        /// Gets or sets the Product Family.
        /// </summary>
        public virtual string ProductFamily { get; set; }

        /// <summary>
        /// Gets or sets the Product Type.
        /// </summary>
        public virtual string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the Access Type.
        /// </summary>
        public virtual string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the Product Description.
        /// </summary>
        public virtual string ProductDesc { get; set; }

        /// <summary>
        /// Gets or sets the Product Group.
        /// </summary>
        public virtual string ProductGroup { get; set; }

        /// <summary>
        /// Gets or sets the Vendor.
        /// </summary>
        public virtual string VendorName { get; set; }

        /// <summary>
        /// Gets or sets the Frequency.
        /// </summary>
        public virtual string Frequency { get; set; }

        /// <summary>
        /// Gets or sets the Product Rate.
        /// </summary>
        public virtual string Rate { get; set; }

        /// <summary>
        /// Gets or sets the Product Detail1.
        /// </summary>
        public virtual string ProductDetail1 { get; set; }

        /// <summary>
        /// Gets or sets the Product Detail2.
        /// </summary>
        public virtual string ProductDetail2 { get; set; }

        /// <summary>
        /// Gets or sets the Product Detail3.
        /// </summary>
        public virtual string ProductDetail3 { get; set; }

        /// <summary>
        /// Gets or sets the Product Rate Type.
        /// </summary>
        public virtual string ProductRateType { get; set; }

        /// <summary>
        /// Gets or sets the Product Location Group ID.
        /// </summary>
        public virtual string ProductGrouping { get; set; }

        /// <summary>
        /// Gets or sets the Download Speed.
        /// </summary>
        public virtual string DownloadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the Upload Speed.
        /// </summary>
        public virtual string UploadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the IP Quantity.
        /// </summary>
        public virtual Int32? IpQuantity { get; set; }

        /// <summary>
        /// Gets or sets the Contract Term.
        /// </summary>
        public virtual string ContractTerm { get; set; }

        /// <summary>
        /// Get or Sets Market from PimResponse
        /// </summary>
        public virtual string Market { get; set; }

        /// <summary>
        /// Gets or sets the MCU_Utilities_ID.
        /// </summary>
        public virtual string MCU_Utilities_ID { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Address.
        /// </summary>
        public virtual string CarrierAddress { get; set; }

        /// <summary>
        /// Gets or sets the Carrier City.
        /// </summary>
        public virtual string CarrierCity { get; set; }

        /// <summary>
        /// Gets or sets the Carrier State.
        /// </summary>
        public virtual string CarrierState { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Zip.
        /// </summary>
        public virtual string CarrierZip { get; set; }

        /// <summary>
        /// Gets or sets the Building Status.
        /// </summary>
        public virtual string BuildingStatus { get; set; }

        /// <summary>
        /// Gets or sets the Prequal Results.
        /// </summary>
        public virtual string PrequalResults { get; set; }

        /// <summary>
        /// Gets or sets the Prequal Status.
        /// </summary>
        public virtual string PrequalStatus { get; set; }

        /// <summary>
        /// Gets or sets the Prequal Service Ability ID.
        /// </summary>
        public virtual string PrequalServiceAbilityID { get; set; }

        /// <summary>
        /// Gets or sets the House Number.
        /// </summary>
        public virtual string HouseNumber { get; set; }

        /// <summary>
        /// Gets or sets the House Number Suffix.
        /// </summary>
        public virtual string HouseNumberSuffix { get; set; }

        /// <summary>
        /// Gets or sets the Street Prefix.
        /// </summary>
        public virtual string StreetPrefix { get; set; }

        /// <summary>
        /// Gets or sets the Street Name.
        /// </summary>
        public virtual string StreetName { get; set; }

        /// <summary>
        /// Gets or sets the Street Suffix.
        /// </summary>
        public virtual string StreetSuffix { get; set; }

        /// <summary>
        /// Represents the house number of the address.
        /// </summary>
        public virtual string AddressHouseNumber { get; set; }

        /// <summary>
        /// Represents the street name of the address.
        /// </summary>
        public virtual string AddressStreetName { get; set; }

        /// <summary>
        /// Represents the street suffix of the address (e.g., St., Ave., Blvd.).
        /// </summary>
        public virtual string AddressStreetSuffix { get; set; }

        /// <summary>
        /// Represents the suite of the address, if applicable. (e.g., Ste 2a)
        /// </summary>
        public virtual string AddressSuite { get; set; }

        /// <summary>
        /// Represents the suite name of the address, if applicable.
        /// </summary>
        public virtual string AddressSuiteName { get; set; }

        /// <summary>
        /// Represents the suite number of the address, if applicable.
        /// </summary>
        public virtual string AddressSuiteNumber { get; set; }

        /// <summary>
        /// Represents the pre-directional component of the address (e.g., N, S, E, W).
        /// </summary>
        public virtual string AddressPreDirection { get; set; }

        /// <summary>
        /// Represents the post-directional component of the address (e.g., N, S, E, W).
        /// </summary>
        public virtual string AddressPostDirection { get; set; }

        /// <summary>
        /// Represents any additional information or extras related to the address.
        /// </summary>
        public virtual string AddressExtras { get; set; }

        /// <summary>
        /// Represents the error code returned from Melissa Data during address standardization.
        /// </summary>
        /// <remarks>
        /// This property is used to store error messages from Melissa Data. These errors can occur if the address provided is invalid or cannot be standardized.
        /// </remarks>
        public virtual string ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets the Thorough Fare.
        /// </summary>
        public virtual string ThoroughFare { get; set; }

        /// <summary>
        /// Gets or sets the Unit Type.
        /// </summary>
        public virtual string UnitType { get; set; }

        /// <summary>
        /// Gets or sets the Unit Value.
        /// </summary>
        public virtual string UnitValue { get; set; }

        /// <summary>
        /// Gets or sets the Elevation Type.
        /// </summary>
        public virtual string ElevationType { get; set; }

        /// <summary>
        /// Gets or sets the Elevation Value.
        /// </summary>
        public virtual string ElevationValue { get; set; }

        /// <summary>
        /// Gets or sets the Structure Type.
        /// </summary>
        public virtual string StructureType { get; set; }

        /// <summary>
        /// Gets or sets the Structure Value.
        /// </summary>
        public virtual string StructureValue { get; set; }

        /// <summary>
        /// Gets or sets the Range Start Number.
        /// </summary>
        public virtual string RangeStartNumber { get; set; }

        /// <summary>
        /// Gets or sets the Range End Number.
        /// </summary>
        public virtual string RangeEndNumber { get; set; }

        /// <summary>
        /// Gets or sets the Range Side Type.
        /// </summary>
        public virtual string RangeSideType { get; set; }

        /// <summary>
        /// Gets or sets the Property Name.
        /// </summary>
        public virtual string BuildingName { get; set; }

        /// <summary>
        /// Gets or sets the Surcharge Percentage.
        /// </summary>
        public virtual decimal? SurchargePercentage { get; set; }

        /// <summary>
        /// Gets or sets the Surcharge.
        /// </summary>
        public virtual decimal? SurchargeValue { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Max Download Speed.
        /// </summary>
        public virtual decimal? CarrierMaxDownloadSpeed { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Max Upload Speed.
        /// </summary>
        public virtual decimal? CarrierMaxUploadSpeed { get; set; }
    }
}
