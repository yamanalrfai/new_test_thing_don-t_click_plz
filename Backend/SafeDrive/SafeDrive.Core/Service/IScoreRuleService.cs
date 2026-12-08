using SafeDrive.Core.DTOs.ScoreRulesDTOs;

namespace SafeDrive.Core.Service;

public interface IScoreRuleService
{
 Task<List<ScoreRuleResponseDto>> GetAllAsync();
 Task<ScoreRuleResponseDto> GetByIdAsync(int id);
 Task<ScoreRuleResponseDto> CreateAsync(CreateScoreRuleDto dto);
 Task<ScoreRuleResponseDto> UpdateAsync(int id,UpdateScoreRuleDto dto);
 Task DeleteAsync(int id);
 Task<List<ScoreRuleResponseDto>> GetActiveScoreRuleByTripIdAsync(int tripId);

}