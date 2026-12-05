using SafeDrive.Core.DTOs.ScoreRulesDTOs;
using SafeDrive.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Mappings
{
    public static class ScoreRuleMappings
    {
        public static ScoreRuleResponseDto ToDto(this ScoreRule scoreRule)
        {
            return new ScoreRuleResponseDto(scoreRule.Id, scoreRule.EventType, scoreRule.PenaltyPoints, scoreRule.IsActive);
            
        }
        public static ScoreRule ToEntity(this CreateScoreRuleDto dto)
        {
            return new ScoreRule
            {
                EventType = dto.EventType,
                IsActive = dto.IsActive,
                PenaltyPoints = dto.Penaltypoints
            };
        }

        public static ScoreRule ToEntity(this UpdateScoreRuleDto dto)
        {
            return new ScoreRule
            {
                IsActive = dto.IsActive,
                PenaltyPoints = dto.PenaltyPoints
            };
        }


    }
}
