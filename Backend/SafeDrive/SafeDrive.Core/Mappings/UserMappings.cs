using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums.User;
using System;
using System.Collections.Generic;
using System.Data;
using System.Net.NetworkInformation;
using System.Text;

namespace SafeDrive.Core.Mappings
{
    public static class UserMappings
    {
        public static UserResponseDto ToDto(this User user)
        {
            return new UserResponseDto
                (
                   user.Id,
                   user.FullName,
                   user.Email,
                   user.PhoneNumber,
                   user?.ImageURL,
                   user.Role.Name,
                   user.Status.ToString(),
                   user?.LicenceNumber ,
                   user?.JoinedAt
                );
        }

        

        public static User ToEntity(this CreateUserRequestDto dto, int roleId,
        string passwordHash)
        {
            return new User
            {
                FullName = dto.fullName,
                Email = dto.email,
                PhoneNumber = dto.phoneNumber,
                PasswordHash = passwordHash,
                RoleId = roleId,
                ImageURL = dto.imageURL,
                JoinedAt = dto.joinedAt,
                LicenceNumber = dto.licenceNumber,
                IsActive = true,
                Status = UserStatus.Active,
                MustChangePassword = true,
                RiskLevel = SafeDrive.Core.Enums.RiskLevel.NoData
            };
        }

        public static User ToEntity(this EditUserRequestDto dto, User user)
        {
            user.FullName = dto.fullName;
            user.Email = dto.email;
            user.PhoneNumber = dto.phoneNumber;
            if (dto.imageURL is not null)
                user.ImageURL = dto.imageURL;
            return user;
        }

        public static User ToEntity(this ChangeUserRoleDto dto, User user,
    Role role)
        {
            if (user.Id != dto.userId)
            {
                throw new ArgumentException(
                    "User ID mismatch.");
            }

            user.RoleId = role.Id;
            user.Role = role;

            return user;
        }

        public static User ToEntity(this ChangeUserStatusDto dto ,User user)
        {
            if (user.Id != dto.userId)
            {
                throw new ArgumentException(
                    "User ID mismatch.");
            }

            if (!Enum.IsDefined(
                typeof(UserStatus),
                dto.statusId))
            {
                throw new ArgumentException(
                    "Invalid user status.");
            }

            user.Status = (UserStatus)dto.statusId;
            user.IsActive =
                user.Status == UserStatus.Active;

            return user;
        }
    }
}
