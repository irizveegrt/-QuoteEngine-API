using System;
using Newtonsoft.Json;

namespace ServiceAvailabilityAPI.Models
{
   public class EbondedCarrierResponse
    {
        public int RequestId { get; set; }
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationId { get; set; }
        public string Message { get; set; }
        public string Status { get; set; }

        public bool IsSuccessful => !string.IsNullOrWhiteSpace(Status) && Status.Equals("success") && string.IsNullOrWhiteSpace(Message);

        public object PrequalResponse { get; set; }
        public class Verizon
        {
            public string messageId { get; set; }
            public string interactionDate { get; set; }
            public string companyCode { get; set; }
            public string stateOrProvince { get; set; }
            public string workingTelephoneNumber { get; set; }
            public string exactMatchAddressIndicato { get; set; }
            public string angeAddressIndicator { get; set; }
            public string fttiCapableIndicator { get; set; }
            public string existingFIOSCustomerIndicato { get; set; }
            public string dslCapableIndicator { get; set; }
            public string addressBuildIndicator { get; set; }
            public string estimatedBuildPlanInfo { get; set; }
            public Errors errors { get; set; }
            public class Errors
            {
                public string code { get; set; }
                public string detail { get; set; }
            }
            public Address[] addresses { get; set; }

            public class Address
            {
                public string addressId { get; set; }
                public string houseNumber { get; set; }
                public string houseNumberSuffix { get; set; }
                public string streetPrefix { get; set; }
                public string streetName { get; set; }
                public string streetSuffix { get; set; }
                public string horoughfare { get; set; }
                public string unitType { get; set; }
                public string unitValue { get; set; }
                public string elevationType { get; set; }
                public string elevationValue { get; set; }
                public string structureType { get; set; }
                public string structureValue { get; set; }
                public string city { get; set; }
                public string zipCode { get; set; }

            }
            public rangeAddress RangeAddress { get; set; }

            public class rangeAddress
            {
                public string rangeStartNumber { get; set; }
                public string rangeEndNumber { get; set; }
                public string streetDirectional { get; set; }
                public string streetName { get; set; }
                public string throughFare { get; set; }
                public string streetSuffix { get; set; }
                public string angeSideType { get; set; }
                public string city { get; set; }
                public string stateOrProvince { get; set; }
                public string zipCode { get; set; }

            }
            public broadBandQualifiedProducts BroadBandQualifiedProducts { get; set; }

            public class broadBandQualifiedProducts
            {
                public class dsl
                {
                    public business Business { get; set; }
                    public residential Residential { get; set; }
                }

                public class ftti
                {
                    public business Business { get; set; }
                    public residential Residential { get; set; }
                }
            }

            public class business
            {                
                public string maximumDownloadSpeed { get; set; }
                public string maximumUploadSpeed { get; set; }
            }
            public class residential
            {
                public string maximumDownloadSpeed { get; set; }
                public string maximumUploadSpeed { get; set; }
            }

        }
    }


}
