using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.DrivingEvents {

  public record CreateDrivingEventDto(EventType
        Type,SeverityLevel Severity,  
        double SpeedKmh, 
        double Latitude,
        double Longitude,
        DateTime OccurredAt);
    public record DrivingEventResponseDto( int Id,
                int TripId,
                int DriverId,
                string DriverName,
                EventType Type,
                SeverityLevel Severity,
                bool IsHighSeverity,
                double SpeedKmh,
                double Latitude,
                double Longitude,
                DateTime OccurredAt,
                EventReviewStatus ReviewStatus);
    public record DrivingEventDetailsDto(
                int Id,
                int TripId,
                int DriverId,
                string DriverName,
                EventType Type,
                SeverityLevel Severity,
                double SpeedKmh,
                double Latitude,
                double Longitude,
                DateTime OccurredAt,
                EventReviewStatus ReviewStatus,
                string? DisputeReason,
                string? ReviewNote,
                int? ReviewedById,
                string? ReviewedByName,
                DateTime? ReviewedAt);
    public record DrivingEventFilterDto(
    int? TripId = null,
    int? DriverId = null,
    EventType? Type = null,
    SeverityLevel? Severity = null,
    EventReviewStatus? ReviewStatus = null,
    DateTime? From = null,
    DateTime? To = null,
    int PageNumber = 1,
    int PageSize = 10
);
public record DisputeEventDto(string Reason);
public record ReviewEventDto(ReviewAction Action, string? Note);

}