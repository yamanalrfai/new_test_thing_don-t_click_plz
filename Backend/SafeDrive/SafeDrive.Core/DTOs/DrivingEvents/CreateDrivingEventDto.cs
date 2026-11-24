using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.DrivingEvents {

  public record CreateDrivingEventDto(  DrivingEventType 
        Type,SeverityLevel Severity,  
        double SpeedKmh, 
        double Latitude,
        double Longitude,
        DateTime OccurredAt);
    public record DrivingEventResponseDto( int Id,
                int TripId,
                int DriverId,
                string DriverName,
                DrivingEventType Type,
                SeverityLevel Severity,
                bool IsHighSeverity,
                double SpeedKmh,
                double Latitude,
                double Longitude,
                DateTime OccurredAt,
                EventReviewStatus ReviewStatus);
//     public record DrivingEventDetailsDto(
//                 int Id,
//                 int TripId,
//                 int DriverId,
//                 string DriverName,
//                 DrivingEventType Type,
//                 SeverityLevel Severity,
//                 double SpeedKmh,
//                 double Latitude,
//                 double Longitude,
//                 DateTime OccurredAt,
//                 EventReviewStatus ReviewStatus,
//                 string? DisputeReason,
//                 string? ReviewNote,
//                 int? ReviewedById,
//                 string? ReviewedByName,
//                 DateTime? ReviewedAt);
public record DrivingEventFilterDto(
    int TripId,
    int DriverId,
    DrivingEventType? Type,
    SeverityLevel Severity,
    EventReviewStatus ReviewStatus,
    DateTime From,
    DateTime To
);
public record DisputeEventDto(string Reason);
public record ReviewEventDto(ReviewAction Action, string? Note);

}