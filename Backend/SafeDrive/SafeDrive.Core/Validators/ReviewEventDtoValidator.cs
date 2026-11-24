using FluentValidation;
using SafeDrive.Core.DTOs;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Enums;
namespace SafeDrive.Core.Validators
{
    public class ReviewEventDtoValidator : AbstractValidator<ReviewEventDto>
    {
        public ReviewEventDtoValidator()
        {
          RuleFor(x =>x.Action).IsInEnum();
          RuleFor(x => x.Note)
            .NotEmpty()
            .When(x => x.Action == ReviewAction.Dismissed)
            .WithMessage("A note is required when dismissing an event");

      RuleFor(x => x.Note).MaximumLength(500);
        }
        
        }
}