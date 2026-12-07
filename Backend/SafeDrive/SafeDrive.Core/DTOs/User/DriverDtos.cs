
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.User;

public record DriverFilterDto(
    string? SearchTerm = null,
    RiskLevel? RiskLevel = null,
    string? SortBy = "FullName",
    string? SortDirection = "asc",
    int PageNumber = 1,
    int PageSize = 10
);

public record DriverResponseDto(
    int Id,
    string FullName,
    string Email,
    string PhoneNumber,
    string? ImageURL,
    string? LicenceNumber,
    DateTime? JoinedAt,
    decimal? CurrentScore,
    RiskLevel RiskLevel,
    bool IsActive
);
