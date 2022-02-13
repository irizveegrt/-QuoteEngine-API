using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AuthAuthorization_API.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class AuthController : ControllerBase
    {

        readonly PermissionRequirement _requirement;

        public AuthController(PermissionRequirement requirement)
        {
            _requirement = requirement;
        }

        [AllowAnonymous]
        [HttpPost("/auth/connect")]
        public IActionResult GetToken(string username, string password)//, string role)
        {
            string role = "admin";

            var isValidated = username == _requirement.Issuer && password == _requirement.Password;
            if (!isValidated)
            {
                return new JsonResult(new
                {
                    Status = false,
                    Message = "Invalid Authentication. Please send valid username and password."
                });
            }
            else
            {
                
                var claims = new Claim[] {
                    new Claim(ClaimTypes.Name, username),
                    new Claim(ClaimTypes.Role, role),
                    new Claim(ClaimTypes.Expiration, DateTime.Now.AddSeconds(_requirement.Expiration.TotalSeconds).ToString())
                };

                var token = JwtToken.BuildJwtToken(claims, _requirement);
                return new JsonResult(token);

            }
        }

    }
}
