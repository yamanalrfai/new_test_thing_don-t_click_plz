
using FluentValidation;
using SafeDrive.Core.DTOs.User;

namespace SafeDrive.Core.Validators;

public class DriverFilterDtoValidator
    : AbstractValidator<DriverFilterDto>
{
    public DriverFilterDtoValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Page number must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x.RiskLevel)
            .Must(level => !level.HasValue ||
                           Enum.IsDefined(level.Value))
            .WithMessage("Invalid risk level.");

        RuleFor(x => x.SortBy)
            .Must(value =>
                string.IsNullOrWhiteSpace(value) ||
                value.Trim().Equals(
                    "FullName",
                    StringComparison.OrdinalIgnoreCase) ||
                value.Trim().Equals(
                    "CurrentScore",
                    StringComparison.OrdinalIgnoreCase))
            .WithMessage(
                "Sort field must be FullName or CurrentScore.");

        RuleFor(x => x.SortDirection)
            .Must(value =>
                string.IsNullOrWhiteSpace(value) ||
                value.Trim().Equals(
                    "asc",
                    StringComparison.OrdinalIgnoreCase) ||
                value.Trim().Equals(
                    "desc",
                    StringComparison.OrdinalIgnoreCase))
            .WithMessage(
                "Sort direction must be asc or desc.");
    }
}
