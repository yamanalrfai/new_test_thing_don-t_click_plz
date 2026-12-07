using Microsoft.EntityFrameworkCore;
using Npgsql;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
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
        {
            var from = DateTime.SpecifyKind(filter.FromDate.Value, DateTimeKind.Utc);
            query = query.Where(t => t.StartedAt >= from);
        }

        if (filter.ToDate.HasValue)
        {
            var to = DateTime.SpecifyKind(filter.ToDate.Value, DateTimeKind.Utc);

            query = filter.ToDate.Value.TimeOfDay == TimeSpan.Zero
                ? query.Where(t => t.StartedAt < to.AddDays(1))
                : query.Where(t => t.StartedAt <= to);
        }

        if (filter.MinScore.HasValue)
            query = query.Where(t => t.Score >= filter.MinScore.Value);

        if (filter.MaxScore.HasValue)
            query = query.Where(t => t.Score <= filter.MaxScore.Value);

        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);

        var totalCount = await query.CountAsync();

        var descending = !string.Equals(filter.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);
        IOrderedQueryable<Trip> ordered = filter.SortBy?.ToLowerInvariant() switch
        {
            "score" => descending ? query.OrderByDescending(t => t.Score) : query.OrderBy(t => t.Score),
            "distancekm" => descending ? query.OrderByDescending(t => t.DistanceKm) : query.OrderBy(t => t.DistanceKm),
            _ => descending ? query.OrderByDescending(t => t.StartedAt) : query.OrderBy(t => t.StartedAt)
        };

        var items = await ordered
            .ThenBy(t => t.Id) 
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
            .Include(t => t.DrivingEvents.OrderBy(e => e.OccurredAt))
            .FirstOrDefaultAsync(t => t.Id == id);

    public Task<Trip?> GetByIdWithDriverAsync(int id) =>
        db.Trips
            .AsNoTracking()
            .Include(t => t.Driver)
            .FirstOrDefaultAsync(t => t.Id == id);

    public Task<Trip?> GetActiveTripByDriverIdAsync(int driverId) =>
        db.Trips.FirstOrDefaultAsync(t => t.DriverId == driverId && t.Status == TripStatus.InProgress);

    public Task<bool> HasActiveTripForVehicleAsync(int vehicleId) =>
        db.Trips.AnyAsync(t => t.VehicleId == vehicleId && t.Status == TripStatus.InProgress);

    public async Task<Dictionary<EventType, decimal>> GetActivePenaltyMapAsync() =>
    await db.ScoreRules
        .AsNoTracking()
        .Where(r => r.IsActive)
        .ToDictionaryAsync(r => r.EventType, r => (decimal)r.PenaltyPoints);

    public async Task<Trip> AddAsync(Trip trip)
    {
        db.Trips.Add(trip);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("You already have an active trip in progress.");
        }
        return trip;
    }

    public async Task UpdateAsync(Trip trip)
    {
        
        if (db.Entry(trip).State == EntityState.Detached)
            db.Trips.Update(trip);

        await db.SaveChangesAsync();
    }
}