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

    public class A3RecordTemp
    {
        public A3Attributes attributes { get; set; }
        public string Name { get; set; }
        public string CurrencyIsoCode { get; set; }
        public string Quote_Location_Option__c { get; set; }
        public string Access_Type__c { get; set; }
        public string Activation_Cost__c { get; set; }
        public string Activation_MRC_NRC_Rate__c { get; set; }
        public string Activation_PIM_Product_Pricing_ID__c { get; set; }
        public string Building_Status__c { get; set; }
        public object Cheapest_Product__c { get; set; }
        public string Circuit_MRC_Rate__c { get; set; }
        public string Circuit_PIM_Product_Pricing_ID__c { get; set; }
        public string Circuit_Product_Cost__c { get; set; }
        public string Download_Speed__c { get; set; }
        public string IP_Cost__c { get; set; }
        public string IP_MRC_Rate__c { get; set; }
        public string IP_PIM_Product_Pricing_ID__c { get; set; }
        public string IP_Type__c { get; set; }
        public string Number_of_IPs__c { get; set; }
        public string Product_Cost__c { get; set; }
        public string Product_Description__c { get; set; }
        public string Product_Frequency_MRC_NRC__c { get; set; }
        public string Product_Rate__c { get; set; }
        public string Product_Term__c { get; set; }
        public string Product_Type__c { get; set; }
        public string QE_Request_Id__c { get; set; }
        public string Record_Error_Info__c { get; set; }
        public string Record_Status__c { get; set; }
        public string Upload_Speed__c { get; set; }
        public string Vendor__c { get; set; }
    }

    public class A3Record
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
    public class A3Attributes
    {
        public string type { get; set; }
        public string url { get; set; }
        public string referenceId { get; set; }
    }

}
