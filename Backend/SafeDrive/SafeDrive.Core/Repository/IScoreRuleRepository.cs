using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;

public interface IScoreRuleRepository
{ Task<List<ScoreRule>> GetAllAsync();
    Task<ScoreRule?> GetByIdAsync(int id);
    Task<ScoreRule?> GetByEventTypeAsync(DrivingEventType eventType);
    Task<bool> EventTypeExistsAsync(DrivingEventType eventType, int? excludeId = null);
    Task<ScoreRule> CreateAsync(ScoreRule rule);
    Task UpdateAsync(ScoreRule rule);
    Task DeleteAsync(ScoreRule rule);
}
