using System.ComponentModel.DataAnnotations;

namespace AutoRent.Application.DTOs.Cart;

public sealed record ExtraOptionDto(
    long Id,
    string Name,
    decimal Price,
    string PricingType);

public sealed record CartItemFeatureDto(
    long CarFeatureId,
    string Name,
    decimal PricePerDay);

public sealed record CartItemExtraDto(
    long ExtraOptionId,
    string Name,
    decimal UnitPrice,
    string PricingType,
    decimal TotalPrice);

public sealed record CartItemDto(
    long Id,
    long CarId,
    long CarModelId,
    string BrandName,
    string ModelName,
    short ModelYear,
    string LicensePlate,
    string? ImageUrl,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    int RentalDays,
    decimal BasePricePerDay,
    decimal DailyRate,
    decimal ExtrasTotal,
    decimal LineTotal,
    bool IsAvailable,
    string? UnavailableReason,
    IReadOnlyList<CartItemFeatureDto> Features,
    IReadOnlyList<CartItemExtraDto> ExtraOptions);

public sealed record CartDto(
    IReadOnlyList<CartItemDto> Items,
    int MaxItems,
    decimal Subtotal,
    string Currency,
    bool AllAvailable,
    IReadOnlyList<ExtraOptionDto> AvailableExtraOptions);

public sealed record AddCartItemRequest(
    [Range(1, long.MaxValue)] long CarId,
    [Required] DateTimeOffset StartDate,
    [Required] DateTimeOffset EndDate,
    IReadOnlyList<long>? ExtraOptionIds = null);

public sealed record UpdateCartItemRequest(
    [Required] DateTimeOffset StartDate,
    [Required] DateTimeOffset EndDate,
    IReadOnlyList<long>? ExtraOptionIds = null);
