using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace ServiceAvailabilityAPI.Models
{
    /// <summary>
    /// Represents the response from an eBonded carrier.
    /// </summary>
    public class EbondedCarrierResponse
    {
        /// <summary>
        /// Gets or sets the unique identifier for the request.
        /// </summary>
        /// <value>The request identifier.</value>
        public int RequestId { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the quote request.
        /// </summary>
        /// <value>The quote request identifier.</value>
        public int QuoteRequestId { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier for the quote request location product.
        /// </summary>
        /// <value>The quote request location product identifier.</value>
        public int QuoteRequestLocationProductId { get; set; }

        /// <summary>
        /// Gets or sets the message from the carrier.
        /// </summary>
        /// <value>The message from the carrier.</value>
        public string Message { get; set; }

        /// <summary>
        /// Gets or sets the status of the request.
        /// </summary>
        /// <value>The status of the request.</value>
        public string Status { get; set; }

        /// <summary>
        /// Gets a value indicating whether the request was successful.
        /// </summary>
        /// <value><c>true</c> if the request was successful; otherwise, <c>false</c>.</value>
        /// <remarks>This property is determined by the absence of a message and the status being "success".</remarks>
        public bool IsSuccessful =>
            !string.IsNullOrWhiteSpace(Status)
            && Status.Equals("success")
            && string.IsNullOrWhiteSpace(Message);

        /// <summary>
        /// Gets or sets the prequalification response from the carrier.
        /// </summary>
        /// <value>The prequalification response from the carrier.</value>
        public object PrequalResponse { get; set; }

        /// <summary>
        /// Sets the carrier for the ebonded response, Comcast, ATT etc.
        /// </summary>
        public string Carrier { get; set; }
    }

    public class MobilityEbondedResponse : EbondedCarrierResponse
    {
        public MobilityGatewayResponse PrequalResponse { get; set; }

        public bool IsSuccessful { get; set; }
    }

    /// <summary>
    /// The VerizonResponse class is a part of the Quoting Engine API. It is used to handle the responses from Verizon when checking for service availability.
    /// </summary>
    public class VerizonResponse
    {
        /// <summary>
        /// The VerizonServiceRequest class represents a request for service from Verizon.
        /// </summary>
        [Serializable]
        public class VerizonServiceRequest
        {
            /// <summary>
            /// Gets or sets the message ID.
            /// </summary>
            public string messageId { get; set; }

            /// <summary>
            /// Gets or sets the interaction date.
            /// </summary>
            public string interactionDate { get; set; }

            /// <summary>
            /// Gets or sets the company code.
            /// </summary>
            public string companyCode { get; set; }

            /// <summary>
            /// Gets or sets the state or province.
            /// </summary>
            public string stateOrProvince { get; set; }

            /// <summary>
            /// Gets or sets the working telephone number.
            /// </summary>
            public string workingTelephoneNumber { get; set; }

            /// <summary>
            /// Gets or sets the address input.
            /// </summary>
            public AddressInput address { get; set; }
        }

        /// <summary>
        /// The AddressInput class represents the input address for a service request.
        /// </summary>
        [Serializable]
        public class AddressInput
        {
            /// <summary>
            /// Gets or sets the address ID.
            /// </summary>
            public string addressId { get; set; }

            /// <summary>
            /// Gets or sets the house number.
            /// </summary>
            public string houseNumber { get; set; }

            /// <summary>
            /// Gets or sets the house number suffix.
            /// </summary>
            public string houseNumberSuffix { get; set; }

            /// <summary>
            /// Gets or sets the street prefix.
            /// </summary>
            public string streetPrefix { get; set; }

            /// <summary>
            /// Gets or sets the street name.
            /// </summary>
            public string streetName { get; set; }

            /// <summary>
            /// Gets or sets the street suffix.
            /// </summary>
            public string streetSuffix { get; set; }

            /// <summary>
            /// Gets or sets the thoroughfare.
            /// </summary>
            public string thoroughfare { get; set; }

            /// <summary>
            /// Gets or sets the unit type.
            /// </summary>
            public string unitType { get; set; }

            /// <summary>
            /// Gets or sets the unit value.
            /// </summary>
            public string unitValue { get; set; }

            /// <summary>
            /// Gets or sets the elevation type.
            /// </summary>
            public string elevationType { get; set; }

            /// <summary>
            /// Gets or sets the elevation value.
            /// </summary>
            public string elevationValue { get; set; }

            /// <summary>
            /// Gets or sets the structure type.
            /// </summary>
            public string structureType { get; set; }

            /// <summary>
            /// Gets or sets the structure value.
            /// </summary>
            public string structureValue { get; set; }

            /// <summary>
            /// Gets or sets the city.
            /// </summary>
            public string city { get; set; }

            /// <summary>
            /// Gets or sets the zip code.
            /// </summary>
            public string zipCode { get; set; }
        }

        /// <summary>
        /// The ResponseObject class represents the response from Verizon for a service request.
        /// </summary>
        [Serializable]
        public class ResponseObject
        {
            /// <summary>
            /// Gets or sets the message ID.
            /// </summary>
            public string messageId { get; set; }

            /// <summary>
            /// Gets or sets the interaction date.
            /// </summary>
            public string interactionDate { get; set; }

            /// <summary>
            /// Gets or sets the company code.
            /// </summary>
            public string companyCode { get; set; }

            /// <summary>
            /// Gets or sets the state or province.
            /// </summary>
            public string stateOrProvince { get; set; }

            /// <summary>
            /// Gets or sets the working telephone number.
            /// </summary>
            public string workingTelephoneNumber { get; set; }

            /// <summary>
            /// Gets or sets the exact match address indicator.
            /// </summary>
            public string exactMatchAddressIndicator { get; set; }

            /// <summary>
            /// Gets or sets the range address indicator.
            /// </summary>
            public string rangeAddressIndicator { get; set; }

            /// <summary>
            /// Gets or sets the FTTI capable indicator.
            /// </summary>
            public string fttiCapableIndicator { get; set; }

            /// <summary>
            /// Gets or sets the DSL capable indicator.
            /// </summary>
            public string dslCapableIndicator { get; set; }

            /// <summary>
            /// Gets or sets the address build indicator.
            /// </summary>
            public string addressBuildIndicator { get; set; }

            /// <summary>
            /// Gets or sets the existing FIOS customer indicator.
            /// </summary>
            public string existingFIOSCustomerIndicator { get; set; }

            /// <summary>
            /// Gets or sets the list of address outputs.
            /// </summary>
            public List<AddressOutput> address { get; set; }

            /// <summary>
            /// Gets or sets the list of range addresses.
            /// </summary>
            public List<RangeAddress> rangeAddress { get; set; }

            /// <summary>
            /// Gets or sets the list of broadband qualified products.
            /// </summary>
            public List<BBQualifiedProducts> broadBandQualifiedProducts { get; set; }

            /// <summary>
            /// Gets or sets the list of response errors.
            /// </summary>
            public List<ResponseErrors> errors { get; set; }

            /// <summary>
            /// Gets or sets the transaction ID.
            /// </summary>
            public string transactionId { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the product type is DSL.
            /// </summary>
            public bool IsProductTypeDSL { get; set; }
        }

        /// <summary>
        /// The RangeAddress class represents a range of addresses for a service request.
        /// </summary>
        [Serializable]
        public class RangeAddress
        {
            /// <summary>
            /// Gets or sets the range start number.
            /// </summary>
            public string rangeStartNumber { get; set; }

            /// <summary>
            /// Gets or sets the range end number.
            /// </summary>
            public string rangeEndNumber { get; set; }

            /// <summary>
            /// Gets or sets the street prefix.
            /// </summary>
            public string streetPrefix { get; set; }

            /// <summary>
            /// Gets or sets the street name.
            /// </summary>
            public string streetName { get; set; }

            /// <summary>
            /// Gets or sets the street suffix.
            /// </summary>
            public string streetSuffix { get; set; }

            /// <summary>
            /// Gets or sets the thoroughfare.
            /// </summary>
            public string thoroughfare { get; set; }

            /// <summary>
            /// Gets or sets the range side type.
            /// </summary>
            public string rangeSideType { get; set; }

            /// <summary>
            /// Gets or sets the city.
            /// </summary>
            public string city { get; set; }

            /// <summary>
            /// Gets or sets the state or province.
            /// </summary>
            public string stateOrProvince { get; set; }

            /// <summary>
            /// Gets or sets the zip code.
            /// </summary>
            public string zipCode { get; set; }
        }

        /// <summary>
        /// The ResponseErrors class represents the errors in a response from Verizon.
        /// </summary>
        [Serializable]
        public class ResponseErrors
        {
            /// <summary>
            /// Gets or sets the error code.
            /// </summary>
            public string code { get; set; }

            /// <summary>
            /// Gets or sets the error details.
            /// </summary>
            public string details { get; set; }
        }

        /// <summary>
        /// The AddressOutput class represents the output address from a service request.
        /// </summary>
        [Serializable]
        public class AddressOutput
        {
            /// <summary>
            /// Gets or sets the address ID.
            /// </summary>
            public string addressId { get; set; }

            /// <summary>
            /// Gets or sets the house number.
            /// </summary>
            public string houseNumber { get; set; }

            /// <summary>
            /// Gets or sets the house number suffix.
            /// </summary>
            public string houseNumberSuffix { get; set; }

            /// <summary>
            /// Gets or sets the street prefix.
            /// </summary>
            public string streetPrefix { get; set; }

            /// <summary>
            /// Gets or sets the street name.
            /// </summary>
            public string streetName { get; set; }

            /// <summary>
            /// Gets or sets the street suffix.
            /// </summary>
            public string streetSuffix { get; set; }

            /// <summary>
            /// Gets or sets the thoroughfare.
            /// </summary>
            public string thoroughfare { get; set; }

            /// <summary>
            /// Gets or sets the unit type.
            /// </summary>
            public string unitType { get; set; }

            /// <summary>
            /// Gets or sets the unit value.
            /// </summary>
            public string unitValue { get; set; }

            /// <summary>
            /// Gets or sets the elevation type.
            /// </summary>
            public string elevationType { get; set; }

            /// <summary>
            /// Gets or sets the elevation value.
            /// </summary>
            public string elevationValue { get; set; }

            /// <summary>
            /// Gets or sets the structure type.
            /// </summary>
            public string structureType { get; set; }

            /// <summary>
            /// Gets or sets the structure value.
            /// </summary>
            public string structureValue { get; set; }

            /// <summary>
            /// Gets or sets the city.
            /// </summary>
            public string city { get; set; }

            /// <summary>
            /// Gets or sets the zip code.
            /// </summary>
            public string zipCode { get; set; }
        }

        /// <summary>
        /// The BBQualifiedProducts class represents the broadband qualified products for a service request.
        /// </summary>
        public class BBQualifiedProducts
        {
            /// <summary>
            /// Gets or sets the DSL product.
            /// </summary>
            public DSL dsl { get; set; }

            /// <summary>
            /// Gets or sets the FTTI product.
            /// </summary>
            public FTTI ftti { get; set; }
        }

        /// <summary>
        /// The DSL class represents the DSL product for a service request.
        /// </summary>
        [Serializable]
        public class DSL
        {
            /// <summary>
            /// Gets or sets the business DSL product.
            /// </summary>
            public Business business { get; set; }

            /// <summary>
            /// Gets or sets the residential DSL product.
            /// </summary>
            public Residential residential { get; set; }
        }

        /// <summary>
        /// The FTTI class represents the FTTI product for a service request.
        /// </summary>
        [Serializable]
        public class FTTI
        {
            /// <summary>
            /// Gets or sets the business FTTI product.
            /// </summary>
            public Business business { get; set; }

            /// <summary>
            /// Gets or sets the residential FTTI product.
            /// </summary>
            public Residential residential { get; set; }
        }

        /// <summary>
        /// The Business class represents the business product for a service request.
        /// </summary>
        [Serializable]
        public class Business
        {
            /// <summary>
            /// Gets or sets the maximum download speed.
            /// </summary>
            public string maximumDownloadSpeed { get; set; }

            /// <summary>
            /// Gets or sets the maximum upload speed.
            /// </summary>
            public string maximumUploadSpeed { get; set; }
        }

        /// <summary>
        /// The Residential class represents the residential product for a service request.
        /// </summary>
        [Serializable]
        public class Residential
        {
            /// <summary>
            /// Gets or sets the maximum download speed.
            /// </summary>
            public string maximumDownloadSpeed { get; set; }

            /// <summary>
            /// Gets or sets the maximum upload speed.
            /// </summary>
            public string maximumUploadSpeed { get; set; }
        }

        /// <summary>
        /// The ServiceReturnStatus class represents the return status of a service request.
        /// </summary>
        [Serializable]
        public class ServiceReturnStatus
        {
            /// <summary>
            /// Gets or sets the response code.
            /// </summary>
            public int ResponseCode { get; set; }

            /// <summary>
            /// Gets or sets the response message.
            /// </summary>
            public string ResponseMessage { get; set; }

            /// <summary>
            /// Gets or sets the current period requests used.
            /// </summary>
            public int CurrentPeriodRequestsUsed { get; set; }

            /// <summary>
            /// Gets or sets the current period requests available.
            /// </summary>
            public int CurrentPeriodRequestsAvailable { get; set; }
        }

        /// <summary>
        /// The AddressStatus class represents the status of an address for a service request.
        /// </summary>
        [Serializable]
        public class AddressStatus
        {
            /// <summary>
            /// Gets or sets the status code.
            /// </summary>
            public int StatusCode { get; set; }

            /// <summary>
            /// Gets or sets the status message.
            /// </summary>
            public string StatusMessage { get; set; }
        }
    }

    public class AlternateAddressDB
    {
        public int RequestID { get; set; }
        
        public int QuoteLocationProductID { get; set; }

        public string Address { get; set; }

        public string houseNumber { get; set; }

        public string houseNumberSuffix { get; set; }

        public string streetPrefix { get; set; }

        public string streetName { get; set; }

        public string streetSuffix { get; set; }

        public string Thoroughfare { get; set; }
        
        public string unitType { get; set; }

        public string unitValue { get; set; }

        public string elevationType { get; set; }

        public string elevationValue { get; set; }

        public string structureType { get; set; }

        public string structureValue  { get; set; }

        public string rangeStartNumber { get; set; }

        public string rangeEndNumber { get; set; }

        public string rangeSideType { get; set; }

        public string City { get; set; }

        public string State { get; set; }

        public string ZipCode { get; set; }
    }

    public class ATTV2
    {
        [Serializable]
        public class ErrorPrequalResponse
        {
            public string error { get; set; }

            public string ErrorMessage { get; set; }

            public string ErrorDescription { get; set; }

            public string Status { get; set; }
            
            public string message { get; set; }

            public int code { get; set; }

            public string node { get; set; }

            [JsonProperty("trace_id")]
            public string traceId { get; set; }
        }

        [Serializable]
        public class PrequalResponse
        {
            public SuccessPrequalResponse successPrequalResponse { get; set; }

            public ErrorPrequalResponse errorPrequalResponse { get; set; }
        }

        [Serializable]
        public class SuccessPrequalResponse
        {
            public string requestId { get; set; }

            public string channel { get; set; }

            public List<string> requestedProducts { get; set; }

            public string createdAt { get; set; }

            public string lastUpdatedAt { get; set; }

            public string expirationDate { get; set; }

            public List<AddressResponse> addressResponse { get; set; }
        }

        [Serializable]
        public class AddressResponse
        {
            public string addressId { get; set; }

            public string lastUpdatedAt { get; set; }

            public List<string> qualifiedProducts { get; set; }

            public string addressStatus { get; set; }

            public string expirationDate { get; set; }

            public AddressPlace place { get; set; }

            public List<ServiceQualificationItem> serviceQualificationItem { get; set; }

            public List<ResultResponses> resultResponse { get; set; }

            public ServiceQualificationAdditionalProperties serviceQualificationAdditionalProperties { get; set; }
        }

        [Serializable]
        public class AddressPlace
        {
            public string id { get; set; }

            public string href { get; set; }

            public SubmittedAddress submittedGeographicAddress { get; set; }

            public List<PlaceErrors> error { get; set; }

            public List<ValidGeographicAddresses> validGeographicAddress { get; set; }
        }

        [Serializable]
        public class SubmittedAddress
        {
            public string stateOrProvince { get; set; }

            public string postcode { get; set; }

            public string id { get; set; }

            public string streetaddress { get; set; }

            public string city { get; set; }

            public SubmittedGeographicSubAddress geographicSubAddress { get; set; }

            public List<Characteristic> characteristics { get; set; }

            [JsonProperty("@baseType")]
            public string baseType { get; set; }

            [JsonProperty("@type")]
            public string type { get; set; }
        }

        [Serializable]
        public class PlaceErrors
        {
            public string node { get; set; }

            public int code { get; set; }

            public string message { get; set; }

            public string description { get; set; }

            public string transactionId { get; set; }

            public string traceId { get; set; }
        }

        [Serializable]
        public class ValidGeographicAddresses
        {
            public string id { get; set; }

            public string streetaddress { get; set; }

            [JsonProperty("@baseType")]
            public string baseType { get; set; }

            [JsonProperty("@type")]
            public string type { get; set; }

            public string streetNr { get; set; }

            public string streetNrLast { get; set; }

            public string streetName { get; set; }

            public string streetType { get; set; }

            public string city { get; set; }

            public string stateOrProvince { get; set; }

            public string postcode { get; set; }

            public string country { get; set; }

            public ValidGeographicSubAddress geographySubAddress { get; set; }

            public List<Characteristic> characteristic { get; set; }
        }

        [Serializable]
        public class GeographicLocation
        {
            public string id { get; set; }

            public Geometry geometry { get; set; }
        }

        [Serializable]
        public class Geometry
        {
            public decimal x { get; set; }

            public decimal y { get; set; }
        }

        [Serializable]
        public class ValidGeographicSubAddress
        {
            public string id { get; set; }

            [JsonProperty("@type")]
            public string type { get; set; }

            public string subUnitType { get; set; }

            public string subUnitNumber { get; set; }

            public string subStructureType { get; set; }

            public string subStructureValue { get; set; }
        }

        [Serializable]
        public class SubmittedGeographicSubAddress
        {
            public string id { get; set; }

            [JsonProperty("@type")]
            public string type { get; set; }
        }

        [Serializable]
        public class ServiceQualificationItem
        {
            public ServiceItem service { get; set; }
        }

        [Serializable]
        public class ServiceItem
        {
            public string id { get; set; }

            public string href { get; set; }

            public string name { get; set; }

            public string availability { get; set; }

            public string serviceDate { get; set; }

            public List<ServicePlace> place { get; set; }

            public ServiceSpecification serviceSpecification { get; set; }

            public List<Characteristic> serviceCharacteristic { get; set; }
        }

        [Serializable]
        public class ServicePlace 
        { 
            public string id { get; set; }

            public string href { get; set; }
        }

        [Serializable]
        public class ServiceSpecification
        {
            public string id { get; set; }

            public string name { get; set; }
        }

        [Serializable]
        public class ResultResponses
        {
            public string id { get; set; }

            public string href { get; set; }

            public string name { get; set; }

            public List<Characteristic> characteristic { get; set; }
        }

        [Serializable]
        public class ServiceQualificationAdditionalProperties
        {
            public List<Characteristic> characteristic { get; set; }
        }

        [Serializable]
        public class Characteristic
        {
            public string name { get; set; }

            public string value { get; set; }

            public string valueType { get; set; }
        }
    }

    /// <summary>
    /// The AttResponse class is the main class that contains all the nested classes related to the AT&amp;T response.
    /// </summary>
    public class AttReponse
    {
        /// <summary>
        /// The AttQualResponse class contains the external ID and a list of sites.
        /// </summary>
        public class AttQualResponse
        {
            /// <summary>
            /// Gets or sets the external ID.
            /// </summary>
            public string externalId { get; set; }

            /// <summary>
            /// Gets or sets the list of sites.
            /// </summary>
            public List<Site> site { get; set; }
        }

        /// <summary>
        /// The Site class contains the details of a site.
        /// </summary>
        public class Site
        {
            /// <summary>
            /// Gets or sets the ID of the site.
            /// </summary>
            public string id { get; set; }

            /// <summary>
            /// Gets or sets the href of the site.
            /// </summary>
            public string href { get; set; }

            /// <summary>
            /// Gets or sets the description of the site.
            /// </summary>
            public string description { get; set; }

            /// <summary>
            /// Gets or sets the interaction date.
            /// </summary>
            public DateTime interactionDate { get; set; }

            /// <summary>
            /// Gets or sets the interaction date complete.
            /// </summary>
            public DateTime interactionDateComplete { get; set; }

            /// <summary>
            /// Gets or sets the interaction status.
            /// </summary>
            public string interactionStatus { get; set; }

            /// <summary>
            /// Gets or sets the place.
            /// </summary>
            public Place place { get; set; }

            /// <summary>
            /// Gets or sets the service availability.
            /// </summary>
            public ServiceAvailability serviceAvailability { get; set; }
        }

        /// <summary>
        /// The Characteristic class contains the name and value of a characteristic.
        /// </summary>
        public class Characteristic
        {
            /// <summary>
            /// Gets or sets the name of the characteristic.
            /// </summary>
            public string name { get; set; }

            /// <summary>
            /// Gets or sets the value of the characteristic.
            /// </summary>
            public string value { get; set; }
        }

        /// <summary>
        /// The Place class contains the ID, href and a list of characteristics of a place.
        /// </summary>
        public class Place
        {
            /// <summary>
            /// Gets or sets the ID of the place.
            /// </summary>
            public string id { get; set; }

            /// <summary>
            /// Gets or sets the href of the place.
            /// </summary>
            public string href { get; set; }

            /// <summary>
            /// Gets or sets the list of characteristics of the place.
            /// </summary>
            public List<Characteristic> characteristic { get; set; }
        }

        /// <summary>
        /// The Service class contains the details of a service.
        /// </summary>
        public class Service
        {
            /// <summary>
            /// Gets or sets the ID of the service.
            /// </summary>
            public string id { get; set; }

            /// <summary>
            /// Gets or sets the href of the service.
            /// </summary>
            public string href { get; set; }

            /// <summary>
            /// Gets or sets the name of the service.
            /// </summary>
            public string name { get; set; }

            /// <summary>
            /// Gets or sets the availability of the service.
            /// </summary>
            public string availability { get; set; }

            /// <summary>
            /// Gets or sets the serviceability date.
            /// </summary>
            public DateTime serviceabilityDate { get; set; }

            /// <summary>
            /// Gets or sets the list of service specifications.
            /// </summary>
            public List<ServiceSpecification> serviceSpecification { get; set; }
        }

        /// <summary>
        /// The ServiceAvailability class contains a list of services.
        /// </summary>
        public class ServiceAvailability
        {
            /// <summary>
            /// Gets or sets the list of services.
            /// </summary>
            public List<Service> service { get; set; }
        }

        /// <summary>
        /// The ServiceSpecification class contains the details of a service specification.
        /// </summary>
        public class ServiceSpecification
        {
            /// <summary>
            /// Gets or sets the ID of the service specification.
            /// </summary>
            public string id { get; set; }

            /// <summary>
            /// Gets or sets the availability of the service specification.
            /// </summary>
            public string availability { get; set; }

            /// <summary>
            /// Gets or sets the href of the service specification.
            /// </summary>
            public string href { get; set; }

            /// <summary>
            /// Gets or sets the name of the service specification.
            /// </summary>
            public string name { get; set; }

            /// <summary>
            /// Gets or sets the list of characteristics of the service specification.
            /// </summary>
            public List<Characteristic> characteristic { get; set; }
        }

        /// <summary>
        /// The attAltAddress class contains the details of an alternate address.
        /// </summary>
        public class attAltAddress
        {
            /// <summary>
            /// Gets or sets the ID of the alternate address.
            /// </summary>
            public string id { get; set; }

            /// <summary>
            /// Gets or sets the fault code of the alternate address.
            /// </summary>
            public string faultCode { get; set; }

            /// <summary>
            /// Gets or sets the description of the alternate address.
            /// </summary>
            public string description { get; set; }

            /// <summary>
            /// Gets or sets the end date of the alternate address.
            /// </summary>
            public DateTime endDate { get; set; }

            /// <summary>
            /// Gets or sets the list of alternate addresses.
            /// </summary>
            public alternateAddresses[] alternateAddresses { get; set; }
        }

        /// <summary>
        /// The alternateAddresses class contains the details of an alternate address.
        /// </summary>
        public class alternateAddresses
        {
            /// <summary>
            /// Gets or sets the address line of the alternate address.
            /// </summary>
            public string addressLine { get; set; }

            /// <summary>
            /// Gets or sets the unit type of the alternate address.
            /// </summary>
            public string unitType { get; set; }

            /// <summary>
            /// Gets or sets the unit value of the alternate address.
            /// </summary>
            public string unitValue { get; set; }

            /// <summary>
            /// Gets or sets the city of the alternate address.
            /// </summary>
            public string city { get; set; }

            /// <summary>
            /// Gets or sets the state of the alternate address.
            /// </summary>
            public string state { get; set; }

            /// <summary>
            /// Gets or sets the postal code of the alternate address.
            /// </summary>
            public string postalCode { get; set; }
        }
    }

    /// <summary>
    /// Represents the response from Telus, has both Address and Service Qualification classes specific to Telus
    /// </summary>
    public class TelusResponse
    {
        /// <summary>
        /// The address response from Telus class, used to query the Service Qualification API
        /// </summary>
        public class AddressResponse
        {
            /// <summary>
            /// The action of the address API: query
            /// </summary>
            public string action { get; set; }

            /// <summary>
            /// A message indicating success or failure
            /// </summary>
            public string response { get; set; }

            /// <summary>
            /// The address wrapper in the response
            /// </summary>
            public ResponseData responseData { get; set; }

            /// <summary>
            /// The response data wrapper class
            /// </summary>
            public class ResponseData
            {
                /// <summary>
                /// How many hits for a given address
                /// </summary>
                public int numhits { get; set; }

                /// <summary>
                /// List of hit addresses returned from Telus
                /// </summary>
                public List<Hit> hit { get; set; }
            }

            /// <summary>
            /// Overview information of the address in the Telus API
            /// </summary>
            public class Hit
            {
                /// <summary>
                /// Identifier for the hit address
                /// </summary>
                public string id { get; set; }

                /// <summary>
                /// Accuracy score, IE 99
                /// </summary>
                public string score { get; set; }

                /// <summary>
                /// 1 line address info, IE: 2800 RAMSDEN ROAD SOOKE BC V9Z0J9
                /// </summary>
                public string address { get; set; }

                /// <summary>
                /// Who the hit address came from, IE: Telus
                /// </summary>
                public string source { get; set; }

                /// <summary>
                /// When the address was last updated
                /// </summary>
                public DateTime lastUpdated { get; set; }

                /// <summary>
                /// Actual Address information
                /// </summary>
                public Payload payload { get; set; }
            }

            public class ReferenceId
            {
                public string fmsId { get; set; }
                public string locGrpId { get; set; }
                public string locBuildingId { get; set; }
            }

            /// <summary>
            /// Location in lat/long coordinates
            /// </summary>
            public class Location
            {
                /// <summary>
                /// Lattitude
                /// </summary>
                public double lat { get; set; }

                /// <summary>
                /// Longtitude
                /// </summary>
                public double lon { get; set; }
            }

            /// <summary>
            /// Payload class of the hit address information
            /// </summary>
            public class Payload
            {
                /// <summary>
                /// Payload identifier
                /// </summary>
                public string id { get; set; }

                public ReferenceId referenceId { get; set; }

                /// <summary>
                /// For Suite, Bldg etc
                /// </summary>
                public string unit { get; set; }

                /// <summary>
                /// Floor 1 etc.
                /// </summary>
                public string floor { get; set; }

                /// <summary>
                /// Prefix to the street number
                /// </summary>
                public string streetNumberPrefix { get; set; }

                /// <summary>
                /// Street number of the address
                /// </summary>
                public string streetNumber { get; set; }

                /// <summary>
                /// Street number suffix
                /// </summary>
                public string streetNumberSuffix { get; set; }

                /// <summary>
                /// Direction prefix like N, E, S, SW etc.
                /// </summary>
                public string dirPrefix { get; set; }

                /// <summary>
                /// The type of street prefix
                /// </summary>
                public string streetTypePrefix { get; set; }

                /// <summary>
                /// Actual street name
                /// </summary>
                public string streetName { get; set; }

                /// <summary>
                /// Street Type Suffix
                /// </summary>
                public string streetTypeSuffix { get; set; }

                /// <summary>
                /// Direction suffix like the prefix values
                /// </summary>
                public string dirSuffix { get; set; }

                /// <summary>
                /// City on the address
                /// </summary>
                public string city { get; set; }

                /// <summary>
                /// Province, BC, ON etc.
                /// </summary>
                public string province { get; set; }

                /// <summary>
                /// The Canadian postal code
                /// </summary>
                public string postalCode { get; set; }

                /// <summary>
                /// The type of building if there is one
                /// </summary>
                public string buildingType { get; set; }

                /// <summary>
                /// Country, Ca/Canada
                /// </summary>
                public string country { get; set; }

                /// <summary>
                /// Location by lat/long coords
                /// </summary>
                public Location location { get; set; }

                /// <summary>
                /// The accuracy of the address return by a score IE 99
                /// </summary>
                public string locationAccuracyScore { get; set; }

                /// <summary>
                /// IE: ENCEPTA
                /// </summary>
                public string locationProvider { get; set; }

                /// <summary>
                /// Timestamp for location update
                /// </summary>
                public string locationUpdateTs { get; set; }
            }
        }

        /// <summary>
        /// The service qualification response from Telus given an address ID from the Address API
        /// </summary>
        public class ServiceQualificationResponse
        {
            /// <summary>
            /// ID of the qualification result
            /// </summary>
            public long Id { get; set; }

            /// <summary>
            /// qualified or not-qualified - if at least one service/product qualifies, this will be qualified
            /// </summary>
            public string QualificationResult { get; set; }

            /// <summary>
            /// serviceQualification
            /// </summary>
            public string ExternalId { get; set; }

            /// <summary>
            /// What the request was, Service Qualification
            /// </summary>
            public string Description { get; set; }

            /// <summary>
            /// List of the services and their qualification results
            /// </summary>
            public List<ServiceQualificationItemResult> ServiceQualificationItem { get; set; }

            /// <summary>
            /// A single service with wrapper information
            /// </summary>
            public class ServiceQualificationItemResult
            {
                /// <summary>
                /// ID of the service
                /// </summary>
                public long Id { get; set; }

                /// <summary>
                /// Whether the service is qualified or not-qualified
                /// </summary>
                public string QualificationResult { get; set; }

                /// <summary>
                /// When the service is expected to become available
                /// </summary>
                public string ExpectedServiceAvailabilityDate { get; set; }

                /// <summary>
                /// The service specification/name object wrapper
                /// </summary>
                public ServiceSpecification ServiceSpecification { get; set; }

                /// <summary>
                /// Information about the service via place and charateristical data
                /// </summary>
                public Service Service { get; set; }
            }

            /// <summary>
            /// The name of the service specified
            /// </summary>
            public class ServiceSpecification
            {
                /// <summary>
                /// Actual name, GPON, lte, wireless etc.
                /// </summary>
                public string Name { get; set; }
            }

            /// <summary>
            /// The different characteristics about the service and its place information
            /// </summary>
            public class Service
            {
                /// <summary>
                /// List of the characteristics of the service
                /// </summary>
                public List<Characteristic> Characteristic { get; set; }

                /// <summary>
                /// List of the place information about the service
                /// </summary>
                public List<Place> Place { get; set; }
            }

            /// <summary>
            /// Characteristic information. IE: dropStatus = Constructed
            /// </summary>
            public class Characteristic
            {
                /// <summary>
                /// Name of the Characteristic
                /// </summary>
                public string Name { get; set; }

                /// <summary>
                /// Value of the Characteristic
                /// </summary>
                public object Value { get; set; } // Using object to handle different types (string, bool, numeric)
            }

            /// <summary>
            /// Place information, usually just an installation address id
            /// </summary>
            public class Place
            {
                /// <summary>
                /// The role, IE installationAddress
                /// </summary>
                public string Role { get; set; }

                /// <summary>
                /// The id for the role
                /// </summary>
                public object Id { get; set; } // Using object to handle both string and long types
            }
        }
    }

    /// <summary>
    /// The SpectrumResponse class is a part of the Quoting Engine API. It is used to store and manage the response received from the Spectrum service after a quote request.
    /// </summary>
    public class SpectrumResponse
    {
        /// <summary>
        /// The SpectrumPrequalReponse class is used to store and manage the prequalification response received from the Spectrum service.
        /// </summary>
        public class SpectrumPrequalReponse
        {
            /// <summary>
            /// Gets or sets the client ID.
            /// </summary>
            public string ClientId { get; set; }

            /// <summary>
            /// Gets or sets the client tracking ID.
            /// </summary>
            public string ClientTrackingId { get; set; }

            /// <summary>
            /// Gets or sets the service return status.
            /// </summary>
            public ServiceReturnStatus ServiceReturnStatus { get; set; }

            /// <summary>
            /// Gets or sets the carrier serviceability SMB result.
            /// </summary>
            public CarrierServiceabilitySMBResult CarrierServiceabilitySMBResult { get; set; }
        }

        /// <summary>
        /// The ServiceReturnStatus class is used to store and manage the status of the service return.
        /// </summary>
        public class ServiceReturnStatus
        {
            /// <summary>
            /// Gets or sets the response code.
            /// </summary>
            public int ResponseCode { get; set; }

            /// <summary>
            /// Gets or sets the response message.
            /// </summary>
            public string ResponseMessage { get; set; }

            /// <summary>
            /// Gets or sets the number of requests used in the current period.
            /// </summary>
            public int CurrentPeriodRequestsUsed { get; set; }

            /// <summary>
            /// Gets or sets the number of requests available in the current period.
            /// </summary>
            public int CurrentPeriodRequestsAvailable { get; set; }
        }

        /// <summary>
        /// The CarrierServiceabilitySMBResult class is used to store and manage the result of the carrier serviceability SMB.
        /// </summary>
        public class CarrierServiceabilitySMBResult
        {
            /// <summary>
            /// Gets or sets the address status.
            /// </summary>
            public AddressStatus AddressStatus { get; set; }

            /// <summary>
            /// Gets or sets the client address key.
            /// </summary>
            public string ClientAddressKey { get; set; }

            /// <summary>
            /// Gets or sets the request number.
            /// </summary>
            public int RequestNumber { get; set; }

            /// <summary>
            /// Gets or sets the validated address.
            /// </summary>
            public ValidatedAddress ValidatedAddress { get; set; }

            /// <summary>
            /// Gets or sets the request address.
            /// </summary>
            public object RequestAddress { get; set; }

            /// <summary>
            /// Gets or sets the serviceability SMB.
            /// </summary>
            public ServiceabilitySMB ServiceabilitySMB { get; set; }
        }

        /// <summary>
        /// The ServiceabilitySMB class is used to store and manage the serviceability SMB.
        /// </summary>
        public class ServiceabilitySMB
        {
            /// <summary>
            /// Gets or sets the fiber status.
            /// </summary>
            public string FiberStatus { get; set; }

            /// <summary>
            /// Gets or sets the coax serviceability color.
            /// </summary>
            public string CoaxServiceabilityColor { get; set; }

            /// <summary>
            /// Gets or sets the LATA.
            /// </summary>
            public string Lata { get; set; }

            /// <summary>
            /// Gets or sets the CLLI code.
            /// </summary>
            public string ClliCode { get; set; }

            /// <summary>
            /// Gets or sets the legacy footprint.
            /// </summary>
            public string LegacyFootprint { get; set; }
        }

        /// <summary>
        /// The AddressStatus class is used to store and manage the status of the address.
        /// </summary>
        public class AddressStatus
        {
            /// <summary>
            /// Gets or sets the status code.
            /// </summary>
            public int StatusCode { get; set; }

            /// <summary>
            /// Gets or sets the status message.
            /// </summary>
            public string StatusMessage { get; set; }
        }

        /// <summary>
        /// The ValidatedAddress class is used to store and manage the validated address.
        /// </summary>
        public class ValidatedAddress
        {
            /// <summary>
            /// Gets or sets the first line of the address.
            /// </summary>
            public string Address1 { get; set; }

            /// <summary>
            /// Gets or sets the second line of the address.
            /// </summary>
            public string Address2 { get; set; }

            /// <summary>
            /// Gets or sets the city.
            /// </summary>
            public string City { get; set; }

            /// <summary>
            /// Gets or sets the state.
            /// </summary>
            public string State { get; set; }

            /// <summary>
            /// Gets or sets the zip code.
            /// </summary>
            public string ZipCode { get; set; }
        }
    }

    /// <summary>
    /// The WindstreamResponse class is a part of the Quoting Engine API that handles the responses from the Windstream carrier.
    /// </summary>
    public class WindstreamResponse
    {
        /// <summary>
        /// The WindstreamPrequalResponse class represents the pre-qualification response from the Windstream carrier.
        /// </summary>
        public class SuccessWindstreamResponse : BaseWindstreamResponse
        {
            /// <summary>
            /// Gets or sets the qualification details of the pre-qualification response.
            /// </summary>
            [JsonProperty("qualification")]
            public Qualification Qualification { get; set; }

            /// <summary>
            /// Gets or sets the address information of the pre-qualification response.
            /// </summary>
            [JsonProperty("addressInfo")]
            public AddressInfo[] AddressInfo { get; set; }

            //[JsonProperty("addressInfo")]
            //public System.Text.Json.JsonElement[][] AddressInfo { get; set; }

            /// <summary>
            /// Gets or sets the price details of the pre-qualification response.
            /// </summary>
            [JsonProperty("price")]
            public Price Price { get; set; }
        }

        public class BaseWindstreamResponse
        {
            /// <summary>
            /// Gets or sets the status of the pre-qualification response.
            /// </summary>
            [JsonProperty("status")]
            public string Status { get; set; }

            /// <summary>
            /// Gets or sets the message of the pre-qualification response.
            /// </summary>
            [JsonProperty("message")]
            public string Message { get; set; }
        }

        /// <summary>
        /// The Qualification class represents the qualification details in the pre-qualification response.
        /// </summary>
        [Serializable]
        public class Qualification
        {
            /// <summary>
            /// Gets or sets a value indicating whether the address is qualified for the service.
            /// </summary>
            [JsonProperty("qualified")]
            public bool Qualified { get; set; }

            /// <summary>
            /// Gets or sets the maximum bandwidth available at the address.
            /// </summary>
            [JsonProperty("maxBandwidth")]
            public string MaxBandwidth { get; set; }

            /// <summary>
            /// Gets or sets the chipset information.
            /// </summary>
            [JsonProperty("chipset")]
            public string Chipset { get; set; }
        }

        /// <summary>
        /// The AddressInfo class represents the address information in the pre-qualification response.
        /// </summary>
        [Serializable]
        public class AddressInfo
        {
            /// <summary>
            /// Gets or sets the type of the address.
            /// </summary>
            [JsonProperty("type")]
            public string Type { get; set; }

            /// <summary>
            /// Gets or sets the street number of the address.
            /// </summary>
            [JsonProperty("sano")]
            public string Sano { get; set; }

            /// <summary>
            /// Gets or sets the street direction of the address.
            /// </summary>
            [JsonProperty("sasd")]
            public string Sasd { get; set; }

            /// <summary>
            /// Gets or sets the street name of the address.
            /// </summary>
            [JsonProperty("sasn")]
            public string Sasn { get; set; }

            /// <summary>
            /// Gets or sets the street type of the address.
            /// </summary>
            [JsonProperty("sath")]
            public string Sath { get; set; }

            /// <summary>
            /// Gets or sets the street suffix of the address.
            /// </summary>
            [JsonProperty("sass")]
            public string Sass { get; set; }

            /// <summary>
            /// Gets or sets the location description of the address.
            /// </summary>
            [JsonProperty("ld")]
            public string Ld { get; set; }

            /// <summary>
            /// Gets or sets the location value of the address.
            /// </summary>
            [JsonProperty("lv")]
            public string Lv { get; set; }

            /// <summary>
            /// Gets or sets the city of the address.
            /// </summary>
            [JsonProperty("city")]
            public string City { get; set; }

            /// <summary>
            /// Gets or sets the state of the address.
            /// </summary>
            [JsonProperty("state")]
            public string State { get; set; }

            /// <summary>
            /// Gets or sets the zip code of the address.
            /// </summary>
            [JsonProperty("zip")]
            public string Zip { get; set; }
        }

        /// <summary>
        /// The Price class represents the price details in the pre-qualification response.
        /// </summary>
        [Serializable]
        public class Price
        {
            /// <summary>
            /// Gets or sets the description of the price.
            /// </summary>
            [JsonProperty("description")]
            public string Description { get; set; }

            /// <summary>
            /// Gets or sets the monthly recurring charge (MRC).
            /// </summary>
            [JsonProperty("mrc")]
            public string Mrc { get; set; }

            /// <summary>
            /// Gets or sets the non-recurring charge (NRC).
            /// </summary>
            [JsonProperty("nrc")]
            public string Nrc { get; set; }
        }
    }

    [Serializable]
    public class VerizonV2Response
    {
        public string messageId { get; set; }

        public string externalId { get; set; }

        public string productOfferingQualificationDate { get; set; }

        public string description { get; set; }

        public string state { get; set; }

        public string qualificationResult { get; set; }

        public string apiVersion { get; set; }

        [JsonProperty("@baseType")]
        public string baseType { get; set; }

        [JsonProperty("@type")]
        public string type { get; set; }

        [JsonProperty("@schemaLocation")]
        public string schemaLocation { get; set; }

        public List<BBProductOfferingQualificationItem> productOfferingQualificationItem { get; set; }

        public List<EbondedCarrierRequest.Verizon.RelatedParty> relatedParty { get; set; }

        [Serializable]
        public class BBProductOfferingQualificationItem
        {
            public string id { get; set; }

            public string qualificationItemResult { get; set; }

            public List<BBEligibilityUnavailabilityReason> eligibilityUnavailabilityReason { get; set; }

            public BBProductOffering productOffering { get; set; }

            public BBProduct product { get; set; }

            [Serializable]
            public class BBEligibilityUnavailabilityReason
            {
                public string code { get; set; }

                public string label { get; set; }
            }

            [Serializable]
            public class BBProductOffering
            {
                public string id { get; set; }

                public string name { get; set; }
            }

            [Serializable]
            public class BBProduct
            {
                public string id { get; set; }

                public string name { get; set; }

                public List<BBProdCharacteristic> productCharacteristic { get; set; }

                public List<BBPlace> place { get; set; }

                [Serializable]
                public class BBProdCharacteristic
                {
                    public string name { get; set; }

                    public string value { get; set; }
                }

                [Serializable]
                public class BBPlace
                {
                    public string role { get; set; }

                    public string state { get; set; }

                    public string qualificationItemResult { get; set; }

                    public BBGeographicAddress geographicAddress { get; set; }

                    public string uspsAddress { get; set; }

                    [Serializable]
                    public class BBGeographicAddress
                    {
                        public string addressId { get; set; }

                        public string locusId { get; set; }

                        public string houseNumber { get; set; }

                        public string houseNumberSuffix { get; set; }

                        public string streetPrefix { get; set; }

                        public string streetName { get; set; }

                        public string streetSuffix { get; set; }

                        public string thoroughfare { get; set; }

                        public List<BBGeographicSubAddress> geographicSubAddress { get; set; }

                        [Serializable]
                        public class BBGeographicSubAddress
                        {
                            public string addressId { get; set; }

                            public string subUnitType { get; set; }

                            public string subUnitValue { get; set; }

                            public string levelType { get; set; }

                            public string levelNumber { get; set; }

                            public string structureType { get; set; }

                            public string structureValue { get; set; }
                        }
                        
                        public List<BBGeographicLocation> geographicLocation { get; set; }

                        public class BBGeographicLocation
                        {
                            public List<BBGeometry> geometry { get; set; }

                            public class BBGeometry
                            {
                                public string latitude { get; set; }

                                public string longitude { get; set; }
                            }
                        }

                        public string city { get; set; }

                        public string zipCode { get; set; }

                        public string country { get; set; }

                        public string stateOrProvince { get; set; }
                    }
                }
            }
        }
    }

    #region Mobility
    /// <summary>
    /// MobilityGatewayResponse is used to store and manage the respose received from the GEMM Api
    /// </summary>
    public class MobilityGatewayResponse
    {
        public Responsedetail responseDetail { get; set; }
        public string carrierKey { get; set; }
        public string requestType { get; set; }
        public DateTime transactionDateTime { get; set; }
        public string transactionKey { get; set; }
        public Result result { get; set; }

        public class Responsedetail
        {
            public string latitude { get; set; }
            public string longitude { get; set; }
            public string roamingStatus { get; set; }
            public string gmtDstOffset { get; set; }
            public string siteDistance { get; set; }
            public string distanceUnit { get; set; }
            public Status status { get; set; }
            public Bands bands { get; set; }
            public int callbackCount { get; set; }
            public int maxCallbackThreshold { get; set; }
            public object[] domesticCoverages { get; set; }
            public object[] fwaCoverages { get; set; }
        }

        public class Status
        {
            public string status3G { get; set; }
            public string status4G { get; set; }
            public string status5G { get; set; }
        }

        public class Bands
        {
            public string gsmSignal { get; set; }
            public string umtsSignal { get; set; }
            public string nbiotMidBand { get; set; }
            public string bandU1900 { get; set; }
            public string bandU2100 { get; set; }
            public string bandL600 { get; set; }
            public string nbiotLowBand { get; set; }
            public string lteband4Signal { get; set; }
            public string lteband2Signal { get; set; }
            public string lteband12Signal { get; set; }
            public string bandN600_5Gnsa { get; set; }
            public string bandN2500_5Gsa { get; set; }
            public string bandN600_5Gsa { get; set; }
        }

        public class Result
        {
            public string status { get; set; }
            public Message[] messages { get; set; }
        }

        public class Message
        {
            public string code { get; set; }
            public string gatewayMessage { get; set; }
        }
    }

    /// <summary>
    /// Wrapper class to store the Verizon FWA Response
    /// </summary>
    public class VerizonFWAEbondedResponse : EbondedCarrierResponse
    {
        /// <summary>
        /// The deserialized response from Verizon
        /// </summary>
        public new VerizonFWAResponse PrequalResponse { get; set; }

        /// <summary>
        /// The raw string result from Verizon
        /// </summary>
        public string APIResult { get; set; }

        /// <summary>
        /// Whether or not the API call was successful, does not indicate qualification
        /// </summary>
        public new bool IsSuccessful { get; set; }
    }

    /// <summary>
    /// The deserialized/mapped response from Verizon FWA API
    /// </summary>
    public class VerizonFWAResponse
    {
        /// <summary>
        /// Message ID for the Verizon Request - From the Request
        /// </summary>
        public string messageId { get; set; }

        /// <summary>
        /// External ID - Granite Quote Location Product ID - From the Request
        /// </summary>
        public string externalId { get; set; }

        /// <summary>
        /// The Date Time of the Product Offering Qualification Request - From the Request
        /// </summary>
        public string productOfferingQualificationDate { get; set; }

        /// <summary>
        /// Qualification for WIRELESSACCESS Product Offering - From the Request
        /// </summary>
        public string description { get; set; }

        /// <summary>
        /// What state the request is in, IE: done
        /// </summary>
        public string state { get; set; }

        /// <summary>
        /// Whether the address is qualified
        /// </summary>
        public string qualificationResult { get; set; }

        /// <summary>
        /// List of product offering prequalification results
        /// </summary>
        public List<FWAProductOfferingQualificationItem> productOfferingQualificationItem { get; set; }

        /// <summary>
        /// List of Company Information - From the Request
        /// </summary>
        public List<EbondedCarrierRequest.Verizon.RelatedParty> relatedParty { get; set; }        
    }

    /// <summary>
    /// Wrapper class for the product offering prequalification results
    /// </summary>
    [Serializable]
    public class FWAProductOfferingQualificationItem
    {
        /// <summary>
        /// Whether the address was qualified for a product
        /// </summary>
        public string qualificationItemResult { get; set; }

        /// <summary>
        /// Product offering details
        /// </summary>
        public ProductOffering productOffering { get; set; }

        /// <summary>
        /// The Product wrapper class with product qualification information
        /// </summary>
        public Product product { get; set; }

        /// <summary>
        /// Class representing the product offering details
        /// </summary>
        [Serializable]
        public class ProductOffering
        {
            /// <summary>
            /// Product offering ID
            /// </summary>
            public string id { get; set; }

            /// <summary>
            /// Product offering name
            /// </summary>
            public string name { get; set; }
        }

        /// <summary>
        /// Class representing the product details
        /// </summary>
        [Serializable]
        public class Product
        {
            /// <summary>
            /// Product ID
            /// </summary>
            public string id { get; set; }

            /// <summary>
            /// Product name
            /// </summary>
            public string name { get; set; }

            /// <summary>
            /// The specific information about the product
            /// </summary>
            public List<ProdConfiguration> prodConfiguration { get; set; }

            /// <summary>
            /// List of place/addresses that are associated to the qualified products
            /// </summary>
            public List<Place> place { get; set; }

            /// <summary>
            /// Class representing the product configuration details
            /// </summary>
            [Serializable]
            public class ProdConfiguration
            {
                /// <summary>
                /// List of the different wireless capabilities the address is capable of, IE 4G and/or 5G
                /// </summary>
                public List<FixedWirelessCapable> fixedWirelessCapable { get; set; }

                /// <summary>
                /// List of the 4G speeds
                /// </summary>
                [JsonProperty("4GAvailableSpeeds")]
                public List<AvailableSpeed> _4GAvailableSpeeds { get; set; }

                /// <summary>
                /// List of the 5G speeds
                /// </summary>
                [JsonProperty("5GCbandAvailableSpeeds")]
                public List<AvailableSpeed> _5GCbandAvailableSpeeds { get; set; }

                /// <summary>
                /// Class representing the wireless capabilities
                /// </summary>
                [Serializable]
                public class FixedWirelessCapable
                {
                    /// <summary>
                    /// 4G or 5G
                    /// </summary>
                    public string value { get; set; }
                }

                /// <summary>
                /// Class representing the available speeds
                /// </summary>
                [Serializable]
                public class AvailableSpeed
                {
                    /// <summary>
                    /// Speed value, e.g., 10 Mbps, 200 Mbps etc.
                    /// </summary>
                    public string value { get; set; }
                }
            }

            /// <summary>
            /// Class representing the place information wrapper for the address
            /// </summary>
            [Serializable]
            public class Place
            {
                /// <summary>
                /// Role of the place, e.g., installationAddress
                /// </summary>
                public string role { get; set; }

                /// <summary>
                /// State of the request, e.g., done
                /// </summary>
                public string state { get; set; }

                /// <summary>
                /// Whether the place was qualified or not
                /// </summary>
                public string qualificationItemResult { get; set; }

                /// <summary>
                /// Geographic address details
                /// </summary>
                public GeographicAddress geographicAddress { get; set; }

                /// <summary>
                /// USPS formatted address
                /// </summary>
                public string uspsAddress { get; set; }

                /// <summary>
                /// Flag indicating whether to return all sublocations
                /// </summary>
                public bool returnAllSublocs { get; set; }

                /// <summary>
                /// Flag indicating whether the address was from type-ahead
                /// </summary>
                public bool fromTypeAhead { get; set; }

                /// <summary>
                /// Class representing the geographic address details
                /// </summary>
                [Serializable]
                public class GeographicAddress
                {
                    /// <summary>
                    /// Address ID
                    /// </summary>
                    public string addressId { get; set; }

                    /// <summary>
                    /// House number
                    /// </summary>
                    public string houseNumber { get; set; }

                    /// <summary>
                    /// House number suffix
                    /// </summary>
                    public string houseNumberSuffix { get; set; }

                    /// <summary>
                    /// Street prefix
                    /// </summary>
                    public string streetPrefix { get; set; }

                    /// <summary>
                    /// Street name
                    /// </summary>
                    public string streetName { get; set; }

                    /// <summary>
                    /// Street suffix
                    /// </summary>
                    public string streetSuffix { get; set; }

                    /// <summary>
                    /// Thoroughfare
                    /// </summary>
                    public string thoroughfare { get; set; }

                    /// <summary>
                    /// List of geographic sub-addresses
                    /// </summary>
                    public List<VerizonGeographicSubAddress> geographicSubAddress { get; set; }

                    /// <summary>
                    /// List of geographic locations
                    /// </summary>
                    public List<GeographicLocation> geographicLocation { get; set; }

                    /// <summary>
                    /// City
                    /// </summary>
                    public string city { get; set; }

                    /// <summary>
                    /// Zip code
                    /// </summary>
                    public string zipCode { get; set; }

                    /// <summary>
                    /// Country
                    /// </summary>
                    public string country { get; set; }

                    /// <summary>
                    /// State or province
                    /// </summary>
                    public string stateOrProvince { get; set; }

                    /// <summary>
                    /// Class representing the geographic sub-address details
                    /// </summary>
                    [Serializable]
                    public class VerizonGeographicSubAddress
                    {
                        /// <summary>
                        /// Sub-address ID
                        /// </summary>
                        public string addressId { get; set; }

                        /// <summary>
                        /// Sub-unit type
                        /// </summary>
                        public string subUnitType { get; set; }

                        /// <summary>
                        /// Sub-unit value
                        /// </summary>
                        public string subUnitValue { get; set; }

                        /// <summary>
                        /// Level type
                        /// </summary>
                        public string levelType { get; set; }

                        /// <summary>
                        /// Level number
                        /// </summary>
                        public string levelNumber { get; set; }

                        /// <summary>
                        /// Structure type
                        /// </summary>
                        public string structureType { get; set; }

                        /// <summary>
                        /// Structure value
                        /// </summary>
                        public string structureValue { get; set; }
                    }

                    /// <summary>
                    /// Class representing the geographic location details
                    /// </summary>
                    [Serializable]
                    public class GeographicLocation
                    {
                        /// <summary>
                        /// List of geometry details
                        /// </summary>
                        public List<Geometry> geometry { get; set; }

                        /// <summary>
                        /// Class representing the geometry details
                        /// </summary>
                        [Serializable]
                        public class Geometry
                        {
                            /// <summary>
                            /// Latitude
                            /// </summary>
                            public string latitude { get; set; }

                            /// <summary>
                            /// Longitude
                            /// </summary>
                            public string longitude { get; set; }
                        }
                    }
                }
            }
        }
    }

    #endregion
}
