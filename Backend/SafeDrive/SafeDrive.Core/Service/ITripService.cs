using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;

namespace SafeDrive.Core.Service;

public interface ITripService
{
    Task<TripResponseDto> StartTripAsync(int driverId, StartTripDto dto);
    Task<TripResponseDto> EndTripAsync(int tripId, int driverId, EndTripDto dto);
    Task<PagedResultDto<TripResponseDto>> GetTripsAsync(TripFilterDto filter, int currentUserId, string currentUserRole);
    Task<TripDetailsDto> GetTripDetailsAsync(int tripId, int currentUserId, string currentUserRole);
    Task<List<TripEventItemDto>> GetTripEventsAsync(int tripId, int currentUserId, string currentUserRole);
}
