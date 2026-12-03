using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Repository
{
    public class RoleRepository(AppDbContext db) : IRoleRepository
    {
        public async Task<List<Role>> GetAllAsync()
        {
            return await db.Roles.AsNoTracking().ToListAsync();
        }

        public async Task<Role?> GetByIdAsync(int id)
        {
            return await db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<Role?> GetByNameAsync(string name)
        {
            var normalizedName = name.Trim().ToLowerInvariant();

    return await db.Roles
        .FirstOrDefaultAsync(
            r => r.Name.ToLower() == normalizedName);
             
        }
    }
}
