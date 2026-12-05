using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository
{
    public class ScoreRulesRepository(AppDbContext db) : IScoreRuleRepository
    {
        public async Task<ScoreRule> CreateAsync(ScoreRule rule)
        {
            ArgumentNullException.ThrowIfNull(rule);

            db.ScoreRules.Add(rule);
            await db.SaveChangesAsync();
            return rule;
        }

        public async Task DeleteAsync(ScoreRule rule)
        {
            ArgumentNullException.ThrowIfNull(rule);

            if (!await db.ScoreRules.AnyAsync(sr => sr.Id == rule.Id))
                throw new KeyNotFoundException($"Score rule with id {rule.Id} was not found.");

            db.ScoreRules.Remove(rule);
            await db.SaveChangesAsync();

        }

        public Task<bool> EventTypeExistsAsync(EventType eventType, int? excludeId = null) =>
            db.ScoreRules.AnyAsync(sr =>sr.EventType == eventType &&(!excludeId.HasValue || sr.Id != excludeId.Value));
           
        public Task<List<ScoreRule>> GetAllAsync() =>
            db.ScoreRules.AsNoTracking().ToListAsync();

        public Task<ScoreRule?> GetByEventTypeAsync(EventType eventType) =>
            db.ScoreRules.AsNoTracking().FirstOrDefaultAsync(sr => sr.EventType == eventType);


        public Task<ScoreRule?> GetByIdAsync(int id) =>
            db.ScoreRules.AsNoTracking().FirstOrDefaultAsync(sr => sr.Id == id);


        public async Task UpdateAsync(ScoreRule rule)
        {
            ArgumentNullException.ThrowIfNull(rule);

            if (!await db.ScoreRules.AnyAsync(sr => sr.Id == rule.Id))
                throw new KeyNotFoundException($"Score rule with id {rule.Id} was not found.");

            if (!await CanUpdateScoreRuleStatus(rule))
                throw new InvalidOperationException("Only one active score rule is allowed for each event type.");

            db.ScoreRules.Update(rule);
            await db.SaveChangesAsync();
        }


        private async Task<bool> CanUpdateScoreRuleStatus(ScoreRule scoreRule)
        {
            if (!scoreRule.IsActive)
                return true;

            var currentRule = await db.ScoreRules
                .AsNoTracking()
                .SingleAsync(sr => sr.Id == scoreRule.Id);

            if (currentRule.IsActive)
                return true;

            return !await db.ScoreRules.AnyAsync(sr =>
                sr.EventType == scoreRule.EventType &&
                sr.IsActive);
        }

    }
}
