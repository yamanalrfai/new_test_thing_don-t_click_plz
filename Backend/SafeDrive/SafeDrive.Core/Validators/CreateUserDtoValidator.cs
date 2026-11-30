using FluentValidation;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Validators
{
    public class CreateUserDtoValidator : AbstractValidator<CreateUserRequestDto>
    {
        private static readonly string[] AllowedRoles =
    {
        UserRoles.Admin,
        UserRoles.SafetyManger,
        UserRoles.Driver
    };

        public CreateUserDtoValidator()
        {
            RuleFor(x => x.fullName)
                .NotEmpty().WithMessage("Full name is required.")
                .MaximumLength(100).WithMessage("Full name must not exceed 100 characters.");

            RuleFor(x => x.email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Email format is invalid.")
                .MaximumLength(254).WithMessage("Email is too long.");

            RuleFor(x => x.phoneNumber)
                .NotEmpty().WithMessage("Phone number is required.")
                .Matches(@"^\+?[0-9]{8,15}$")
                .WithMessage("Phone number must contain 8 to 15 digits and may start with +.");

            RuleFor(x => x.password)
                .NotEmpty().WithMessage("Temporary password is required.")
                .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
                .MaximumLength(100).WithMessage("Password is too long.");

            RuleFor(x => x.role)
                .NotEmpty().WithMessage("Role is required.")
                .Must(role => AllowedRoles.Contains(role))
                .WithMessage("Role must be Admin, SafetyManager or Driver.");

            RuleFor(x => x.licenceNumber)
                .NotEmpty().WithMessage("Licence number is required for drivers.")
                .When(x => x.role == UserRoles.Driver);

            RuleFor(x => x.licenceNumber)
                .MaximumLength(50).WithMessage("Licence number is too long.");

            RuleFor(x => x.joinedAt)
                .Must(date => date == null || date.Value <= DateTime.UtcNow)
                .WithMessage("Join date cannot be in the future.");
        }
    }
}
