using System.ComponentModel.DataAnnotations;
using AutoRent.Application.DTOs.Catalog;

namespace AutoRent.Application.DTOs.Wishlist;

public sealed record AddWishlistItemRequest([Range(1, long.MaxValue)] long CarId);

public sealed record WishlistItemDto(
    long CarId,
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
