using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities;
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
                   user.Role.ToString(),
                   user.Status.ToString(),
                   user?.LicenceNumber ,
                   user?.JoinedAt
                );
        }

        

        public static User ToEntity(this CreateUserRequestDto dto)
        {
            return new User
            {
                FullName = dto.fullName,
                Email = dto.email,
                PhoneNumber = dto.phoneNumber,
                Role = Enum.Parse<UserRole>(dto.role,true),
                JoinedAt = dto.joinedAt,
                LicenceNumber = dto.licenceNumber,
            };
        }

        public static User ToEntity(this EditUserRequestDto dto)
        {
            return new User
            {
                FullName = dto.fullName,
                Email = dto.email,
                PhoneNumber = dto.phoneNumber,
              
            };
        }

        public static User ToEntity(this ChangeUserRoleDto dto)
        {
            return new User
            {
                Id = dto.userId,
                Role = (UserRole)dto.roleId
            };
        }

        public static User ToEntity(this ChangeUserStatusDto dto)
        {
            return new User
            {
                Id = dto.userId,
                Status = (UserStatus)dto.statusId
            };
        }
    }
}
