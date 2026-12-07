using Microsoft.Extensions.Logging;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public class TripService(
    ITripRepository tripRepo,
    IVehicleRepository vehicleRepo,
    IScoringService scoringService,
    ILogger<TripService> logger
) : ITripService
{
    public async Task<TripResponseDto> StartTripAsync(int driverId, StartTripDto dto)
    {
        // FR-10: one InProgress trip per driver (409)
        if (await tripRepo.GetActiveTripByDriverIdAsync(driverId) is not null)
            throw new ConflictException("You already have an active trip in progress.");

        var vehicle = await vehicleRepo.GetByIdAsync(dto.VehicleId)
            ?? throw new NotFoundException($"Vehicle {dto.VehicleId} was not found.");

        if (!vehicle.IsActive)
            throw new ArgumentException("Selected vehicle is inactive and cannot be used.");

        if (await tripRepo.HasActiveTripForVehicleAsync(vehicle.Id))
            throw new ConflictException("Selected vehicle is currently used in another trip.");

        var created = await tripRepo.AddAsync(dto.ToEntity(driverId));

        var loaded = await tripRepo.GetByIdWithDetailsAsync(created.Id);
        return loaded!.ToDto();
    }

    public async Task<TripResponseDto> EndTripAsync(int tripId, int driverId, EndTripDto dto)
    {
        var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (trip.DriverId != driverId)
            throw new ForbiddenException("You can only end your own trips.");

        if (trip.Status != TripStatus.InProgress)
            throw new ConflictException("This trip has already been ended.");

        trip.EndedAt = DateTime.UtcNow;
        trip.DistanceKm = dto.DistanceKm;
        trip.Status = TripStatus.Completed;
        await tripRepo.UpdateAsync(trip);

        // FR-12: trip score + driver score + risk level (Yazan's scoring service)
        try
        {
            await scoringService.RecalculateTripAndDriverAsync(trip.Id);
        }
        catch (Exception ex)
        {
            // The trip is already saved as Completed; the nightly job will fix the scores.
            logger.LogError(ex, "Score recalculation failed after ending trip {TripId}.", trip.Id);
        }

        var updated = await tripRepo.GetByIdWithDetailsAsync(trip.Id);
        return (updated ?? trip).ToDto();
    }

    public Task<PagedResultDto<TripResponseDto>> GetTripsAsync(
        TripFilterDto filter, int currentUserId, string currentUserRole)
    {
        var effectiveFilter = currentUserRole == UserRoles.Driver
            ? filter with { DriverId = currentUserId }
            : filter;

        return tripRepo.GetPagedAsync(effectiveFilter);
    }

    public async Task<TripDetailsDto> GetTripDetailsAsync(int tripId, int currentUserId, string currentUserRole)
    {
        var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (currentUserRole == UserRoles.Driver && trip.DriverId != currentUserId)
            throw new ForbiddenException("You can only view your own trips.");

        return trip.ToDetailsDto();
    }

    public async Task<List<TripEventItemDto>> GetTripEventsAsync(int tripId, int currentUserId, string currentUserRole)
    {
        var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (currentUserRole == UserRoles.Driver && trip.DriverId != currentUserId)
            throw new ForbiddenException("You can only view your own trips.");

        return trip.DrivingEvents.Select(e => e.ToTripEventDto()).ToList();
    }
}