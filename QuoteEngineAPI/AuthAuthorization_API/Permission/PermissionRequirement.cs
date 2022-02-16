using AuthAuthorization_API;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AuthAuthorization_API
{
    public class PermissionRequirement : IAuthorizationRequirement
    {
      public List<Permission> Permissions { get; private set; }
      public string DeniedAction { get; set; }
     public string ClaimType { internal get; set; }
       public string LoginPath { get; set; } = "/auth/Connect";
      public string Issuer { get; set; }
       public string Audience { get; set; }
        public TimeSpan Expiration { get; set; }
       public SigningCredentials SigningCredentials { get; set; }

        public string Password { get; set; }

      
        /// <summary>
        /// 
        /// </summary>
        /// <param name="deniedAction"></param>
        /// <param name="permissions"></param>
        /// <param name="claimType"></param>
        /// <param name="issuer"></param>
        /// <param name="audience"></param>
        /// <param name="signingCredentials"></param>
        public PermissionRequirement(string deniedAction, List<Permission> permissions, string claimType, string issuer, string audience, SigningCredentials signingCredentials, TimeSpan expiration, string password)
        {
            ClaimType = claimType;
            DeniedAction = deniedAction;
            Permissions = permissions;
            Issuer = issuer;
            Audience = audience;
            Expiration = expiration;
            SigningCredentials = signingCredentials;
            Password = password;
        }
    }

}
