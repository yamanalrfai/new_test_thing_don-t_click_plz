using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service
{
    public class NoOpDrivingEventPublisher : IDrivingEventPublisher
    {
        public Task PublishNewEventAsync(DrivingEventResponseDto drivingEvent) =>
        Task.CompletedTask;
    }
}
