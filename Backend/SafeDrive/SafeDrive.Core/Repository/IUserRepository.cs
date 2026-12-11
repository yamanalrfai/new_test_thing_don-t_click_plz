using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Text;

namespace SafeDrive.Core.Repository
{
    public interface IUserRepository
    {
        Task<bool> EditProfileAsync(User user); //for all useres

        Task<int> AddUserAsync(User user); //for admin

        Task<bool> DeleteUserByIdAsync(int userId);


        Task<List<User>> GetAllUsersAsync(string? search , int?roleId , bool?isActive , string?sortBy ,
                                            bool descending ,int pageNmber ,int pageSize );

        Task<User?> GetUserByIdAsync(int userId);

        Task<User?> GetUserByEmailAsync(string email);

        Task<bool> ChangUserRole(int id, int roleId);

        Task<bool> ChangeUserStatus(int UserID , bool newStatus);
        Task<bool> IsEmailExist(string email ,int? excludeId = null);
        Task<bool> IsLicenceNumberExistAsync(string licenceNumber);
        Task<List<User>> GetUsersByRoleAsync (int roleId);
        Task<List<User>> GetUsersByRoleAsync (string roleName);
        Task<bool> ChangePasswordAsync (int UserID , string passwordHash);
        Task<PagedResultDto<User>> GetPagedDriversAsync(DriverFilterDto filter);
        Task<bool> UpdateScoreAndRiskLevelAsync(int userId, decimal? score, RiskLevel riskLevel);

    }
}
