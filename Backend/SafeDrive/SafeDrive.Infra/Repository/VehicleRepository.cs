using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class VehicleRepository(AppDbContext db) : IVehicleRepository
{
    public async Task<PagedResultDto<VehicleResponseDto>> GetPagedAsync(VehicleFilterDto filter)
    {
        var query = db.Vehicles.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(v => v.PlateNumber.ToLower().Contains(term) || v.Model.ToLower().Contains(term));
        }

        if (filter.Type.HasValue)
            query = query.Where(v => v.Type == filter.Type.Value);

        if (filter.IsActive.HasValue)
            query = query.Where(v => v.IsActive == filter.IsActive.Value);

        var totalCount = await query.CountAsync();

        bool desc = filter.SortDirection?.ToLower() == "desc";
        query = filter.SortBy?.ToLower() switch
        {
            "model" => desc ? query.OrderByDescending(v => v.Model) : query.OrderBy(v => v.Model),
            "year" => desc ? query.OrderByDescending(v => v.Year) : query.OrderBy(v => v.Year),
            "type" => desc ? query.OrderByDescending(v => v.Type) : query.OrderBy(v => v.Type),
            _ => desc ? query.OrderByDescending(v => v.PlateNumber) : query.OrderBy(v => v.PlateNumber)
        };

        var items = await query
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(v => new VehicleResponseDto(
                v.Id, v.PlateNumber, v.Model, v.Type, v.Year, v.PhotoUrl, v.IsActive))
            .ToListAsync();

        int totalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize);
        return new PagedResultDto<VehicleResponseDto>(items, totalCount, filter.PageNumber, filter.PageSize, totalPages);
    }

    public Task<Vehicle?> GetByIdAsync(int id) =>
        db.Vehicles.FindAsync(id).AsTask();

    public Task<bool> ExistsByPlateAsync(string plateNumber, int? excludeId = null) =>
        db.Vehicles.AnyAsync(v =>
            v.PlateNumber.ToLower() == plateNumber.Trim().ToLower() &&
            (!excludeId.HasValue || v.Id != excludeId.Value));

    public async Task<Vehicle> AddAsync(Vehicle vehicle)
    {
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();
        return vehicle;
    }

    public async Task UpdateAsync(Vehicle vehicle)
    {
        db.Vehicles.Update(vehicle);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Vehicle vehicle)
    {
        db.Vehicles.Remove(vehicle);
        await db.SaveChangesAsync();
    }
    public Task<bool> HasTripsAsync(int vehicleId)
    {
        return db.Trips.AnyAsync(t => t.VehicleId == vehicleId);
    }
    public Task<bool> HasInProgressTripsAsync(int vehicleId)
    {
        return db.Trips.AnyAsync(
            t => t.VehicleId == vehicleId &&
                 t.Status == TripStatus.InProgress);
    }
}