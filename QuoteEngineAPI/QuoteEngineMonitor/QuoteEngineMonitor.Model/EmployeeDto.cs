#region Using
using System;
#endregion

namespace QuoteEngineMonitor.Model
{
    public class EmployeeDto
    {
        public int       Id              { get; set; }
        public string    Name            { get; set; }
        public int?      ReportsTo       { get; set; }
        public string    Title           { get; set; }
        public DateTime? InactiveDate    { get; set; }
        public string    Phone           { get; set; }
        public string    Email           { get; set; }
        public DateTime? LastLogin       { get; set; }
        public string    GRT0DomainLogin { get; set; }
        public string    SystemId        { get; set; }
    }
}
