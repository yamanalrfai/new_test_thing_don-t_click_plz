using FluentValidation;
using SafeDrive.Core.DTOs.Auth;

namespace SafeDrive.Core.Validators;

public sealed class ForgotPasswordDtoValidator : AbstractValidator<ForgotPasswordDto>
{
    public ForgotPasswordDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
    }
}

public sealed class ResetPasswordDtoValidator : AbstractValidator<ResetPasswordDto>
{
    public ResetPasswordDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Token).NotEmpty().Length(64).Matches("^[a-fA-F0-9]{64}$");
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(100);
        RuleFor(x => x.ConfirmPassword).NotEmpty().Equal(x => x.NewPassword).WithMessage("Password confirmation must match.");
    }
}
