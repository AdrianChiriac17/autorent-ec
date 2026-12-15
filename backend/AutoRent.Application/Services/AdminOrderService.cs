using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Admin;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AutoRent.Application.Services;

public sealed class AdminOrderService(
    IAutoRentDbContextProvider dbProvider,
    IEmailSender emailSender,
    ILogger<AdminOrderService> logger)
{
    public const int MaxPageSize = 50;

    public async Task<PagedResult<AdminOrderSummaryDto>> ListOrdersAsync(
        int page,
        int pageSize,
        string? status,
        string? search,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
        {
            throw AppException.Validation(
                "pagination.invalid",
                $"Page must be at least 1 and page size between 1 and {MaxPageSize}.");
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

        var query = db.Orders.AsNoTracking();
        if (parsedStatus is { } filter)
        {
            query = query.Where(o => o.Status == filter);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
#pragma warning disable CA1304, CA1311, CA1862
            query = query.Where(o =>
                o.OrderNumber.ToLower().Contains(term) ||
                o.User.FullName.ToLower().Contains(term) ||
                o.User.Email.Contains(term) ||
                o.Items.Any(i => i.Car.LicensePlate.ToLower().Contains(term)));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var total = await query.CountAsync(ct);

        var orders = await IncludeAdminOrderGraph(query)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = orders.Select(MapToSummary).ToList();
        return new PagedResult<AdminOrderSummaryDto>(items, page, pageSize, total);
    }

    public async Task<AdminOrderSummaryDto> UpdateOrderStatusAsync(
        long orderId,
        UpdateAdminOrderStatusRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Status) ||
            !Enum.TryParse<OrderStatus>(request.Status.Trim(), ignoreCase: true, out var targetStatus))
        {
            throw AppException.Validation("orders.invalid_status", "Unknown target order status.");
        }

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var (summary, notification) = await db.ExecuteInTransactionAsync<(AdminOrderSummaryDto Summary, EmailMessage? Email)>(async innerCt =>
        {
            var order = await IncludeAdminOrderGraph(db.Orders)
                .SingleOrDefaultAsync(o => o.Id == orderId, innerCt)
                ?? throw AppException.NotFound("order.not_found", "Order not found.");

            if (order.Status == targetStatus)
            {
                return (MapToSummary(order), null);
            }

            if (targetStatus == OrderStatus.Paid)
            {
                throw AppException.BusinessRule(
                    "admin.payment_webhook_only",
                    "Orders can only be marked Paid through verified Stripe payment confirmation.");
            }

            var allowed = GetAllowedNextStatuses(order.Status);
            if (!allowed.Contains(targetStatus))
            {
                throw AppException.BusinessRule(
                    "admin.invalid_order_transition",
                    $"Cannot transition order from '{order.Status}' to '{targetStatus}'.");
            }

            EmailMessage? email = null;
            switch (targetStatus)
            {
                case OrderStatus.Shipped:
                    if (order.PaymentStatus != PaymentStatus.Paid)
                    {
                        throw AppException.BusinessRule(
                            "admin.unpaid_handover_forbidden",
                            "Only paid orders can be handed over (Shipped).");
                    }

                    order.Status = OrderStatus.Shipped;
                    foreach (var item in order.Items)
                    {
                        if (item.Reservation is { Status: ReservationStatus.Confirmed } reservation)
                        {
                            reservation.Status = ReservationStatus.Active;
                        }
                    }

                    email = OrderEmailComposer.OrderHandedOver(order.User.Email, order.User.FullName, order);
                    break;

                case OrderStatus.Delivered:
                    order.Status = OrderStatus.Delivered;
                    foreach (var item in order.Items)
                    {
                        if (item.Reservation is { Status: ReservationStatus.Active or ReservationStatus.Confirmed } reservation)
                        {
                            reservation.Status = ReservationStatus.Completed;
                        }
                    }
                    break;

                case OrderStatus.Cancelled:
                    order.Status = OrderStatus.Cancelled;
                    foreach (var item in order.Items)
                    {
                        if (item.Reservation is { Status: ReservationStatus.PendingPayment or ReservationStatus.Confirmed } reservation)
                        {
                            reservation.Status = ReservationStatus.Cancelled;
                        }
                    }

                    email = OrderEmailComposer.OrderCancelled(order.User.Email, order.User.FullName, order);
                    break;
            }

            await db.SaveChangesAsync(innerCt);
            return (MapToSummary(order), email);
        }, ct);

        if (notification is not null)
        {
            try
            {
                await emailSender.SendAsync(notification, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Failed to send order status email '{Subject}'.", notification.Subject);
            }
        }

        return summary;
    }

    internal static IReadOnlyList<OrderStatus> GetAllowedNextStatuses(OrderStatus current) =>
        current switch
        {
            OrderStatus.New => [OrderStatus.Cancelled],
            OrderStatus.Paid => [OrderStatus.Shipped, OrderStatus.Cancelled],
            OrderStatus.Shipped => [OrderStatus.Delivered],
            _ => [],
        };

    private static IQueryable<Order> IncludeAdminOrderGraph(IQueryable<Order> query) =>
        query
            .Include(o => o.User)
            .Include(o => o.PickupLocation)
            .Include(o => o.Items)
                .ThenInclude(i => i.Car)
            .Include(o => o.Items)
                .ThenInclude(i => i.Reservation);

    private static AdminOrderSummaryDto MapToSummary(Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.UserId,
            order.User.FullName,
            order.User.Email,
            order.Status.ToString(),
            order.PaymentStatus.ToString(),
            order.TotalAmount,
            order.Currency,
            order.PickupLocation.Name,
            order.CreatedAt,
            GetAllowedNextStatuses(order.Status).Select(s => s.ToString()).ToList(),
            order.Items
                .OrderBy(i => i.Id)
                .Select(i => new AdminOrderItemDto(
                    i.Id,
                    i.CarId,
                    i.Car.LicensePlate,
                    i.CarDescriptionSnapshot,
                    i.StartDate,
                    i.EndDate,
                    i.LineTotal,
                    i.Reservation?.BookingReference,
                    i.Reservation?.Status.ToString()))
                .ToList());
}
