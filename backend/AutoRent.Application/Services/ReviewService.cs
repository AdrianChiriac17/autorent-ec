using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Reviews;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.Application.Services;

public sealed class ReviewService(IAutoRentDbContextProvider dbProvider)
{
    public const int MaxPageSize = 50;

    public async Task<ModelReviewsDto> ListModelReviewsAsync(
        long carModelId,
        long? currentUserId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
        {
            throw AppException.Validation(
                "pagination.invalid",
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");
        }

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var modelExists = await db.CarModels.AsNoTracking()
            .AnyAsync(m => m.Id == carModelId && m.IsActive, ct);
        if (!modelExists)
        {
            throw AppException.NotFound("car_model.not_found", "Car model not found.");
        }

        var visibleQuery = db.Reviews.AsNoTracking()
            .Where(r => r.CarModelId == carModelId && !r.IsHidden);

        var totalCount = await visibleQuery.CountAsync(ct);
        double? averageRating = null;
        if (totalCount > 0)
        {
            var avgRaw = await visibleQuery.AverageAsync(r => (double)r.Rating, ct);
            averageRating = Math.Round(avgRaw, 1);
        }

        var items = await visibleQuery
            .OrderByDescending(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReviewDto(
                r.Id,
                r.CarModelId,
                r.User.FullName,
                r.Rating,
                r.Comment,
                r.Reservation.EndDate))
            .ToListAsync(ct);

        var hasReviewed = false;
        var canReview = false;
        if (currentUserId is { } uid)
        {
            hasReviewed = await db.Reviews.AsNoTracking()
                .AnyAsync(r => r.UserId == uid && r.CarModelId == carModelId, ct);

            if (!hasReviewed)
            {
                canReview = await db.Reservations.AsNoTracking()
                    .AnyAsync(r =>
                        r.Status == ReservationStatus.Completed &&
                        r.Car.CarModelId == carModelId &&
                        r.OrderItem.Order.UserId == uid &&
                        r.Review == null, ct);
            }
        }

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new ModelReviewsDto(
            items,
            page,
            pageSize,
            totalCount,
            totalPages,
            averageRating,
            totalCount,
            canReview,
            hasReviewed);
    }

    public async Task<ReviewDto> CreateModelReviewAsync(
        long carModelId,
        long userId,
        CreateReviewRequest request,
        CancellationToken ct = default)
    {
        if (request.Rating is < 1 or > 5)
        {
            throw AppException.Validation("review.invalid_rating", "Rating must be between 1 and 5.");
        }

        var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        return await db.ExecuteInTransactionAsync(async innerCt =>
        {
            var modelExists = await db.CarModels.AsNoTracking()
                .AnyAsync(m => m.Id == carModelId && m.IsActive, innerCt);
            if (!modelExists)
            {
                throw AppException.NotFound("car_model.not_found", "Car model not found.");
            }

            var alreadyReviewed = await db.Reviews.AsNoTracking()
                .AnyAsync(r => r.UserId == userId && r.CarModelId == carModelId, innerCt);
            if (alreadyReviewed)
            {
                throw AppException.Conflict("review.already_exists", "You have already reviewed this car model.");
            }

            var eligible = await db.Reservations.AsNoTracking()
                .Where(r =>
                    r.Status == ReservationStatus.Completed &&
                    r.Car.CarModelId == carModelId &&
                    r.OrderItem.Order.UserId == userId &&
                    r.Review == null)
                .OrderByDescending(r => r.EndDate)
                .Select(r => new
                {
                    r.Id,
                    r.EndDate,
                    AuthorName = r.OrderItem.Order.User.FullName,
                })
                .FirstOrDefaultAsync(innerCt)
                ?? throw AppException.Forbidden(
                    "review.not_eligible",
                    "Only customers with a completed rental for this model can leave a review.");

            var review = new Review
            {
                UserId = userId,
                ReservationId = eligible.Id,
                CarModelId = carModelId,
                Rating = request.Rating,
                Comment = comment,
                IsHidden = false,
            };

            db.Reviews.Add(review);
            await db.SaveChangesAsync(innerCt);

            return new ReviewDto(
                review.Id,
                review.CarModelId,
                eligible.AuthorName,
                review.Rating,
                review.Comment,
                eligible.EndDate);
        }, ct);
    }

    public async Task<PagedResult<AdminReviewDto>> ListAdminReviewsAsync(
        int page,
        int pageSize,
        bool? isHidden,
        string? search,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
        {
            throw AppException.Validation(
                "pagination.invalid",
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");
        }

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var query = db.Reviews.AsNoTracking();
        if (isHidden is { } hiddenFilter)
        {
            query = query.Where(r => r.IsHidden == hiddenFilter);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
#pragma warning disable CA1304, CA1311, CA1862
            query = query.Where(r =>
                r.User.FullName.ToLower().Contains(term) ||
                r.User.Email.ToLower().Contains(term) ||
                r.CarModel.Name.ToLower().Contains(term) ||
                r.CarModel.CarBrand.Name.ToLower().Contains(term) ||
                r.Reservation.BookingReference.ToLower().Contains(term) ||
                (r.Comment != null && r.Comment.ToLower().Contains(term)));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new AdminReviewDto(
                r.Id,
                r.CarModelId,
                r.CarModel.CarBrand.Name,
                r.CarModel.Name,
                r.UserId,
                r.User.FullName,
                r.User.Email,
                r.Reservation.BookingReference,
                r.Rating,
                r.Comment,
                r.IsHidden,
                r.Reservation.EndDate))
            .ToListAsync(ct);

        return new PagedResult<AdminReviewDto>(items, page, pageSize, totalCount);
    }

    public async Task<AdminReviewDto> SetVisibilityAsync(
        long reviewId,
        bool isHidden,
        CancellationToken ct = default)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var review = await db.Reviews
            .Include(r => r.User)
            .Include(r => r.CarModel)
                .ThenInclude(m => m.CarBrand)
            .Include(r => r.Reservation)
            .SingleOrDefaultAsync(r => r.Id == reviewId, ct)
            ?? throw AppException.NotFound("review.not_found", "Review not found.");

        review.IsHidden = isHidden;
        await db.SaveChangesAsync(ct);

        return new AdminReviewDto(
            review.Id,
            review.CarModelId,
            review.CarModel.CarBrand.Name,
            review.CarModel.Name,
            review.UserId,
            review.User.FullName,
            review.User.Email,
            review.Reservation.BookingReference,
            review.Rating,
            review.Comment,
            review.IsHidden,
            review.Reservation.EndDate);
    }
}
