
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Simulator.Models;

using LogonRequestDto =
    SafeDrive.Core.DTOs.Auth.LoginDto.LogonRequestDto;

using LoginResponseDto =
    SafeDrive.Core.DTOs.Auth.LoginDto.LoginResponseDto;

namespace SafeDrive.Simulator.Api;

public sealed class SimulatorApiClient : ISimulatorApiClient
{
    private readonly HttpClient _httpClient;
    private string? _token;

    public SimulatorApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient
            ?? throw new ArgumentNullException(nameof(httpClient));

        if (_httpClient.BaseAddress is null)
            throw new ArgumentException(
                "API BaseAddress is required.",
                nameof(httpClient));
    }

    // Login as Driver
    public async Task<LoginResponseDto> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
            throw new ArgumentException(
                "Email and password are required.");

        _token = null;

        var dto = new LogonRequestDto(email, password);

        var result = await PostAsync<LoginResponseDto>(
            "api/auth/login",
            dto,
            false,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(result.Token))
            throw new InvalidOperationException(
                "Login response does not contain a token.");

        _token = result.Token;

        return result;
    }

    // Start Trip
    public Task<TripResponseDto> StartTripAsync(
        int vehicleId,
        CancellationToken cancellationToken = default)
    {
        if (vehicleId <= 0)
            throw new ArgumentOutOfRangeException(nameof(vehicleId));

        return PostAsync<TripResponseDto>(
            "api/trips/start",
            new StartTripDto(vehicleId),
            true,
            cancellationToken);
    }

    // Send Driving Event
    public async Task SendDrivingEventAsync(
        int tripId,
        SimulatedDrivingEvent drivingEvent,
        CancellationToken cancellationToken = default)
    {
        if (tripId <= 0)
            throw new ArgumentOutOfRangeException(nameof(tripId));

        ArgumentNullException.ThrowIfNull(drivingEvent);

        var dto = new CreateDrivingEventDto(
            drivingEvent.Type,
            drivingEvent.Severity,
            drivingEvent.SpeedKmh,
            drivingEvent.Latitude,
            drivingEvent.Longitude,
            drivingEvent.OccurredAt);

        using var response = await SendAsync(
            $"api/driving-events?tripId={tripId}",
            dto,
            true,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    // End Trip
    public Task<TripResponseDto> EndTripAsync(
        int tripId,
        decimal distanceKm,
        CancellationToken cancellationToken = default)
    {
        if (tripId <= 0)
            throw new ArgumentOutOfRangeException(nameof(tripId));

        if (distanceKm <= 0)
            throw new ArgumentOutOfRangeException(nameof(distanceKm));

        return PostAsync<TripResponseDto>(
            $"api/trips/{tripId}/end",
            new EndTripDto(distanceKm),
            true,
            cancellationToken);
    }

    // Send POST request and deserialize response
    private async Task<T> PostAsync<T>(
        string endpoint,
        object body,
        bool requiresAuth,
        CancellationToken cancellationToken)
    {
        using var response = await SendAsync(
            endpoint,
            body,
            requiresAuth,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<T>(
            cancellationToken: cancellationToken);

        return result ?? throw new JsonException(
            "API returned an empty response.");
    }

    // Shared HTTP request
    private async Task<HttpResponseMessage> SendAsync(
        string endpoint,
        object body,
        bool requiresAuth,
        CancellationToken cancellationToken)
    {
        if (requiresAuth && string.IsNullOrWhiteSpace(_token))
            throw new InvalidOperationException(
                "Driver must login first.");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            endpoint);

        request.Content = JsonContent.Create(body);

        if (requiresAuth)
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    _token);
        }

        return await _httpClient.SendAsync(
            request,
            cancellationToken);
    }
}
