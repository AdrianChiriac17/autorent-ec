using System.ComponentModel.DataAnnotations;

namespace AutoRent.Application.DTOs.Admin;

public sealed record AdminCarBrandDto(long Id, string Name, int ModelCount);

public sealed record CreateCarBrandRequest(
    [Required, StringLength(100, MinimumLength = 2)] string Name);

public sealed record AdminCarModelImageDto(
    long Id,
    string ImageUrl,
    int SortOrder,
    bool IsPrimary);

public sealed record AdminCarModelFeatureDto(
    long CarFeatureId,
    long FeatureDefinitionId,
    string Name,
    string FeatureGroup,
    bool UniquePerCar,
    decimal ExtraPricePerDay);

public sealed record AdminCarModelDto(
    long Id,
    long CarBrandId,
    string BrandName,
    string Name,
    short ModelYear,
    short Seats,
    decimal BasePricePerDay,
    string? Description,
    bool IsActive,
    int CarCount,
    IReadOnlyList<AdminCarModelImageDto> Images,
    IReadOnlyList<AdminCarModelFeatureDto> Features);

public sealed record ModelFeaturePriceInput(
    [Range(1, long.MaxValue)] long FeatureDefinitionId,
    [Range(0, 100000)] decimal ExtraPricePerDay);

public sealed record UpsertCarModelRequest(
    [Range(1, long.MaxValue)] long CarBrandId,
    [Required, StringLength(120, MinimumLength = 1)] string Name,
    [Range(1990, 2035)] short ModelYear,
    [Range(2, 9)] short Seats,
    [Range(1, 100000)] decimal BasePricePerDay,
    [StringLength(2000)] string? Description,
    bool IsActive,
    IReadOnlyList<ModelFeaturePriceInput>? Features);

public sealed record ToggleCarModelActiveRequest(bool IsActive);

public sealed record AdminCarFeatureDto(
    long CarFeatureId,
    long FeatureDefinitionId,
    string Name,
    string FeatureGroup,
    decimal ExtraPricePerDay);

public sealed record AdminCarDto(
    long Id,
    long CarModelId,
    string BrandName,
    string ModelName,
    short ModelYear,
    string Vin,
    string LicensePlate,
    string Status,
    bool IsActive,
    decimal DailyRate,
    IReadOnlyList<AdminCarFeatureDto> Features,
    int UpcomingMaintenanceCount);

public sealed record CreateCarRequest(
    [Range(1, long.MaxValue)] long CarModelId,
    [Required, StringLength(32, MinimumLength = 5)] string Vin,
    [Required, StringLength(20, MinimumLength = 3)] string LicensePlate,
    [Required] string Status,
    IReadOnlyList<long>? CarFeatureIds);

public sealed record UpdateCarRequest(
    [Required, StringLength(32, MinimumLength = 5)] string Vin,
    [Required, StringLength(20, MinimumLength = 3)] string LicensePlate,
    [Required] string Status,
    bool IsActive,
    IReadOnlyList<long>? CarFeatureIds);

public sealed record UpdateCarStatusRequest(
    [Required] string Status);

public sealed record AdminMaintenanceBlockDto(
    long Id,
    long CarId,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    string? Reason);

public sealed record CreateMaintenanceBlockRequest(
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    [StringLength(500)] string? Reason);

public sealed record AdminExtraOptionDto(
    long Id,
    string Name,
    decimal Price,
    string PricingType,
    bool IsActive);

public sealed record UpsertExtraOptionRequest(
    [Required, StringLength(100, MinimumLength = 2)] string Name,
    [Range(0, 100000)] decimal Price,
    [Required] string PricingType,
    bool IsActive);
