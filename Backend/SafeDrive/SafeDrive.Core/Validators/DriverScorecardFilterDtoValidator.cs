using FluentValidation;
using SafeDrive.Core.DTOs.Reports;

namespace SafeDrive.Core.Validators;

public class DriverScorecardFilterDtoValidator
    : AbstractValidator<DriverScorecardFilterDto>
{
    public DriverScorecardFilterDtoValidator()
    {
        RuleFor(x => x.FromDate)
            .NotEmpty()
            .WithMessage("FromDate is required.");

        RuleFor(x => x.ToDate)
            .NotEmpty()
            .WithMessage("ToDate is required.");

        RuleFor(x => x)
            .Must(x => x.FromDate <= x.ToDate)
            .WithMessage("FromDate cannot be after ToDate.");

        RuleFor(x => x)
            .Must(x => (x.ToDate - x.FromDate).TotalDays <= 366)
            .When(x => x.FromDate != default && x.ToDate != default)
            .WithMessage("Date range cannot exceed 366 days.");
    }
}
