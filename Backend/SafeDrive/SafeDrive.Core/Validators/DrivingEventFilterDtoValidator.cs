using FluentValidation;
using SafeDrive.Core.DTOs.DrivingEvents;

namespace SafeDrive.Core.Validators;

public sealed class DrivingEventFilterDtoValidator
    : AbstractValidator<DrivingEventFilterDto>
{
    public DrivingEventFilterDtoValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);

        RuleFor(x => x.TripId)
            .GreaterThan(0).When(x => x.TripId.HasValue);

        RuleFor(x => x.DriverId)
            .GreaterThan(0).When(x => x.DriverId.HasValue);

        RuleFor(x => x.Type)
            .IsInEnum().When(x => x.Type.HasValue);

        RuleFor(x => x.Severity)
            .IsInEnum().When(x => x.Severity.HasValue);

        RuleFor(x => x.ReviewStatus)
            .IsInEnum().When(x => x.ReviewStatus.HasValue);

        RuleFor(x => x.To)
            .GreaterThanOrEqualTo(x => x.From!.Value)
            .When(x => x.From.HasValue && x.To.HasValue);
    }
}