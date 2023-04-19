#region Using
using System;
using System.Collections.Generic;
#endregion

namespace Domain.Model
{
    public class CmsApiResponseWrapper 
    {
        public CmsApiResponseWrapper( ) { } 
        public CmsApiResponseWrapper(IEnumerable<CmsApiRequest> cmsApiRequests, string error)
        {
            Error     = error;
            Status    = "failed";
            Timestamp = DateTime.Now;

            foreach (var cmsApiRequest in cmsApiRequests)
                Data.Add(new CmsApiResponse(cmsApiRequest, error));
        }

        public void CheckError( )
        {
            if (HasError) foreach (var cmsApiResponse in Data) cmsApiResponse.SetError(Error);
        }

        public string   Status    { get; set; }
        public string   Error     { get; set; }
        public DateTime Timestamp { get; set; }

        public bool     HasError => !string.IsNullOrWhiteSpace(Status) && Status != "success";

        
        public List<CmsApiResponse> Data { get; set; } = new List<CmsApiResponse>();
    }

    public class CmsApiResponse : CmsApiRequest
    {
        public CmsApiResponse( ) { }
        public CmsApiResponse(CmsApiRequest cmsApiRequest, string error) : base(cmsApiRequest)
        {
            SetError(error);
        }

        public void SetError(string error)
        {
            CostItemId = -1;
            Index      = 1;
            Cost       = 0;
            Currency   = string.Empty;

            Errors.Add(error);
        }

        public int     CostItemId  { get; set; } 
        public int     Index       { get; set; } 
        public decimal Cost        { get; set; }
        public string  Currency    { get; set; }
        
        public  string Tier { get; set; }

        public string City { get; set; }

        public string OrderType { get; set; }

        public string VolumeType { get; set; }

        public int? VolumeMin { get; set; }

        public int? VolumeMax { get; set; }

        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public decimal? Msrp { get; set; }
        public string SubscriptionLength { get; set; }
        public string ProductName { get; set; }
        public string CostUnit { get; set; }


        #region vendorMap
        public string externalProviderName { get; set; }
        public string cmsVendorName { get; set; }
        public string graniteNetwork { get; set; }
        
        #endregion


        public bool    HasErrors   { get { return Errors.Count > 0; } }
        public List<string> Errors { get; set; } = new List<string>();
    }
}
