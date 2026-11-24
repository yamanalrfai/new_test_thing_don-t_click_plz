using FluentValidation;
using SafeDrive.Core.DTOs.DrivingEvents;

namespace SafeDrive.Core.Validators
{
    public class CreateDrivingEventDtoValidator : AbstractValidator<CreateDrivingEventDto>
    {
        public CreateDrivingEventDtoValidator()
        {

        RuleFor(x => x.Type)
            .IsInEnum()
            .WithMessage("Invalid driving event type.");

        RuleFor(x => x.Severity)
            .IsInEnum()
            .WithMessage("Invalid event severity level.");

        RuleFor(x => x.SpeedKmh)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Speed cannot be negative.")
            .LessThanOrEqualTo(300)
            .WithMessage("Speed value is out of range.");

        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90)
            .WithMessage("Latitude must be between -90 and 90.");

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180)
            .WithMessage("Longitude must be between -180 and 180.");

        RuleFor(x => x.OccurredAt)
            .NotEmpty()
            .WithMessage("OccurredAt is required.")
            .Must(date => date <= DateTime.UtcNow.AddMinutes(5))
            .WithMessage("OccurredAt cannot be in the future.");
        }
        
    }
}
