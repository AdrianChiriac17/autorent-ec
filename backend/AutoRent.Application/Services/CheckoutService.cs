using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Checkout;
using AutoRent.Application.DTOs.Orders;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AutoRent.Application.Services;

public sealed class CheckoutService(
    IAutoRentDbContextProvider dbProvider,
    IEmailSender emailSender,
    ILogger<CheckoutService> logger)
{
    public async Task<IReadOnlyList<PickupLocationDto>> ListPickupLocationsAsync(CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        return await db.PickupLocations.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Fee)
            .ThenBy(p => p.Id)
            .Select(p => new PickupLocationDto(p.Id, p.Name, p.Address, p.Fee))
            .ToListAsync(ct);
    }

    public async Task<CheckoutPreviewDto> PreviewAsync(
        long userId, CheckoutPreviewRequest request, CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var pickup = await db.PickupLocations.AsNoTracking()
            .Where(p => p.Id == request.PickupLocationId && p.IsActive)
            .Select(p => new PickupLocationDto(p.Id, p.Name, p.Address, p.Fee))
            .SingleOrDefaultAsync(ct)
            ?? throw AppException.NotFound("checkout.pickup_not_found", "Selected pick-up location is not available.");

        var cart = await CartService.BuildCartDtoAsync(db, userId, DateTimeOffset.UtcNow, ct);
        if (cart.Items.Count == 0)
        {
            throw AppException.BusinessRule("checkout.empty_cart", "Your cart is empty.");
        }

        var totalAmount = PricingService.CalculateOrderTotal(
            cart.Items.Select(i => i.LineTotal),
            pickup.Fee);

        return new CheckoutPreviewDto(
            cart.Items,
            pickup,
            cart.Subtotal,
            pickup.Fee,
            totalAmount,
            cart.Currency,
            cart.AllAvailable);
    }

    public async Task<OrderDetailDto> PlaceOrderAsync(
        long userId, PlaceOrderRequest request, CancellationToken ct)
    {
        var nowUtc = DateTimeOffset.UtcNow;
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var pickup = await db.PickupLocations.AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == request.PickupLocationId && p.IsActive, ct)
            ?? throw AppException.NotFound("checkout.pickup_not_found", "Selected pick-up location is not available.");

        var cart = await db.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.Car)
                    .ThenInclude(car => car.CarModel)
                        .ThenInclude(m => m.CarBrand)
            .Include(c => c.Items)
                .ThenInclude(i => i.Car)
                    .ThenInclude(car => car.CarModel)
                        .ThenInclude(m => m.Images)
            .Include(c => c.Items)
                .ThenInclude(i => i.Car)
                    .ThenInclude(car => car.FeatureAssignments)
                        .ThenInclude(a => a.CarFeature)
                            .ThenInclude(f => f.FeatureDefinition)
            .Include(c => c.Items)
                .ThenInclude(i => i.ExtraOptions)
                    .ThenInclude(e => e.ExtraOption)
            .SingleOrDefaultAsync(c => c.UserId == userId, ct);

        if (cart is null || cart.Items.Count == 0)
        {
            throw AppException.BusinessRule("checkout.empty_cart", "Your cart is empty.");
        }

        if (cart.Items.Count > CartService.MaxCartItems)
        {
            throw AppException.BusinessRule(
                "checkout.too_many_items",
                $"An order can hold at most {CartService.MaxCartItems} cars.");
        }

        var orderedItems = cart.Items.OrderBy(i => i.Id).ToList();

        // Check for duplicate overlapping car intervals within the cart itself.
        for (var i = 0; i < orderedItems.Count; i++)
        {
            for (var j = i + 1; j < orderedItems.Count; j++)
            {
                var a = orderedItems[i];
                var b = orderedItems[j];
                if (a.CarId == b.CarId && a.StartDate < b.EndDate && a.EndDate > b.StartDate)
                {
                    throw AppException.Conflict(
                        "checkout.duplicate_car_interval",
                        "Your cart contains overlapping dates for the same car.");
                }
            }
        }

        // Re-validate every car's rental period, availability, and extra options before creating the order.
        var orderItems = new List<OrderItem>(orderedItems.Count);
        foreach (var cartItem in orderedItems)
        {
            var days = PricingService.ValidateRentalPeriod(cartItem.StartDate, cartItem.EndDate, nowUtc);
            var unavailability = await CartService.GetCarUnavailableReasonAsync(
                db, cartItem.Car, cartItem.StartDate, cartItem.EndDate, nowUtc, ct);
            if (unavailability is not null)
            {
                throw AppException.Conflict("checkout.car_unavailable", unavailability);
            }

            if (cartItem.ExtraOptions.Any(e => !e.ExtraOption.IsActive))
            {
                throw AppException.Conflict(
                    "checkout.extra_unavailable",
                    "One or more selected extra options are no longer available.");
            }

            var car = cartItem.Car;
            var model = car.CarModel;
            var featureSnapshots = car.FeatureAssignments
                .OrderBy(a => a.CarFeature.FeatureDefinition.FeatureGroup)
                .ThenBy(a => a.CarFeature.FeatureDefinition.Name)
                .Select(a => new OrderItemFeature
                {
                    CarFeatureId = a.CarFeatureId,
                    NameSnapshot = a.CarFeature.FeatureDefinition.Name,
                    PricePerDaySnapshot = a.CarFeature.ExtraPricePerDay,
                })
                .ToList();

            var extraSnapshots = cartItem.ExtraOptions
                .OrderBy(e => e.ExtraOptionId)
                .Select(e => new OrderItemExtraOption
                {
                    ExtraOptionId = e.ExtraOptionId,
                    NameSnapshot = e.ExtraOption.Name,
                    PriceSnapshot = e.ExtraOption.Price,
                    PricingTypeSnapshot = e.ExtraOption.PricingType,
                })
                .ToList();

            var dailyRate = PricingService.CalculateCarDailyRate(
                model.BasePricePerDay,
                featureSnapshots.Select(f => f.PricePerDaySnapshot));

            var lineTotal = PricingService.CalculateLineTotal(
                dailyRate,
                days,
                extraSnapshots.Select(e => (e.PriceSnapshot, e.PricingTypeSnapshot)));

            var orderItem = new OrderItem
            {
                CarId = car.Id,
                Car = car,
                StartDate = cartItem.StartDate,
                EndDate = cartItem.EndDate,
                BasePriceSnapshot = model.BasePricePerDay,
                LineTotal = lineTotal,
                CarDescriptionSnapshot = $"{model.CarBrand.Name} {model.Name} {model.ModelYear} ({car.LicensePlate})",
            };

            foreach (var feature in featureSnapshots)
            {
                orderItem.Features.Add(feature);
            }

            foreach (var extra in extraSnapshots)
            {
                orderItem.ExtraOptions.Add(extra);
            }

            orderItems.Add(orderItem);
        }

        var subtotal = decimal.Round(orderItems.Sum(i => i.LineTotal), 2, MidpointRounding.AwayFromZero);
        var totalAmount = PricingService.CalculateOrderTotal(orderItems.Select(i => i.LineTotal), pickup.Fee);
        var orderNumber = await GenerateUniqueOrderNumberAsync(db, nowUtc.Year, ct);

        var order = new Order
        {
            UserId = userId,
            PickupLocationId = pickup.Id,
            OrderNumber = orderNumber,
            Status = OrderStatus.New,
            PaymentStatus = PaymentStatus.Unpaid,
            Subtotal = subtotal,
            PickupFeeSnapshot = pickup.Fee,
            TotalAmount = totalAmount,
            Currency = CartService.DefaultCurrency,
            BillingAddressSnapshot = FormatBillingAddress(request.BillingAddress, request.DeliveryAddress),
            CreatedAt = nowUtc,
        };

        foreach (var item in orderItems)
        {
            order.Items.Add(item);
        }

        db.Orders.Add(order);

        if (request.SaveAddressToProfile)
        {
            var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, ct);
            if (user is not null)
            {
                user.AddressLine = request.BillingAddress.AddressLine.Trim();
                user.City = request.BillingAddress.City.Trim();
                user.County = request.BillingAddress.County.Trim();
                user.PostalCode = request.BillingAddress.PostalCode.Trim();
                user.Country = string.IsNullOrWhiteSpace(request.BillingAddress.Country)
                    ? "Romania"
                    : request.BillingAddress.Country.Trim();
                if (!string.IsNullOrWhiteSpace(request.BillingAddress.Phone))
                {
                    user.Phone = request.BillingAddress.Phone.Trim();
                }
            }
        }

        // Clear the user's cart atomically inside the same SaveChanges transaction.
        db.CartItems.RemoveRange(cart.Items);
        cart.UpdatedAt = nowUtc;

        await db.SaveChangesAsync(ct);

        order.PickupLocation = pickup;
        var detail = OrderService.MapToDetail(order);

        var recipient = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Email, u.FullName })
            .SingleOrDefaultAsync(ct);

        if (recipient is not null)
        {
            try
            {
                await emailSender.SendAsync(
                    OrderEmailComposer.OrderPlaced(recipient.Email, recipient.FullName, detail),
                    ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Failed to send order placed email for {OrderNumber}.", detail.OrderNumber);
            }
        }

        return detail;
    }

    private static async Task<string> GenerateUniqueOrderNumberAsync(
        IAutoRentDbContext db, int year, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var candidate = $"AR-{year}-{RandomNumberGenerator.GetInt32(100_000, 1_000_000)}";
            var exists = await db.Orders.AsNoTracking().AnyAsync(o => o.OrderNumber == candidate, ct);
            if (!exists)
            {
                return candidate;
            }
        }

        return $"AR-{year}-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }

    private static string FormatBillingAddress(BillingAddressInput billing, string? deliveryAddress)
    {
        var country = string.IsNullOrWhiteSpace(billing.Country) ? "Romania" : billing.Country.Trim();
        var sb = new StringBuilder();
        sb.AppendLine(billing.FullName.Trim());
        sb.AppendLine(billing.AddressLine.Trim());
        sb.Append(CultureInfo.InvariantCulture, $"{billing.PostalCode.Trim()} {billing.City.Trim()}, {billing.County.Trim()}, {country}");
        if (!string.IsNullOrWhiteSpace(billing.Phone))
        {
            sb.AppendLine();
            sb.Append(billing.Phone.Trim());
        }

        if (!string.IsNullOrWhiteSpace(deliveryAddress))
        {
            sb.AppendLine();
            sb.Append("Delivery: ");
            sb.Append(deliveryAddress.Trim());
        }

        return sb.ToString();
    }
}
