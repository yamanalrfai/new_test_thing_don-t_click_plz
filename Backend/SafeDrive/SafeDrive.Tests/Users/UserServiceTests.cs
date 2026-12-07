
using FluentValidation;
using Moq;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Service;
using Xunit;

namespace SafeDrive.Tests.Users;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IRoleRepository> _roles = new();
    private readonly Mock<IPasswordHasher> _hasher = new();

    private readonly InlineValidator<CreateUserRequestDto>
        _createValidator = new();

    private readonly InlineValidator<EditUserRequestDto>
        _profileValidator = new();

    private readonly InlineValidator<ChangeUserRoleDto>
        _roleValidator = new();

    private readonly InlineValidator<ChangeUserStatusDto>
        _statusValidator = new();

    private UserService CreateService()
    {
        return new UserService(
            _users.Object,
            _roles.Object,
            _hasher.Object,
            _createValidator,
            _profileValidator,
            _roleValidator,
            _statusValidator,
             new DriverFilterDtoValidator());
    }

    private static Role DriverRole() => new()
    {
        Id = 3,
        Name = UserRoles.Driver
    };

    private static User CreateUser() => new()
    {
        Id = 1,
        FullName = "Ahmad Ali",
        Email = "ahmad@example.com",
        PhoneNumber = "+962791234567",
        PasswordHash = "stored-hash",
        RoleId = 3,
        Role = DriverRole(),
        IsActive = true,
        Status = UserStatus.Active,
        MustChangePassword = true
    };

    private static CreateUserRequestDto CreateDto() => new(
        "Ahmad Ali",
        "ahmad@example.com",
        "Temp@12345",
        null,
        UserRoles.Driver,
        "LIC-123",
        DateTime.UtcNow.AddDays(-10),
        "+962791234567");

    private static EditUserRequestDto EditDto() => new(
        "Updated Name",
        "updated@example.com",
        "+962791234567",
        null);

    // Create User - Success
    [Fact]
    public async Task AddUserAsync_ValidDto_CreatesUser()
    {
        var dto = CreateDto();

        _users.Setup(x => x.IsEmailExist(
                dto.email,
                null))
            .ReturnsAsync(false);

        _roles.Setup(x => x.GetByNameAsync(
                UserRoles.Driver))
            .ReturnsAsync(DriverRole());

        _hasher.Setup(x => x.Hash(dto.password))
            .Returns("generated-hash");

        _users.Setup(x => x.AddUserAsync(
                It.IsAny<User>()))
            .ReturnsAsync(10);

        var service = CreateService();

        var result = await service.AddUserAsync(dto);

        Assert.Equal(10, result.id);

        _users.Verify(
            x => x.AddUserAsync(
                It.Is<User>(u =>
                    u.Email == dto.email &&
                    u.PasswordHash == "generated-hash" &&
                    u.MustChangePassword &&
                    u.RoleId == 3)),
            Times.Once);
    }

    // Create User - Duplicate Email
    [Fact]
    public async Task AddUserAsync_DuplicateEmail_Throws()
    {
        var dto = CreateDto();

        _users.Setup(x => x.IsEmailExist(
                dto.email,
                null))
            .ReturnsAsync(true);

        var service = CreateService();

        await Assert.ThrowsAsync<
            InvalidOperationException>(
            () => service.AddUserAsync(dto));

        _users.Verify(
            x => x.AddUserAsync(It.IsAny<User>()),
            Times.Never);
    }

    // Create User - Invalid DTO
    [Fact]
    public async Task AddUserAsync_InvalidDto_ThrowsValidation()
    {
        _createValidator.RuleFor(x => x.email)
            .EmailAddress();

        var dto = CreateDto() with
        {
            email = "invalid-email"
        };

        var service = CreateService();

        await Assert.ThrowsAsync<ValidationException>(
            () => service.AddUserAsync(dto));

        _users.Verify(
            x => x.AddUserAsync(It.IsAny<User>()),
            Times.Never);
    }

    // Edit Profile - Success
    [Fact]
    public async Task EditProfileAsync_ValidDto_UpdatesProfile()
    {
        var user = CreateUser();
        var dto = EditDto();

        _users.Setup(x => x.GetUserByIdAsync(1))
            .ReturnsAsync(user);

        _users.Setup(x => x.IsEmailExist(
                dto.email, 1))
            .ReturnsAsync(false);

        _users.Setup(x => x.EditProfileAsync(
                It.IsAny<User>()))
            .ReturnsAsync(true);

        var service = CreateService();

        var result = await service.EditProfileAsync(1, dto);

        Assert.True(result);
        Assert.Equal("Updated Name", user.FullName);
        Assert.Equal("updated@example.com", user.Email);

        _users.Verify(
            x => x.EditProfileAsync(user),
            Times.Once);
    }

    // Edit Profile - Duplicate email
    [Fact]
    public async Task EditProfileAsync_DuplicateEmail_Throws()
    {
        var user = CreateUser();
        var dto = EditDto();

        _users.Setup(x => x.GetUserByIdAsync(1))
            .ReturnsAsync(user);

        _users.Setup(x => x.IsEmailExist(
                dto.email, 1))
            .ReturnsAsync(true);

        var service = CreateService();

        await Assert.ThrowsAsync<
            ConflictException>(
            () => service.EditProfileAsync(1, dto));

        _users.Verify(
            x => x.EditProfileAsync(
                It.IsAny<User>()),
            Times.Never);
    }

    // Get User by ID
    [Fact]
    public async Task GetUserByIdAsync_ExistingUser_ReturnsDto()
    {
        var user = CreateUser();

        _users.Setup(x => x.GetUserByIdAsync(1))
            .ReturnsAsync(user);

        var service = CreateService();

        var result = await service.GetUserByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.id);
    }

    // Get User by Email
    [Fact]
    public async Task GetUserByEmailAsync_ExistingEmail_ReturnsDto()
    {
        var user = CreateUser();

        _users.Setup(x => x.GetUserByEmailAsync(
                "ahmad@example.com"))
            .ReturnsAsync(user);

        var service = CreateService();

        var result = await service.GetUserByEmailAsync(
            "AHMAD@EXAMPLE.COM");

        Assert.NotNull(result);
        Assert.Equal(1, result.id);
    }

    // Get Users by Role
    [Fact]
    public async Task GetUsersByRoleAsync_Driver_ReturnsDrivers()
    {
        _users.Setup(x => x.GetUsersByRoleAsync(
                UserRoles.Driver))
            .ReturnsAsync(new List<User>
            {
                CreateUser()
            });

        var service = CreateService();

        var result = await service.GetUsersByRoleAsync(
            UserRoles.Driver);

        Assert.Single(result);
        Assert.Equal(1, result[0].id);
    }


    [Fact]
    public async Task GetAllUsersAsync_ReturnsMappedUsers()
    {
        _users.Setup(x => x.GetAllUsersAsync(
                null, null, null, null,
                false, 1, 10))
            .ReturnsAsync(new List<User>
            {
            CreateUser()
            });

        var service = CreateService();

        var result = await service.GetAllUsersAsync(
            null, null, null, null,
            false, 1, 10);

        Assert.Single(result);
        Assert.Equal(1, result[0].id);
    }


    // Change Role - Success
    [Fact]
    public async Task ChangUserRole_ValidRole_UpdatesRole()
    {
        var user = CreateUser();
        var managerRole = new Role
        {
            Id = 2,
            Name = UserRoles.SafetyManger
        };

        _users.Setup(x => x.GetUserByIdAsync(1))
            .ReturnsAsync(user);

        _roles.Setup(x => x.GetByNameAsync(
                UserRoles.SafetyManger))
            .ReturnsAsync(managerRole);

        _users.Setup(x => x.ChangUserRole(1, 2))
            .ReturnsAsync(true);

        var service = CreateService();

        var result = await service.ChangUserRole(
            1, UserRoles.SafetyManger);

        Assert.Equal(
            UserRoles.SafetyManger,
            result.role);

        _users.Verify(
            x => x.ChangUserRole(1, 2),
            Times.Once);
    }

    // Change Status - Deactivate
    [Fact]
    public async Task ChangeUserStatus_Deactivate_UpdatesAccount()
    {
        var user = CreateUser();

        _users.Setup(x => x.GetUserByIdAsync(1))
            .ReturnsAsync(user);

        _users.Setup(x => x.ChangeUserStatus(
                1, false))
            .ReturnsAsync(true);

        var service = CreateService();

        var result = await service.ChangeUserStatus(
            1, (int)UserStatus.Deactive);

        Assert.False(user.IsActive);
        Assert.Equal(UserStatus.Deactive, user.Status);
        Assert.Equal("Deactive", result.status);

        _users.Verify(
            x => x.ChangeUserStatus(1, false),
            Times.Once);
    }

    // Change Status - Invalid enum value
    [Fact]
    public async Task ChangeUserStatus_InvalidStatus_ThrowsValidation()
    {
        _statusValidator.RuleFor(x => x.statusId)
    .Must(status => Enum.IsDefined(
        typeof(UserStatus), status));

        var service = CreateService();

        await Assert.ThrowsAsync<ValidationException>(
            () => service.ChangeUserStatus(1, 999));

        _users.Verify(
            x => x.ChangeUserStatus(
                It.IsAny<int>(),
                It.IsAny<bool>()),
            Times.Never);
    }

    // Change Role - Invalid role
    [Fact]
    public async Task ChangUserRole_EmptyRole_ThrowsValidation()
    {
        _roleValidator.RuleFor(x => x.role)
            .NotEmpty();

        var service = CreateService();

        await Assert.ThrowsAsync<ValidationException>(
            () => service.ChangUserRole(1, ""));

        _users.Verify(
            x => x.ChangUserRole(
                It.IsAny<int>(),
                It.IsAny<int>()),
            Times.Never);
    }
}
