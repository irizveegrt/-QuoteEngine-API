using System;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace ServiceAvailabilityAPI.Models
{
   public class EbondedCarrierResponse
    {
        public int RequestId { get; set; }
        public int QuoteRequestId { get; set; }
        public int QuoteRequestLocationProductId { get; set; }
        public string Message { get; set; }
        public string Status { get; set; }

        public bool IsSuccessful => !string.IsNullOrWhiteSpace(Status) && Status.Equals("success") && string.IsNullOrWhiteSpace(Message);

        public object PrequalResponse { get; set; } 
    }

    public class VerizonResponse
    {
        [Serializable]
        public class VerizonServiceRequest //: AddressValidationRequest
        {
            public string messageId { get; set; }
            public string interactionDate { get; set; }
            public string companyCode { get; set; }
            public string stateOrProvince { get; set; }
            public string workingTelephoneNumber { get; set; }
            public AddressInput address { get; set; }
        }

        [Serializable]
        public class AddressInput //: AddressDetails
        {
            public string addressId { get; set; }
            public string houseNumber { get; set; }
            public string houseNumberSuffix { get; set; }
            public string streetPrefix { get; set; }
            public string streetName { get; set; }
            public string streetSuffix { get; set; }
            public string thoroughfare { get; set; }
            public string unitType { get; set; }
            public string unitValue { get; set; }
            public string elevationType { get; set; }
            public string elevationValue { get; set; }
            public string structureType { get; set; }
            public string structureValue { get; set; }
            public string city { get; set; }
            public string zipCode { get; set; }
        }


        [Serializable]
        public class ResponseObject
        {
            public string messageId { get; set; }
            public string interactionDate { get; set; }
            public string companyCode { get; set; }
            public string stateOrProvince { get; set; }
            public string workingTelephoneNumber { get; set; }
            public string exactMatchAddressIndicator { get; set; }
            public string rangeAddressIndicator { get; set; }
            public string fttiCapableIndicator { get; set; }
            public string dslCapableIndicator { get; set; }
            public string addressBuildIndicator { get; set; }
            public string existingFIOSCustomerIndicator { get; set; }

            public List<AddressOutput> address { get; set; }

            public List<RangeAddress> rangeAddress { get; set; }

            public List<BBQualifiedProducts> broadBandQualifiedProducts { get; set; }
            public List<ResponseErrors> errors { get; set; }
            public string transactionId { get; set; }

            public bool IsProductTypeDSL { get; set; }
        }


        [Serializable]
        public class RangeAddress
        {
            public string rangeStartNumber { get; set; }
            public string rangeEndNumber { get; set; }
            public string streetPrefix { get; set; }
            public string streetName { get; set; }
            public string streetSuffix { get; set; }
            public string thoroughfare { get; set; }
            public string rangeSideType { get; set; }
            public string city { get; set; }
            public string stateOrProvince { get; set; }
            public string zipCode { get; set; }
        }

        [Serializable]
        public class ResponseErrors
        {
            public string code { get; set; }
            public string details { get; set; }
        }




        [Serializable]
        public class AddressOutput
        {
            public string addressId { get; set; }
            public string houseNumber { get; set; }
            public string houseNumberSuffix { get; set; }
            public string streetPrefix { get; set; }
            public string streetName { get; set; }
            public string streetSuffix { get; set; }
            public string thoroughfare { get; set; }
            public string unitType { get; set; }
            public string unitValue { get; set; }
            public string elevationType { get; set; }
            public string elevationValue { get; set; }
            public string structureType { get; set; }
            public string structureValue { get; set; }
            public string city { get; set; }
            public string zipCode { get; set; }
        }

        public class BBQualifiedProducts
        {
            public DSL dsl { get; set; }
            public FTTI ftti { get; set; }
        }
        [Serializable]
        public class DSL
        {
            public Business business { get; set; }
            public Residential residential { get; set; }
        }
        [Serializable]
        public class FTTI
        {
            public Business business { get; set; }
            public Residential residential { get; set; }
        }
        [Serializable]
        public class Business
        {
            public string maximumDownloadSpeed { get; set; }
            public string maximumUploadSpeed { get; set; }
        }
        [Serializable]
        public class Residential
        {
            public string maximumDownloadSpeed { get; set; }
            public string maximumUploadSpeed { get; set; }
        }
        [Serializable]
        public class ServiceReturnStatus
        {
            public int ResponseCode { get; set; }
            public string ResponseMessage { get; set; }
            public int CurrentPeriodRequestsUsed { get; set; }
            public int CurrentPeriodRequestsAvailable { get; set; }
        }
        [Serializable]
        public class AddressStatus
        {
            public int StatusCode { get; set; }
            public string StatusMessage { get; set; }
        }

    }


}
