using FluentValidation;
using SafeDrive.Core.DTOs.Coaching;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Validators;

public class CompleteCoachingDtoValidator
    : AbstractValidator<CompleteCoachingDto>
{
    public CompleteCoachingDtoValidator()
    {
        RuleFor(x => x.Notes)
            .NotEmpty()
            .MaximumLength(2000);
    }
}
