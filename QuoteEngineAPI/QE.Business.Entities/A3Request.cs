using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    /// <summary>
    /// Represents a request to the A3 system, which is part of Salesforce.
    /// </summary>
    public class A3Request
    {
        /// <summary>
        /// Gets or sets the array of A3 records associated with the request.
        /// </summary>
        public A3Record[] records { get; set; }
    }

    /// <summary>
    /// Represents a record in the A3 system, which includes various details about a quote.
    /// </summary>
    public class A3Record
    {
        /// <summary>
        /// Gets or sets the attributes of the A3 record.
        /// </summary>
        public A3Attributes attributes { get; set; }

        /// <summary>
        /// Gets or sets the Quote Location Option.
        /// </summary>
        public string Quote_Location_Option__c { get; set; }

        /// <summary>
        /// Gets or sets the Quote Option Item.
        /// </summary>
        public string Quote_Option_Item__c { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request ID.
        /// </summary>
        public string Quote_Request_ID__c { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request Status.
        /// </summary>
        public string Quote_Request_Status__c { get; set; }

        /// <summary>
        /// Gets or sets the Quote ID.
        /// </summary>
        public string Quote_ID__c { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request Location ID.
        /// </summary>
        public string Quote_Request_Location_ID__c { get; set; }

        /// <summary>
        /// Gets or sets the Standardized Address.
        /// </summary>
        public string Standardized_Address__c { get; set; }

        /// <summary>
        /// Gets or sets the Standardized Address2.
        /// </summary>
        public string Standardized_Address2__c { get; set; }

        /// <summary>
        /// Gets or sets the Standardized City.
        /// </summary>
        public string Standardized_City__c { get; set; }

        /// <summary>
        /// Gets or sets the Standardized State.
        /// </summary>
        public string Standardized_State__c { get; set; }

        /// <summary>
        /// Gets or sets the Standardized Zip.
        /// </summary>
        public string Standardized_Zip__c { get; set; }

        /// <summary>
        /// Gets or sets the Melissa Data Address Key.
        /// </summary>
        public string Melissa_Data_Address_Key__c { get; set; }

        /// <summary>
        /// Gets or sets the Granite Quote Location Product ID.
        /// </summary>
        public string Granite_Quote_Location_Product_ID__c { get; set; }

        /// <summary>
        /// Gets or sets the Quote Request Location Product Id.
        /// </summary>
        public string Quote_Request_Location_Product_Id__c { get; set; }

        /// <summary>
        /// Gets or sets the Record Status.
        /// </summary>
        public string Record_Status__c { get; set; }

        /// <summary>
        /// Gets or sets the Record Error Info.
        /// </summary>
        public string Record_Error_Info__c { get; set; }

        /// <summary>
        /// Gets or sets the Read Flag.
        /// </summary>
        public Boolean Read_Flag__c { get; set; }

        /// <summary>
        /// Gets or sets the Cheapest Product.
        /// </summary>
        public Boolean Cheapest_Product__c { get; set; }

        /// <summary>
        /// Gets or sets the RFQ Number.
        /// </summary>
        public string RFQ_Number__c { get; set; }

        /// <summary>
        /// Gets or sets the Pim Product Pricing ID.
        /// </summary>
        public string Pim_Product_Pricing_ID__c { get; set; }

        /// <summary>
        /// Gets or sets the CMS Cost Item ID.
        /// </summary>
        public string CMS_Cost_Item_ID__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Family.
        /// </summary>
        public string Product_Family__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Type.
        /// </summary>
        public string Product_Type__c { get; set; }

        /// <summary>
        /// Gets or sets the Access Type.
        /// </summary>
        public string Access_Type__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Description.
        /// </summary>
        public string Product_Description__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Group.
        /// </summary>
        public string Product_Group__c { get; set; }

        /// <summary>
        /// Gets or sets the Vendor.
        /// </summary>
        public string Vendor__c { get; set; }

        /// <summary>
        /// Gets or sets the Frequency.
        /// </summary>
        public string Frequency__c { get; set; }

        /// <summary>
        /// Gets or sets the QE Cost.
        /// </summary>
        public string QE_Cost__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Rate.
        /// </summary>
        public string Product_Rate__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Detail1.
        /// </summary>
        public string Product_Detail1__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Detail2.
        /// </summary>
        public string Product_Detail2__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Detail3.
        /// </summary>
        public string Product_Detail3__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Rate Type.
        /// </summary>
        public string ProductRateType__c { get; set; }

        /// <summary>
        /// Gets or sets the Product Location Group ID.
        /// </summary>
        public string Product_Location_GroupID__c { get; set; }

        /// <summary>
        /// Gets or sets the Download Speed.
        /// </summary>
        public string Download_Speed__c { get; set; }

        /// <summary>
        /// Gets or sets the Upload Speed.
        /// </summary>
        public string Upload_Speed__c { get; set; }

        /// <summary>
        /// Gets or sets the IP Quantity.
        /// </summary>
        public Int32? Ip_Quantity__c { get; set; }

        /// <summary>
        /// Gets or sets the Contract Term.
        /// </summary>
        public string Contract_Term__c { get; set; }

        /// <summary>
        /// Represents the term for the product returned from CMS.
        /// </summary>
        public string CMS_Vendor_Term__c { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Address.
        /// </summary>
        public string Carrier_Address__c { get; set; }

        /// <summary>
        /// Gets or sets the Carrier City.
        /// </summary>
        public string Carrier_City__c { get; set; }

        /// <summary>
        /// Gets or sets the Carrier State.
        /// </summary>
        public string Carrier_State__c { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Zip.
        /// </summary>
        public string Carrier_Zip__c { get; set; }

        /// <summary>
        /// Gets or sets the Building Status.
        /// </summary>
        public string Building_Status__c { get; set; }

        /// <summary>
        /// Gets or sets the Prequal Results.
        /// </summary>
        public string Prequal_Results__c { get; set; }

        /// <summary>
        /// Gets or sets the Prequal Status.
        /// </summary>
        public string Prequal_Status__c { get; set; }

        /// <summary>
        /// Gets or sets the Prequal Service Ability ID.
        /// </summary>
        public string Prequal_Service_Ability_ID__c { get; set; }

        /// <summary>
        /// Gets or sets the House Number.
        /// </summary>
        public string House_Number__c { get; set; }

        /// <summary>
        /// Gets or sets the House Number Suffix.
        /// </summary>
        public string House_Number_Suffix__c { get; set; }

        /// <summary>
        /// Gets or sets the Street Prefix.
        /// </summary>
        public string Street_Prefix__c { get; set; }

        /// <summary>
        /// Gets or sets the Street Name.
        /// </summary>
        public string Street_Name__c { get; set; }

        /// <summary>
        /// Gets or sets the Street Suffix.
        /// </summary>
        public string Street_Suffix__c { get; set; }

        /// <summary>
        /// Represents the house number of the address.
        /// </summary>
        public string Address_House_Number__c { get; set; }

        /// <summary>
        /// Represents the street name of the address.
        /// </summary>
        public string Address_Street_Name__c { get; set; }

        /// <summary>
        /// Represents the street suffix of the address (e.g., St., Ave., Blvd.).
        /// </summary>
        public string Address_Street_Suffix__c { get; set; }

        /// <summary>
        /// Represents the suite name of the address, if applicable.
        /// </summary>
        public string Address_Suite_Name__c { get; set; }

        /// <summary>
        /// Represents the suite number of the address, if applicable.
        /// </summary>
        public string Address_Suite_Number__c { get; set; }

        /// <summary>
        /// Represents the pre-directional component of the address (e.g., N, S, E, W).
        /// </summary>
        public string Address_Pre_Direction__c { get; set; }

        /// <summary>
        /// Represents the post-directional component of the address (e.g., N, S, E, W).
        /// </summary>
        public string Address_Post_Direction__c { get; set; }

        /// <summary>
        /// Represents any additional information or extras related to the address.
        /// </summary>
        public string Address_Extras__c { get; set; }

        /// <summary>
        /// Represents the error code returned from Melissa Data during address standardization.
        /// </summary>
        /// <remarks>
        /// This property is used to store error messages from Melissa Data. These errors can occur if the address provided is invalid or cannot be standardized.
        /// </remarks>
        public string Error_Code__c { get; set; }

        /// <summary>
        /// Gets or sets the Thorough Fare.
        /// </summary>
        public string Thorough_Fare__c { get; set; }

        /// <summary>
        /// Gets or sets the Unit Type.
        /// </summary>
        public string Unit_Type__c { get; set; }

        /// <summary>
        /// Gets or sets the Unit Value.
        /// </summary>
        public string Unit_Value__c { get; set; }

        /// <summary>
        /// Gets or sets the Elevation Type.
        /// </summary>
        public string Elevation_Type__c { get; set; }

        /// <summary>
        /// Gets or sets the Elevation Value.
        /// </summary>
        public string Elevation_Value__c { get; set; }

        /// <summary>
        /// Gets or sets the Structure Type.
        /// </summary>
        public string Structure_Type__c { get; set; }

        /// <summary>
        /// Gets or sets the Structure Value.
        /// </summary>
        public string Structure_Value__c { get; set; }

        /// <summary>
        /// Gets or sets the Range Start Number.
        /// </summary>
        public string Range_Start_Number__c { get; set; }

        /// <summary>
        /// Gets or sets the Range End Number.
        /// </summary>
        public string Range_End_Number__c { get; set; }

        /// <summary>
        /// Gets or sets the Range Side Type.
        /// </summary>
        public string Range_Side_Type__c { get; set; }

        /// <summary>
        /// Gets or sets the Property Name.
        /// </summary>
        public string PropertyName__c { get; set; }

        /// <summary>
        /// Gets or sets the Surcharge Percentage.
        /// </summary>
        public decimal? Surcharge_Percentage__c { get; set; }

        /// <summary>
        /// Gets or sets the Surcharge.
        /// </summary>
        public decimal? Surcharge__c { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Max Download Speed.
        /// </summary>
        public decimal? Carrier_Max_Download_Speed__c { get; set; }

        /// <summary>
        /// Gets or sets the Carrier Max Upload Speed.
        /// </summary>
        public decimal? Carrier_Max_Upload_Speed__c { get; set; }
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