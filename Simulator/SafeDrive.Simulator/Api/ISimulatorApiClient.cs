
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Simulator.Models;

using LoginResponseDto =
    SafeDrive.Core.DTOs.Auth.LoginDto.LoginResponseDto;

namespace SafeDrive.Simulator.Api;

public interface ISimulatorApiClient
{
    Task<LoginResponseDto> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<TripResponseDto> StartTripAsync(
        int vehicleId,
        CancellationToken cancellationToken = default);

    Task SendDrivingEventAsync(
        int tripId,
        SimulatedDrivingEvent drivingEvent,
        CancellationToken cancellationToken = default);

    Task<TripResponseDto> EndTripAsync(
        int tripId,
        decimal distanceKm,
        CancellationToken cancellationToken = default);
}
