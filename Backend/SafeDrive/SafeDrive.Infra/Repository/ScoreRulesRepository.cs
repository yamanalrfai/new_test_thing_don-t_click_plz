using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Data;
using SafeDrive.Core.Exceptions;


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



        public async Task<List<ScoreRule>> GetActiveScoreRuleByTripIdAsync(int tripId)
        {

            var tripExist = await db.Trips.FirstOrDefaultAsync(t => t.Id == tripId);

            if (tripExist == null)
                throw new NotFoundException($"Trip with ID : {tripId} not found");

            var activeScoreRules = await db.DrivingEvents
           .Where(drivingEvent => drivingEvent.TripId == tripId)
           .Join(
            db.ScoreRules.Where(scoreRule => scoreRule.IsActive),
            drivingEvent => drivingEvent.Type,
            scoreRule => scoreRule.EventType,
            (_, scoreRule) => scoreRule)
            .AsNoTracking()
            .ToListAsync();

            return  activeScoreRules;

        }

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

            
            db.ScoreRules.Update(rule);
            await db.SaveChangesAsync();
        }


       

    }
}
