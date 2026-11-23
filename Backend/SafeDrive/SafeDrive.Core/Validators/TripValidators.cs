using FluentValidation;
using SafeDrive.Core.DTOs.Trips;

namespace SafeDrive.Core.Validators;

public class StartTripDtoValidator : AbstractValidator<StartTripDto>
{
    public StartTripDtoValidator()
    {
        RuleFor(x => x.VehicleId).GreaterThan(0);
    }
}

public class EndTripDtoValidator : AbstractValidator<EndTripDto>
{
    public EndTripDtoValidator()
    {
        RuleFor(x => x.DistanceKm)
            .GreaterThan(0).WithMessage("Distance driven must be greater than 0 km.")
            .LessThanOrEqualTo(5000);
    }
}