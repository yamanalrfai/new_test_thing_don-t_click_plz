namespace SafeDrive.Core.DTOs.Badges;

public sealed record BadgeResponseDto(
    int Id,
    string Name,
    string Description,
    string Icon);

public sealed record DriverBadgeResponseDto(
    int Id,
    int DriverId,
    string DriverName,
    int BadgeId,
    string BadgeName,
    string Description,
    string Icon,
    string AwardPeriod,
    DateTime EarnedAt);
