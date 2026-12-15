using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Payments;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AutoRent.Application.Services;

/// <summary>
/// Orchestrates Stripe Test Mode checkout sessions and idempotent webhook settlement.
/// Critical invariant: DB transactions are kept short and committed BEFORE calling Stripe;
/// an order becomes Paid ONLY through a verified Stripe webhook, never from a browser redirect.
/// </summary>
public sealed class PaymentService(
    IAutoRentDbContextProvider dbProvider,
    AvailabilityService availabilityService,
    IPaymentGateway paymentGateway,
    IEmailSender emailSender,
    ILogger<PaymentService> logger,
    TimeProvider timeProvider)
{
    public async Task<StartPaymentCheckoutResponse> StartCheckoutAsync(
        long actingUserId,
        StartPaymentCheckoutRequest request,
        CancellationToken ct = default)
    {
        var nowUtc = timeProvider.GetUtcNow();

        Order order;
        await using (var db = await dbProvider.CreateDbContextAsync(ct))
        {
            order = await db.Orders.AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.PickupLocation)
                .Include(o => o.Items)
                .SingleOrDefaultAsync(o => o.Id == request.OrderId, ct)
                ?? throw AppException.NotFound("payment.order_not_found", "Order not found.");
        }

        if (order.UserId != actingUserId)
        {
            throw AppException.Forbidden("payment.forbidden", "You do not have access to this order.");
        }

        if (order.PaymentStatus == PaymentStatus.Paid || order.Status == OrderStatus.Paid)
        {
            throw AppException.Conflict("payment.already_paid", "This order has already been paid.");
        }

        if (order.Status != OrderStatus.New)
        {
            throw AppException.BusinessRule(
                "payment.order_not_payable",
                $"Orders with status '{order.Status}' cannot be paid.");
        }

        if (order.Items.Count == 0)
        {
            throw AppException.BusinessRule("payment.empty_order", "This order has no rental items.");
        }

        var orderedItems = order.Items.OrderBy(i => i.Id).ToList();
        foreach (var item in orderedItems)
        {
            PricingService.ValidateRentalPeriod(item.StartDate, item.EndDate, nowUtc);
        }

        // Step 1: Short committed DB transaction creating (or re-activating) bounded PendingPayment holds.
        var holdRequests = orderedItems
            .Select(i => new HoldRequest(i.Id, i.CarId, i.StartDate, i.EndDate))
            .ToList();
        var holds = await availabilityService.CreateHoldsAsync(holdRequests, paymentGateway.HoldDuration, ct);
        var holdExpiresAt = holds[0].ExpiresAt;

        // Step 2: External Stripe call with NO database transaction open.
        var lineItems = orderedItems
            .Select(i => new PaymentLineItem(
                i.CarDescriptionSnapshot,
                $"{i.StartDate:yyyy-MM-dd HH:mm} UTC to {i.EndDate:yyyy-MM-dd HH:mm} UTC",
                i.LineTotal))
            .ToList();

        if (order.PickupFeeSnapshot > 0m)
        {
            lineItems.Add(new PaymentLineItem(
                $"Pick-up: {order.PickupLocation.Name}",
                order.PickupLocation.Address,
                order.PickupFeeSnapshot));
        }

        var baseUrl = paymentGateway.FrontendBaseUrl.TrimEnd('/');
        var encodedOrderNumber = Uri.EscapeDataString(order.OrderNumber);
        var sessionRequest = new PaymentCheckoutSessionRequest(
            order.Id,
            order.OrderNumber,
            order.Currency,
            order.User.Email,
            lineItems,
            holdExpiresAt,
            SuccessUrl: $"{baseUrl}/orders/{encodedOrderNumber}/placed?payment=success",
            CancelUrl: $"{baseUrl}/orders/{encodedOrderNumber}/placed?payment=cancelled");

        PaymentCheckoutSessionResult session;
        try
        {
            session = await paymentGateway.CreateCheckoutSessionAsync(sessionRequest, ct);
        }
        catch
        {
            // Release holds immediately so a Stripe API error or client disconnect never leaves cars blocked.
            await availabilityService.ReleaseHoldsAsync(order.Id, ReservationStatus.Cancelled, CancellationToken.None);
            throw;
        }

        // Step 3: Record the pending payment attempt.
        await using var writeDb = await dbProvider.CreateDbContextAsync(ct);
        var payment = new Payment
        {
            OrderId = order.Id,
            Provider = "Stripe",
            StripeSessionId = session.SessionId,
            Amount = order.TotalAmount,
            Status = PaymentAttemptStatus.Pending,
        };
        writeDb.Payments.Add(payment);
        await writeDb.SaveChangesAsync(ct);

        return new StartPaymentCheckoutResponse(
            payment.Id,
            order.Id,
            order.OrderNumber,
            session.SessionId,
            session.CheckoutUrl,
            holdExpiresAt);
    }

    public async Task HandleWebhookAsync(
        string rawBody,
        string? signatureHeader,
        CancellationToken ct = default)
    {
        var webhook = paymentGateway.VerifyAndParseWebhook(rawBody, signatureHeader);
        if (webhook.Outcome == PaymentWebhookOutcome.Ignored)
        {
            return;
        }

        var nowUtc = timeProvider.GetUtcNow();
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var notification = await db.ExecuteInTransactionAsync<EmailMessage?>(async innerCt =>
        {
            // Strict idempotency: ignore already-processed Stripe events.
            var alreadyProcessed = await db.PaymentWebhookEvents.AsNoTracking()
                .AnyAsync(e => e.StripeEventId == webhook.EventId, innerCt);
            if (alreadyProcessed)
            {
                return null;
            }

            var payment = await FindMatchingPaymentAsync(db, webhook, innerCt);
            if (payment is null)
            {
                return null;
            }

            var order = await db.Orders
                .Include(o => o.User)
                .Include(o => o.PickupLocation)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Reservation)
                .SingleOrDefaultAsync(o => o.Id == payment.OrderId, innerCt);

            if (order is null)
            {
                return null;
            }

            db.PaymentWebhookEvents.Add(new PaymentWebhookEvent
            {
                PaymentId = payment.Id,
                StripeEventId = webhook.EventId,
                EventType = webhook.EventType,
                ProcessedAt = nowUtc,
            });

            if (!string.IsNullOrWhiteSpace(webhook.StripePaymentIntentId))
            {
                payment.StripePaymentIntentId = webhook.StripePaymentIntentId;
            }

            var wasPaid = order.PaymentStatus == PaymentStatus.Paid;

            switch (webhook.Outcome)
            {
                case PaymentWebhookOutcome.Succeeded:
                    await SettleSucceededPaymentAsync(db, payment, order, webhook, nowUtc, innerCt);
                    break;

                case PaymentWebhookOutcome.Failed:
                case PaymentWebhookOutcome.Expired:
                    await SettleFailedOrExpiredPaymentAsync(db, payment, order, webhook.Outcome, innerCt);
                    break;
            }

            await db.SaveChangesAsync(innerCt);

            if (!wasPaid && order.PaymentStatus == PaymentStatus.Paid)
            {
                return OrderEmailComposer.PaymentConfirmed(order.User.Email, order.User.FullName, order);
            }

            return null;
        }, ct);

        if (notification is not null)
        {
            try
            {
                await emailSender.SendAsync(notification, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Failed to send payment confirmation email '{Subject}'.", notification.Subject);
            }
        }
    }

    private static async Task<Payment?> FindMatchingPaymentAsync(
        IAutoRentDbContext db,
        VerifiedPaymentWebhook webhook,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(webhook.StripeSessionId))
        {
            var bySession = await db.Payments
                .SingleOrDefaultAsync(p => p.StripeSessionId == webhook.StripeSessionId, ct);
            if (bySession is not null)
            {
                return bySession;
            }
        }

        if (!string.IsNullOrWhiteSpace(webhook.StripePaymentIntentId))
        {
            var byIntent = await db.Payments
                .OrderByDescending(p => p.Id)
                .FirstOrDefaultAsync(p => p.StripePaymentIntentId == webhook.StripePaymentIntentId, ct);
            if (byIntent is not null)
            {
                return byIntent;
            }
        }

        if (webhook.OrderId is { } orderId)
        {
            return await db.Payments
                .Where(p => p.OrderId == orderId)
                .OrderByDescending(p => p.Id)
                .FirstOrDefaultAsync(ct);
        }

        return null;
    }

    private static async Task SettleSucceededPaymentAsync(
        IAutoRentDbContext db,
        Payment payment,
        Order order,
        VerifiedPaymentWebhook webhook,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        if (webhook.AmountTotal is { } amountTotal && amountTotal != order.TotalAmount)
        {
            throw AppException.BusinessRule(
                "payment.amount_mismatch",
                "Stripe payment amount does not match the order total.");
        }

        if (!string.IsNullOrWhiteSpace(webhook.Currency) &&
            !string.Equals(webhook.Currency, order.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw AppException.BusinessRule(
                "payment.currency_mismatch",
                "Stripe payment currency does not match the order currency.");
        }

        payment.Status = PaymentAttemptStatus.Succeeded;
        payment.ConfirmedAt = nowUtc;

        // Already confirmed by an earlier event: keep idempotent.
        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            return;
        }

        var reservations = order.Items
            .Select(i => i.Reservation)
            .Where(r => r is not null)
            .Cast<Reservation>()
            .ToList();

        var allHoldsValid = reservations.Count == order.Items.Count &&
            reservations.All(r =>
                r.Status == ReservationStatus.PendingPayment &&
                (r.ExpiresAt is null || r.ExpiresAt > nowUtc));

        if (!allHoldsValid)
        {
            // Late payment after hold expiry: verify cars are still uncontested before confirming;
            // never allow blind double-allocation.
            var canSafelyReconfirm = reservations.Count == order.Items.Count &&
                await AreReservationsStillUncontestedAsync(db, order, nowUtc, ct);

            if (!canSafelyReconfirm)
            {
                order.Status = OrderStatus.Cancelled;
                order.PaymentStatus = PaymentStatus.Refunded;
                foreach (var reservation in reservations)
                {
                    if (reservation.Status == ReservationStatus.PendingPayment)
                    {
                        reservation.Status = ReservationStatus.Expired;
                    }
                }

                return;
            }
        }

        order.PaymentStatus = PaymentStatus.Paid;
        order.Status = OrderStatus.Paid;
        foreach (var reservation in reservations)
        {
            reservation.Status = ReservationStatus.Confirmed;
            reservation.ExpiresAt = null;
        }
    }

    private static async Task SettleFailedOrExpiredPaymentAsync(
        IAutoRentDbContext db,
        Payment payment,
        Order order,
        PaymentWebhookOutcome outcome,
        CancellationToken ct)
    {
        payment.Status = outcome == PaymentWebhookOutcome.Expired
            ? PaymentAttemptStatus.Expired
            : PaymentAttemptStatus.Failed;

        // Never downgrade an already-paid order (e.g. out-of-order expiry event from an older session).
        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            return;
        }

        // Do not release active holds if a newer pending payment attempt already superseded this session.
        var hasNewerPendingAttempt = await db.Payments.AsNoTracking()
            .AnyAsync(p => p.OrderId == order.Id && p.Id > payment.Id && p.Status == PaymentAttemptStatus.Pending, ct);
        if (hasNewerPendingAttempt)
        {
            return;
        }

        var releaseStatus = outcome == PaymentWebhookOutcome.Expired
            ? ReservationStatus.Expired
            : ReservationStatus.Cancelled;

        foreach (var item in order.Items)
        {
            if (item.Reservation is { Status: ReservationStatus.PendingPayment } reservation)
            {
                reservation.Status = releaseStatus;
            }
        }
    }

    private static async Task<bool> AreReservationsStillUncontestedAsync(
        IAutoRentDbContext db,
        Order order,
        DateTimeOffset nowUtc,
        CancellationToken ct)
    {
        var orderItemIds = order.Items.Select(i => i.Id).ToList();
        var carIds = order.Items.Select(i => i.CarId).Distinct().ToList();

        var activeReservations = await db.Reservations.AsNoTracking()
            .Where(r =>
                carIds.Contains(r.CarId) &&
                !orderItemIds.Contains(r.OrderItemId) &&
                (r.Status == ReservationStatus.Confirmed ||
                 r.Status == ReservationStatus.Active ||
                 (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > nowUtc))))
            .Select(r => new { r.CarId, r.StartDate, r.EndDate })
            .ToListAsync(ct);

        var maintenanceBlocks = await db.MaintenanceBlocks.AsNoTracking()
            .Where(m => carIds.Contains(m.CarId))
            .Select(m => new { m.CarId, m.StartDate, m.EndDate })
            .ToListAsync(ct);

        foreach (var item in order.Items)
        {
            if (activeReservations.Any(r => r.CarId == item.CarId && r.StartDate < item.EndDate && r.EndDate > item.StartDate) ||
                maintenanceBlocks.Any(m => m.CarId == item.CarId && m.StartDate < item.EndDate && m.EndDate > item.StartDate))
            {
                return false;
            }
        }

        return true;
    }
}
