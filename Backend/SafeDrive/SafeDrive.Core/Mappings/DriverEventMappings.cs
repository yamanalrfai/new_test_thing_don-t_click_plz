using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Mappings
{
    public static class DriverEventMappings
    {
        public static DrivingEventResponseDto ToDto(this DrivingEvent dto)
        {
            return new DrivingEventResponseDto(
                    dto.Id,
                    dto.TripId,
                    dto.Trip.DriverId,
                    dto.Trip.Driver!.FullName,
                    dto.Type,
                    dto.Severity,
                    dto.Severity == SeverityLevel.High,
                    dto.SpeedKmh,
                    dto.Latitude,
                    dto.Longitude,
                    dto.OccurredAt,
                    dto.ReviewStatus);
        }
    }
}
