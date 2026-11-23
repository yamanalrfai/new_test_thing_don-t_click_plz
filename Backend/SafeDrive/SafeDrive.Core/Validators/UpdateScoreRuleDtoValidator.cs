using FluentValidation;
using SafeDrive.Core.DTOs.ScoreRulesDTOs;

namespace SafeDrive.Core.Validators
{
    public class UpdateScoreRuleDtoValidator : AbstractValidator<UpdateScoreRuleDto>
    {
        public UpdateScoreRuleDtoValidator()
        {
            
            RuleFor(x =>x.PenaltyPoints).InclusiveBetween(1,100).WithMessage("Penalty points must be between 1 and 100.");
        }
    }}