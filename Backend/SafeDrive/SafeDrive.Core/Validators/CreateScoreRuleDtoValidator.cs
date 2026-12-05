using FluentValidation;
using SafeDrive.Core.DTOs.ScoreRulesDTOs;

namespace SafeDrive.Core.Validators;

public class CreateScoreRuleDtoValidator : AbstractValidator<CreateScoreRuleDto>
{
    public CreateScoreRuleDtoValidator()
    {
        RuleFor(x => x.EventType)
            .IsInEnum()
            .WithMessage("Event type must be a valid score rule event type.");

        RuleFor(x => x.Penaltypoints)
            .InclusiveBetween(1, 100)
            .WithMessage("Penalty points must be between 1 and 100.");
    }
}
