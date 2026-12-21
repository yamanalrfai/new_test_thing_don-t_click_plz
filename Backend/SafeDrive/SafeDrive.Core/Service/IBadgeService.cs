using SafeDrive.Core.DTOs.Badges;

namespace SafeDrive.Core.Service;

public interface IBadgeService
{
    Task<IReadOnlyList<BadgeResponseDto>> GetAllBadgesAsync();

    Task<IReadOnlyList<DriverBadgeResponseDto>> GetMyBadgesAsync(int currentDriverId);

    Task<IReadOnlyList<DriverBadgeResponseDto>> GetDriverBadgesAsync(
        int targetDriverId,
        int requesterUserId,
        string requesterRole);

    Task<IReadOnlyList<DriverBadgeResponseDto>> EvaluateAndAwardBadgesAsync();
}
