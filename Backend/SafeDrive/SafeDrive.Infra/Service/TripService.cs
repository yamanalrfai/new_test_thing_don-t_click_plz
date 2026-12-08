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
            throw new ForbiddenException("You can only end your own trips.");

        if (trip.Status != TripStatus.InProgress)
            throw new ConflictException("Only an in-progress trip can be ended.");

        trip.EndedAt = DateTime.UtcNow;
        trip.DistanceKm = dto.DistanceKm;
        trip.Status = TripStatus.Completed;
        trip.Score = await CalculateTripScoreAsync(trip.DrivingEvents);

        await tripRepo.UpdateAsync(trip);

        await scoringService.RecalculateTripAndDriverAsync(trip.Id);

        return trip.ToDto();
    }

    public Task<PagedResultDto<TripResponseDto>> GetTripsAsync(TripFilterDto filter, int currentUserId, string currentUserRole)
    {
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

    private async Task<decimal> CalculateTripScoreAsync(IEnumerable<DrivingEvent> events)
    {
        var penalties = await tripRepo.GetActivePenaltyMapAsync();
        decimal totalPenalties = 0;

        foreach (var ev in events)
        {
            if (ev.ReviewStatus == EventReviewStatus.Dismissed)
                continue;

            if (penalties.TryGetValue(ev.Type, out var basePenalty))
            {
                int multiplier = ev.Severity switch
                {
                    SeverityLevel.Low => 1,
                    SeverityLevel.Medium => 2,
                    SeverityLevel.High => 3,
                    _ => 1
                };
                totalPenalties += basePenalty * multiplier;
            }
        }

        return Math.Max(0m, 100m - totalPenalties);
    }
}