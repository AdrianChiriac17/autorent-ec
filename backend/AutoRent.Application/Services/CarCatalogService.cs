using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Catalog;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.Application.Services;

public sealed class CarCatalogService(
    IAutoRentDbContextProvider dbProvider,
    TimeProvider timeProvider)
{
    public const int DefaultPageSize = 12;
    public const int MaxPageSize = 24;

    private static readonly string[] AllowedSorts = ["nameAsc", "priceAsc", "priceDesc", "newest"];

    public async Task<IReadOnlyList<CarBrandDto>> ListBrandsAsync(CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        return await db.CarBrands
            .AsNoTracking()
            .Where(b => b.CarModels.Any(m => m.IsActive))
            .OrderBy(b => b.Name)
            .Select(b => new CarBrandDto(b.Id, b.Name, b.CarModels.Count(m => m.IsActive)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<FeatureDefinitionDto>> ListFeatureDefinitionsAsync(CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        return await db.FeatureDefinitions
            .AsNoTracking()
            .OrderBy(f => f.FeatureGroup)
            .ThenBy(f => f.Name)
            .Select(f => new FeatureDefinitionDto(f.Id, f.Name, f.FeatureGroup.ToString(), f.UniquePerCar))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ExtraOptionDto>> ListExtraOptionsAsync(CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        return await db.ExtraOptions
            .AsNoTracking()
            .Where(o => o.IsActive)
            .OrderBy(o => o.PricingType)
            .ThenBy(o => o.Price)
            .ThenBy(o => o.Name)
            .Select(o => new ExtraOptionDto(o.Id, o.Name, o.Price, o.PricingType.ToString()))
            .ToListAsync(ct);
    }

    public async Task<PagedResult<CarModelSummaryDto>> ListModelsAsync(CarModelQuery query, CancellationToken ct)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > MaxPageSize)
        {
            throw AppException.Validation(
                "pagination.invalid",
                $"Page must be at least 1 and pageSize between 1 and {MaxPageSize}.");
        }

        if (query.MinPrice < 0 || query.MaxPrice < 0 || (query.MinPrice is not null && query.MaxPrice is not null && query.MinPrice > query.MaxPrice))
        {
            throw AppException.Validation(
                "price_range.invalid",
                "Price range must be non-negative and minPrice cannot exceed maxPrice.");
        }

        if (!string.IsNullOrWhiteSpace(query.Sort) && !AllowedSorts.Contains(query.Sort, StringComparer.Ordinal))
        {
            throw AppException.Validation(
                "sort.invalid",
                $"Unsupported sort '{query.Sort}'. Allowed values: {string.Join(", ", AllowedSorts)}.");
        }

        CarFilterService.ValidateDateRange(query.StartDate, query.EndDate);

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var featureIds = query.FeatureIds?.Distinct().ToList() ?? [];
        await CarFilterService.ValidateFeatureIdsAsync(db, featureIds, ct);

        var hasDates = query.StartDate is not null && query.EndDate is not null;
        var start = query.StartDate ?? default;
        var end = query.EndDate ?? default;
        var now = timeProvider.GetUtcNow();

        var models = db.CarModels
            .AsNoTracking()
            .Where(m => m.IsActive);

        if (query.BrandId is { } brandId)
        {
            models = models.Where(m => m.CarBrandId == brandId);
        }

        if (query.Seats is { } seats)
        {
            models = models.Where(m => m.Seats >= seats);
        }

        if (query.MinPrice is { } minPrice)
        {
            models = models.Where(m => m.BasePricePerDay >= minPrice);
        }

        if (query.MaxPrice is { } maxPrice)
        {
            models = models.Where(m => m.BasePricePerDay <= maxPrice);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            // Translated to SQL LOWER(...) LIKE ...; culture/StringComparison overloads are unsupported in EF LINQ.
#pragma warning disable CA1304, CA1311, CA1862
            models = models.Where(m =>
                m.Name.ToLower().Contains(term)
                || m.CarBrand.Name.ToLower().Contains(term)
                || (m.CarBrand.Name + " " + m.Name).ToLower().Contains(term));
#pragma warning restore CA1304, CA1311, CA1862
        }

        if (featureIds.Count > 0 || query.OnlyAvailable)
        {
            models = models.Where(m => m.Cars.Any(c =>
                c.IsActive
                && (!query.OnlyAvailable || (
                    c.Status == CarStatus.Available
                    && (!hasDates || (
                        !c.Reservations.Any(r =>
                            (r.Status == ReservationStatus.Confirmed
                             || r.Status == ReservationStatus.Active
                             || (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > now)))
                            && r.StartDate < end && r.EndDate > start)
                        && !c.MaintenanceBlocks.Any(b => b.StartDate < end && b.EndDate > start)))))
                && featureIds.All(fid => c.FeatureAssignments.Any(a =>
                    a.CarFeature.IsActive && a.CarFeature.FeatureDefinitionId == fid))));
        }

        var ordered = query.Sort switch
        {
            "priceAsc" => models.OrderBy(m => m.BasePricePerDay).ThenBy(m => m.Id),
            "priceDesc" => models.OrderByDescending(m => m.BasePricePerDay).ThenBy(m => m.Id),
            "newest" => models.OrderByDescending(m => m.Id),
            _ => models.OrderBy(m => m.CarBrand.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
        };

        var totalCount = await ordered.CountAsync(ct);

        var rows = await ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(m => new
            {
                m.Id,
                m.CarBrandId,
                BrandName = m.CarBrand.Name,
                m.Name,
                m.ModelYear,
                m.Seats,
                m.BasePricePerDay,
                m.Description,
                PrimaryImageUrl = m.Images
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => i.ImageUrl)
                    .FirstOrDefault(),
                TotalCarCount = m.Cars.Count(c => c.IsActive),
                AvailableCarCount = m.Cars.Count(c =>
                    c.IsActive
                    && c.Status == CarStatus.Available
                    && (!hasDates || (
                        !c.Reservations.Any(r =>
                            (r.Status == ReservationStatus.Confirmed
                             || r.Status == ReservationStatus.Active
                             || (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > now)))
                            && r.StartDate < end && r.EndDate > start)
                        && !c.MaintenanceBlocks.Any(b => b.StartDate < end && b.EndDate > start)))),
                ReviewCount = m.Reviews.Count(r => !r.IsHidden),
                AverageRating = m.Reviews
                    .Where(r => !r.IsHidden)
                    .Select(r => (double?)r.Rating)
                    .Average(),
                CarSurcharges = m.Cars
                    .Where(c => c.IsActive)
                    .Select(c => c.FeatureAssignments
                        .Where(a => a.CarFeature.IsActive)
                        .Select(a => a.CarFeature.ExtraPricePerDay)
                        .ToList())
                    .ToList(),
            })
            .ToListAsync(ct);

        var items = rows.Select(m =>
        {
            var minDailyRate = m.CarSurcharges.Count == 0
                ? m.BasePricePerDay
                : m.CarSurcharges.Min(prices => CarFilterService.CalculateDailyRate(m.BasePricePerDay, prices));

            return new CarModelSummaryDto(
                m.Id,
                m.CarBrandId,
                m.BrandName,
                m.Name,
                m.ModelYear,
                m.Seats,
                m.BasePricePerDay,
                minDailyRate,
                m.Description,
                m.PrimaryImageUrl,
                m.TotalCarCount,
                m.AvailableCarCount,
                m.AverageRating is { } avg ? Math.Round(avg, 1) : null,
                m.ReviewCount);
        }).ToList();

        return new PagedResult<CarModelSummaryDto>(items, query.Page, query.PageSize, totalCount);
    }

    public async Task<CarModelDetailDto> GetModelByIdAsync(
        long id,
        DateTimeOffset? startDate,
        DateTimeOffset? endDate,
        CancellationToken ct)
    {
        CarFilterService.ValidateDateRange(startDate, endDate);

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var hasDates = startDate is not null && endDate is not null;
        var start = startDate ?? default;
        var end = endDate ?? default;
        var now = timeProvider.GetUtcNow();

        var model = await db.CarModels
            .AsNoTracking()
            .Where(m => m.Id == id && m.IsActive)
            .Select(m => new
            {
                m.Id,
                m.CarBrandId,
                BrandName = m.CarBrand.Name,
                m.Name,
                m.ModelYear,
                m.Seats,
                m.BasePricePerDay,
                m.Description,
                Images = m.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => new CarModelImageDto(i.Id, i.ImageUrl, i.SortOrder, i.IsPrimary))
                    .ToList(),
                AvailableFeatures = m.CarFeatures
                    .Where(f => f.IsActive)
                    .OrderBy(f => f.FeatureDefinition.FeatureGroup)
                    .ThenBy(f => f.ExtraPricePerDay)
                    .ThenBy(f => f.FeatureDefinition.Name)
                    .Select(f => new CarModelFeatureDto(
                        f.Id,
                        f.FeatureDefinitionId,
                        f.FeatureDefinition.Name,
                        f.FeatureDefinition.FeatureGroup.ToString(),
                        f.FeatureDefinition.UniquePerCar,
                        f.ExtraPricePerDay))
                    .ToList(),
                TotalCarCount = m.Cars.Count(c => c.IsActive),
                AvailableCarCount = m.Cars.Count(c =>
                    c.IsActive
                    && c.Status == CarStatus.Available
                    && (!hasDates || (
                        !c.Reservations.Any(r =>
                            (r.Status == ReservationStatus.Confirmed
                             || r.Status == ReservationStatus.Active
                             || (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > now)))
                            && r.StartDate < end && r.EndDate > start)
                        && !c.MaintenanceBlocks.Any(b => b.StartDate < end && b.EndDate > start)))),
                ReviewCount = m.Reviews.Count(r => !r.IsHidden),
                AverageRating = m.Reviews
                    .Where(r => !r.IsHidden)
                    .Select(r => (double?)r.Rating)
                    .Average(),
            })
            .SingleOrDefaultAsync(ct)
            ?? throw AppException.NotFound("car_model.not_found", "Car model not found.");

        return new CarModelDetailDto(
            model.Id,
            model.CarBrandId,
            model.BrandName,
            model.Name,
            model.ModelYear,
            model.Seats,
            model.BasePricePerDay,
            model.Description,
            model.Images,
            model.AvailableFeatures,
            model.TotalCarCount,
            model.AvailableCarCount,
            model.AverageRating is { } avg ? Math.Round(avg, 1) : null,
            model.ReviewCount);
    }
}
