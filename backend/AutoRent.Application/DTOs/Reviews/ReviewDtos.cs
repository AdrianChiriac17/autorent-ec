using System.ComponentModel.DataAnnotations;

namespace AutoRent.Application.DTOs.Reviews;

public sealed record CreateReviewRequest(
    [Range(1, 5)] short Rating,
    [StringLength(2000)] string? Comment);

public sealed record ReviewDto(
    long Id,
    long CarModelId,
    string AuthorName,
    short Rating,
    string? Comment,
    DateTimeOffset RentalEndDate);

public sealed record ModelReviewsDto(
    IReadOnlyList<ReviewDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    double? AverageRating,
    int ReviewCount,
    bool CanReview,
    bool HasReviewed);

public sealed record AdminReviewDto(
    long Id,
    long CarModelId,
    string BrandName,
    string ModelName,
    long UserId,
    string AuthorName,
    string AuthorEmail,
    string BookingReference,
    short Rating,
    string? Comment,
    bool IsHidden,
    DateTimeOffset RentalEndDate);

public sealed record UpdateReviewVisibilityRequest(bool IsHidden);
