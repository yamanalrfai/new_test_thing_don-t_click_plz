
using FluentValidation;
using Moq;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Infra.Service;
using Xunit;
using static SafeDrive.Core.DTOs.Auth.LoginDto;

namespace SafeDrive.Tests.Auth;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenService> _tokens = new();

    private readonly InlineValidator<ChangePasswordDto>
        _passwordValidator = new();

    private AuthService CreateService()
    {
        return new AuthService(
            _users.Object,
            _hasher.Object,
            _tokens.Object,
            _passwordValidator);
    }

    private static User CreateUser(
        bool isActive = true)
    {
        return new User
        {
            Id = 1,
            FullName = "Ahmad Ali",
            Email = "ahmad@example.com",
            PasswordHash = "stored-hash",
            IsActive = isActive,
            Status = isActive
                ? UserStatus.Active
                : UserStatus.Deactive,
            RoleId = 3,
            Role = new Role
            {
                Id = 3,
                Name = "Driver"
            }
        };
    }

    // Login - Success
    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsToken()
    {
        var user = CreateUser();
        var expires = DateTime.UtcNow.AddHours(1);

        _users.Setup(x => x.GetUserByEmailAsync(
                "ahmad@example.com"))
            .ReturnsAsync(user);

        _hasher.Setup(x => x.Verify(
                "Correct@123",
                "stored-hash"))
            .Returns(true);

        _tokens.Setup(x => x.CreateToken(user))
            .Returns(("jwt-token", expires));

        var service = CreateService();

        var result = await service.loginAsync(
            new LogonRequestDto(
                "ahmad@example.com",
                "Correct@123"));

        Assert.NotNull(result);

        _tokens.Verify(
            x => x.CreateToken(user),
            Times.Once);
    }

    // Login - User does not exist
    [Fact]
    public async Task LoginAsync_UserNotFound_ThrowsUnauthorized()
    {
        _users.Setup(x => x.GetUserByEmailAsync(
                It.IsAny<string>()))
            .ReturnsAsync((User?)null);

        var service = CreateService();

        await Assert.ThrowsAsync<
            UnauthorizedAccessException>(
            () => service.loginAsync(
                new LogonRequestDto(
                    "missing@example.com",
                    "Password@123")));

        _tokens.Verify(
            x => x.CreateToken(It.IsAny<User>()),
            Times.Never);
    }

    // Login - Wrong password
    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorized()
    {
        var user = CreateUser();

        _users.Setup(x => x.GetUserByEmailAsync(
                user.Email))
            .ReturnsAsync(user);

        _hasher.Setup(x => x.Verify(
                "WrongPassword",
                user.PasswordHash))
            .Returns(false);

        var service = CreateService();

        await Assert.ThrowsAsync<
            UnauthorizedAccessException>(
            () => service.loginAsync(
                new LogonRequestDto(
                    user.Email,
                    "WrongPassword")));

        _tokens.Verify(
            x => x.CreateToken(It.IsAny<User>()),
            Times.Never);
    }

    // Login - Deactivated account
    [Fact]
    public async Task LoginAsync_DeactivatedUser_ThrowsUnauthorized()
    {
        var user = CreateUser(isActive: false);

        _users.Setup(x => x.GetUserByEmailAsync(
                user.Email))
            .ReturnsAsync(user);

        _hasher.Setup(x => x.Verify(
                It.IsAny<string>(),
                user.PasswordHash))
            .Returns(true);

        var service = CreateService();

        await Assert.ThrowsAsync<
            UnauthorizedAccessException>(
            () => service.loginAsync(
                new LogonRequestDto(
                    user.Email,
                    "Correct@123")));

        _tokens.Verify(
            x => x.CreateToken(It.IsAny<User>()),
            Times.Never);
    }

    // Change Password - Success
    [Fact]
    public async Task ChangePasswordAsync_ValidData_UpdatesPassword()
    {
        var user = CreateUser();

        var dto = new ChangePasswordDto(
            "Old@12345",
            "New@12345",
            "New@12345");

        _users.Setup(x => x.GetUserByIdAsync(1))
            .ReturnsAsync(user);

        _hasher.Setup(x => x.Verify(
                "Old@12345",
                "stored-hash"))
            .Returns(true);

        _hasher.Setup(x => x.Verify(
                "New@12345",
                "stored-hash"))
            .Returns(false);

        _hasher.Setup(x => x.Hash("New@12345"))
            .Returns("new-hash");

        _users.Setup(x => x.ChangePasswordAsync(
                1,
                "new-hash"))
            .ReturnsAsync(true);

        var service = CreateService();

        await service.ChangePasswordAsync(1, dto);

        _users.Verify(
            x => x.ChangePasswordAsync(
                1,
                "new-hash"),
            Times.Once);
    }

    // Change Password - Wrong current password
    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_Throws()
    {
        var user = CreateUser();

        _users.Setup(x => x.GetUserByIdAsync(1))
            .ReturnsAsync(user);

        _hasher.Setup(x => x.Verify(
                "Wrong@123",
                user.PasswordHash))
            .Returns(false);

        var service = CreateService();

        var dto = new ChangePasswordDto(
            "Wrong@123",
            "New@12345",
            "New@12345");

        await Assert.ThrowsAsync<
            UnauthorizedAccessException>(
            () => service.ChangePasswordAsync(1, dto));

        _users.Verify(
            x => x.ChangePasswordAsync(
                It.IsAny<int>(),
                It.IsAny<string>()),
            Times.Never);
    }

    // Change Password - Reusing current password
    [Fact]
    public async Task ChangePasswordAsync_ReusedPassword_ThrowsValidation()
    {
        var user = CreateUser();

        _users.Setup(x => x.GetUserByIdAsync(1))
            .ReturnsAsync(user);

        _hasher.Setup(x => x.Verify(
                "Same@12345",
                user.PasswordHash))
            .Returns(true);

        var service = CreateService();

        var dto = new ChangePasswordDto(
            "Same@12345",
            "Same@12345",
            "Same@12345");

        await Assert.ThrowsAsync<ValidationException>(
            () => service.ChangePasswordAsync(1, dto));

        _users.Verify(
            x => x.ChangePasswordAsync(
                It.IsAny<int>(),
                It.IsAny<string>()),
            Times.Never);
    }

    // Change Password - Validator stops invalid request
    [Fact]
    public async Task ChangePasswordAsync_InvalidDto_ThrowsValidation()
    {
        _passwordValidator.RuleFor(x => x.NewPassword)
            .MinimumLength(8);

        var service = CreateService();

        var dto = new ChangePasswordDto(
            "Old@12345",
            "short",
            "short");

        await Assert.ThrowsAsync<ValidationException>(
            () => service.ChangePasswordAsync(1, dto));

        _users.Verify(
            x => x.GetUserByIdAsync(It.IsAny<int>()),
            Times.Never);
    }
}
