using SafeDrive.Core.DTOs.Auth;
using System;
using System.Collections.Generic;
using System.Text;
using static SafeDrive.Core.DTOs.Auth.LoginDto;

namespace SafeDrive.Core.Service
{
    public interface IAuthService
    {
      Task<LoginResponseDto> loginAsync(LogonRequestDto dto);
      Task ChangePasswordAsync( int userId,ChangePasswordDto dto);
      Task EnsureAuthenticatedAccessAsync(int userId, bool isPasswordChangeRequest);

    }
}
