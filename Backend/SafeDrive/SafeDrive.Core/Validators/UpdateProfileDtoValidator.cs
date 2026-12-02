using FluentValidation;
using SafeDrive.Core.DTOs.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Validators
{
    public class UpdateProfileDtoValidator : AbstractValidator<EditUserRequestDto>
    {
        public UpdateProfileDtoValidator()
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

            RuleFor(x => x.imageURL)
                .Must(UserImageUrlRules.IsAllowed)
                .WithMessage("Invalid profile image URL.");
        }
    }
}
