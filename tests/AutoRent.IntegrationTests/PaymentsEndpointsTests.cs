using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using AutoRent.Application.DTOs.Orders;
using AutoRent.Application.DTOs.Payments;
using AutoRent.Domain.Enums;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static AutoRent.IntegrationTests.Infrastructure.ApiClientExtensions;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class PaymentsEndpointsTests(ApiFixture api)
{
    private static object SampleBilling(string name = "Maria Ionescu") => new
    {
        fullName = name,
        addressLine = "Calea Bucuresti 42",
        city = "Craiova",
        county = "Dolj",
        postalCode = "200678",
        country = "Romania",
        phone = "+40 744 987 654",
    };

    [Fact]
    public async Task Checkout_creates_pending_hold_and_signed_webhook_confirms_order_idempotently()
    {
        var (client, order, _) = await PlaceSingleCarOrderAsync("pay-ok", daysAhead: 110);

        var checkoutRes = await client.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = order.Id });
        Assert.Equal(HttpStatusCode.OK, checkoutRes.StatusCode);

        var checkout = await checkoutRes.Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>();
        Assert.NotNull(checkout);
        Assert.Equal(order.Id, checkout.OrderId);
        Assert.Equal(order.OrderNumber, checkout.OrderNumber);
        Assert.StartsWith("cs_test_fake_", checkout.StripeSessionId, StringComparison.Ordinal);
        Assert.StartsWith("https://checkout.stripe.test/", checkout.CheckoutUrl, StringComparison.Ordinal);

        await using (var db = await api.CreateDbContextAsync())
        {
            var payment = await db.Payments.AsNoTracking().SingleAsync(p => p.Id == checkout.PaymentId);
            Assert.Equal(PaymentAttemptStatus.Pending, payment.Status);
            Assert.Equal(order.TotalAmount, payment.Amount);

            var reservation = await db.Reservations.AsNoTracking()
                .SingleAsync(r => r.OrderItemId == order.Items[0].Id);
            Assert.Equal(ReservationStatus.PendingPayment, reservation.Status);
            Assert.NotNull(reservation.ExpiresAt);
        }

        // Send valid HMAC-signed checkout.session.completed webhook
        var eventId = $"evt_ok_{Guid.NewGuid():N}";
        var payload = BuildSessionWebhookJson(
            eventId,
            "checkout.session.completed",
            checkout.StripeSessionId,
            $"pi_test_{Guid.NewGuid():N}",
            order.Id,
            order.OrderNumber,
            order.TotalAmount,
            paymentStatus: "paid");

        var firstWebhook = await PostWebhookAsync(payload, api.PaymentGateway.BuildValidStripeSignature(payload));
        Assert.Equal(HttpStatusCode.OK, firstWebhook.StatusCode);

        var paidOrder = await client.GetFromJsonAsync<OrderDetailDto>($"/api/v1/orders/{order.Id}");
        Assert.NotNull(paidOrder);
        Assert.Equal("Paid", paidOrder.Status);
        Assert.Equal("Paid", paidOrder.PaymentStatus);

        // Re-deliver the exact same event — must remain strictly idempotent
        var duplicateWebhook = await PostWebhookAsync(payload, api.PaymentGateway.BuildValidStripeSignature(payload));
        Assert.Equal(HttpStatusCode.OK, duplicateWebhook.StatusCode);

        await using (var db = await api.CreateDbContextAsync())
        {
            var eventCount = await db.PaymentWebhookEvents.AsNoTracking()
                .CountAsync(e => e.StripeEventId == eventId);
            Assert.Equal(1, eventCount);

            var payment = await db.Payments.AsNoTracking().SingleAsync(p => p.Id == checkout.PaymentId);
            Assert.Equal(PaymentAttemptStatus.Succeeded, payment.Status);
            Assert.NotNull(payment.ConfirmedAt);

            var reservation = await db.Reservations.AsNoTracking()
                .SingleAsync(r => r.OrderItemId == order.Items[0].Id);
            Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
            Assert.Null(reservation.ExpiresAt);
        }

        // Starting checkout again on an already-paid order is rejected
        var secondCheckout = await client.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = order.Id });
        Assert.Equal(HttpStatusCode.Conflict, secondCheckout.StatusCode);
        Assert.Equal("payment.already_paid", await secondCheckout.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task Webhook_rejects_missing_or_forged_signature_and_leaves_order_unpaid()
    {
        var (client, order, _) = await PlaceSingleCarOrderAsync("pay-sig", daysAhead: 120);
        var checkout = await (await client.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = order.Id }))
            .Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>();
        Assert.NotNull(checkout);

        var payload = BuildSessionWebhookJson(
            $"evt_forged_{Guid.NewGuid():N}",
            "checkout.session.completed",
            checkout.StripeSessionId,
            "pi_test_forged",
            order.Id,
            order.OrderNumber,
            order.TotalAmount,
            paymentStatus: "paid");

        var missingSigRes = await PostWebhookAsync(payload, signatureHeader: null);
        Assert.Equal(HttpStatusCode.BadRequest, missingSigRes.StatusCode);
        Assert.Equal("payment.missing_signature", await missingSigRes.ReadProblemCodeAsync());

        var forgedSigRes = await PostWebhookAsync(payload, signatureHeader: "t=1700000000,v1=deadbeef");
        Assert.Equal(HttpStatusCode.BadRequest, forgedSigRes.StatusCode);
        Assert.Equal("payment.invalid_signature", await forgedSigRes.ReadProblemCodeAsync());

        var stillUnpaid = await client.GetFromJsonAsync<OrderDetailDto>($"/api/v1/orders/{order.Id}");
        Assert.Equal("New", stillUnpaid!.Status);
        Assert.Equal("Unpaid", stillUnpaid.PaymentStatus);
    }

    [Fact]
    public async Task Expired_session_releases_hold_keeps_order_unpaid_and_allows_retry_to_succeed()
    {
        var (client, order, _) = await PlaceSingleCarOrderAsync("pay-retry", daysAhead: 130);

        var firstCheckout = await (await client.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = order.Id }))
            .Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>();
        Assert.NotNull(firstCheckout);

        var expiredPayload = BuildSessionWebhookJson(
            $"evt_exp_{Guid.NewGuid():N}",
            "checkout.session.expired",
            firstCheckout.StripeSessionId,
            null,
            order.Id,
            order.OrderNumber,
            order.TotalAmount,
            paymentStatus: "unpaid");

        var expiredRes = await PostWebhookAsync(expiredPayload, api.PaymentGateway.BuildValidStripeSignature(expiredPayload));
        Assert.Equal(HttpStatusCode.OK, expiredRes.StatusCode);

        await using (var db = await api.CreateDbContextAsync())
        {
            var firstPayment = await db.Payments.AsNoTracking().SingleAsync(p => p.Id == firstCheckout.PaymentId);
            Assert.Equal(PaymentAttemptStatus.Expired, firstPayment.Status);

            var reservation = await db.Reservations.AsNoTracking()
                .SingleAsync(r => r.OrderItemId == order.Items[0].Id);
            Assert.Equal(ReservationStatus.Expired, reservation.Status);
        }

        // Retry payment on the same unpaid order (re-activates existing Reservation row safely)
        var retryRes = await client.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = order.Id });
        Assert.Equal(HttpStatusCode.OK, retryRes.StatusCode);
        var secondCheckout = await retryRes.Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>();
        Assert.NotNull(secondCheckout);
        Assert.NotEqual(firstCheckout.StripeSessionId, secondCheckout.StripeSessionId);

        var succeededPayload = BuildSessionWebhookJson(
            $"evt_retry_ok_{Guid.NewGuid():N}",
            "checkout.session.completed",
            secondCheckout.StripeSessionId,
            $"pi_test_{Guid.NewGuid():N}",
            order.Id,
            order.OrderNumber,
            order.TotalAmount,
            paymentStatus: "paid");

        var okRes = await PostWebhookAsync(succeededPayload, api.PaymentGateway.BuildValidStripeSignature(succeededPayload));
        Assert.Equal(HttpStatusCode.OK, okRes.StatusCode);

        var finalOrder = await client.GetFromJsonAsync<OrderDetailDto>($"/api/v1/orders/{order.Id}");
        Assert.Equal("Paid", finalOrder!.Status);
        Assert.Equal("Paid", finalOrder.PaymentStatus);
    }

    [Fact]
    public async Task Failed_payment_releases_hold_so_another_customer_can_book_the_car()
    {
        var (clientA, orderA, carId) = await PlaceSingleCarOrderAsync("pay-fail-a", daysAhead: 140);
        var (clientB, orderB, _) = await PlaceSingleCarOrderAsync("pay-fail-b", daysAhead: 140, carIdOverride: carId);

        // Customer A starts checkout -> holds the car
        var checkoutA = await (await clientA.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = orderA.Id }))
            .Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>();
        Assert.NotNull(checkoutA);

        // While A holds the car, B cannot start checkout for the same car & dates
        var blockedB = await clientB.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = orderB.Id });
        Assert.Equal(HttpStatusCode.Conflict, blockedB.StatusCode);
        Assert.Equal("availability.car_unavailable", await blockedB.ReadProblemCodeAsync());

        // Customer A's payment fails -> hold is released and order A remains Unpaid
        var failedPayload = BuildSessionWebhookJson(
            $"evt_fail_{Guid.NewGuid():N}",
            "checkout.session.async_payment_failed",
            checkoutA.StripeSessionId,
            $"pi_fail_{Guid.NewGuid():N}",
            orderA.Id,
            orderA.OrderNumber,
            orderA.TotalAmount,
            paymentStatus: "unpaid");

        var failRes = await PostWebhookAsync(failedPayload, api.PaymentGateway.BuildValidStripeSignature(failedPayload));
        Assert.Equal(HttpStatusCode.OK, failRes.StatusCode);

        var orderAAfter = await clientA.GetFromJsonAsync<OrderDetailDto>($"/api/v1/orders/{orderA.Id}");
        Assert.Equal("New", orderAAfter!.Status);
        Assert.Equal("Unpaid", orderAAfter.PaymentStatus);

        // Customer B can now immediately start checkout for the same car & dates
        var checkoutBRes = await clientB.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = orderB.Id });
        Assert.Equal(HttpStatusCode.OK, checkoutBRes.StatusCode);
    }

    [Fact]
    public async Task Non_owner_cannot_start_checkout_for_another_users_order()
    {
        var (_, orderA, _) = await PlaceSingleCarOrderAsync("pay-owner", daysAhead: 150);

        var otherClient = api.CreateClient();
        var otherAuth = await otherClient.RegisterAsync(UniqueEmail("pay-other"));
        otherClient.WithToken(otherAuth.AccessToken);

        var forbiddenRes = await otherClient.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = orderA.Id });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);
        Assert.Equal("payment.forbidden", await forbiddenRes.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task Stripe_api_error_immediately_releases_reservation_holds()
    {
        var (clientA, orderA, carId) = await PlaceSingleCarOrderAsync("pay-err-a", daysAhead: 160);
        var (clientB, orderB, _) = await PlaceSingleCarOrderAsync("pay-err-b", daysAhead: 160, carIdOverride: carId);

        api.PaymentGateway.FailNextCheckoutForOrder(orderA.Id);
        var failedStart = await clientA.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = orderA.Id });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, failedStart.StatusCode);
        Assert.Equal("payment.stripe_error", await failedStart.ReadProblemCodeAsync());

        await using (var db = await api.CreateDbContextAsync())
        {
            var reservation = await db.Reservations.AsNoTracking()
                .SingleAsync(r => r.OrderItemId == orderA.Items[0].Id);
            Assert.Equal(ReservationStatus.Cancelled, reservation.Status);

            var paymentCount = await db.Payments.AsNoTracking().CountAsync(p => p.OrderId == orderA.Id);
            Assert.Equal(0, paymentCount);
        }

        // Because the hold was rolled back immediately, Customer B is unblocked
        var checkoutBRes = await clientB.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = orderB.Id });
        Assert.Equal(HttpStatusCode.OK, checkoutBRes.StatusCode);
    }

    [Fact]
    public async Task Late_paid_webhook_after_hold_expiry_when_car_rebooked_does_not_double_allocate()
    {
        var (clientA, orderA, carId) = await PlaceSingleCarOrderAsync("pay-late-a", daysAhead: 170);
        var (clientB, orderB, _) = await PlaceSingleCarOrderAsync("pay-late-b", daysAhead: 170, carIdOverride: carId);

        var checkoutA = await (await clientA.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = orderA.Id }))
            .Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>();
        Assert.NotNull(checkoutA);

        // Simulate A's hold expiring before A finishes paying
        await using (var db = await api.CreateDbContextAsync())
        {
            await db.Reservations
                .Where(r => r.OrderItemId == orderA.Items[0].Id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-5)));
        }

        // Customer B acquires the car and confirms payment
        var checkoutB = await (await clientB.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = orderB.Id }))
            .Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>();
        Assert.NotNull(checkoutB);

        var paidBPayload = BuildSessionWebhookJson(
            $"evt_late_b_{Guid.NewGuid():N}",
            "checkout.session.completed",
            checkoutB.StripeSessionId,
            $"pi_late_b_{Guid.NewGuid():N}",
            orderB.Id,
            orderB.OrderNumber,
            orderB.TotalAmount,
            paymentStatus: "paid");
        Assert.Equal(HttpStatusCode.OK, (await PostWebhookAsync(paidBPayload, api.PaymentGateway.BuildValidStripeSignature(paidBPayload))).StatusCode);

        // Now A's late payment webhook arrives — must NOT double-book the car!
        var lateAPayload = BuildSessionWebhookJson(
            $"evt_late_a_{Guid.NewGuid():N}",
            "checkout.session.completed",
            checkoutA.StripeSessionId,
            $"pi_late_a_{Guid.NewGuid():N}",
            orderA.Id,
            orderA.OrderNumber,
            orderA.TotalAmount,
            paymentStatus: "paid");
        Assert.Equal(HttpStatusCode.OK, (await PostWebhookAsync(lateAPayload, api.PaymentGateway.BuildValidStripeSignature(lateAPayload))).StatusCode);

        var finalOrderA = await clientA.GetFromJsonAsync<OrderDetailDto>($"/api/v1/orders/{orderA.Id}");
        var finalOrderB = await clientB.GetFromJsonAsync<OrderDetailDto>($"/api/v1/orders/{orderB.Id}");
        Assert.Equal("Cancelled", finalOrderA!.Status);
        Assert.Equal("Refunded", finalOrderA.PaymentStatus);
        Assert.Equal("Paid", finalOrderB!.Status);
        Assert.Equal("Paid", finalOrderB.PaymentStatus);

        await using (var db = await api.CreateDbContextAsync())
        {
            var itemIds = new[] { orderA.Items[0].Id, orderB.Items[0].Id };
            var confirmedCount = await db.Reservations.AsNoTracking()
                .CountAsync(r => itemIds.Contains(r.OrderItemId) && r.Status == ReservationStatus.Confirmed);
            Assert.Equal(1, confirmedCount);
        }
    }

    private async Task<(HttpClient Client, OrderDetailDto Order, long CarId)> PlaceSingleCarOrderAsync(
        string emailPrefix,
        int daysAhead,
        long? carIdOverride = null)
    {
        var client = api.CreateClient();
        var auth = await client.RegisterAsync(UniqueEmail(emailPrefix));
        client.WithToken(auth.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var carId = carIdOverride ?? await db.Cars.AsNoTracking()
            .Where(c => c.IsActive && c.Status == CarStatus.Available)
            .OrderBy(c => c.Id)
            .Select(c => c.Id)
            .FirstAsync();
        var office = await db.PickupLocations.AsNoTracking().SingleAsync(p => p.Fee == 0m);

        var start = DateTimeOffset.UtcNow.AddDays(daysAhead);
        var end = start.AddDays(2);

        var addRes = await client.PostAsJsonAsync("/api/v1/cart/items", new
        {
            carId,
            startDate = start,
            endDate = end,
            extraOptionIds = Array.Empty<long>(),
        });
        Assert.Equal(HttpStatusCode.Created, addRes.StatusCode);

        var placeRes = await client.PostAsJsonAsync("/api/v1/checkout/orders", new
        {
            pickupLocationId = office.Id,
            billingAddress = SampleBilling(),
        });
        Assert.Equal(HttpStatusCode.Created, placeRes.StatusCode);

        var order = await placeRes.Content.ReadFromJsonAsync<OrderDetailDto>();
        Assert.NotNull(order);
        return (client, order, carId);
    }

    private async Task<HttpResponseMessage> PostWebhookAsync(string rawJson, string? signatureHeader)
    {
        var client = api.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/webhook")
        {
            Content = new StringContent(rawJson, Encoding.UTF8, "application/json"),
        };

        if (signatureHeader is not null)
        {
            request.Headers.Add("Stripe-Signature", signatureHeader);
        }

        return await client.SendAsync(request);
    }

    private static string BuildSessionWebhookJson(
        string eventId,
        string eventType,
        string sessionId,
        string? paymentIntentId,
        long orderId,
        string orderNumber,
        decimal totalAmount,
        string paymentStatus)
    {
        var minorUnits = (long)decimal.Round(totalAmount * 100m, 0, MidpointRounding.AwayFromZero);
        var piField = paymentIntentId is null ? "null" : $"\"{paymentIntentId}\"";
        return string.Format(
            CultureInfo.InvariantCulture,
            """
            {{
              "id": "{0}",
              "object": "event",
              "api_version": "2024-06-20",
              "type": "{1}",
              "data": {{
                "object": {{
                  "id": "{2}",
                  "object": "checkout.session",
                  "payment_intent": {3},
                  "payment_status": "{4}",
                  "amount_total": {5},
                  "currency": "ron",
                  "metadata": {{
                    "orderId": "{6}",
                    "orderNumber": "{7}"
                  }}
                }}
              }}
            }}
            """,
            eventId,
            eventType,
            sessionId,
            piField,
            paymentStatus,
            minorUnits,
            orderId,
            orderNumber);
    }
}
