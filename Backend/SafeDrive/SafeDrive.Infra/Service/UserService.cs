using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service
{
    public class UserService(IUserRepository userRepo) : IUserService
    {
        public Task<User> AddUserAsync(CreateUserRequestDto createUserRequestDto)
        {
            throw new NotImplementedException();
        }

        public Task<UserResponseDto> ChangeUserStatus(int userId, int statusId)
        {
            throw new NotImplementedException();
        }

        public Task<UserResponseDto> ChangUserRole(int id, int role)
        {
            throw new NotImplementedException();
        }

        public Task<bool> EditProfileAsync(EditUserRequestDto editUserRequestDto)
        {
            throw new NotImplementedException();
        }

        

        public Task<List<UserResponseDto>> GetAllUsersAsync(string? search, int? roleId, bool? isActive, string? sortBy
                                                                , bool descending, int pageNmber, int pageSize)
        {
            throw new NotImplementedException();
        }

        public Task<UserResponseDto?> GetUserByEmailAsync(string email)
        {
            throw new NotImplementedException();
        }

        public Task<UserResponseDto?> GetUserByIdAsync(int userId)
        {
            throw new NotImplementedException();
        }

        public Task<List<UserResponseDto>> GetUsersByRoleAsync(string role)
        {
            throw new NotImplementedException();
        }

        public Task ChangePasswordAsync(int userId,ChangePasswordDto dto)
        {
            throw new NotImplementedException();
        }
    }
}
