using FluentValidation;
using SafeDrive.Core.DTOs.Coaching;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Validators;

public class ScheduleCoachingDtoValidator
    : AbstractValidator<ScheduleCoachingDto>
{
    public ScheduleCoachingDtoValidator()
    {
        RuleFor(x => x.DriverId)
            .GreaterThan(0);

        RuleFor(x => x.ScheduledAt)
            .Must(date =>
                date.Kind == DateTimeKind.Utc &&
                date > DateTime.UtcNow)
            .WithMessage(
                "ScheduledAt must be a future UTC date.");

        RuleFor(x => x.Topic)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.DrivingEventIds)
            .NotNull()
            .Must(ids =>
                ids != null &&
                ids.Count > 0 &&
                ids.Count == ids.Distinct().Count())
            .WithMessage(
                "Provide at least one unique driving event.");
    }
}
