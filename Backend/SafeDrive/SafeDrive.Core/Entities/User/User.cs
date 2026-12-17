using SafeDrive.Core.Enums;
using SafeDrive.Core.Enums.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Entities.User
{
    public class User
    {
        public int Id { get; set; }
        public int RoleId { get; set; }
        public Role Role { get; set; } = null!;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public int TokenVersion { get; set; } = 0;

        public string? LicenceNumber { get; set; }
        public string? ImageURL { get; set; }
        public DateTime? JoinedAt { get; set; } = DateTime.UtcNow;
        public decimal? CurrentScore { get; set; }
        public RiskLevel RiskLevel { get; set; } = RiskLevel.NoData;
        public bool IsActive { get; set; } = true;
        public bool MustChangePassword { get; set; } = true;
        public UserStatus Status { get; set; } = UserStatus.Active;
        
    }

   
}
