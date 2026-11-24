using SafeDrive.Core.Entities;

public interface IScoreRuleRepository
{ Task<List<ScoreRule>> GetAllAsync();
    Task<ScoreRule?> GetByIdAsync(int id);
    Task<ScoreRule?> GetByEventTypeAsync(DriveType eventType);
    Task<bool> EventTypeExistsAsync(DriveType eventType, int? excludeId = null);
    Task<ScoreRule> CreateAsync(ScoreRule rule);
    Task UpdateAsync(ScoreRule rule);
    Task DeleteAsync(ScoreRule rule);
}