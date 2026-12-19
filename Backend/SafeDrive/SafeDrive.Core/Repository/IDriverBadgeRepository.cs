using SafeDrive.Core.Entities;

namespace SafeDrive.Core.Repository;

public interface IDriverBadgeRepository
{
    Task<List<DriverBadge>> GetByDriverIdAsync(int driverId);
    Task<List<DriverBadge>> GetByBadgeAndPeriodAsync(int badgeId, string awardPeriod);
    Task<bool> ExistsAsync(int driverId, int badgeId, string awardPeriod);
    Task<DriverBadge> AddAsync(DriverBadge driverBadge);
}
