using FluentValidation;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.DTOs.ScoreRulesDTOs;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;

namespace SafeDrive.Infra.Service
{
    public class ScoreRuleService(
        IScoreRuleRepository rep,
        IValidator<CreateScoreRuleDto> createValidator,
        IValidator<UpdateScoreRuleDto> updateValidator,
         ITripRepository? tripRepository = null,
         IAuditLogService? auditLog = null) : IScoreRuleService
    {
        public async Task<ScoreRuleResponseDto> CreateAsync(CreateScoreRuleDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await createValidator.ValidateAndThrowAsync(dto);

            var scoreRule = dto.ToEntity();

           if (await rep.EventTypeExistsAsync(scoreRule.EventType))
    throw new ConflictException(
        "A score rule for this event type already exists.");

            scoreRule = await rep.CreateAsync(scoreRule);
            if (auditLog is not null)
                await auditLog.LogAsync("ScoreRuleCreated", "ScoreRule", scoreRule.Id,
                    $"Created rule for {scoreRule.EventType}: {scoreRule.PenaltyPoints} points, active: {scoreRule.IsActive}.");
            return scoreRule.ToDto();
             
        }

        public async Task DeleteAsync(int id)
        {
            ValidateId(id);
            var scoreRule = await rep.GetByIdAsync(id)
                ?? throw new NotFoundException($"Score rule with id {id} was not found.");

            scoreRule.IsActive = false;

            await rep.UpdateAsync(scoreRule);

            if (auditLog is not null)
            {
                await auditLog.LogAsync(
                    "ScoreRuleDeactivated",
                    "ScoreRule",
                    id,
                    $"Disabled rule for {scoreRule.EventType}.");
            }

        }

        public async Task<List<ScoreRuleResponseDto>> GetAllAsync()
        {
            var scoreRules = await rep.GetAllAsync();
            return scoreRules.Select(sr => sr.ToDto()).ToList();
        }

        public async Task<ScoreRuleResponseDto> GetByIdAsync(int id)
        {
            ValidateId(id);
            var scoreRule = await rep.GetByIdAsync(id)
                ?? throw new NotFoundException( $"Score rule with id {id} was not found.");

            return scoreRule.ToDto();
        }

        public async Task<ScoreRuleResponseDto> UpdateAsync(int id, UpdateScoreRuleDto dto)
        {
            ValidateId(id);
            ArgumentNullException.ThrowIfNull(dto);
            await updateValidator.ValidateAndThrowAsync(dto);

            var scoreRule = await rep.GetByIdAsync(id)
                ?? throw new NotFoundException($"Score rule with id {id} was not found.");

            var previousPoints = scoreRule.PenaltyPoints;
            var previousActive = scoreRule.IsActive;

            scoreRule.PenaltyPoints = dto.PenaltyPoints;
            scoreRule.IsActive = dto.IsActive;

            await rep.UpdateAsync(scoreRule);
            if (auditLog is not null)
                await auditLog.LogAsync("ScoreRuleUpdated", "ScoreRule", id,
                    $"Rule for {scoreRule.EventType}: points {previousPoints} -> {scoreRule.PenaltyPoints}, active {previousActive} -> {scoreRule.IsActive}.");
            return scoreRule.ToDto();
        }

        

        private static void ValidateId(int id)
        {
            if (id <= 0)
                 throw new ValidationException( "Score rule ID must be greater than zero.");
        }

        public async Task<List<ScoreRuleResponseDto>> GetActiveScoreRuleByTripIdAsync(int tripId)
        {
            if (tripId <= 0)
                throw new ValidationException("Trip ID must be greater than zero.");

            var tripRepo = tripRepository ?? throw new InvalidOperationException("Trip repository is not configured.");
            if (await tripRepo.GetByIdWithDriverAsync(tripId) is null)
                throw new NotFoundException($"Trip with ID {tripId} was not found.");

            var activeScoreRules = await rep.GetActiveScoreRuleByTripIdAsync(tripId);

            return activeScoreRules.Select(asr => asr.ToDto()).ToList();

        }
    }
}
