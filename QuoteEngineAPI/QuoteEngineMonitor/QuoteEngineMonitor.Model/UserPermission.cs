using System;

namespace QuoteEngineMonitor.Model
{
    public class UserPermission
    {
        public int    EmployeeId { get; set; }
        public int    PolicyId   { get; set; }
        public string PolicyName { get; set; }
        public Guid   PolicyUid  { get; set; }
    }
}
