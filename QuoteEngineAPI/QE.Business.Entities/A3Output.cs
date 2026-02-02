using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    /// <summary>
    /// Represents a Quote Output to the A3 system, which is part of Salesforce.
    /// </summary>
    public class A3Output : BaseOutput<A3Record> { }

    /// <summary>
    /// Represents a record in the A3 system, which includes various details about a quote.
    /// </summary>
    public class A3Record : BaseRecord
    {
        /// <summary>
        /// Gets or sets the attributes of the A3 record.
        /// </summary>
        public A3Attributes attributes { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public string? ProductAlias { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public string SalesforceCompanyID { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public string? GrandparentMacnum { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public string? ParentMacnum { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public string? ChildMacnum { get; set; }

        /// <summary>
        /// Gets or sets the Quote Location Option.
        /// </summary>
        [JsonProperty("Quote_Location_Option__c")]
        public string QuoteLocationOption { get; set; }

        /// <summary>
        /// Gets or sets the Quote Option Item.
        /// </summary>
        [JsonProperty("Quote_Option_Item__c")]
        public override string QuoteOptionItem { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request ID.
        /// </summary>
        [JsonProperty("Quote_Request_ID__c")]
        public override string QuoteRequestID { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request Status.
        /// </summary>
        [JsonProperty("Quote_Request_Status__c")]
        public override string QuoteRequestStatus { get; set; }

        /// <summary>
        /// Gets or sets the Quote ID.
        /// </summary>
        [JsonProperty("Quote_ID__c")]
        public override string ExternalQuoteID { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request Location ID.
        /// </summary>
        [JsonProperty("Quote_Request_Location_ID__c")]
        public override string QuoteRequestLocationID { get; set; }

        /// <summary>
        /// Gets or sets the Standardized Address.
        /// </summary>
        [JsonProperty("Standardized_Address__c")]
        public override string StandardizedAddress { get; set; }

        /// <summary>
        /// Gets or sets the Standardized Address2.
        /// </summary>
        [JsonProperty("Standardized_Address2__c")]
        public override string StandardizedAddress2 { get; set; }

        /// <summary>
        /// Gets or sets the Standardized City.
        /// </summary>
        [JsonProperty("Standardized_City__c")]
        public override string StandardizedCity { get; set; }

        /// <summary>
        /// Gets or sets the Standardized State.
        /// </summary>
        [JsonProperty("Standardized_State__c")]
        public override string StandardizedState { get; set; }

        /// <summary>
        /// Gets or sets the Standardized Zip.
        /// </summary>
        [JsonProperty("Standardized_Zip__c")]
        public override string StandardizedZip { get; set; }

        /// <summary>
        /// Gets or sets the Melissa Data Address Key.
        /// </summary>
        [JsonProperty("Melissa_Data_Address_Key__c")]
        public override string MelissaDataAddressKey { get; set; }

        /// <summary>
        /// Gets or sets the Granite Quote Location Product ID.
        /// </summary>
        [JsonProperty("Granite_Quote_Location_Product_ID__c")]
        public override string GraniteQuoteLocationProductID { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request Location Product Id.
        /// </summary>
        [JsonProperty("Quote_Request_Location_Product_Id__c")]
        public override string QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the Record Status.
        /// </summary>
        [JsonProperty("Record_Status__c")]
        public override string QuoteRecordStatus { get; set; }

        /// <summary>
        /// Gets or sets the Record Error Info.
        /// </summary>
        [JsonProperty("Record_Error_Info__c")]
        public override string RecordErrorInfo { get; set; }

        /// <summary>
        /// Gets or sets the Read Flag.
        /// </summary>
        [JsonProperty("Read_Flag__c")]
        public override Boolean ReadFlag { get; set; }

        /// <summary>
        /// Gets or sets the Cheapest Product.
        /// </summary>
        [JsonProperty("Cheapest_Product__c")]
        public Boolean CheapestProduct { get; set; }

        /// <summary>
        /// Gets or sets the FastestPreferredReadFlag.
        /// </summary>
        [JsonProperty("Fastest_Preferred__c")]
        public Boolean FastestPreferredReadFlag { get; set; }

        /// <summary>
        /// Gets or sets the AccessPreferredReadFlag.
        /// </summary>
        [JsonProperty("Access_Preferred__c")]
        public Boolean AccessPreferredReadFlag { get; set; }

        /// <summary>
        /// Gets or sets the RFQ Number.
        /// </summary>
        [JsonProperty("RFQ_Number__c")]
        public override string RFQNumber { get; set; }

        /// <summary>
        /// Gets or sets the Pim Product Pricing ID.
        /// </summary>
        [JsonProperty("Pim_Product_Pricing_ID__c")]
        public override string PimProductPricingID { get; set; }

        /// <summary>
        /// Gets or sets the CMS Cost Item ID.
        /// </summary>
        [JsonProperty("CMS_Cost_Item_ID__c")]
        public string CMSCostItemID { get; set; }

        /// <summary>
        /// Gets or sets the Product Family.
        /// </summary>
        [JsonProperty("Product_Family__c")]
        public override string ProductFamily { get; set; }

        /// <summary>
        /// Gets or sets the Product Type.
        /// </summary>
        [JsonProperty("Product_Type__c")]
        public override string ProductType { get; set; }

        /// <summary>
        /// Gets or sets the Access Type.
        /// </summary>
        [JsonProperty("Access_Type__c")]
        public override string AccessType { get; set; }

        /// <summary>
        /// Gets or sets the Product Description.
        /// </summary>
        [JsonProperty("Product_Description__c")]
        public override string ProductDesc { get; set; }

        /// <summary>
        /// Gets or sets the Product Group.
        /// </summary>
        [JsonProperty("Product_Group__c")]
        public override string ProductGroup { get; set; }

        /// <summary>
        /// Gets or sets the Vendor.
        /// </summary>
        [JsonProperty("Vendor__c")]
        public override string VendorName { get; set; }

        /// <summary>
        /// Gets or sets the Frequency.
        /// </summary>
        [JsonProperty("Frequency__c")]
        public override string Frequency { get; set; }

        /// <summary>
        /// Gets or sets the QE Cost.
        /// </summary>
        [JsonProperty("QE_Cost__c")]
        public string QECost { get; set; }

        /// <summary>
        /// The status for if the Special Rate applied or Manual Review is required
        /// </summary>
        [JsonProperty("SPStatus__c")]
        public string SpecialRateStatus { get; set; }

        /// <summary>
        /// Boolean flag if a Special Rate was applied
        /// </summary>
        [JsonProperty("SPEnabledFlag__c")]
        public bool SpecialRateApplied { get; set; }

        /// <summary>
        /// The actual SP Rate if applied
        /// </summary>
        [JsonProperty("ProductSPRate__c")]
        public string SpecialRate { get; set; }

        /// <summary>
        /// Gets or sets the Product Rate.
        /// </summary>
        [JsonProperty("Product_Rate__c")]
        public override string Rate { get; set; }

        /// <summary>
        /// Gets or sets the Product Detail1.
        /// </summary>
        [JsonProperty("Product_Detail1__c")]
        public override string ProductDetail1 { get; set; }

        /// <summary>
        /// Gets or sets the Product Detail2.
        /// </summary>
        [JsonProperty("Product_Detail2__c")]
        public override string ProductDetail2 { get; set; }

        /// <summary>
        /// Gets or sets the Product Detail3.
        /// </summary>
        [JsonProperty("Product_Detail3__c")]
        public override string ProductDetail3 { get; set; }

        /// <summary>
        /// Gets or sets the Product Rate Type.
        /// </summary>
        [JsonProperty("ProductRateType__c")]
        public override string ProductRateType { get; set; }

        /// <summary>
        /// Gets or sets the Product Location Group ID.
        /// </summary>
        [JsonProperty("Product_Location_GroupID__c")]
        public override string ProductGrouping { get; set; }

        /// <summary>
        /// Gets or sets the Download Speed.
        /// </summary>
        [JsonProperty("Download_Speed__c")]
        public override string DownloadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the Upload Speed.
        /// </summary>
        [JsonProperty("Upload_Speed__c")]
        public override string UploadSpeedInKbps { get; set; }

        /// <summary>
        /// Gets or sets the IP Quantity.
        /// </summary>
        [JsonProperty("Ip_Quantity__c")]
        public override Int32? IpQuantity { get; set; }

        /// <summary>
        /// Gets or sets the Contract Term.
        /// </summary>
        [JsonProperty("Contract_Term__c")]
        public override string ContractTerm { get; set; }

        /// <summary>
        /// Gets or sets the MCU_Utilities_ID.
        /// </summary>
        [JsonProperty("MCUID__c")]
        public override string MCU_Utilities_ID { get; set; }

        /// <summary>
        /// Gets or sets the Market.
        /// </summary>
        [JsonProperty("Market__c")]
        public override string Market { get; set; }

        /// <summary>
        /// Represents the term for the product returned from CMS.
        /// </summary>
        [JsonProperty("CMS_Vendor_Term__c")]
        public string CMSVendorTerm { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Address.
        /// </summary>
        [JsonProperty("Carrier_Address__c")]
        public override string CarrierAddress { get; set; }

        /// <summary>
        /// Gets or sets the Carrier City.
        /// </summary>
        [JsonProperty("Carrier_City__c")]
        public override string CarrierCity { get; set; }

        /// <summary>
        /// Gets or sets the Carrier State.
        /// </summary>
        [JsonProperty("Carrier_State__c")]
        public override string CarrierState { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Zip.
        /// </summary>
        [JsonProperty("Carrier_Zip__c")]
        public override string CarrierZip { get; set; }

        /// <summary>
        /// Gets or sets the Building Status.
        /// </summary>
        [JsonProperty("Building_Status__c")]
        public override string BuildingStatus { get; set; }

        /// <summary>
        /// Gets or sets the Granite Network Status.
        /// </summary>
        [JsonProperty("Granite_Network_Status__c")]
        public string? GraniteNetworkStatus { get; set; }

        /// <summary>
        /// Gets or sets the Prequal Results.
        /// </summary>
        [JsonProperty("Prequal_Results__c")]
        public override string PrequalResults { get; set; }

        /// <summary>
        /// Gets or sets the Prequal Status.
        /// </summary>
        [JsonProperty("Prequal_Status__c")]
        public override string PrequalStatus { get; set; }

        /// <summary>
        /// Gets or sets the Prequal Service Ability ID.
        /// </summary>
        [JsonProperty("Prequal_Service_Ability_ID__c")]
        public override string PrequalServiceAbilityID { get; set; }

        /// <summary>
        /// Gets or sets the House Number.
        /// </summary>
        [JsonProperty("House_Number__c")]
        public override string HouseNumber { get; set; }

        /// <summary>
        /// Gets or sets the House Number Suffix.
        /// </summary>
        [JsonProperty("House_Number_Suffix__c")]
        public override string HouseNumberSuffix { get; set; }

        /// <summary>
        /// Gets or sets the Street Prefix.
        /// </summary>
        [JsonProperty("Street_Prefix__c")]
        public override string StreetPrefix { get; set; }

        /// <summary>
        /// Gets or sets the Street Name.
        /// </summary>
        [JsonProperty("Street_Name__c")]
        public override string StreetName { get; set; }

        /// <summary>
        /// Gets or sets the Street Suffix.
        /// </summary>
        [JsonProperty("Street_Suffix__c")]
        public override string StreetSuffix { get; set; }

        /// <summary>
        /// Represents the house number of the address.
        /// </summary>
        [JsonProperty("Address_House_Number__c")]
        public override string AddressHouseNumber { get; set; }

        /// <summary>
        /// Represents the street name of the address.
        /// </summary>
        [JsonProperty("Address_Street_Name__c")]
        public override string AddressStreetName { get; set; }

        /// <summary>
        /// Represents the street suffix of the address (e.g., St., Ave., Blvd.).
        /// </summary>
        [JsonProperty("Address_Street_Suffix__c")]
        public override string AddressStreetSuffix { get; set; }

        /// <summary>
        /// Represents the suite of the address, if applicable. (e.g., Ste 2a)
        /// </summary>
        [JsonProperty("Suite__c")]
        public override string AddressSuite { get; set; }

        /// <summary>
        /// Represents the suite name of the address, if applicable.
        /// </summary>
        [JsonProperty("Address_Suite_Name__c")]
        public override string AddressSuiteName { get; set; }

        /// <summary>
        /// Represents the suite number of the address, if applicable.
        /// </summary>
        [JsonProperty("Address_Suite_Number__c")]
        public override string AddressSuiteNumber { get; set; }

        /// <summary>
        /// Represents the pre-directional component of the address (e.g., N, S, E, W).
        /// </summary>
        [JsonProperty("Address_Pre_Direction__c")]
        public override string AddressPreDirection { get; set; }

        /// <summary>
        /// Represents the post-directional component of the address (e.g., N, S, E, W).
        /// </summary>
        [JsonProperty("Address_Post_Direction__c")]
        public override string AddressPostDirection { get; set; }

        /// <summary>
        /// Represents any additional information or extras related to the address.
        /// </summary>
        [JsonProperty("Address_Extras__c")]
        public override string AddressExtras { get; set; }

        /// <summary>
        /// Represents the error code returned from Melissa Data during address standardization.
        /// </summary>
        /// <remarks>
        /// This property is used to store error messages from Melissa Data. These errors can occur if the address provided is invalid or cannot be standardized.
        /// </remarks>
        [JsonProperty("Error_Code__c")]
        public override string ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets the Thorough Fare.
        /// </summary>
        [JsonProperty("Thorough_Fare__c")]
        public override string ThoroughFare { get; set; }

        /// <summary>
        /// Gets or sets the Unit Type.
        /// </summary>
        [JsonProperty("Unit_Type__c")]
        public override string UnitType { get; set; }

        /// <summary>
        /// Gets or sets the Unit Value.
        /// </summary>
        [JsonProperty("Unit_Value__c")]
        public override string UnitValue { get; set; }

        /// <summary>
        /// Gets or sets the Elevation Type.
        /// </summary>
        [JsonProperty("Elevation_Type__c")]
        public override string ElevationType { get; set; }

        /// <summary>
        /// Gets or sets the Elevation Value.
        /// </summary>
        [JsonProperty("Elevation_Value__c")]
        public override string ElevationValue { get; set; }

        /// <summary>
        /// Gets or sets the Structure Type.
        /// </summary>
        [JsonProperty("Structure_Type__c")]
        public override string StructureType { get; set; }

        /// <summary>
        /// Gets or sets the Structure Value.
        /// </summary>
        [JsonProperty("Structure_Value__c")]
        public override string StructureValue { get; set; }

        /// <summary>
        /// Gets or sets the Range Start Number.
        /// </summary>
        [JsonProperty("Range_Start_Number__c")]
        public override string RangeStartNumber { get; set; }

        /// <summary>
        /// Gets or sets the Range End Number.
        /// </summary>
        [JsonProperty("Range_End_Number__c")]
        public override string RangeEndNumber { get; set; }

        /// <summary>
        /// Gets or sets the Range Side Type.
        /// </summary>
        [JsonProperty("Range_Side_Type__c")]
        public override string RangeSideType { get; set; }

        /// <summary>
        /// Gets or sets the Property Name.
        /// </summary>
        [JsonProperty("PropertyName__c")]
        public override string BuildingName { get; set; }

        /// <summary>
        /// Gets or sets the Surcharge Percentage.
        /// </summary>
        [JsonProperty("Surcharge_Percentage__c")]
        public override decimal? SurchargePercentage { get; set; }

        /// <summary>
        /// Gets or sets the Surcharge.
        /// </summary>
        [JsonProperty("Surcharge__c")]
        public override decimal? SurchargeValue { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Max Download Speed.
        /// </summary>
        [JsonProperty("Carrier_Max_Download_Speed__c")]
        public override decimal? CarrierMaxDownloadSpeed { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Max Upload Speed.
        /// </summary>
        [JsonProperty("Carrier_Max_Upload_Speed__c")]
        public override decimal? CarrierMaxUploadSpeed { get; set; }

        ///// <summary>
        ///// Gets or sets the Grid Level Tier.
        ///// </summary>
        //[JsonProperty("Grid_Level_Tier__c")]
        //public string GridLevelTier { get; set; }

        /// <summary>
        /// Gets or sets the AddressValidation flag.
        /// </summary>
        [JsonProperty("Address_Validation__c")]
        public bool AddressValidation { get; set; }
    }

    /// <summary>
    /// Represents the attributes of an A3 record, which includes the type, URL, and reference ID.
    /// </summary>
    public class A3Attributes
    {
        /// <summary>
        /// Gets or sets the type of the A3 record.
        /// </summary>
        public string type { get; set; }

        /// <summary>
        /// Gets or sets the URL of the A3 record.
        /// </summary>
        public string url { get; set; }

        /// <summary>
        /// Gets or sets the reference ID of the A3 record.
        /// </summary>
        public string referenceId { get; set; }
    }
}
