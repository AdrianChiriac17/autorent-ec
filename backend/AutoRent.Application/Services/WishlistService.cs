using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Catalog;
using AutoRent.Application.DTOs.Wishlist;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.Application.Services;

public sealed class WishlistService(IAutoRentDbContextProvider dbProvider, TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<WishlistItemDto>> ListAsync(
        long userId,
        DateTimeOffset? startDate,
        DateTimeOffset? endDate,
        CancellationToken ct)
    {
        CarFilterService.ValidateDateRange(startDate, endDate);

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        return await QueryItemsAsync(db, userId, carId: null, startDate, endDate, ct);
    }

    public async Task<WishlistItemDto> AddAsync(long userId, long carId, CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var carExists = await db.Cars
            .AsNoTracking()
            .AnyAsync(c => c.Id == carId && c.IsActive && c.CarModel.IsActive, ct);

        if (!carExists)
        {
            throw AppException.NotFound("wishlist.car_not_found", "The requested car was not found.");
        }

        var alreadySaved = await db.WishlistItems
            .AsNoTracking()
            .AnyAsync(w => w.UserId == userId && w.CarId == carId, ct);

        if (!alreadySaved)
        {
            db.WishlistItems.Add(new WishlistItem { UserId = userId, CarId = carId });
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Concurrent duplicate insert is safe to treat as idempotent if the row now exists.
                var persisted = await db.WishlistItems
                    .AsNoTracking()
                    .AnyAsync(w => w.UserId == userId && w.CarId == carId, ct);
                if (!persisted)
                {
                    throw;
                }
            }
        }

        var items = await QueryItemsAsync(db, userId, carId, startDate: null, endDate: null, ct);
        return items.Single();
    }

    public async Task RemoveAsync(long userId, long carId, CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        await db.WishlistItems
            .Where(w => w.UserId == userId && w.CarId == carId)
            .ExecuteDeleteAsync(ct);
    }

    private async Task<IReadOnlyList<WishlistItemDto>> QueryItemsAsync(
        IAutoRentDbContext db,
        long userId,
        long? carId,
        DateTimeOffset? startDate,
        DateTimeOffset? endDate,
        CancellationToken ct)
    {
        var hasDates = startDate is not null && endDate is not null;
        var start = startDate ?? default;
        var end = endDate ?? default;
        var now = timeProvider.GetUtcNow();

        var query = db.WishlistItems
            .AsNoTracking()
            .Where(w => w.UserId == userId && w.Car.IsActive && w.Car.CarModel.IsActive);

        if (carId is { } targetCarId)
        {
            query = query.Where(w => w.CarId == targetCarId);
        }

        var rows = await query
            .OrderBy(w => w.Car.CarModel.CarBrand.Name)
            .ThenBy(w => w.Car.CarModel.Name)
            .ThenBy(w => w.Car.LicensePlate)
            .Select(w => new
            {
                w.CarId,
                w.Car.CarModelId,
                BrandName = w.Car.CarModel.CarBrand.Name,
                ModelName = w.Car.CarModel.Name,
                w.Car.CarModel.ModelYear,
                w.Car.CarModel.Seats,
                w.Car.LicensePlate,
                w.Car.Status,
                w.Car.CarModel.BasePricePerDay,
                IsAvailable = w.Car.Status == CarStatus.Available
                    && (!hasDates || (
                        !w.Car.Reservations.Any(r =>
                            (r.Status == ReservationStatus.Confirmed
                             || r.Status == ReservationStatus.Active
                             || (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > now)))
                            && r.StartDate < end && r.EndDate > start)
                        && !w.Car.MaintenanceBlocks.Any(b => b.StartDate < end && b.EndDate > start))),
                PrimaryImageUrl = w.Car.CarModel.Images
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => i.ImageUrl)
                    .FirstOrDefault(),
                Features = w.Car.FeatureAssignments
                    .Where(a => a.CarFeature.IsActive)
                    .OrderBy(a => a.CarFeature.FeatureDefinition.FeatureGroup)
                    .ThenBy(a => a.CarFeature.FeatureDefinition.Name)
                    .Select(a => new InstalledFeatureDto(
                        a.CarFeatureId,
                        a.CarFeature.FeatureDefinitionId,
                        a.CarFeature.FeatureDefinition.Name,
                        a.CarFeature.FeatureDefinition.FeatureGroup.ToString(),
                        a.CarFeature.FeatureDefinition.UniquePerCar,
                        a.CarFeature.ExtraPricePerDay))
                    .ToList(),
            })
            .ToListAsync(ct);

        return rows
            .Select(r => new WishlistItemDto(
                r.CarId,
                r.CarModelId,
                r.BrandName,
                r.ModelName,
                r.ModelYear,
                r.Seats,
                r.LicensePlate,
                r.Status.ToString(),
                r.BasePricePerDay,
                CarFilterService.CalculateDailyRate(r.BasePricePerDay, r.Features.Select(f => f.ExtraPricePerDay)),
                r.IsAvailable,
                r.PrimaryImageUrl,
                r.Features))
            .ToList();
    }
}
