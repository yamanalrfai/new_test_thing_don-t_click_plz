using FluentValidation;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Service;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Repository;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using static SafeDrive.Core.DTOs.Auth.LoginDto;
using static SafeDrive.Core.Service.IAuthService;

namespace SafeDrive.Infra.Service;

public class AuthService(
    IUserRepository userRepo,
    IPasswordHasher passwordHasher,
    ITokenService tokenService, IValidator<ChangePasswordDto> validator,
    IValidator<LogonRequestDto>? loginValidator = null) : IAuthService
{

    public async Task<LoginResponseDto> loginAsync(LogonRequestDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        await (loginValidator ?? new LogonRequestDtoValidator()).ValidateAndThrowAsync(dto);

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


    public async Task ChangePasswordAsync(
        int userId,
        ChangePasswordDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        await validator.ValidateAndThrowAsync(dto);

        var user = await userRepo.GetUserByIdAsync(userId)
            ?? throw new KeyNotFoundException(
                "User not found.");

        if (!user.IsActive ||
            user.Status != UserStatus.Active)
        {
            throw new UnauthorizedAccessException(
                "Account is deactivated.");
        }

        if (string.IsNullOrEmpty(user.PasswordHash) ||
            !passwordHasher.Verify(
                dto.CurrentPassword,
                user.PasswordHash))
        {
            throw new UnauthorizedAccessException(
                "Current password is incorrect.");
        }

        if (passwordHasher.Verify(
            dto.NewPassword,
            user.PasswordHash))
        {
            throw new FluentValidation.ValidationException(
                     "New password must differ from the current password.");
        }

        var newHash = passwordHasher.Hash(dto.NewPassword);
        user.MustChangePassword = false;

        var updated = await userRepo.ChangePasswordAsync(
            userId, newHash);

        if (!updated)
        {
            throw new InvalidOperationException(
                "Failed to change password.");
        }
    }

    // The API middleware only identifies the request. All account rules remain here.
    public async Task EnsureAuthenticatedAccessAsync(int userId, bool isPasswordChangeRequest)
    {
        var user = await userRepo.GetUserByIdAsync(userId)
            ?? throw new UnauthorizedAccessException("Invalid authenticated account.");

        if (!user.IsActive || user.Status != UserStatus.Active)
            throw new UnauthorizedAccessException("Account is deactivated.");

        if (user.MustChangePassword && !isPasswordChangeRequest)
            throw new SafeDrive.Core.Exceptions.ForbiddenException(
                "Change your temporary password before using SafeDrive.");
    }


}
