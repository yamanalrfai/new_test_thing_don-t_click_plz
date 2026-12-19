using SafeDrive.Core.Entities;

namespace SafeDrive.Core.Repository;

public interface IBadgeRepository
{
    Task<List<Badge>> GetAllAsync();
    Task<Badge?> GetByIdAsync(int id);
    Task<Badge?> GetByNameAsync(string name);
    Task<Badge> AddAsync(Badge badge);
}
