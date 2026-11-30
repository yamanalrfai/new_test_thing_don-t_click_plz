using FluentValidation;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Validators;

public class ChangeUserRoleDtoValidator
    : AbstractValidator<ChangeUserRoleDto>
{
    public ChangeUserRoleDtoValidator()
    {
        RuleFor(x => x.userId)
            .GreaterThan(0)
            .WithMessage("Invalid user ID.");

        RuleFor(x => x.role)
            .NotEmpty()
            .WithMessage("Role is required.")
            .Must(role => role == UserRoles.Admin
                       || role == UserRoles.SafetyManger
                       || role == UserRoles.Driver)
            .WithMessage("Invalid user role.");
    }
}