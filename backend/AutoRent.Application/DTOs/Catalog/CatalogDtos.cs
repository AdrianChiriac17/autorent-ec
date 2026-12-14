namespace AutoRent.Application.DTOs.Catalog;

public sealed record CarBrandDto(long Id, string Name, int ModelCount);

public sealed record FeatureDefinitionDto(long Id, string Name, string FeatureGroup, bool UniquePerCar);

public sealed record ExtraOptionDto(long Id, string Name, decimal Price, string PricingType);

public sealed record CarModelImageDto(long Id, string ImageUrl, int SortOrder, bool IsPrimary);

public sealed record CarModelFeatureDto(
    long CarFeatureId,
    long FeatureDefinitionId,
    string Name,
    string FeatureGroup,
    bool UniquePerCar,
    decimal ExtraPricePerDay);

public sealed record CarModelSummaryDto(
    long Id,
    long BrandId,
    string BrandName,
    string Name,
    short ModelYear,
    short Seats,
    decimal BasePricePerDay,
    decimal MinDailyRate,
    string? Description,
    string? PrimaryImageUrl,
    int TotalCarCount,
    int AvailableCarCount,
    double? AverageRating,
    int ReviewCount);

public sealed record CarModelDetailDto(
    long Id,
    long BrandId,
    string BrandName,
    string Name,
    short ModelYear,
    short Seats,
    decimal BasePricePerDay,
    string? Description,
    IReadOnlyList<CarModelImageDto> Images,
    IReadOnlyList<CarModelFeatureDto> AvailableFeatures,
    int TotalCarCount,
    int AvailableCarCount,
    double? AverageRating,
    int ReviewCount);

public sealed record InstalledFeatureDto(
    long CarFeatureId,
    long FeatureDefinitionId,
    string Name,
    string FeatureGroup,
    bool UniquePerCar,
    decimal ExtraPricePerDay);

public sealed record CarSummaryDto(
    long Id,
    long CarModelId,
    string BrandName,
    string ModelName,
    short ModelYear,
    short Seats,
    string LicensePlate,
    string Status,
    decimal BasePricePerDay,
    decimal DailyRate,
    bool IsAvailable,
    string? PrimaryImageUrl,
    IReadOnlyList<InstalledFeatureDto> Features);

public sealed record CarDetailDto(
    long Id,
    long CarModelId,
    string BrandName,
    string ModelName,
    short ModelYear,
    short Seats,
    string? ModelDescription,
    string Vin,
    string LicensePlate,
    string Status,
    decimal BasePricePerDay,
    decimal DailyRate,
    bool IsAvailable,
    IReadOnlyList<CarModelImageDto> Images,
    IReadOnlyList<InstalledFeatureDto> Features);

public sealed record CarModelQuery(
    int Page = 1,
    int PageSize = 12,
    string? Search = null,
    long? BrandId = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    short? Seats = null,
    DateTimeOffset? StartDate = null,
    DateTimeOffset? EndDate = null,
    bool OnlyAvailable = false,
    IReadOnlyList<long>? FeatureIds = null,
    string? Sort = null);

public sealed record CarFilterQuery(
    long? CarModelId = null,
    IReadOnlyList<long>? FeatureIds = null,
    DateTimeOffset? StartDate = null,
    DateTimeOffset? EndDate = null,
    bool OnlyAvailable = false);
