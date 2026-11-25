using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Repository;
using System;
using System.Collections.Generic;
using System.Text;
using static SafeDrive.Core.DTOs.Auth.LoginDto;
using static SafeDrive.Core.Service.IAuthService;

namespace SafeDrive.Infra.Service
{
    public class AuthService(IUserRepository userReop, IPasswordHasher passwordHasher, ITokenService tokenService)
            : IAuthService
    {
        public Task ChangePasswordAsync(int userId, ChangePasswordDto dto)
        {
            throw new NotImplementedException();
        }

        public async Task<LoginResponseDto> loginAsync(LogonRequestDto dto)
        {
            var user = await userReop.GetUserByEmailAsync(dto.email);

            if (user == null || !passwordHasher.Verify(dto.password, user.PasswordHash))
            {
                throw new UnauthorizedAccessException("not valid email or password");
            }
            var (token, expireAt) = tokenService.CreateToken(user);
            return new LoginResponseDto(token, expireAt);
        }

    }
}
