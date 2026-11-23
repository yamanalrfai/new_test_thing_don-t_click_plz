using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.Service;
using static SafeDrive.Core.DTOs.Auth.LoginDto;

namespace SafeDrive.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController (IAuthService AuthService): ControllerBase
    {
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login(LogonRequestDto dto)
        {
            return Ok(await AuthService.loginAsync(dto));
        }



    }
}