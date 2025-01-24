#region Using
using System;
using System.Collections.Generic;
#endregion

namespace Domain.Model
{
    /// <summary>
    /// This class is a wrapper for the CMS API response. It contains the status, error message, timestamp, and data of the response.
    /// </summary>
    public class CmsApiResponseWrapper
    {
        /// <summary>
        /// Default constructor for the CmsApiResponseWrapper class.
        /// </summary>
        public CmsApiResponseWrapper() { }

        /// <summary>
        /// Overloaded constructor for the CmsApiResponseWrapper class.
        /// </summary>
        /// <param name="cmsApiRequests">The list of CMS API requests.</param>
        /// <param name="error">The error message.</param>
        public CmsApiResponseWrapper(IEnumerable<CmsApiRequest> cmsApiRequests, string error)
        {
            Error = error;
            Status = "failed";
            Timestamp = DateTime.Now;

            foreach (var cmsApiRequest in cmsApiRequests)
                Data.Add(new CmsApiResponse(cmsApiRequest, error));
        }

        /// <summary>
        /// Checks if there is an error and sets the error for each CMS API response in the data.
        /// </summary>
        public void CheckError()
        {
            if (HasError)
                foreach (var cmsApiResponse in Data)
                    cmsApiResponse.SetError(Error);
        }

        /// <summary>
        /// The status of the CMS API response.
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// The error message of the CMS API response.
        /// </summary>
        public string Error { get; set; }

        /// <summary>
        /// The timestamp of the CMS API response.
        /// </summary>
        public DateTime Timestamp { get; set; }

        /// <summary>
        /// Checks if there is an error in the CMS API response.
        /// </summary>
        public bool HasError => !string.IsNullOrWhiteSpace(Status) && Status != "success";

        /// <summary>
        /// The data of the CMS API response.
        /// </summary>
        public List<CmsApiResponse> Data { get; set; } = new List<CmsApiResponse>();
    }

    /// <summary>
    /// This class represents a CMS API response. It inherits from the CmsApiRequest class and contains additional properties related to the response.
    /// </summary>
    public class CmsApiResponse : CmsApiRequest
    {
        /// <summary>
        /// Default constructor for the CmsApiResponse class.
        /// </summary>
        public CmsApiResponse() { }

        /// <summary>
        /// Overloaded constructor for the CmsApiResponse class.
        /// </summary>
        /// <param name="cmsApiRequest">The CMS API request.</param>
        /// <param name="error">The error message.</param>
        public CmsApiResponse(CmsApiRequest cmsApiRequest, string error)
            : base(cmsApiRequest)
        {
            SetError(error);
        }

        /// <summary>
        /// Sets the error for the CMS API response.
        /// </summary>
        /// <param name="error">The error message.</param>
        public void SetError(string error)
        {
            CostItemId = -1;
            Index = 1;
            Cost = 0;
            Currency = string.Empty;

            Errors.Add(error);
        }

        /// <summary>
        /// The cost item ID of the CMS API response.
        /// </summary>
        public int CostItemId { get; set; }

        /// <summary>
        /// The index of the CMS API response.
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// The cost of the CMS API response.
        /// </summary>
        public decimal Cost { get; set; }

        /// <summary>
        /// The currency of the CMS API response.
        /// </summary>
        public string Currency { get; set; }

        /// <summary>
        /// The tier of the CMS API response.
        /// </summary>
        public string Tier { get; set; }

        /// <summary>
        /// The city of the CMS API response.
        /// </summary>
        public string City { get; set; }

        /// <summary>
        /// The order type of the CMS API response.
        /// </summary>
        public string OrderType { get; set; }

        /// <summary>
        /// The volume type of the CMS API response.
        /// </summary>
        public string VolumeType { get; set; }

        /// <summary>
        /// The minimum volume of the CMS API response.
        /// </summary>
        public int? VolumeMin { get; set; }

        /// <summary>
        /// The maximum volume of the CMS API response.
        /// </summary>
        public int? VolumeMax { get; set; }

        /// <summary>
        /// The start date of the CMS API response.
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// The end date of the CMS API response.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// The MSRP of the CMS API response.
        /// </summary>
        public decimal? Msrp { get; set; }

        /// <summary>
        /// The subscription length of the CMS API response.
        /// </summary>
        public string SubscriptionLength { get; set; }

        /// <summary>
        /// The product name of the CMS API response.
        /// </summary>
        public string ProductName { get; set; }

        /// <summary>
        /// The cost unit of the CMS API response.
        /// </summary>
        public string CostUnit { get; set; }

        /// <summary>
        /// The contract name for the cost record
        /// </summary>
        public string ContractName { get; set; }

        /// <summary>
        /// Contract type for the cost record
        /// </summary>
        public string ContractType { get; set; }

        /// <summary>
        /// Checks if there are errors in the CMS API response.
        /// </summary>
        public bool HasErrors
        {
            get { return Errors.Count > 0; }
        }

        /// <summary>
        /// The list of errors in the CMS API response.
        /// </summary>
        public List<string> Errors { get; set; } = new List<string>();
    }
}
