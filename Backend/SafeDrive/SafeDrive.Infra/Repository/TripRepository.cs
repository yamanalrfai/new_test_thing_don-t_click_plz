using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class TripRepository(AppDbContext db) : ITripRepository
{
    public async Task<PagedResultDto<TripResponseDto>> GetPagedAsync(TripFilterDto filter)
    {
        var query = db.Trips.AsNoTracking().AsQueryable();

        if (filter.DriverId.HasValue)
            query = query.Where(t => t.DriverId == filter.DriverId.Value);

        if (filter.VehicleId.HasValue)
            query = query.Where(t => t.VehicleId == filter.VehicleId.Value);

        if (filter.FromDate.HasValue)
            query = query.Where(t => t.StartedAt >= DateTime.SpecifyKind(filter.FromDate.Value, DateTimeKind.Utc));

        if (filter.ToDate.HasValue)
            query = query.Where(t => t.StartedAt <= DateTime.SpecifyKind(filter.ToDate.Value, DateTimeKind.Utc));

        if (filter.MinScore.HasValue)
            query = query.Where(t => t.Score >= filter.MinScore.Value);

        if (filter.MaxScore.HasValue)
            query = query.Where(t => t.Score <= filter.MaxScore.Value);

        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);

        var totalCount = await query.CountAsync();

        bool desc = filter.SortDirection?.ToLower() != "asc";
        query = filter.SortBy?.ToLower() switch
        {
            "score" => desc ? query.OrderByDescending(t => t.Score) : query.OrderBy(t => t.Score),
            "distancekm" => desc ? query.OrderByDescending(t => t.DistanceKm) : query.OrderBy(t => t.DistanceKm),
            _ => desc ? query.OrderByDescending(t => t.StartedAt) : query.OrderBy(t => t.StartedAt)
        };

        var items = await query
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(t => new TripResponseDto(
                t.Id,
                t.DriverId,
                t.Driver != null ? t.Driver.FullName : string.Empty,
                t.VehicleId,
                t.Vehicle != null ? t.Vehicle.PlateNumber : string.Empty,
                t.Vehicle != null ? t.Vehicle.Model : string.Empty,
                t.StartedAt,
                t.EndedAt,
                t.DistanceKm,
                t.Score,
                t.Status))
            .ToListAsync();

        return new PagedResultDto<TripResponseDto>(items, totalCount, filter.PageNumber, filter.PageSize);
    }

    public Task<Trip?> GetByIdWithDetailsAsync(int id) =>
     db.Trips
         .Include(t => t.Driver)
         .Include(t => t.Vehicle)
         .Include(t => t.DrivingEvents
             .OrderBy(e => e.OccurredAt)
             .ThenBy(e => e.Id))
         .FirstOrDefaultAsync(t => t.Id == id);

    public Task<Trip?> GetActiveTripByDriverIdAsync(int driverId) =>
        db.Trips.FirstOrDefaultAsync(t => t.DriverId == driverId && t.Status == TripStatus.InProgress);

    public Task<Dictionary<EventType, decimal>> GetActivePenaltyMapAsync() =>
        Task.FromResult(new Dictionary<EventType, decimal>
        {
            [EventType.Speeding] = 5m,
            [EventType.HarshBraking] = 4m,
            [EventType.HarshAcceleration] = 3m,
            [EventType.SharpTurn] = 3m,
            [EventType.PhoneUse] = 10m
        });

    public async Task<Trip> AddAsync(Trip trip)
    {
        db.Trips.Add(trip);
        await db.SaveChangesAsync();
        return trip;
    }

    public async Task UpdateAsync(Trip trip)
    {
        db.Trips.Update(trip);
        await db.SaveChangesAsync();
    }
    public async Task<List<Trip>> GetCompletedTripsForDriverAsync(
    int driverId,
    DateTime fromUtc,
    DateTime toUtc)
    {
        return await db.Trips
            .AsNoTracking()
            .Where(t =>
                t.DriverId == driverId &&
                t.Status == TripStatus.Completed &&
                t.EndedAt.HasValue &&
                t.EndedAt.Value >= fromUtc &&
                t.EndedAt.Value <= toUtc &&
                t.DistanceKm > 0)
            .ToListAsync();
    }

    public Task<Trip?> GetByIdWithDriverAsync(int id) =>
    db.Trips.Include(t => t.Driver).FirstOrDefaultAsync(t => t.Id == id);
}
