using FluentValidation;
using SafeDrive.Core.DTOs.Coaching;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Validators;

public class RescheduleCoachingDtoValidator
    : AbstractValidator<RescheduleCoachingDto>
{
    public RescheduleCoachingDtoValidator()
    {
        RuleFor(x => x.ScheduledAt)
            .Must(date =>
                date.Kind == DateTimeKind.Utc &&
                date > DateTime.UtcNow)
            .WithMessage(
                "New scheduled date must be in the future (UTC).");
    }
}
