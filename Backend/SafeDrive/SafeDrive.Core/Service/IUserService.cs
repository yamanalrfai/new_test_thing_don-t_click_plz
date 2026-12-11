using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Service
{
    public interface IUserService
    {
        Task<bool> EditProfileAsync(int userId, EditUserRequestDto editUserRequestDto); //for all useres
        Task<string> UploadProfileImageAsync(int userId, UploadUserImageDto dto);
        Task<string> UploadUserImageAsync(UploadUserImageDto dto);
        Task<UserResponseDto> AddUserAsync(CreateUserRequestDto createUserRequestDto); //for admin


        Task<List<UserResponseDto>> GetAllUsersAsync(string? search, int? roleId, bool? isActive, string? sortBy,
                                            bool descending, int pageNmber, int pageSize);

        Task<UserResponseDto?> GetUserByIdAsync(int userId);

        Task<UserResponseDto?> GetUserByEmailAsync(string email);

        Task<List<UserResponseDto>> GetUsersByRoleAsync(string role);

        Task<UserResponseDto> ChangUserRole(int id, string role);
        Task<UserResponseDto> ChangeUserRoleRequestAsync(int id, ChangeUserRoleDto dto);
        Task<UserResponseDto> DeactivateUserAsync(int id, int currentUserId);
        Task<UserResponseDto> ChangeUserStatus(int userId , int statusId);
        Task<PagedResultDto<DriverResponseDto>> GetPagedDriversAsync(DriverFilterDto filter);


    }
}
