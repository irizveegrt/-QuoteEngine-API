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
    public class AttReponse
    {
        public class AttQualResponse
        {
            public string externalId { get; set; }
            public List<Site> site { get; set; }
        }
        public class Site
        {
            public string id { get; set; }
            public string href { get; set; }
            public string description { get; set; }
            public DateTime interactionDate { get; set; }
            public DateTime interactionDateComplete { get; set; }
            public string interactionStatus { get; set; }
            public Place place { get; set; }
            public ServiceAvailability serviceAvailability { get; set; }
        }
        public class Characteristic
        {
            public string name { get; set; }
            public string value { get; set; }
        }

        public class Place
        {
            public string id { get; set; }
            public string href { get; set; }
            public List<Characteristic> characteristic { get; set; }
        }


        public class Service
        {
            public string id { get; set; }
            public string href { get; set; }
            public string name { get; set; }
            public string availability { get; set; }
            public DateTime serviceabilityDate { get; set; }
            public List<ServiceSpecification> serviceSpecification { get; set; }
        }

        public class ServiceAvailability
        {
            public List<Service> service { get; set; }
        }

        public class ServiceSpecification
        {
            public string id { get; set; }
            public string availability { get; set; }
            public string href { get; set; }
            public string name { get; set; }
            public List<Characteristic> characteristic { get; set; }
        }

        public class attAltAddress
        {
            public string id { get; set; }
            public string faultCode { get; set; }
            public string description { get; set; }
            public DateTime endDate { get; set; }
            public alternateAddresses[] alternateAddresses { get; set; }
        }


        public class alternateAddresses
        {
            public string addressLine { get; set; }
            public string unitType { get; set; }
            public string unitValue { get; set; }
            public string city { get; set; }
            public string state { get; set; }
            public string postalCode { get; set; }
          
        }


        ////old

        //public class Address
        //{
        //    public string houseNumberLow { get; set; }
        //    public string houseNumberHigh { get; set; }
        //    public string streetName { get; set; }
        //    public string streetThoroughfare { get; set; }
        //    public string addressLine { get; set; }
        //    public string city { get; set; }
        //    public string state { get; set; }
        //    public string zipCode { get; set; }
        //    public string levelValue { get; set; }
        //    public string unitValue { get; set; }
        //    public string structureValue { get; set; }
        //    public string postalCode { get; set; }
        //    public string county { get; set; }
        //    public string country { get; set; }
        //    public string rangeType { get; set; }
        //    public string oddEvenType { get; set; }

        //}

        //public class SimilarAddress
        //{
        //    public Address address { get; set; }
        //}
        //public class RangedAddress
        //{
        //    public Address address { get; set; }
        //}
        //public class AlternateAdresses
        //{
        //    public string matchStatus { get; set; }
        //    public List<SimilarAddress> similarAddresses { get; set; }
        //    public List<RangedAddress> rangedAddresses { get; set; }
        //}
        //public class PrioritizedSpeed
        //{
        //    public string serviceType { get; set; }
        //    public string transportType { get; set; }
        //    public string downStreamSpeed { get; set; }
        //    public string upStreamSpeed { get; set; }
        //}

        //public class ABFIntervalDetails
        //{
        //    public string abfQualificationStatus { get; set; }
        //    public string abfIntervalType { get; set; }
        //    public string abfIntervalTypeDescription { get; set; }
        //    public string abfInterval { get; set; }
        //}

        //public class Details
        //{
        //    public DateTime qualTimestamp { get; set; }
        //    public bool addressValid { get; set; }
        //    public bool siteQualified { get; set; }
        //    public string siteInvalidityReason { get; set; }
        //    public string globalLocationId { get; set; }
        //    public string taxGeoCode { get; set; }
        //    public List<PrioritizedSpeed> prioritizedSpeeds { get; set; }
        //    public ABFIntervalDetails ABFIntervalDetails { get; set; }
        //    public string insideWireRecommendedCode { get; set; }
        //    public string siteName { get; set; }
        //    public AlternateAdresses alternateAdresses { get; set; }
        //}

        //public class QualResponse
        //{
        //    public string status { get; set; }
        //    public string id { get; set; }
        //    public DateTime startDate { get; set; }
        //    public DateTime endDate { get; set; }
        //    public Details details { get; set; }
        //}

        //public class ErrorDetails
        //{
        //    public string faultCode { get; set; }
        //    public string description { get; set; }
        //}
        //public class OrderAsyncResponse
        //{
        //    public string status { get; set; }
        //    public string id { get; set; }
        //    public DateTime startDate { get; set; }
        //    public DateTime endDate { get; set; }
        //    public ErrorDetails errorDetails { get; set; }
        //}

    }
    public class SpectrumResponse
    {
        public class SpectrumPrequalReponse
        {
            public string ClientId { get; set; }
            public string ClientTrackingId { get; set; }
            public ServiceReturnStatus ServiceReturnStatus { get; set; }
            public CarrierServiceabilitySMBResult CarrierServiceabilitySMBResult { get; set; }

        }
        public class ServiceReturnStatus
        {
            public int ResponseCode { get; set; }
            public string ResponseMessage { get; set; }
            public int CurrentPeriodRequestsUsed { get; set; }
            public int CurrentPeriodRequestsAvailable { get; set; }
        }
        public class CarrierServiceabilitySMBResult
        {
            public AddressStatus AddressStatus { get; set; }
            public string ClientAddressKey { get; set; }
            public int RequestNumber { get; set; }
            public ValidatedAddress ValidatedAddress { get; set; }
            public object RequestAddress { get; set; }
            public ServiceabilitySMB ServiceabilitySMB { get; set; }
        }
        public class ServiceabilitySMB
        {
            public string FiberStatus { get; set; }
            public string CoaxServiceabilityColor { get; set; }
            public string Lata { get; set; }
            public string ClliCode { get; set; }
            public string LegacyFootprint { get; set; }
        }
        public class AddressStatus
        {
            public int StatusCode { get; set; }
            public string StatusMessage { get; set; }
        }
        public class ValidatedAddress
        {
            public string Address1 { get; set; }
            public string Address2 { get; set; }
            public string City { get; set; }
            public string State { get; set; }
            public string ZipCode { get; set; }
        }
    }
    public class WindstreamResponse
    {
        public class WindstreamPrequalResponse
        {
            [JsonProperty("status")]
            public string Status { get; set; }

            [JsonProperty("message")]
            public string Message { get; set; }

            [JsonProperty("qualification")]
            public Qualification Qualification { get; set; }

            [JsonProperty("addressInfo")]
            public AddressInfo[] AddressInfo { get; set; }

            [JsonProperty("price")]
            public Price Price { get; set; }
        }


        [Serializable]
        public class Qualification
        {
            [JsonProperty("qualified")]
            public bool Qualified { get; set; }

            [JsonProperty("maxBandwidth")]
            public string MaxBandwidth { get; set; }

            [JsonProperty("chipset")]
            public string Chipset { get; set; }
        }

        [Serializable]
        public class AddressInfo
        {
            [JsonProperty("type")]
            public string Type { get; set; }

            [JsonProperty("sano")]
            public string Sano { get; set; }

            [JsonProperty("sasd")]
            public string Sasd { get; set; }

            [JsonProperty("sasn")]
            public string Sasn { get; set; }

            [JsonProperty("sath")]
            public string Sath { get; set; }

            [JsonProperty("sass")]
            public string Sass { get; set; }

            [JsonProperty("ld")]
            public string Ld { get; set; }

            [JsonProperty("lv")]
            public string Lv { get; set; }

            [JsonProperty("city")]
            public string City { get; set; }

            [JsonProperty("state")]
            public string State { get; set; }

            [JsonProperty("zip")]
            public string Zip { get; set; }

        }
        [Serializable]
        public class Price
        {
            [JsonProperty("description")]
            public string Description { get; set; }

            [JsonProperty("mrc")]
            public string Mrc { get; set; }

            [JsonProperty("nrc")]
            public string Nrc { get; set; }
        }
    }
}
