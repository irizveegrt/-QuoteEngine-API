#region Using
using System;
using Newtonsoft.Json;
#endregion

namespace QuoteEngineMonitor.Model
{
    [JsonObject(MemberSerialization.OptIn)]
    public class AppException 
    {
        public AppException( )
        {
            Id                = Guid.NewGuid().ToString();
            OccurenceDateTime = DateTime.Now.ToString();
        }

        public override string ToString() => JsonConvert.SerializeObject(this);

        [JsonProperty]
        public int    ErrorCode         { get; set; }
        [JsonProperty]
        public string ErrorMessage      { get; set; }
        [JsonProperty]
        public string Id                { get; set; }
        public string OccurenceDateTime { get; set; }
    }
}
