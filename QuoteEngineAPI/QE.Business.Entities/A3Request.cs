using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    public class A3Request
    {
        public A3Record[] records { get; set; }
    }


    public class A3Record
    {
        public A3Attributes attributes { get; set; }
        public string Quote_Request_ID__c { get; set; }
        public string Quote_Request_Status__c { get; set; }
        public string Quote_ID__c { get; set; }
        public string Quote_Request_Location_ID__c { get; set; }
        public string Standardized_Address__c { get; set; }
        public string Standardized_Address2__c { get; set; }
        public string Standardized_City__c { get; set; }
        public string Standardized_State__c { get; set; }
        public string Melissa_Data_Address_Key__c { get; set; }
        public string Granite_Quote_Location_Product_ID__c { get; set; }
        public string Quote_Request_Location_Product_Id__c { get; set; }
        public string Record_Status__c { get; set; }
        public string Record_Error_Info__c { get; set; }
        public string Read_Flag__c { get; set; }
        public string RFQ_Number__c { get; set; }
        public string Pim_Product_Pricing_ID__c { get; set; }
        public string Product_Family__c { get; set; }
        public string Product_Type__c { get; set; }
        public string Access_Type__c { get; set; }
        public string Product_Description__c { get; set; }
        public string Product_Group__c { get; set; }
        public string Vendor__c { get; set; }
        public string Frequency__c { get; set; }
        public string QE_Cost__c { get; set; }
        public string Product_Rate__c { get; set; }
        public string Product_Detail1__c { get; set; }
        public string Product_Detail2__c { get; set; }
        public string Product_Detail3__c { get; set; }
        public string Download_Speed__c { get; set; }
        public string Upload_Speed__c { get; set; }
        public string Ip_Quantity__c { get; set; }
        public string Contract_Term__c { get; set; }
        public string Carrier_Address__c { get; set; }
        public string Carrier_City__c { get; set; }
        public string Carrier_State__c { get; set; }
        public string Carrier_Zip__c { get; set; }
        public string Building_Status__c { get; set; }
        public string Prequal_Results__c { get; set; }
        public string Prequal_Status__c { get; set; }
        public string Prequal_Service_Ability_ID__c { get; set; }
    }

    public class A3Attributes
    {
        public string type { get; set; }
        public string url { get; set; }
        public string referenceId { get; set; }
    }

    

    public class A3Record_1
    {
        public string QuoteRequestID__c { get; set; }
        public string QuoteRequestStatus__c { get; set; }
        public string A3QuoteID__c { get; set; }
        public string QuoteRequestLocationID__c { get; set; }
        public string StandardizedAddress__c { get; set; }
        public string StandardizedAddress2__c { get; set; }
        public string StandardizedCity__c { get; set; }
        public string StandardizedState__c { get; set; }
        public string MelissaDataAddressKey__c { get; set; }
        public string graniteQuoteLocationProductID__c { get; set; }
        public string QuoteRequestLocationProductId__c { get; set; }
        public string QuoteRecordStatus__c { get; set; }
        public string RecordErrorInfo__c { get; set; }
        public string ReadFlag__c { get; set; }
        public string RFQNumber__c { get; set; }
        public string PimProductPricingID__c { get; set; }
        public string ProductFamily__c { get; set; }
        public string ProductType__c { get; set; }
        public string AccessType__c { get; set; }
        public string ProductDesc__c { get; set; }
        public string ProductGroup__c { get; set; }
        public string VendorName__c { get; set; }
        public string Frequency__c { get; set; }
        public decimal? Cost__c { get; set; }
        public decimal? Rate__c { get; set; }
        public string ProductDetail1__c { get; set; }
        public string ProductDetail2__c { get; set; }
        public string ProductDetail3__c { get; set; }
        public string DownloadSpeedInKbps__c { get; set; }
        public string UploadSpeedInKbps__c { get; set; }
        public string IpQuantity__c { get; set; }
        public string ContractTerm__c { get; set; }
        public string CarrierAddress__c { get; set; }
        public string CarrierCity__c { get; set; }
        public string CarrierState__c { get; set; }
        public string CarrierZip__c { get; set; }
        public string BuildingStatus__c { get; set; }
        public string PrequalResults__c { get; set; }
        public string PrequalStatus__c { get; set; }

    }
   

}
