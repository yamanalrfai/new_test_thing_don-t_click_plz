using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Vehicles;

public record CreateVehicleDto(
    string PlateNumber,
    string Model,
    VehicleType Type,
    int Year,
    string? PhotoUrl
);

public record UpdateVehicleDto(
    string PlateNumber,
    string Model,
    VehicleType Type,
    int Year,
    string? PhotoUrl,
    bool IsActive
);

public record VehicleFilterDto(
    string? SearchTerm,
    VehicleType? Type,
    bool? IsActive,
    string? SortBy = "PlateNumber",
    string? SortDirection = "asc",
    int PageNumber = 1,
    int PageSize = 10
);

public record VehicleResponseDto(
    int Id,
    string PlateNumber,
    string Model,
    VehicleType Type,
    int Year,
    string? PhotoUrl,
    bool IsActive
);

public record UploadVehicleImageDto(
    Stream? Content,
    string? FileName,
    long Length
);