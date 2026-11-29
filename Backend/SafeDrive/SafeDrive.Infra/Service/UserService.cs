using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service
{
    public class UserService(IUserRepository userRepo, IRoleRepository roleRepo,
    IPasswordHasher passwordHasher) : IUserService
    {
        public async Task<UserResponseDto> AddUserAsync(CreateUserRequestDto createUserRequestDto)
        {
            // 1. Normalize email
            var email = createUserRequestDto.email.Trim();

            // 2. Check email uniqueness
            var emailExists = await userRepo.IsEmailExist(email);

            if (emailExists)
            {
                throw new InvalidOperationException(
                    "Email is already registered.");
            }

            // 3. Find the requested role
            var roleName = createUserRequestDto.role.Trim();

            var role = await roleRepo.GetByNameAsync(roleName);

            if (role is null)
            {
                throw new ArgumentException(
                    "The selected role does not exist.");
            }

            // 4. Hash the temporary password
            var passwordHash = passwordHasher.Hash(
                createUserRequestDto.passwordHash);

            // 5. Create the User entity
            var user = new User
            {
                FullName = createUserRequestDto.fullName,
                Email = email,
                PhoneNumber = createUserRequestDto.phoneNumber,
                PasswordHash = passwordHash,
                RoleId = role.Id,
                Role = role,
                LicenceNumber = createUserRequestDto.licenceNumber,
                JoinedAt = createUserRequestDto.joinedAt,
                IsActive = true,
                Status = UserStatus.Active,
                MustChangePassword = true,
                RiskLevel = RiskLevel.NoData
            };

            // 6. Save to database
            user.Id = await userRepo.AddUserAsync(user);

            // 7. Return safe response
            return user.ToDto();
        }

        public  async Task<UserResponseDto> ChangeUserStatus(int userId, int statusId)
        {
            throw new NotImplementedException();
        }

        public async Task<UserResponseDto> ChangUserRole(int id, int role)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> EditProfileAsync(EditUserRequestDto editUserRequestDto)
        {
            throw new NotImplementedException();
        }


        ///////////// Filtering, Sorting, and Pagination will be added to this method /////////////////////
        //public async Task<List<UserResponseDto>> GetAllUsersAsync(string? search, int? roleId, bool? isActive, string? sortBy
        //                                                        , bool descending, int pageNmber, int pageSize)
        //{
        //    var users = await userRepo.GetAllUsersAsync(
        // search,
        // roleId,
        // isActive,
        // sortBy,
        // descending,
        // pageNmber,
        // pageSize);

        //    return users.Select(user => user.ToDto()).ToList();
        //}


        public async Task<UserResponseDto?> GetUserByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException("Email is required.");
            }

            var user = await userRepo.GetUserByEmailAsync(email.Trim());

            if (user is null)
            {
                return null;
            }

            return user.ToDto();
        }


        public async Task<UserResponseDto?> GetUserByIdAsync(int userId)
        {
            if (userId <= 0)
            {
                throw new ArgumentException("Invalid user ID.");
            }

            var user = await userRepo.GetUserByIdAsync(userId);

            if (user is null)
            {
                return null;
            }

            return user.ToDto();
        }

        public async Task<List<UserResponseDto>> GetUsersByRoleAsync(string role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                throw new ArgumentException("Role is required.");
            }

            var users = await userRepo.GetUsersByRoleAsync(role.Trim());

            return users.Select(user => user.ToDto())
                        .ToList();
        }

        public async Task ChangePasswordAsync(int userId,ChangePasswordDto dto)
        {
            throw new NotImplementedException();
        }

        public Task<List<UserResponseDto>> GetAllUsersAsync(string? search, int? roleId, bool? isActive, string? sortBy, bool descending, int pageNmber, int pageSize)
        {
            throw new NotImplementedException();
        }
    }
}
