using FluentValidation;
using SafeDrive.Core.DTOs.Trips;

namespace SafeDrive.Core.Validators;

public class TripFilterDtoValidator : AbstractValidator<TripFilterDto>
{
    private static readonly string[] SortFields = { "startedat", "score", "distancekm" };
    private static readonly string[] SortDirections = { "asc", "desc" };

    public TripFilterDtoValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);

        RuleFor(x => x.MinScore).InclusiveBetween(0m, 100m)
            .When(x => x.MinScore.HasValue);
        RuleFor(x => x.MaxScore).InclusiveBetween(0m, 100m)
            .When(x => x.MaxScore.HasValue);

        RuleFor(x => x)
            .Must(x => x.MinScore!.Value <= x.MaxScore!.Value)
            .When(x => x.MinScore.HasValue && x.MaxScore.HasValue)
            .WithMessage("MinScore cannot be greater than MaxScore.");

        RuleFor(x => x)
            .Must(x => x.FromDate!.Value <= x.ToDate!.Value)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("FromDate cannot be after ToDate.");

        RuleFor(x => x.SortBy)
            .Must(s => SortFields.Contains(s!.ToLowerInvariant()))
            .When(x => !string.IsNullOrWhiteSpace(x.SortBy))
            .WithMessage("SortBy must be one of: startedAt, score, distanceKm.");

        RuleFor(x => x.SortDirection)
            .Must(s => SortDirections.Contains(s!.ToLowerInvariant()))
            .When(x => !string.IsNullOrWhiteSpace(x.SortDirection))
            .WithMessage("SortDirection must be asc or desc.");
    }
}