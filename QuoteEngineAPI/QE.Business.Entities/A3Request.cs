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
        public string Quote_Location_Option__c { get; set; }
        public string Quote_Option_Item__c { get; set; }
        public string Quote_Request_ID__c { get; set; }
        public string Quote_Request_Status__c { get; set; }
        public string Quote_ID__c { get; set; }
        public string Quote_Request_Location_ID__c { get; set; }
        public string Standardized_Address__c { get; set; }
        public string Standardized_Address2__c { get; set; }
        public string Standardized_City__c { get; set; }
        public string Standardized_State__c { get; set; }
        public string Standardized_Zip__c { get; set; }
        public string Melissa_Data_Address_Key__c { get; set; }
        public string Granite_Quote_Location_Product_ID__c { get; set; }
        public string Quote_Request_Location_Product_Id__c { get; set; }
        public string Record_Status__c { get; set; }
        public string Record_Error_Info__c { get; set; }
        public Boolean Read_Flag__c { get; set; }
        public Boolean Cheapest_Product__c { get; set; }
        public string RFQ_Number__c { get; set; }
        public string Pim_Product_Pricing_ID__c { get; set; }
        public string CMS_Cost_Item_ID__c { get; set; }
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
        public string ProductRateType__c { get; set; }
        public string Product_Location_GroupID__c { get; set; }
        public string Download_Speed__c { get; set; }
        public string Upload_Speed__c { get; set; }
        //public string Display_Download_Speed__c { get; set; }
        //public string Display_Upload_Speed__c { get; set; }
        public Int32? Ip_Quantity__c { get; set; }
        public string Contract_Term__c { get; set; }
        public string Carrier_Address__c { get; set; }
        public string Carrier_City__c { get; set; }
        public string Carrier_State__c { get; set; }
        public string Carrier_Zip__c { get; set; }
        public string Building_Status__c { get; set; }
        public string Prequal_Results__c { get; set; }
        public string Prequal_Status__c { get; set; }
        public string Prequal_Service_Ability_ID__c { get; set; }

                                 
        public string House_Number__c { get; set; }
        public string House_Number_Suffix__c { get; set; }
        public string Street_Prefix__c { get; set; }
        public string Street_Name__c { get; set; }
        public string Street_Suffix__c { get; set; }
        public string Thorough_Fare__c { get; set; }
        public string Unit_Type__c { get; set; }
        public string Unit_Value__c { get; set; }
        public string Elevation_Type__c { get; set; }
        public string Elevation_Value__c { get; set; }
        public string Structure_Type__c { get; set; }
        public string Structure_Value__c { get; set; }
        public string Range_Start_Number__c { get; set; }
        public string Range_End_Number__c { get; set; }
        public string Range_Side_Type__c { get; set; }
        public string PropertyName__c { get; set; }

        public decimal? Surcharge_Percentage__c { get; set; }
        public decimal? Surcharge__c { get; set; }

        public decimal? Carrier_Max_Download_Speed__c { get; set; }
        public decimal? Carrier_Max_Upload_Speed__c { get; set; }

        
    }

    public class A3Attributes
    {
        public string type { get; set; }
        public string url { get; set; }
        public string referenceId { get; set; }
    }

}
