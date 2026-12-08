using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.Repository;

public interface ITripRepository
{
    Task<PagedResultDto<TripResponseDto>> GetPagedAsync(TripFilterDto filter);
    Task<Trip?> GetByIdWithDetailsAsync(int id);
    Task<Trip?> GetActiveTripByDriverIdAsync(int driverId);
    Task<Dictionary<EventType, decimal>> GetActivePenaltyMapAsync();
    Task<Trip> AddAsync(Trip trip);
    Task UpdateAsync(Trip trip);

    Task<Trip?> GetByIdWithDriverAsync(int id);
    Task<List<Trip>> GetCompletedTripsForDriverAsync(
    int driverId,
    DateTime fromUtc,
    DateTime toUtc);
}