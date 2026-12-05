using FluentValidation;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service
{
    public class UserService(
     IUserRepository userRepo,
     IRoleRepository roleRepo,
     IPasswordHasher passwordHasher,
     IValidator<CreateUserRequestDto> createValidator,
     IValidator<EditUserRequestDto> profileValidator,
     IValidator<ChangeUserRoleDto> roleValidator,
     IValidator<ChangeUserStatusDto> statusValidator, 
     IValidator<DriverFilterDto> driverFilterValidator
 ) : IUserService
    {
        // FR-01: Create User
        public async Task<UserResponseDto> AddUserAsync(
            CreateUserRequestDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);

            await createValidator.ValidateAndThrowAsync(dto);

            var email = dto.email.Trim().ToLowerInvariant();

            if (await userRepo.IsEmailExist(email))
            {
                throw new InvalidOperationException(
                    "This email is already registered.");
            }

            var role = await roleRepo.GetByNameAsync(
                dto.role.Trim())
                ?? throw new KeyNotFoundException(
                    "Role not found.");

            var passwordHash = passwordHasher.Hash(dto.password);

            var user = dto.ToEntity(role.Id, passwordHash);

            user.FullName = dto.fullName.Trim();
            user.Email = email;
            user.PhoneNumber = dto.phoneNumber.Trim();
            user.Role = role;
            user.MustChangePassword = true;

            user.Id = await userRepo.AddUserAsync(user);

            return user.ToDto();
        }

        // FR-05: Edit Profile
        public async Task<bool> EditProfileAsync(
            int userId,
            EditUserRequestDto dto)
        {
            await profileValidator.ValidateAndThrowAsync(dto);

            var user = await userRepo.GetUserByIdAsync(userId)
                ?? throw new KeyNotFoundException("User not found.");

            if (!user.IsActive || user.Status != UserStatus.Active)
                throw new UnauthorizedAccessException(
                    "Account is deactivated.");

            var email = dto.email.Trim().ToLowerInvariant();

            if (await userRepo.IsEmailExist(email, userId))
                throw new ConflictException(
                    "This email is already registered.");

            user.FullName = dto.fullName.Trim();
            user.Email = email;
            user.PhoneNumber = dto.phoneNumber.Trim();

            // Update the profile photo only if a new one is provided.
            if (dto.imageURL is not null)
            {
                user.ImageURL = dto.imageURL;
            }

            return await userRepo.EditProfileAsync(user);
        }

        // FR-06: Get All Users
        public async Task<List<UserResponseDto>> GetAllUsersAsync(
            string? search,
            int? roleId,
            bool? isActive,
            string? sortBy,
            bool descending,
            int pageNmber,
            int pageSize)
        {
            var users = await userRepo.GetAllUsersAsync(
                search,
                roleId,
                isActive,
                sortBy,
                descending,
                pageNmber,
                pageSize);

            return users.Select(u => u.ToDto()).ToList();
        }

        // Get User by ID
        public async Task<UserResponseDto?> GetUserByIdAsync(
            int userId)
        {
            if (userId <= 0)
            {
                throw new ArgumentException(
                    "Invalid user ID.");
            }

            var user = await userRepo.GetUserByIdAsync(userId);

            return user?.ToDto();
        }

        // Get User by Email
        public async Task<UserResponseDto?> GetUserByEmailAsync(
            string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException(
                    "Email is required.");
            }

            var normalizedEmail =
                email.Trim().ToLowerInvariant();

            var user = await userRepo.GetUserByEmailAsync(
                normalizedEmail);

            return user?.ToDto();
        }

        // Get Users by Role
        public async Task<List<UserResponseDto>> GetUsersByRoleAsync(
            string role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                throw new ArgumentException(
                    "Role is required.");
            }

            var users = await userRepo.GetUsersByRoleAsync(
                role.Trim());

            return users.Select(u => u.ToDto()).ToList();
        }

        // FR-06: Change User Role
        public async Task<UserResponseDto> ChangUserRole( int id, string role)
        {
            var dto = new ChangeUserRoleDto(id, role);

            await roleValidator.ValidateAndThrowAsync(dto);

            var user = await userRepo.GetUserByIdAsync(dto.userId)
                ?? throw new KeyNotFoundException("User not found.");

            var selectedRole = await roleRepo.GetByNameAsync(dto.role.Trim())
                ?? throw new KeyNotFoundException("Role not found.");

            var updated = await userRepo.ChangUserRole(
                dto.userId, selectedRole.Id);

            if (!updated)
                throw new InvalidOperationException(
                    "Failed to update user role.");

            user.RoleId = selectedRole.Id;
            user.Role = selectedRole;

            return user.ToDto();
        }

        // FR-06: Activate / Deactivate User
        public async Task<UserResponseDto> ChangeUserStatus(
       int userId, int statusId)
        {
            var dto = new ChangeUserStatusDto(userId, statusId);

            await statusValidator.ValidateAndThrowAsync(dto);

            var user = await userRepo.GetUserByIdAsync(dto.userId)
                ?? throw new KeyNotFoundException("User not found.");

            var newStatus = (UserStatus)dto.statusId;
            var isActive = newStatus == UserStatus.Active;

            var updated = await userRepo.ChangeUserStatus(
                dto.userId, isActive);

            if (!updated)
                throw new InvalidOperationException(
                    "Failed to update user status.");

            user.Status = newStatus;
            user.IsActive = isActive;

            return user.ToDto();
        }
        public async Task<PagedResultDto<DriverResponseDto>> GetPagedDriversAsync(DriverFilterDto filter)
        {
            await driverFilterValidator.ValidateAndThrowAsync(filter);

            return await userRepo.GetPagedDriversAsync(filter);
        }
    }
}