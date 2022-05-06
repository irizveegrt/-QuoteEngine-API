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
                Data.Add(new CmsApiResponse(cmsApiRequest, error, Data.Count+1));
        }

        public string   Status    { get; set; }
        public string   Error     { get; set; }
        public DateTime Timestamp { get; set; }

        public bool     HasError => !string.IsNullOrWhiteSpace(Status) && Status != "status";

        
        public List<CmsApiResponse> Data { get; set; } = new List<CmsApiResponse>();
    }

    public class CmsApiResponse : CmsApiRequest
    {
        public CmsApiResponse( ) { }
        public CmsApiResponse(CmsApiRequest cmsApiRequest, string error, int index) : base(cmsApiRequest)
        {
            CostItemId = -1;
            Index      = index;
            Cost       = 0;
            Currency   = string.Empty;

            Errors.Add(error);
        }

        public int     CostItemId  { get; set; } 
        public int     Index       { get; set; } 
        public decimal Cost        { get; set; }
        public string  Currency    { get; set; } 

        public bool    HasErrors   { get { return Errors.Count > 0; } }
        public List<string> Errors { get; set; } = new List<string>();
    }
}
