using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QE.Business.Entities
{
    class A3Request
    {
        public Record[] records { get; set; }
    }
    //public class Rootobject
    //{
    //    public Record[] records { get; set; }
    //}

    public class Record
    {
        public Attributes attributes { get; set; }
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

    public class Attributes
    {
        public string type { get; set; }
        public string url { get; set; }
        public string referenceId { get; set; }
    }

}
