using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.DTOs.ScoreRulesDTOs;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
public interface IDrivingEventService
{
    Task<DrivingEventResponseDto> CreateAsync(int driverId, CreateDrivingEventDto dto);
    Task<DrivingEventResponseDto> CreateAsync(int tripId, int driverId,CreateDrivingEventDto dto);
    Task<DrivingEventResponseDto> GetByIdAsync(int eventId, int currentUserId, bool canViewAll);
    Task<List<DrivingEventResponseDto>> GetByTripIdAsync(int tripId, int currentUserId, bool canViewAll);
    Task<DrivingEventResponseDto> DisputeAsync(int eventId, int driverId, DisputeEventDto dto);
    Task<DrivingEventResponseDto> MarkReviewedAsync(int eventId, int managerId);
    Task<DrivingEventResponseDto> AcceptAsync(int eventId, int managerId);
    Task<DrivingEventResponseDto> DismissAsync(int eventId, int managerId, DismissEventDto dto);
    Task<List<DrivingEventResponseDto>> GetDisputedEventsAsync();
    Task<PagedResultDto<DrivingEventResponseDto>> GetFilteredAsync(
    DrivingEventFilterDto filter);



}