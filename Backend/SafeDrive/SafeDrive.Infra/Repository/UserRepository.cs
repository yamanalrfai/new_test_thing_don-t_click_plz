using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums.User;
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
                throw new Exception("Email Allready exist");

            if ((user.Role.Name == UserRoles.Driver) &&  await IsDrivingLicenceValid(user.LicenceNumber))
                throw new Exception("Driver Licence Number allready exist");

            var newUser = user;
            db.Users.Add(newUser);
            db.SaveChanges();

            return newUser.Id;
        }

        public async Task<bool> ChangePasswordAsync(int UserID, string passwordHash)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == UserID);
            if (user == null)
                throw new KeyNotFoundException("User not found.");


            user.PasswordHash = passwordHash;
            user.MustChangePassword = false;

            
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ChangeUserStatus(int userId, bool newStatus)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                throw new Exception("User ID not found");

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
                throw new Exception("User ID not found");

            var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
            if (role == null)
                throw new Exception("Role ID not found");

            user.RoleId = roleId;
            db.SaveChanges();
            return true;

        }

        public async Task<bool> DeleteUserByIdAsync(int userId)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                throw new Exception("User ID not found");

            db.Users.Remove(user);
            db.SaveChanges();

            return true;

        }


        public async Task<bool> EditProfileAsync(User user)
        {
            var targetUser = await db.Users.FirstOrDefaultAsync(u => u.Id == user.Id);

            if (targetUser == null)
                throw new Exception("User ID not found");

            
            bool emailExists = await db.Users.AnyAsync(u =>u.Email == user.Email && u.Id != user.Id);

            if (emailExists)
                throw new Exception("Email already exists");

            
            
            targetUser.FullName = user.FullName;
            targetUser.Email = user.Email;
            targetUser.PhoneNumber = user.PhoneNumber;
            targetUser.ImageURL = user.ImageURL;

            await db.SaveChangesAsync();

            return true;
        }


        public async Task<List<User>> GetAllUsersAsync(string? search, int? roleId, bool? isActive, string? sortBy, bool descending, int pageNumber, int pageSize)
        {
            var query = db.Users.AsQueryable();

            
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(u =>u.FullName.Contains(search) ||u.Email.Contains(search));
            }

            
            if (roleId.HasValue)
            {
                query = query.Where(u => u.RoleId == roleId.Value);
            }

            if (isActive.HasValue)
            {
                query = query.Where(u => u.IsActive == isActive.Value);
            }

            
            query = sortBy?.ToLower() 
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

                _ => query.OrderBy(u => u.Id)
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
            return await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<User?> GetUserByIdAsync(int userId)
        {
            return await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task<List<User>> GetUsersByRoleAsync(int roleId)
        {
            var users = db.Users.AsNoTracking().Where(u => u.RoleId == roleId);
            return await users.ToListAsync();
        }

        public async Task<List<User>> GetUsersByRoleAsync(string roleName)
        {
            return (await db.Users.AsNoTracking().Where(u => u.Role.Name.ToLower() == roleName.ToLower()).ToListAsync());
        }

        public async Task<bool> IsEmailExist(string email, int? excludeId = null)
        {
            return await db.Users.AnyAsync(u =>
                u.Email == email &&
                (!excludeId.HasValue || u.Id != excludeId.Value));
        }

        private async Task<bool> IsDrivingLicenceValid(string? drivingLicence)
        {
            if (string.IsNullOrWhiteSpace(drivingLicence))
                return false;

            return !await db.Users.AnyAsync(u => u.LicenceNumber == drivingLicence);
        }




    }
}
