#region Using
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
#endregion

namespace QuoteEngineMonitor.Model
{
    public class UserDto : EmployeeDto
    {
        public static UserDto FromEmployee(EmployeeDto dto)
        {
            return new UserDto { Id              = dto.Id,
                                 Name            = dto.Name,
                                 ReportsTo       = dto.ReportsTo,
                                 Title           = dto.Title,
                                 InactiveDate    = dto.InactiveDate,
                                 Phone           = dto.Phone,
                                 Email           = dto.Email,
                                 LastLogin       = dto.LastLogin,
                                GRT0DomainLogin = dto.GRT0DomainLogin,
                                SystemId        = dto.SystemId      };
        }

        public string FirstName => (!string.IsNullOrEmpty(Name)? Name.Split(' ')[0]: "");
        public string LastName => (!string.IsNullOrEmpty(Name) ? Name.Split(' ')[1] : "");

        // Don't deserialize this property. In fact, always set it to null after deserialization.
        [JsonProperty(Required = Required.Default)]
        public UserDto ImpersonatedUser { get; set; }

        [JsonIgnore]
        public UserDto ActivePersona { get { return ImpersonatedUser ?? this; } }

        public IEnumerable<UserRole> Roles { get; set; } = new List<UserRole>();
        public IEnumerable<string> Permissions { get; set; } = new List<string>();

        public bool HasPermission(string permissionUID)
        {
            return Permissions.Any(userPermission => userPermission == permissionUID);
        }
    }
}
