using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Repository;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Repository
{
    public class UserRepository() : IUserRepository
    {
        public Task<User> AddUserAsync(User user)
        {
            throw new NotImplementedException();
        }

        
        public Task<User> ChangeUserStatus(User user)
        {
            throw new NotImplementedException();
        }

        public Task<User> ChangUserRole(int id, int role)
        {
            throw new NotImplementedException();
        }

        public Task<bool> DeleteUserByIdAsync(int userId)
        {
            throw new NotImplementedException();
        }

        public Task<bool> EditProfileAsync(User user)
        {
            throw new NotImplementedException();
        }

        public Task<List<User>> GetAllUsersAsync(string? search, int? roleId, bool? isActive, string? sortBy, 
                                                    bool descending, int pageNmber, int pageSize)
        {
            throw new NotImplementedException();
        }

        public Task<User?> GetUserByEmailAsync(string email)
        {
            throw new NotImplementedException();
        }

        public Task<User?> GetUserByIdAsync(int userId)
        {
            throw new NotImplementedException();
        }

        public Task<bool> IsEmailExist(string email)
        {
            throw new NotImplementedException();
        }
    }
}
