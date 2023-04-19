#region Using
using System;
using System.Collections.Generic;
#endregion

namespace Domain.Model
{
    public class CmsApiResponseWrapper
    {
        public CmsApiResponseWrapper() { }
        public CmsApiResponseWrapper(IEnumerable<CmsApiRequest> cmsApiRequests, string error)
        {
            Error = error;
            Status = "failed";
            Timestamp = DateTime.Now;

            foreach (var cmsApiRequest in cmsApiRequests)
                Data.Add(new CmsApiResponse(cmsApiRequest, error));
        }

        public void CheckError()
        {
            if (HasError) foreach (var cmsApiResponse in Data) cmsApiResponse.SetError(Error);
        }

        public string Status { get; set; }
        public string Error { get; set; }
        public DateTime Timestamp { get; set; }

        public bool HasError => !string.IsNullOrWhiteSpace(Status) && Status != "success";


        public List<CmsApiResponse> Data { get; set; } = new List<CmsApiResponse>();
    }

    public class CmsApiResponseWrapperVendorMap
    {
        public CmsApiResponseWrapperVendorMap() { }
        public CmsApiResponseWrapperVendorMap(IEnumerable<CmsApiRequestVendorMap> cmsApiRequests, string error)
        {
            Error = error;
            Status = "failed";
            Timestamp = DateTime.Now;

            foreach (var cmsApiRequest in cmsApiRequests)
                Data.Add(new CmsApiResponseVendorMap(cmsApiRequest, error));
        }

        public void CheckError()
        {
            if (HasError) foreach (var cmsApiResponse in Data) cmsApiResponse.SetError(Error);
        }

        public string Status { get; set; }
        public string Error { get; set; }
        public DateTime Timestamp { get; set; }

        public bool HasError => !string.IsNullOrWhiteSpace(Status) && Status != "success";


        public List<CmsApiResponseVendorMap> Data { get; set; } = new List<CmsApiResponseVendorMap>();
    }
}
