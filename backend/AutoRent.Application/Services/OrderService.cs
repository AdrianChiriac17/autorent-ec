using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Orders;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AutoRent.Application.Services;

public sealed class OrderService(
    IAutoRentDbContextProvider dbProvider,
    IEmailSender emailSender,
    ILogger<OrderService> logger)
{
    public const int MaxPageSize = 50;

    public async Task<PagedResult<OrderSummaryDto>> ListMyOrdersAsync(
        long userId, int page, int pageSize, string? status, CancellationToken ct)
    {
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
        {
            throw AppException.Validation(
                "pagination.invalid", $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");
        }

        OrderStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrderStatus>(status.Trim(), ignoreCase: true, out var s))
            {
                throw AppException.Validation("orders.invalid_status", "Unknown order status filter.");
            }

            parsedStatus = s;
        }

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var query = db.Orders.AsNoTracking().Where(o => o.UserId == userId);
        if (parsedStatus is { } filter)
        {
            query = query.Where(o => o.Status == filter);
        }

        var total = await query.CountAsync(ct);

        var orders = await IncludeOrderGraph(query)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var summaries = orders.Select(MapToSummary).ToList();
        return new PagedResult<OrderSummaryDto>(summaries, page, pageSize, total);
    }

    public async Task<OrderDetailDto> GetOrderByIdAsync(long actingUserId, long orderId, CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var order = await IncludeOrderGraph(db.Orders.AsNoTracking())
            .SingleOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw AppException.NotFound("order.not_found", "Order not found.");

        await EnsureOwnerOrAdminAsync(db, actingUserId, order.UserId, ct);
        return MapToDetail(order);
    }

    public async Task<OrderDetailDto> GetOrderByNumberAsync(long actingUserId, string orderNumber, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            throw AppException.Validation("order.invalid_number", "Order number is required.");
        }

        var normalized = orderNumber.Trim();
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var order = await IncludeOrderGraph(db.Orders.AsNoTracking())
            .SingleOrDefaultAsync(o => o.OrderNumber == normalized, ct)
            ?? throw AppException.NotFound("order.not_found", "Order not found.");

        await EnsureOwnerOrAdminAsync(db, actingUserId, order.UserId, ct);
        return MapToDetail(order);
    }

    public async Task<OrderDetailDto> CancelOrderAsync(long actingUserId, long orderId, CancellationToken ct)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var order = await IncludeOrderGraph(db.Orders)
            .SingleOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw AppException.NotFound("order.not_found", "Order not found.");

        await EnsureOwnerOrAdminAsync(db, actingUserId, order.UserId, ct);

        if (!CanBeCancelled(order.Status))
        {
            throw AppException.BusinessRule(
                "order.cannot_cancel",
                $"Orders with status '{order.Status}' cannot be cancelled.");
        }

        order.Status = OrderStatus.Cancelled;
        foreach (var item in order.Items)
        {
            if (item.Reservation is { Status: ReservationStatus.PendingPayment or ReservationStatus.Confirmed } reservation)
            {
                reservation.Status = ReservationStatus.Cancelled;
            }
        }

        await db.SaveChangesAsync(ct);

        try
        {
            await emailSender.SendAsync(
                OrderEmailComposer.OrderCancelled(order.User.Email, order.User.FullName, order),
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to send order cancellation email for {OrderNumber}.", order.OrderNumber);
        }

        return MapToDetail(order);
    }

    internal static OrderDetailDto MapToDetail(Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.Status.ToString(),
            order.PaymentStatus.ToString(),
            order.Subtotal,
            order.PickupFeeSnapshot,
            order.TotalAmount,
            order.Currency,
            order.PickupLocationId,
            order.PickupLocation.Name,
            order.PickupLocation.Address,
            order.BillingAddressSnapshot,
            order.CreatedAt,
            CanBeCancelled(order.Status),
            order.Items.OrderBy(i => i.Id).Select(MapItem).ToList());

    private static OrderSummaryDto MapToSummary(Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.Status.ToString(),
            order.PaymentStatus.ToString(),
            order.Subtotal,
            order.PickupFeeSnapshot,
            order.TotalAmount,
            order.Currency,
            order.PickupLocation.Name,
            order.CreatedAt,
            CanBeCancelled(order.Status),
            order.Items.OrderBy(i => i.Id).Select(MapItem).ToList());

    private static OrderItemDto MapItem(OrderItem item)
    {
        var days = PricingService.CalculateRentalDays(item.StartDate, item.EndDate);
        var features = item.Features
            .OrderBy(f => f.CarFeatureId)
            .Select(f => new OrderItemFeatureDto(f.CarFeatureId, f.NameSnapshot, f.PricePerDaySnapshot))
            .ToList();

        var dailyRate = PricingService.CalculateCarDailyRate(
            item.BasePriceSnapshot,
            features.Select(f => f.PricePerDay));

        var extras = item.ExtraOptions
            .OrderBy(e => e.ExtraOptionId)
            .Select(e => new OrderItemExtraDto(
                e.ExtraOptionId,
                e.NameSnapshot,
                e.PriceSnapshot,
                e.PricingTypeSnapshot.ToString(),
                PricingService.CalculateExtraTotal(e.PriceSnapshot, e.PricingTypeSnapshot, days)))
            .ToList();

        var extrasTotal = decimal.Round(extras.Sum(e => e.TotalPrice), 2, MidpointRounding.AwayFromZero);

        var primaryImage = item.Car.CarModel?.Images
            .OrderByDescending(img => img.IsPrimary)
            .ThenBy(img => img.SortOrder)
            .Select(img => img.ImageUrl)
            .FirstOrDefault();

        return new OrderItemDto(
            item.Id,
            item.CarId,
            item.Car.CarModelId,
            item.Car.LicensePlate,
            item.CarDescriptionSnapshot,
            primaryImage,
            item.StartDate,
            item.EndDate,
            days,
            item.BasePriceSnapshot,
            dailyRate,
            extrasTotal,
            item.LineTotal,
            item.Reservation?.BookingReference,
            item.Reservation?.Status.ToString(),
            features,
            extras);
    }

    private static IQueryable<Order> IncludeOrderGraph(IQueryable<Order> query) =>
        query
            .Include(o => o.User)
            .Include(o => o.PickupLocation)
            .Include(o => o.Items)
                .ThenInclude(i => i.Car)
                    .ThenInclude(c => c.CarModel)
                        .ThenInclude(m => m.Images)
            .Include(o => o.Items)
                .ThenInclude(i => i.Features)
            .Include(o => o.Items)
                .ThenInclude(i => i.ExtraOptions)
            .Include(o => o.Items)
                .ThenInclude(i => i.Reservation);

    private static bool CanBeCancelled(OrderStatus status) =>
        status is OrderStatus.New or OrderStatus.Paid;

    private static async Task EnsureOwnerOrAdminAsync(
        IAutoRentDbContext db, long actingUserId, long ownerUserId, CancellationToken ct)
    {
        if (actingUserId == ownerUserId)
        {
            return;
        }

        var isAdmin = await db.Users.AsNoTracking()
            .Where(u => u.Id == actingUserId)
            .Select(u => u.IsAdmin)
            .SingleOrDefaultAsync(ct);

        if (!isAdmin)
        {
            throw AppException.Forbidden("order.forbidden", "You do not have access to this order.");
        }
    }
}
