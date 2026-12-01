using FluentValidation.TestHelper;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Validators;

namespace SafeDrive.Tests.Users;

public class UpdateProfileDtoValidatorTests
{
    private readonly UpdateProfileDtoValidator _validator = new();

    private static EditUserRequestDto Build(
        string fullName = "Ahmad Ali",
        string email = "ahmad@example.com",
        string phoneNumber = "+962791234567")
        => new(fullName, email, phoneNumber, null);

    [Fact]
    public void ValidProfile_HasNoErrors()
    {
        var result = _validator.TestValidate(Build());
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

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void InvalidEmail_HasError(string email)
    {
        var result = _validator.TestValidate(Build(email: email));
        result.ShouldHaveValidationErrorFor(x => x.email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("079abc4567")]
    public void InvalidPhone_HasError(string phone)
    {
        var result = _validator.TestValidate(Build(phoneNumber: phone));
        result.ShouldHaveValidationErrorFor(x => x.phoneNumber);
    }
}