
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
namespace SafeDrive.Core.DTOs.ScoreRulesDTOs
{
    public record ScoreRuleResponseDto(int Id,DrivingEventType EventType,int PenaltyPoints,bool IsActive );
        public record UpdateScoreRuleDto(int PenaltyPoints,bool IsActive );

    public record CreateScoreRuleDto();
    public record PenaltyItemDto(DrivingEventType Type, int Points);

}