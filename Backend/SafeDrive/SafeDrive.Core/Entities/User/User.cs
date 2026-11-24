using SafeDrive.Core.Enums.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Entities.User
{
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string PasswordHash { get; set; }

        public string? LicenceNumber { get; set; }
        public string? ImageURL { get; set; }
        public DateTime? JoinedAt { get; set; } = DateTime.UtcNow;

        public PasswordStatus PasswordStatus { get; set; } = PasswordStatus.NeedChanging;
        public string Role { get; set; } = UserRoles.Driver; 
        public UserStatus Status { get; set; } = UserStatus.Deactive;
        
    }

   
}
