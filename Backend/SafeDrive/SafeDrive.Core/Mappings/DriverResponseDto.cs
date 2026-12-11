using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Mappings
{
    public static class DriverMappings
    {
        public static DriverResponseDto ToDriverDto(this User user) => new(
            user.Id,
            user.FullName,
            user.Email,
            user.PhoneNumber,
            user.ImageURL,
            user.LicenceNumber,
            user.JoinedAt,
            user.CurrentScore,
            user.RiskLevel,
            user.IsActive);
    }
}
