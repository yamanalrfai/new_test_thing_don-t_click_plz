using FluentValidation;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Enums.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Validators;

public class ChangeUserStatusDtoValidator
    : AbstractValidator<ChangeUserStatusDto>
{
    public ChangeUserStatusDtoValidator()
    {
        RuleFor(x => x.userId)
            .GreaterThan(0)
            .WithMessage("Invalid user ID.");

        RuleFor(x => x.statusId)
            .Must(status => Enum.IsDefined(
                typeof(UserStatus), status))
            .WithMessage("Invalid user status.");
    }
}
