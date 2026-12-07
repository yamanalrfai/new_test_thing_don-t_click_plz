using FluentValidation;
using SafeDrive.Core.DTOs.Auth;

namespace SafeDrive.Core.Validators;

public class ChangePasswordDtoValidator : AbstractValidator<ChangePasswordDto>
{
    public ChangePasswordDtoValidator()
    {
        RuleFor(dto => dto.CurrentPassword)
            .NotEmpty()
            .WithMessage("Current password is required.");

        RuleFor(dto => dto.NewPassword)
            .NotEmpty()
            .WithMessage("New password is required.")
            .MinimumLength(8)
            .WithMessage("New password must be at least 8 characters.")
            .MaximumLength(100)
            .WithMessage("New password must be 100 characters or fewer.");

        RuleFor(dto => dto.ConfirmPassword)
            .NotEmpty()
            .WithMessage("Password confirmation is required.")
            .Equal(dto => dto.NewPassword)
            .WithMessage("Password confirmation must match the new password.");
    }
}
