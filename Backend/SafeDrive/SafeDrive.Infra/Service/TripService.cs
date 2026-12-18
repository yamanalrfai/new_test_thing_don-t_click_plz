using FluentValidation;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Core.Validators;

namespace SafeDrive.Infra.Service;

public class TripService(
    ITripRepository tripRepo,
    IVehicleRepository vehicleRepo,
    IScoringService scoringService,
     IValidator<StartTripDto>? startValidator = null,
    IValidator<EndTripDto>? endValidator = null,
    IValidator<TripFilterDto>? filterValidator = null
) : ITripService
{
    public async Task<TripResponseDto> StartTripAsync(int driverId, StartTripDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        await (startValidator ?? new StartTripDtoValidator()).ValidateAndThrowAsync(dto);
        var activeTrip = await tripRepo.GetActiveTripByDriverIdAsync(driverId);
        if (activeTrip is not null)
            throw new ConflictException("You already have an active trip in progress.");

        var vehicle = await vehicleRepo.GetByIdAsync(dto.VehicleId)
            ?? throw new NotFoundException($"Vehicle {dto.VehicleId} was not found.");

        if (!vehicle.IsActive)
            throw new ArgumentException("Selected vehicle is inactive and cannot be used.");

        var trip = dto.ToEntity(driverId);
        var created = await tripRepo.AddAsync(trip);

        var loaded = await tripRepo.GetByIdWithDetailsAsync(created.Id) 
            ?? throw new NotFoundException($"Created trip {created.Id} was not found.");
        return loaded!.ToDto();
    }

    public async Task<TripResponseDto> EndTripAsync(int tripId, int driverId, EndTripDto dto)
    {

        ArgumentNullException.ThrowIfNull(dto);
        await (endValidator ?? new EndTripDtoValidator()).ValidateAndThrowAsync(dto);

        var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (trip.DriverId != driverId)
            throw new ForbiddenException("You can only end your own trips.");

        if (trip.Status != TripStatus.InProgress)
            throw new ConflictException("Only an in-progress trip can be ended.");

        trip.EndedAt = DateTime.UtcNow;
        trip.DistanceKm = dto.DistanceKm;
        trip.Status = TripStatus.Completed;

        await tripRepo.UpdateAsync(trip);

        // Calculates the trip score, updates the driver's
        // 30-day score and risk level, and writes score history.
        await scoringService.RecalculateTripAndDriverAsync(tripId);

        return trip.ToDto();
    }

    public async Task<PagedResultDto<TripResponseDto>> GetTripsAsync(TripFilterDto filter, int currentUserId, string currentUserRole)
    {
        ArgumentNullException.ThrowIfNull(filter);
        await (filterValidator ?? new TripFilterDtoValidator()).ValidateAndThrowAsync(filter);

        var effectiveFilter = currentUserRole == "Driver"
            ? filter with { DriverId = currentUserId }
            : filter;

        effectiveFilter = effectiveFilter with
        {
            FromDate = ToUtc(effectiveFilter.FromDate),
            ToDate = ToUtc(effectiveFilter.ToDate)
        };
        var page = await tripRepo.GetPagedAsync(effectiveFilter);
        return new PagedResultDto<TripResponseDto>(
            page.Items.Select(trip => trip.ToDto()).ToList(),
            page.TotalCount, page.PageNumber, page.PageSize);
    }

    private static DateTime? ToUtc(DateTime? value) => value?.Kind switch
    {
        null => null,
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.Value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value!.Value, DateTimeKind.Utc)
    };
    public async Task<TripDetailsDto> GetTripDetailsAsync(int tripId, int currentUserId, string currentUserRole)
    {
        var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (currentUserRole == "Driver" && trip.DriverId != currentUserId)
            throw new ForbiddenException("You can only view your own trips.");

        return trip.ToDetailsDto();
    }

    public async Task<List<TripEventItemDto>> GetTripEventsAsync(int tripId, int currentUserId, string currentUserRole)
    {
        var trip = await tripRepo.GetByIdWithDetailsAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (currentUserRole == "Driver" && trip.DriverId != currentUserId)
            throw new ForbiddenException("You can only view your own trips.");

        return trip.DrivingEvents
            .OrderBy(e => e.OccurredAt)
            .ThenBy(e => e.Id)
            .Select(e => e.ToTripEventDto())
            .ToList();
    }

}