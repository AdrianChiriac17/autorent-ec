using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Cart;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.Application.Services;

public sealed class CartService(IAutoRentDbContextProvider dbProvider)
{
    public const int MaxCartItems = 3;
    public const string DefaultCurrency = "RON";

    public async Task<CartDto> GetCartAsync(long userId, CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);
        return await BuildCartDtoAsync(db, userId, DateTimeOffset.UtcNow, ct);
    }

    public async Task<CartDto> AddItemAsync(long userId, AddCartItemRequest request, CancellationToken ct)
    {
        var nowUtc = DateTimeOffset.UtcNow;
        var startUtc = request.StartDate.ToUniversalTime();
        var endUtc = request.EndDate.ToUniversalTime();
        PricingService.ValidateRentalPeriod(startUtc, endUtc, nowUtc);

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var car = await db.Cars.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == request.CarId, ct)
            ?? throw AppException.NotFound("cart.car_not_found", "Selected car does not exist.");

        var unavailability = await GetCarUnavailableReasonAsync(db, car, startUtc, endUtc, nowUtc, ct);
        if (unavailability is not null)
        {
            throw AppException.Conflict("cart.car_unavailable", unavailability);
        }

        var extras = await LoadAndValidateExtrasAsync(db, request.ExtraOptionIds, ct);

        return await db.ExecuteInTransactionAsync(async innerCt =>
        {
            var cart = await db.Carts
                .Include(c => c.Items)
                .SingleOrDefaultAsync(c => c.UserId == userId, innerCt);

            if (cart is null)
            {
                cart = new Cart { UserId = userId, UpdatedAt = nowUtc };
                db.Carts.Add(cart);
            }

            if (cart.Items.Count >= MaxCartItems)
            {
                throw AppException.Conflict(
                    "cart.max_items_reached",
                    $"Your cart can hold at most {MaxCartItems} cars at a time.");
            }

            var hasOverlapInCart = cart.Items.Any(i =>
                i.CarId == request.CarId && i.StartDate < endUtc && i.EndDate > startUtc);
            if (hasOverlapInCart)
            {
                throw AppException.Conflict(
                    "cart.duplicate_car_interval",
                    "This car is already in your cart for overlapping dates.");
            }

            var item = new CartItem
            {
                CarId = request.CarId,
                StartDate = startUtc,
                EndDate = endUtc,
            };
            foreach (var extra in extras)
            {
                item.ExtraOptions.Add(new CartItemExtraOption
                {
                    ExtraOptionId = extra.Id,
                    PriceSnapshot = extra.Price,
                    PricingTypeSnapshot = extra.PricingType,
                });
            }

            cart.Items.Add(item);
            cart.UpdatedAt = nowUtc;

            await db.SaveChangesAsync(innerCt);
            return await BuildCartDtoAsync(db, userId, nowUtc, innerCt);
        }, ct);
    }

    public async Task<CartDto> UpdateItemAsync(
        long userId, long cartItemId, UpdateCartItemRequest request, CancellationToken ct)
    {
        var nowUtc = DateTimeOffset.UtcNow;
        var startUtc = request.StartDate.ToUniversalTime();
        var endUtc = request.EndDate.ToUniversalTime();
        PricingService.ValidateRentalPeriod(startUtc, endUtc, nowUtc);

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var item = await db.CartItems
            .Include(i => i.Cart)
                .ThenInclude(c => c.Items)
            .Include(i => i.ExtraOptions)
            .Include(i => i.Car)
            .SingleOrDefaultAsync(i => i.Id == cartItemId, ct)
            ?? throw AppException.NotFound("cart.item_not_found", "Cart item not found.");

        if (item.Cart.UserId != userId)
        {
            throw AppException.Forbidden("cart.forbidden", "You do not have access to this cart item.");
        }

        var hasOverlapInCart = item.Cart.Items.Any(other =>
            other.Id != item.Id && other.CarId == item.CarId && other.StartDate < endUtc && other.EndDate > startUtc);
        if (hasOverlapInCart)
        {
            throw AppException.Conflict(
                "cart.duplicate_car_interval",
                "This car is already in your cart for overlapping dates.");
        }

        var unavailability = await GetCarUnavailableReasonAsync(db, item.Car, startUtc, endUtc, nowUtc, ct);
        if (unavailability is not null)
        {
            throw AppException.Conflict("cart.car_unavailable", unavailability);
        }

        var extras = await LoadAndValidateExtrasAsync(db, request.ExtraOptionIds, ct);

        item.StartDate = startUtc;
        item.EndDate = endUtc;

        db.CartItemExtraOptions.RemoveRange(item.ExtraOptions);
        item.ExtraOptions.Clear();
        foreach (var extra in extras)
        {
            item.ExtraOptions.Add(new CartItemExtraOption
            {
                CartItemId = item.Id,
                ExtraOptionId = extra.Id,
                PriceSnapshot = extra.Price,
                PricingTypeSnapshot = extra.PricingType,
            });
        }

        item.Cart.UpdatedAt = nowUtc;
        await db.SaveChangesAsync(ct);

        return await BuildCartDtoAsync(db, userId, nowUtc, ct);
    }

    public async Task RemoveItemAsync(long userId, long cartItemId, CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var item = await db.CartItems
            .Include(i => i.Cart)
            .SingleOrDefaultAsync(i => i.Id == cartItemId, ct)
            ?? throw AppException.NotFound("cart.item_not_found", "Cart item not found.");

        if (item.Cart.UserId != userId)
        {
            throw AppException.Forbidden("cart.forbidden", "You do not have access to this cart item.");
        }

        db.CartItems.Remove(item);
        item.Cart.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    internal static async Task<CartDto> BuildCartDtoAsync(
        IAutoRentDbContext db, long userId, DateTimeOffset nowUtc, CancellationToken ct)
    {
        var availableExtras = await db.ExtraOptions.AsNoTracking()
            .Where(e => e.IsActive)
            .OrderBy(e => e.Id)
            .Select(e => new ExtraOptionDto(e.Id, e.Name, e.Price, e.PricingType.ToString()))
            .ToListAsync(ct);

        var cartItems = await db.CartItems.AsNoTracking()
            .Where(i => i.Cart.UserId == userId)
            .OrderBy(i => i.Id)
            .Include(i => i.Car)
                .ThenInclude(c => c.CarModel)
                    .ThenInclude(m => m.CarBrand)
            .Include(i => i.Car)
                .ThenInclude(c => c.CarModel)
                    .ThenInclude(m => m.Images)
            .Include(i => i.Car)
                .ThenInclude(c => c.FeatureAssignments)
                    .ThenInclude(a => a.CarFeature)
                        .ThenInclude(f => f.FeatureDefinition)
            .Include(i => i.ExtraOptions)
                .ThenInclude(e => e.ExtraOption)
            .ToListAsync(ct);

        if (cartItems.Count == 0)
        {
            return new CartDto([], MaxCartItems, 0m, DefaultCurrency, true, availableExtras);
        }

        var carIds = cartItems.Select(i => i.CarId).Distinct().ToList();

        var maintenanceBlocks = await db.MaintenanceBlocks.AsNoTracking()
            .Where(m => carIds.Contains(m.CarId))
            .Select(m => new { m.CarId, m.StartDate, m.EndDate })
            .ToListAsync(ct);

        var activeReservations = await db.Reservations.AsNoTracking()
            .Where(r => carIds.Contains(r.CarId) &&
                (r.Status == ReservationStatus.Confirmed ||
                 r.Status == ReservationStatus.Active ||
                 (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > nowUtc))))
            .Select(r => new { r.CarId, r.StartDate, r.EndDate })
            .ToListAsync(ct);

        var itemDtos = new List<CartItemDto>(cartItems.Count);
        foreach (var item in cartItems)
        {
            var car = item.Car;
            var model = car.CarModel;
            var days = PricingService.CalculateRentalDays(item.StartDate, item.EndDate);

            var features = car.FeatureAssignments
                .OrderBy(a => a.CarFeature.FeatureDefinition.FeatureGroup)
                .ThenBy(a => a.CarFeature.FeatureDefinition.Name)
                .Select(a => new CartItemFeatureDto(
                    a.CarFeatureId,
                    a.CarFeature.FeatureDefinition.Name,
                    a.CarFeature.ExtraPricePerDay))
                .ToList();

            var dailyRate = PricingService.CalculateCarDailyRate(
                model.BasePricePerDay,
                features.Select(f => f.PricePerDay));

            var extras = item.ExtraOptions
                .OrderBy(e => e.ExtraOptionId)
                .Select(e =>
                {
                    var totalPrice = PricingService.CalculateExtraTotal(
                        e.ExtraOption.Price, e.ExtraOption.PricingType, days);
                    return new CartItemExtraDto(
                        e.ExtraOptionId,
                        e.ExtraOption.Name,
                        e.ExtraOption.Price,
                        e.ExtraOption.PricingType.ToString(),
                        totalPrice);
                })
                .ToList();

            var extrasTotal = extras.Sum(e => e.TotalPrice);
            var lineTotal = PricingService.CalculateLineTotal(
                dailyRate,
                days,
                item.ExtraOptions.Select(e => (e.ExtraOption.Price, e.ExtraOption.PricingType)));

            string? unavailableReason = null;
            if (!car.IsActive || !model.IsActive || car.Status != CarStatus.Available)
            {
                unavailableReason = "This car is no longer available for rent.";
            }
            else if (item.StartDate < nowUtc - PricingService.PastStartGrace)
            {
                unavailableReason = "Pick-up date is in the past. Update dates to continue.";
            }
            else if (maintenanceBlocks.Any(m => m.CarId == car.Id && m.StartDate < item.EndDate && m.EndDate > item.StartDate))
            {
                unavailableReason = "This car is scheduled for maintenance during these dates.";
            }
            else if (activeReservations.Any(r => r.CarId == car.Id && r.StartDate < item.EndDate && r.EndDate > item.StartDate))
            {
                unavailableReason = "This car is already reserved for these dates.";
            }
            else if (item.ExtraOptions.Any(e => !e.ExtraOption.IsActive))
            {
                unavailableReason = "One or more selected extras are no longer available.";
            }

            var primaryImage = model.Images
                .OrderByDescending(img => img.IsPrimary)
                .ThenBy(img => img.SortOrder)
                .Select(img => img.ImageUrl)
                .FirstOrDefault();

            itemDtos.Add(new CartItemDto(
                item.Id,
                car.Id,
                model.Id,
                model.CarBrand.Name,
                model.Name,
                model.ModelYear,
                car.LicensePlate,
                primaryImage,
                item.StartDate,
                item.EndDate,
                days,
                model.BasePricePerDay,
                dailyRate,
                extrasTotal,
                lineTotal,
                unavailableReason is null,
                unavailableReason,
                features,
                extras));
        }

        var subtotal = decimal.Round(itemDtos.Sum(i => i.LineTotal), 2, MidpointRounding.AwayFromZero);
        var allAvailable = itemDtos.All(i => i.IsAvailable);

        return new CartDto(itemDtos, MaxCartItems, subtotal, DefaultCurrency, allAvailable, availableExtras);
    }

    internal static async Task<string?> GetCarUnavailableReasonAsync(
        IAutoRentDbContext db,
        Car car,
        DateTimeOffset startUtc,
        DateTimeOffset endUtc,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        if (!car.IsActive || car.Status != CarStatus.Available)
        {
            return "This car is not available for rent.";
        }

        var modelActive = await db.CarModels.AsNoTracking()
            .Where(m => m.Id == car.CarModelId)
            .Select(m => m.IsActive)
            .SingleOrDefaultAsync(ct);

        if (!modelActive)
        {
            return "This car model is not currently offered for rent.";
        }

        var inMaintenance = await db.MaintenanceBlocks.AsNoTracking()
            .AnyAsync(m => m.CarId == car.Id && m.StartDate < endUtc && m.EndDate > startUtc, ct);
        if (inMaintenance)
        {
            return "This car is scheduled for maintenance during these dates.";
        }

        var isReserved = await db.Reservations.AsNoTracking()
            .AnyAsync(r =>
                r.CarId == car.Id &&
                r.StartDate < endUtc &&
                r.EndDate > startUtc &&
                (r.Status == ReservationStatus.Confirmed ||
                 r.Status == ReservationStatus.Active ||
                 (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > nowUtc))),
                ct);
        if (isReserved)
        {
            return "This car is already reserved for these dates.";
        }

        return null;
    }

    private static async Task<List<ExtraOption>> LoadAndValidateExtrasAsync(
        IAutoRentDbContext db, IReadOnlyList<long>? extraOptionIds, CancellationToken ct)
    {
        if (extraOptionIds is null || extraOptionIds.Count == 0)
        {
            return [];
        }

        var distinctIds = extraOptionIds.Distinct().ToList();
        var found = await db.ExtraOptions.AsNoTracking()
            .Where(e => distinctIds.Contains(e.Id) && e.IsActive)
            .ToListAsync(ct);

        if (found.Count != distinctIds.Count)
        {
            throw AppException.Validation("cart.invalid_extra_option", "One or more selected extra options are invalid or inactive.");
        }

        return found;
    }
}
