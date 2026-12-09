using FluentValidation;
using SafeDrive.Core.DTOs.Dashboard;

namespace SafeDrive.Core.Validators;

public class FleetScoreHistoryFilterDtoValidator : AbstractValidator<FleetScoreHistoryFilterDto>
{
    public FleetScoreHistoryFilterDtoValidator()
    {
        RuleFor(x => x.Weeks)
            .InclusiveBetween(1, 52)
            .WithMessage("Weeks must be between 1 and 52.");

        RuleFor(x => x)
            .Must(x => x.FromDate!.Value <= x.ToDate!.Value)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("FromDate cannot be after ToDate.");
    }
}

public class EventsByTypeFilterDtoValidator : AbstractValidator<EventsByTypeFilterDto>
{
    public EventsByTypeFilterDtoValidator()
    {
        RuleFor(x => x.Days)
            .InclusiveBetween(1, 365)
            .WithMessage("Days must be between 1 and 365.");

        RuleFor(x => x)
            .Must(x => x.FromDate!.Value <= x.ToDate!.Value)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("FromDate cannot be after ToDate.");

        RuleFor(x => x.DriverId)
            .GreaterThan(0)
            .When(x => x.DriverId.HasValue)
            .WithMessage("DriverId must be greater than 0.");

        RuleFor(x => x.Severity)
            .IsInEnum()
            .When(x => x.Severity.HasValue)
            .WithMessage("Severity must be a valid severity level.");
    }
}

public class DriverWeeklyHistoryFilterDtoValidator : AbstractValidator<DriverWeeklyHistoryFilterDto>
{
    public DriverWeeklyHistoryFilterDtoValidator()
    {
        RuleFor(x => x.Weeks)
            .InclusiveBetween(1, 52)
            .WithMessage("Weeks must be between 1 and 52.");

        RuleFor(x => x)
            .Must(x => x.FromDate!.Value <= x.ToDate!.Value)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("FromDate cannot be after ToDate.");
    }
}
