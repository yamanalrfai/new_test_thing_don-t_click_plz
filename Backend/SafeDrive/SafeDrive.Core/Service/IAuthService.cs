using System;
using System.Collections.Generic;
using System.Text;
using static SafeDrive.Core.DTOs.Auth.LoginDto;

namespace SafeDrive.Core.Service
{
    public interface IAuthService
    {
       public Task<LoginResponseDto> loginAsync(LogonRequestDto dto);
        
    }
}
