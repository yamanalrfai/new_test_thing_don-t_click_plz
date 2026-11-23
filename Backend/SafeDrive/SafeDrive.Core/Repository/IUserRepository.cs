using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Text;

namespace SafeDrive.Core.Repository
{
    public interface IUserRepository
    {
        Task<bool> EditProfileAsync(User user); //for all useres

        Task<User> AddUserAsync(User user); //for admin

        Task<bool> DeleteUserByIdAsync(int userId);


        Task<List<User>> GetAllUsersAsync(string? search , int?roleId , bool?isActive , string?sortBy ,
                                            bool descending ,int pageNmber ,int pageSize );

        Task<User?> GetUserByIdAsync(int userId);

        Task<User?> GetUserByEmailAsync(string email);

        Task<User> ChangUserRole(int id, int role);

        Task<User> ChangeUserStatus(User user);
        Task<bool> IsEmailExist(string email);
        
    }
}
