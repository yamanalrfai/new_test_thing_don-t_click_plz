using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Repository;

public class WeeklyScorecardRepository(AppDbContext _db) : IWeeklyScorecardRepository
{

    public async Task<List<User>> GetActiveDriversAsync()
    {
        return await _db.Users
            .AsNoTracking()
            .Where(u =>
                u.IsActive &&
                u.Role.Name == UserRoles.Driver)
            .ToListAsync();
    }

    public async Task<List<DrivingEvent>> GetWeeklyEventsAsync(
        DateTime fromUtc,
        DateTime toUtc)
    {
        return await _db.DrivingEvents
            .AsNoTracking()
            .Include(e => e.Trip)
            .Where(e =>
                e.OccurredAt >= fromUtc &&
                e.OccurredAt < toUtc &&
                e.ReviewStatus != EventReviewStatus.Dismissed)
            .ToListAsync();
    }
}