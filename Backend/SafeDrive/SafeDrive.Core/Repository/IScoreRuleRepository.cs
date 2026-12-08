using SafeDrive.Core.DTOs.ScoreRulesDTOs;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using System.Numerics;

namespace SafeDrive.Core.Repository;
public interface IScoreRuleRepository
{ Task<List<ScoreRule>> GetAllAsync();
    Task<ScoreRule?> GetByIdAsync(int id);
    Task<ScoreRule?> GetByEventTypeAsync(EventType eventType);
    Task<bool> EventTypeExistsAsync(EventType eventType, int? excludeId = null);
    Task<ScoreRule> CreateAsync(ScoreRule rule);
    Task UpdateAsync(ScoreRule rule);
    Task DeleteAsync(ScoreRule rule);
    Task<List<ScoreRule>> GetActiveScoreRuleByTripIdAsync(int tripId);


}
