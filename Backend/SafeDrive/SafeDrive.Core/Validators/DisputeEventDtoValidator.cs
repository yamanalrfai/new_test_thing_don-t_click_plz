using FluentValidation;
using SafeDrive.Core.DTOs;
using SafeDrive.Core.DTOs.DrivingEvents;
namespace SafeDrive.Core.Validators
{
    public class DisputeEventDtoValidator : AbstractValidator<DisputeEventDto>
    {
        public DisputeEventDtoValidator()
        {
            
            RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Dispute reason is required.")
            .Length(5, 500).WithMessage("Dispute reason must be between 5 and 500 characters.");
        }
        
        }
}