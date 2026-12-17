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
using SafeDrive.Core.Storage;
using SafeDrive.Core.Validators;
using System;
using System.Collections.Generic;
using System.Text;
using System.Transactions;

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
     IValidator<DriverFilterDto> driverFilterValidator,
      IImageService? imageService = null,
     IValidator<UploadUserImageDto>? uploadImageValidator = null,
     IAuditLogService? auditLog = null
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

            if (dto.role == UserRoles.Driver &&
               !string.IsNullOrWhiteSpace(dto.licenceNumber) &&
               await userRepo.IsLicenceNumberExistAsync(dto.licenceNumber.Trim()))
                throw new ConflictException("Driver licence number is already registered.");

            var passwordHash = passwordHasher.Hash(dto.password);

            var user = (dto with
            {
                fullName = dto.fullName.Trim(),
                email = email,
                phoneNumber = dto.phoneNumber.Trim(),
                licenceNumber = dto.licenceNumber?.Trim()
            }).ToEntity(role.Id, passwordHash);

            user.Role = role;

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

            var normalized = dto with
            {
                fullName = dto.fullName.Trim(),
                email = email,
                phoneNumber = dto.phoneNumber.Trim()
            };

            normalized.ToEntity(user); // Mapping is invoked only by the Service.
            if (!await userRepo.EditProfileAsync(user))
                throw new InvalidOperationException("Profile update failed.");
            return true;
        }
        // FR-05: authenticated user's image. Validation and business orchestration live in Service.
        public async Task<string> UploadProfileImageAsync(int userId, UploadUserImageDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await (uploadImageValidator ?? new UploadUserImageDtoValidator()).ValidateAndThrowAsync(dto);

            var user = await userRepo.GetUserByIdAsync(userId)
                ?? throw new NotFoundException("User not found.");
            if (!user.IsActive || user.Status != UserStatus.Active)
                throw new UnauthorizedAccessException("Account is deactivated.");

            var storage = imageService ?? throw new InvalidOperationException("Image storage is not configured.");
            var oldUrl = user.ImageURL;
            var newUrl = storage.CreateUserImageUrl(dto.FileName!);

            // Database first, file second. The ambient SQL transaction is not
            // committed until the file has been written successfully.
            using (var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
            {
                user.ImageURL = newUrl;
                if (!await userRepo.EditProfileAsync(user))
                    throw new InvalidOperationException("Profile photo update failed.");

                await storage.SaveUserImageAtUrlAsync(dto.Content!, newUrl, dto.Length);
                transaction.Complete();
            }

            if (!string.IsNullOrEmpty(oldUrl) &&
                oldUrl.StartsWith("/images/users/", StringComparison.Ordinal))
                storage.DeleteUserImage(oldUrl);

            return newUrl;
        }

        // Original Admin-only standalone upload remains separate for existing admin UI contracts.
        public async Task<string> UploadUserImageAsync(UploadUserImageDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await (uploadImageValidator ?? new UploadUserImageDtoValidator()).ValidateAndThrowAsync(dto);
            var storage = imageService ?? throw new InvalidOperationException("Image storage is not configured.");
            return await storage.SaveUserImageAsync(dto.Content!, dto.FileName!, dto.Length);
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

        public async Task<UserResponseDto> ChangeUserRoleRequestAsync(int id, ChangeUserRoleDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await roleValidator.ValidateAndThrowAsync(dto);
            if (id != dto.userId)
                throw new FluentValidation.ValidationException("User ID mismatch.");
            return await ChangUserRole(id, dto.role);
        }


        public Task<UserResponseDto> DeactivateUserAsync(int id, int currentUserId)
        {
            if (id == currentUserId)
                throw new FluentValidation.ValidationException("You cannot deactivate your own account.");
            return DeactivateAndAuditAsync(id, currentUserId);
        }

        private async Task<UserResponseDto> DeactivateAndAuditAsync(int id, int currentUserId)
        {
            var result = await ChangeUserStatus(id, (int)UserStatus.Deactive);
            if (auditLog is not null)
                await auditLog.LogAsync("UserDeactivated", "User", id,
                    $"Account of user #{id} was deactivated.", currentUserId);
            return result;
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

            // Read before the update: the repository changes the same tracked entity.
            var previousRole = user.Role?.Name ?? "unknown";

            var updated = await userRepo.ChangUserRole(
                dto.userId, selectedRole.Id);

            if (!updated)
                throw new InvalidOperationException(
                    "Failed to update user role.");

            dto.ToEntity(user, selectedRole);

            if (auditLog is not null)
                await auditLog.LogAsync("UserRoleChanged", "User", dto.userId,
                    $"Role changed from {previousRole} to {selectedRole.Name}.");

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

            dto.ToEntity(user);

            return user.ToDto();
        }
        public async Task<PagedResultDto<DriverResponseDto>> GetPagedDriversAsync(DriverFilterDto filter)
        {
            await driverFilterValidator.ValidateAndThrowAsync(filter);

            var page = await userRepo.GetPagedDriversAsync(filter);
            return new PagedResultDto<DriverResponseDto>(
                page.Items.Select(user => user.ToDriverDto()).ToList(),
                page.TotalCount, page.PageNumber, page.PageSize);
        }
    }
}