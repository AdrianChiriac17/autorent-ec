using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Admin;
using AutoRent.Application.DTOs.Orders;
using AutoRent.Application.DTOs.Payments;
using AutoRent.Domain.Enums;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static AutoRent.IntegrationTests.Infrastructure.ApiClientExtensions;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class AdminOrdersEndpointsTests(ApiFixture api)
{
    private static object SampleBilling() => new
    {
        fullName = "Elena Popa",
        addressLine = "Str. Unirii 22",
        city = "Craiova",
        county = "Dolj",
        postalCode = "200585",
        country = "Romania",
        phone = "+40 744 111 222",
    };

    [Fact]
    public async Task Non_admin_cannot_list_or_update_admin_orders()
    {
        var client = api.CreateClient();
        var auth = await client.RegisterAsync(UniqueEmail("nonadmin-ord"));
        client.WithToken(auth.AccessToken);

        var listRes = await client.GetAsync("/api/v1/admin/orders");
        Assert.Equal(HttpStatusCode.Forbidden, listRes.StatusCode);

        var patchRes = await client.PatchAsJsonAsync("/api/v1/admin/orders/1/status", new { status = "Cancelled" });
        Assert.Equal(HttpStatusCode.Forbidden, patchRes.StatusCode);
    }

    [Fact]
    public async Task Admin_can_filter_search_and_advance_paid_order_through_shipped_and_delivered()
    {
        var (customerClient, order, plate) = await PlaceOrderAsync("admin-lifecycle", daysAhead: 210);
        var adminClient = await CreateAdminClientAsync();

        // Admin cannot manually mark an unpaid order as Paid or Shipped
        var manualPaid = await adminClient.PatchAsJsonAsync($"/api/v1/admin/orders/{order.Id}/status", new { status = "Paid" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, manualPaid.StatusCode);
        Assert.Equal("admin.payment_webhook_only", await manualPaid.ReadProblemCodeAsync());

        var unpaidShip = await adminClient.PatchAsJsonAsync($"/api/v1/admin/orders/{order.Id}/status", new { status = "Shipped" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unpaidShip.StatusCode);
        Assert.Equal("admin.invalid_order_transition", await unpaidShip.ReadProblemCodeAsync());

        // Confirm payment via real HMAC-signed webhook
        await PayOrderViaWebhookAsync(customerClient, order);

        // Admin finds the order via search by license plate and status=Paid filter
        var list = await adminClient.GetFromJsonAsync<PagedResult<AdminOrderSummaryDto>>(
            $"/api/v1/admin/orders?status=Paid&search={Uri.EscapeDataString(order.OrderNumber)}");
        Assert.NotNull(list);
        var found = Assert.Single(list.Items);
        Assert.Equal(order.OrderNumber, found.OrderNumber);
        Assert.Contains(found.Items, i => i.LicensePlate == plate);
        Assert.Equal(["Shipped", "Cancelled"], found.AllowedNextStatuses);

        // Transition Paid -> Shipped (handover) syncs Reservation -> Active
        var shippedRes = await adminClient.PatchAsJsonAsync($"/api/v1/admin/orders/{order.Id}/status", new { status = "Shipped" });
        Assert.Equal(HttpStatusCode.OK, shippedRes.StatusCode);
        var shipped = await shippedRes.Content.ReadFromJsonAsync<AdminOrderSummaryDto>();
        Assert.Equal("Shipped", shipped!.Status);
        Assert.Equal(["Delivered"], shipped.AllowedNextStatuses);
        Assert.Equal("Active", shipped.Items[0].ReservationStatus);

        // Transition Shipped -> Delivered (return) syncs Reservation -> Completed
        var deliveredRes = await adminClient.PatchAsJsonAsync($"/api/v1/admin/orders/{order.Id}/status", new { status = "Delivered" });
        Assert.Equal(HttpStatusCode.OK, deliveredRes.StatusCode);
        var delivered = await deliveredRes.Content.ReadFromJsonAsync<AdminOrderSummaryDto>();
        Assert.Equal("Delivered", delivered!.Status);
        Assert.Empty(delivered.AllowedNextStatuses);
        Assert.Equal("Completed", delivered.Items[0].ReservationStatus);

        // Terminal Delivered order cannot transition further
        var cancelDelivered = await adminClient.PatchAsJsonAsync($"/api/v1/admin/orders/{order.Id}/status", new { status = "Cancelled" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cancelDelivered.StatusCode);
        Assert.Equal("admin.invalid_order_transition", await cancelDelivered.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task Admin_cancelling_paid_order_releases_confirmed_reservation()
    {
        var (customerClient, order, _) = await PlaceOrderAsync("admin-cancel", daysAhead: 220);
        await PayOrderViaWebhookAsync(customerClient, order);

        var adminClient = await CreateAdminClientAsync();
        var cancelRes = await adminClient.PatchAsJsonAsync($"/api/v1/admin/orders/{order.Id}/status", new { status = "Cancelled" });
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);
        var cancelled = await cancelRes.Content.ReadFromJsonAsync<AdminOrderSummaryDto>();
        Assert.Equal("Cancelled", cancelled!.Status);
        Assert.Equal("Cancelled", cancelled.Items[0].ReservationStatus);
        Assert.Empty(cancelled.AllowedNextStatuses);
    }

    [Fact]
    public async Task Admin_dashboard_returns_live_revenue_fleet_and_weekly_metrics_and_blocks_non_admins()
    {
        var nonAdmin = api.CreateClient();
        var auth = await nonAdmin.RegisterAsync(UniqueEmail("nonadmin-dash"));
        nonAdmin.WithToken(auth.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await nonAdmin.GetAsync("/api/v1/admin/dashboard")).StatusCode);

        var (customerClient, order, _) = await PlaceOrderAsync("admin-dash", daysAhead: 2);
        await PayOrderViaWebhookAsync(customerClient, order);

        var admin = await CreateAdminClientAsync();
        var dash = await admin.GetFromJsonAsync<AdminDashboardDto>("/api/v1/admin/dashboard");
        Assert.NotNull(dash);
        Assert.True(dash.TotalPaidRevenue >= order.TotalAmount);
        Assert.True(dash.PaidOrdersCount >= 1);
        Assert.True(dash.TotalCarsCount > 0);
        Assert.Equal(8, dash.WeeklyRevenue.Count);
        Assert.Contains(dash.UpcomingCounterEvents, e => e.OrderNumber == order.OrderNumber && e.Action == "Pick-up");
        Assert.NotEmpty(dash.TopModels);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = api.CreateClient();
        var auth = await client.LoginAsync(AdminEmail, api.AdminPassword);
        return client.WithToken(auth.AccessToken);
    }

    private async Task<(HttpClient Client, OrderDetailDto Order, string Plate)> PlaceOrderAsync(string emailPrefix, int daysAhead)
    {
        var client = api.CreateClient();
        var auth = await client.RegisterAsync(UniqueEmail(emailPrefix));
        client.WithToken(auth.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var car = await db.Cars.AsNoTracking()
            .Where(c => c.IsActive && c.Status == CarStatus.Available)
            .OrderBy(c => c.Id)
            .Select(c => new { c.Id, c.LicensePlate })
            .FirstAsync();
        var office = await db.PickupLocations.AsNoTracking().SingleAsync(p => p.Fee == 0m);

        var start = DateTimeOffset.UtcNow.AddDays(daysAhead);
        var addRes = await client.PostAsJsonAsync("/api/v1/cart/items", new
        {
            carId = car.Id,
            startDate = start,
            endDate = start.AddDays(2),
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
        return (client, order!, car.LicensePlate);
    }

    private async Task PayOrderViaWebhookAsync(HttpClient customerClient, OrderDetailDto order)
    {
        var checkoutRes = await customerClient.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = order.Id });
        Assert.Equal(HttpStatusCode.OK, checkoutRes.StatusCode);
        var checkout = await checkoutRes.Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>();

        var minorUnits = (long)decimal.Round(order.TotalAmount * 100m, 0, MidpointRounding.AwayFromZero);
        var payload = string.Format(
            CultureInfo.InvariantCulture,
            """
            {{
              "id": "evt_adm_{0}",
              "object": "event",
              "api_version": "2024-06-20",
              "type": "checkout.session.completed",
              "data": {{
                "object": {{
                  "id": "{1}",
                  "object": "checkout.session",
                  "payment_intent": "pi_adm_{0}",
                  "payment_status": "paid",
                  "amount_total": {2},
                  "currency": "ron",
                  "metadata": {{ "orderId": "{3}", "orderNumber": "{4}" }}
                }}
              }}
            }}
            """,
            Guid.NewGuid().ToString("N"),
            checkout!.StripeSessionId,
            minorUnits,
            order.Id,
            order.OrderNumber);

        var webhookClient = api.CreateClient();
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/webhook")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        req.Headers.Add("Stripe-Signature", api.PaymentGateway.BuildValidStripeSignature(payload));
        var webhookRes = await webhookClient.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, webhookRes.StatusCode);
    }
}
