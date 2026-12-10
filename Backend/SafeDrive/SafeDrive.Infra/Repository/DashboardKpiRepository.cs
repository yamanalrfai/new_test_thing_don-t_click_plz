using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Repository;

public class DashboardKpiRepository(AppDbContext db)
    : IDashboardKpiRepository
{
    public async Task<int> CountActiveDriversAsync(
        DateTime fromUtc,
        DateTime toUtc)
    {
        return await db.Users
        .AsNoTracking()
        .CountAsync(u =>
            u.IsActive &&
            u.Role.Name == "Driver" &&
            db.Trips.Any(t =>
                t.DriverId == u.Id &&
                t.StartedAt >= fromUtc &&
                t.StartedAt <= toUtc));
    }

    public async Task<decimal> GetFleetAverageScoreAsync(
    DateTime fromUtc,
    DateTime toUtc)
    {
        var average = await db.Users
            .AsNoTracking()
            .Where(u =>
                u.IsActive &&
                u.Role.Name == "Driver" &&
                u.RiskLevel != RiskLevel.NoData &&
                u.CurrentScore.HasValue &&
                db.Trips.Any(t =>
                    t.DriverId == u.Id &&
                    t.StartedAt >= fromUtc &&
                    t.StartedAt <= toUtc))
            .AverageAsync(u => u.CurrentScore);

        return average ?? 0m; // Return 0 if there are no users with scores in the specified date range
    }


    public async Task<int> CountHighRiskDriversAsync()
    {
        return await db.Users
            .AsNoTracking()
            .CountAsync(u =>
                u.IsActive &&
                u.Role.Name == "Driver" &&
                u.RiskLevel == RiskLevel.High);
    }


    public async Task<int> CountEventsThisWeekAsync(
        DateTime weekStartUtc,
        DateTime toUtc)
    {
        return await db.DrivingEvents
            .AsNoTracking()
            .CountAsync(e =>
                e.OccurredAt >= weekStartUtc &&
                e.OccurredAt <= toUtc &&
                e.ReviewStatus != EventReviewStatus.Dismissed);
    }


}
