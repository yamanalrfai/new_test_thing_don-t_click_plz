using FluentValidation.TestHelper;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Validators;

namespace SafeDrive.Tests.Users;

public class CreateUserDtoValidatorTests
{
    private readonly CreateUserDtoValidator _validator = new();

    private static CreateUserRequestDto Build(
        string fullName = "Ahmad Ali",
        string email = "ahmad@example.com",
        string password = "Temp@1234",
        string role = UserRoles.Driver,
        string? licenceNumber = "LIC-123",
        DateTime? joinedAt = null,
        string phoneNumber = "+962791234567")
        => new(fullName, email, password, null, role, licenceNumber, joinedAt, phoneNumber);

    [Fact]
    public void ValidDriver_HasNoErrors()
    {
        var result = _validator.TestValidate(Build());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ValidAdminWithoutLicence_HasNoErrors()
    {
        var result = _validator.TestValidate(
            Build(role: UserRoles.Admin, licenceNumber: null));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyFullName_HasError(string fullName)
    {
        var result = _validator.TestValidate(Build(fullName: fullName));
        result.ShouldHaveValidationErrorFor(x => x.fullName);
    }

    [Fact]
    public void FullNameLongerThan100_HasError()
    {
        var result = _validator.TestValidate(Build(fullName: new string('a', 101)));
        result.ShouldHaveValidationErrorFor(x => x.fullName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("a@")]
    public void InvalidEmail_HasError(string email)
    {
        var result = _validator.TestValidate(Build(email: email));
        result.ShouldHaveValidationErrorFor(x => x.email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("079abc4567")]
    [InlineData("+9627912345678901234")]
    public void InvalidPhone_HasError(string phone)
    {
        var result = _validator.TestValidate(Build(phoneNumber: phone));
        result.ShouldHaveValidationErrorFor(x => x.phoneNumber);
    }

    [Theory]
    [InlineData("0791234567")]
    [InlineData("+962791234567")]
    public void ValidPhone_HasNoError(string phone)
    {
        var result = _validator.TestValidate(Build(phoneNumber: phone));
        result.ShouldNotHaveValidationErrorFor(x => x.phoneNumber);
    }

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    public void InvalidPassword_HasError(string password)
    {
        var result = _validator.TestValidate(Build(password: password));
        result.ShouldHaveValidationErrorFor(x => x.password);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Manager")]
    [InlineData("admin")]
    public void InvalidRole_HasError(string role)
    {
        var result = _validator.TestValidate(Build(role: role));
        result.ShouldHaveValidationErrorFor(x => x.role);
    }

    [Theory]
    [InlineData(UserRoles.Admin)]
    [InlineData(UserRoles.SafetyManger)]
    [InlineData(UserRoles.Driver)]
    public void KnownRoles_HaveNoRoleError(string role)
    {
        var result = _validator.TestValidate(Build(role: role));
        result.ShouldNotHaveValidationErrorFor(x => x.role);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void DriverWithoutLicence_HasError(string? licence)
    {
        var result = _validator.TestValidate(
            Build(role: UserRoles.Driver, licenceNumber: licence));
        result.ShouldHaveValidationErrorFor(x => x.licenceNumber);
    }

    [Fact]
    public void FutureJoinDate_HasError()
    {
        var result = _validator.TestValidate(
            Build(joinedAt: DateTime.UtcNow.AddDays(1)));
        result.ShouldHaveValidationErrorFor(x => x.joinedAt);
    }

    [Fact]
    public void PastJoinDate_HasNoError()
    {
        var result = _validator.TestValidate(
            Build(joinedAt: DateTime.UtcNow.AddDays(-30)));
        result.ShouldNotHaveValidationErrorFor(x => x.joinedAt);
    }
}