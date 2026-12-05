
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
namespace SafeDrive.Core.DTOs.ScoreRulesDTOs
{
    public record ScoreRuleResponseDto(int Id, EventType EventType,int PenaltyPoints,bool IsActive );
    public record UpdateScoreRuleDto(int PenaltyPoints,bool IsActive );

    public record CreateScoreRuleDto(EventType EventType , int Penaltypoints , bool IsActive);
    public record PenaltyItemDto(EventType Type, int Points);

}