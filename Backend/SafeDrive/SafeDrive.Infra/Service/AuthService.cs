using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Repository;
using System;
using System.Collections.Generic;
using System.Text;
using static SafeDrive.Core.DTOs.Auth.LoginDto;
using static SafeDrive.Core.Service.IAuthService;

namespace SafeDrive.Infra.Service;

public class AuthService(
    IUserRepository userRepo,
    IPasswordHasher passwordHasher,
    ITokenService tokenService) : IAuthService
{

    public async Task<LoginResponseDto> loginAsync(LogonRequestDto dto)
    {
        if (dto is null ||
            string.IsNullOrWhiteSpace(dto.email) ||
            string.IsNullOrWhiteSpace(dto.password))
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        var email = dto.email.Trim();

        var user = await userRepo.GetUserByEmailAsync(email);

        if (user is null ||
            string.IsNullOrEmpty(user.PasswordHash) ||
            !passwordHasher.Verify(dto.password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        if (!user.IsActive || user.Status != UserStatus.Active)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        // JwtTokenService requires the user's Role.
        if (user.Role is null)
        {
            throw new InvalidOperationException(
                "User role was not loaded.");
        }

        var (token, expireAt) = tokenService.CreateToken(user);

        return new LoginResponseDto(token, expireAt);
    }

    public Task ChangePasswordAsync(int userId, ChangePasswordDto dto)
    {
        throw new NotImplementedException();
    }
}
