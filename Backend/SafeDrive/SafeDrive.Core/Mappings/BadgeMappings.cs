using SafeDrive.Core.DTOs.Badges;
using SafeDrive.Core.Entities;

namespace SafeDrive.Core.Mappings;

public static class BadgeMappings
{
    public static BadgeResponseDto ToDto(this Badge badge)
    {
        ArgumentNullException.ThrowIfNull(badge);

        return new BadgeResponseDto(
            badge.Id,
            badge.Name,
            badge.Description,
            badge.Icon);
    }

    public static DriverBadgeResponseDto ToDto(
        this DriverBadge driverBadge,
        string? fallbackDriverName = null,
        Badge? fallbackBadge = null)
    {
        ArgumentNullException.ThrowIfNull(driverBadge);

        var badge = driverBadge.Badge ?? fallbackBadge;
        return new DriverBadgeResponseDto(
            driverBadge.Id,
            driverBadge.DriverId,
            driverBadge.Driver?.FullName ?? fallbackDriverName ?? string.Empty,
            driverBadge.BadgeId,
            badge?.Name ?? string.Empty,
            badge?.Description ?? string.Empty,
            badge?.Icon ?? string.Empty,
            driverBadge.AwardPeriod,
            driverBadge.EarnedAt);
    }
}
