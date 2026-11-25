
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
namespace SafeDrive.Core.DTOs.ScoreRulesDTOs
{
    public record ScoreRuleResponseDto(int Id, EventType EventType,int PenaltyPoints,bool IsActive );
        public record UpdateScoreRuleDto(int PenaltyPoints,bool IsActive );

    public record CreateScoreRuleDto();
    public record PenaltyItemDto(EventType Type, int Points);

}