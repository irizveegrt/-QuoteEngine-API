#region Using
using System;
using System.Collections.Generic;
#endregion

namespace Domain.Model
{
    public class CmsApiResponseWrapper 
    {
        public string   Status    { get; set; }
        public string   Error     { get; set; }
        public DateTime Timestamp { get; set; }
        
        public List<CmsApiResponse> Data { get; set; } = new List<CmsApiResponse>();
    }

    public class CmsApiResponse : CmsApiRequest
    {
        public int     CostItemId  { get; set; }
        public int     Index       { get; set; }
        public decimal Cost        { get; set; }
        public string  Currency    { get; set; }

        public bool    HasErrors   { get; set; }
        public List<string> Errors { get; set; }
    }
}
