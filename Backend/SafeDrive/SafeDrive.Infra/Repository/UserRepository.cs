using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace SafeDrive.Infra.Repository
{
    public class UserRepository(AppDbContext db ) : IUserRepository
    {

        public async Task<int> AddUserAsync(User user)
        {
            if (await IsEmailExist(user.Email))
            {
                throw new ConflictException(
                    "Email already exists.");
            }

            if (!string.IsNullOrWhiteSpace(user.LicenceNumber))
            {
                var isDriver =
                    user.Role?.Name == UserRoles.Driver ||
                    await db.Roles.AnyAsync(r =>
                        r.Id == user.RoleId &&
                        r.Name == UserRoles.Driver);

                if (isDriver &&
                    await db.Users.AnyAsync(u =>
                        u.LicenceNumber == user.LicenceNumber))
                {
                    throw new ConflictException(
                        "Driver licence number already exists.");
                }
            }

            await db.Users.AddAsync(user);
            await db.SaveChangesAsync();

            return user.Id;
        }


        public async Task<bool> ChangePasswordAsync(int UserID, string passwordHash)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == UserID);
            if (user == null)
                throw new NotFoundException("User not found.");


            user.PasswordHash = passwordHash;
            user.MustChangePassword = false;

            
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ChangeUserStatus(int userId, bool newStatus)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                throw new NotFoundException("User ID not found");

            user.IsActive = newStatus;
            
            if (newStatus)
            user.Status = UserStatus.Active;
            
            else
            user.Status = UserStatus.Deactive;

            await db.SaveChangesAsync();

            return true;
        }

        public async Task<bool> ChangUserRole(int id, int roleId)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                throw new NotFoundException("User ID not found");

            var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
            if (role == null)
                throw new NotFoundException("Role ID not found");

            user.RoleId = role.Id;
            user.Role = role;
            await db.SaveChangesAsync();
            return true;

        }

        public async Task<bool> DeleteUserByIdAsync(int userId)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                throw new NotFoundException("User ID not found");

            db.Users.Remove(user);
            await db.SaveChangesAsync();
            return true;

        }


        public async Task<bool> EditProfileAsync(User user)
        {
            var targetUser = await db.Users.FirstOrDefaultAsync(u => u.Id == user.Id);

            if (targetUser == null)
                throw new NotFoundException("User ID not found");

            
           if (await IsEmailExist(user.Email, user.Id))
            throw new ConflictException("Email already exists.");

            
            
            targetUser.FullName = user.FullName;
            targetUser.Email = user.Email;
            targetUser.PhoneNumber = user.PhoneNumber;
            targetUser.ImageURL = user.ImageURL;

            await db.SaveChangesAsync();

            return true;
        }


        public async Task<List<User>> GetAllUsersAsync(string? search, int? roleId, bool? isActive, string? sortBy, bool descending, int pageNumber, int pageSize)
        {
           IQueryable<User> query = db.Users
            .Include(u => u.Role)
            .AsNoTracking();

            
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(u =>u.FullName.Contains(term) ||u.Email.Contains(term));
            }

            
            if (roleId.HasValue)
            {
                query = query.Where(u => u.RoleId == roleId.Value);
            }

            if (isActive.HasValue)
            {
                query = query.Where(u => u.IsActive == isActive.Value);
            }

            
            query = sortBy?.Trim().ToLower() 
            switch
            {
                "fullname" => descending
                    ? query.OrderByDescending(u => u.FullName)
                    : query.OrderBy(u => u.FullName),

                "email" => descending
                    ? query.OrderByDescending(u => u.Email)
                    : query.OrderBy(u => u.Email),

                "joinedat" => descending
                    ? query.OrderByDescending(u => u.JoinedAt)
                    : query.OrderBy(u => u.JoinedAt),

                "currentscore" => descending
                    ? query.OrderByDescending(u => u.CurrentScore)
                    : query.OrderBy(u => u.CurrentScore),

                _ => descending
                ? query.OrderByDescending(u => u.Id)
                : query.OrderBy(u => u.Id)
            };

           
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 100);

            query = query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize);

            return await query.ToListAsync();
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();

            return await db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.Email.ToLower() == normalizedEmail);
        }

        public async Task<User?> GetUserByIdAsync(int userId)
        {
            return await db.Users
       .Include(u => u.Role)
       .FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task<List<User>> GetUsersByRoleAsync(int roleId)
        {
            var users = db.Users .Include(u => u.Role)
            .AsNoTracking()
            .Where(u => u.RoleId == roleId);
            return await users.ToListAsync();
        }

        public async Task<List<User>> GetUsersByRoleAsync(string roleName)
        {
            var normalizedRole = roleName.Trim().ToLowerInvariant();

            return await db.Users
                .Include(u => u.Role)
                .AsNoTracking()
                .Where(u =>
                    u.Role.Name.ToLower() == normalizedRole)
                .ToListAsync();
        }

        public async Task<bool> IsEmailExist(string email, int? excludeId = null)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();

            return await db.Users.AnyAsync(u =>
                u.Email.ToLower() == normalizedEmail &&
                (!excludeId.HasValue ||
                 u.Id != excludeId.Value));
        }

        private async Task<bool> IsDrivingLicenceValid(string? drivingLicence)
        {
            if (string.IsNullOrWhiteSpace(drivingLicence))
                return false;

            return !await db.Users.AnyAsync(u => u.LicenceNumber == drivingLicence);
        }


        public async Task<PagedResultDto<DriverResponseDto>> GetPagedDriversAsync(
            DriverFilterDto filter)
        {
            var query = db.Users
                .AsNoTracking()
                .Where(u => u.Role.Name == UserRoles.Driver);

            // Search by driver name
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var term = filter.SearchTerm.Trim().ToLower();

                query = query.Where(u =>
                    u.FullName.ToLower().Contains(term));
            }

            // Filter by Risk Level
            if (filter.RiskLevel.HasValue)
            {
                query = query.Where(u =>
                    u.RiskLevel == filter.RiskLevel.Value);
            }

            // Count after filtering
            var totalCount = await query.CountAsync();

            // Sorting
            bool desc = string.Equals(
                filter.SortDirection?.Trim(),
                "desc",
                StringComparison.OrdinalIgnoreCase);

            IOrderedQueryable<User> ordered =
                filter.SortBy?.Trim().ToLowerInvariant() switch
                {
                    "currentscore" => desc
                        ? query.OrderBy(u => u.CurrentScore == null)
                            .ThenByDescending(u => u.CurrentScore)
                        : query.OrderBy(u => u.CurrentScore == null)
                            .ThenBy(u => u.CurrentScore),

                    _ => desc
                        ? query.OrderByDescending(u => u.FullName)
                        : query.OrderBy(u => u.FullName)
                };

            // Stable ordering
            query = ordered.ThenBy(u => u.Id);

            // Pagination
            var items = await query
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(u => new DriverResponseDto(
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.PhoneNumber,
                    u.ImageURL,
                    u.LicenceNumber,
                    u.JoinedAt,
                    u.CurrentScore,
                    u.RiskLevel,
                    u.IsActive))
                .ToListAsync();

            return new PagedResultDto<DriverResponseDto>(
                items,
                totalCount,
                filter.PageNumber,
                filter.PageSize);
        }

    }
}
