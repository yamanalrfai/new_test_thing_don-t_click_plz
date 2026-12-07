using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public class TripService(
    ITripRepository tripRepo,
    IVehicleRepository vehicleRepo,
    IScoringService scoringService
) : ITripService
{
    public async Task<TripResponseDto> StartTripAsync(int driverId, StartTripDto dto)
    {
        // FR-10: A driver can have only one trip InProgress (409 Conflict)[cite: 14]
        var activeTrip = await tripRepo.GetActiveTripByDriverIdAsync(driverId);
        if (activeTrip is not null)
            throw new ConflictException("You already have an active trip in progress.");

        var vehicle = await vehicleRepo.GetByIdAsync(dto.VehicleId)
            ?? throw new NotFoundException($"Vehicle {dto.VehicleId} was not found.");

        if (!vehicle.IsActive)
            throw new ArgumentException("Selected vehicle is inactive and cannot be used.");

        var trip = dto.ToEntity(driverId);
        var created = await tripRepo.AddAsync(trip);

        var loaded = await tripRepo.GetByIdWithDetailsAsync(created.Id);
        return loaded!.ToDto();
    }

    public async Task<TripResponseDto> EndTripAsync(int tripId, int driverId, EndTripDto dto)
    {
        var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (trip.DriverId != driverId)
            throw new UnauthorizedAccessException("You can only end your own trips.");

        if (trip.Status != TripStatus.InProgress)
            throw new ArgumentException("Only an in-progress trip can be ended.");

        trip.EndedAt = DateTime.UtcNow;
        trip.DistanceKm = dto.DistanceKm;
        trip.Status = TripStatus.Completed;
        trip.Score = await scoringService.CalculateTripScoreAsync(tripId);

        await tripRepo.UpdateAsync(trip);

        await scoringService.RecalculateDriverAsync(driverId);
        return trip.ToDto();
    }

    public Task<PagedResultDto<TripResponseDto>> GetTripsAsync(TripFilterDto filter, int currentUserId, string currentUserRole)
    {
        // Section 2: Drivers can only see their own trips[cite: 14]
        var effectiveFilter = currentUserRole == "Driver"
            ? filter with { DriverId = currentUserId }
            : filter;

        return tripRepo.GetPagedAsync(effectiveFilter);
    }

    public async Task<TripDetailsDto> GetTripDetailsAsync(int tripId, int currentUserId, string currentUserRole)
    {
        var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (currentUserRole == "Driver" && trip.DriverId != currentUserId)
            throw new UnauthorizedAccessException("You can only view your own trips.");

        return trip.ToDetailsDto();
    }

    public async Task<List<TripEventItemDto>> GetTripEventsAsync(int tripId, int currentUserId, string currentUserRole)
    {
        var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (currentUserRole == "Driver" && trip.DriverId != currentUserId)
            throw new UnauthorizedAccessException("You can only view your own trips.");

        return trip.DrivingEvents
     .OrderBy(e => e.OccurredAt)
     .ThenBy(e => e.Id)
     .Select(e => e.ToTripEventDto())
     .ToList();
    }

}