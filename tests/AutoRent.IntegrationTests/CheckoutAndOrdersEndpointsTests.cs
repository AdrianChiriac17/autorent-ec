using System.Net;
using System.Net.Http.Json;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Auth;
using AutoRent.Application.DTOs.Cart;
using AutoRent.Application.DTOs.Checkout;
using AutoRent.Application.DTOs.Orders;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static AutoRent.IntegrationTests.Infrastructure.ApiClientExtensions;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class CheckoutAndOrdersEndpointsTests(ApiFixture api)
{
    private static object SampleBilling(string name = "Ana Popescu") => new
    {
        fullName = name,
        addressLine = "Str. Alexandru Ioan Cuza 14",
        city = "Craiova",
        county = "Dolj",
        postalCode = "200585",
        country = "Romania",
        phone = "+40 744 123 456",
    };

    [Fact]
    public async Task Pickup_locations_endpoint_returns_seeded_options_with_distinct_fees()
    {
        var locations = await api.CreateClient()
            .GetFromJsonAsync<List<PickupLocationDto>>("/api/v1/pickup-locations");

        Assert.NotNull(locations);
        Assert.True(locations.Count >= 3);
        Assert.True(locations.Select(l => l.Fee).Distinct().Count() >= 2);
        Assert.Contains(locations, l => l.Fee == 0m);
        Assert.Contains(locations, l => l.Fee == 50m);
    }

    [Fact]
    public async Task Checkout_preview_and_place_order_create_unpaid_order_clear_cart_and_save_address()
    {
        var client = api.CreateClient();
        var auth = await client.RegisterAsync(UniqueEmail("checkout"));
        client.WithToken(auth.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        // Logan manual: base 150 + 1.0 TCe (0) + Manual (0) + Parking sensors (5) = 155/day
        var loganManual = await db.Cars.AsNoTracking()
            .Where(c => c.CarModel.Name == "Logan" && c.FeatureAssignments.Any(a => a.CarFeature.FeatureDefinition.Name == "Manual"))
            .FirstAsync();
        var roofBox = await db.ExtraOptions.AsNoTracking().SingleAsync(e => e.Name == "Roof box"); // 25/day
        var airport = await db.PickupLocations.AsNoTracking().SingleAsync(p => p.Fee == 50m);

        var start = DateTimeOffset.UtcNow.AddDays(40);
        var end = start.AddDays(2);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/cart/items", new
        {
            carId = loganManual.Id,
            startDate = start,
            endDate = end,
            extraOptionIds = new[] { roofBox.Id },
        })).StatusCode);

        // Preview: 2 * 155 = 310 + 2 * 25 = 50 => subtotal 360, pickup 50 => total 410
        var previewRes = await client.PostAsJsonAsync("/api/v1/checkout/preview", new { pickupLocationId = airport.Id });
        Assert.Equal(HttpStatusCode.OK, previewRes.StatusCode);
        var preview = await previewRes.Content.ReadFromJsonAsync<CheckoutPreviewDto>();
        Assert.Equal(360m, preview!.Subtotal);
        Assert.Equal(50m, preview.PickupFee);
        Assert.Equal(410m, preview.TotalAmount);
        Assert.True(preview.AllAvailable);

        // Place order
        var placeRes = await client.PostAsJsonAsync("/api/v1/checkout/orders", new
        {
            pickupLocationId = airport.Id,
            billingAddress = SampleBilling("Elena Ionescu"),
            saveAddressToProfile = true,
        });
        Assert.Equal(HttpStatusCode.Created, placeRes.StatusCode);

        var order = await placeRes.Content.ReadFromJsonAsync<OrderDetailDto>();
        Assert.NotNull(order);
        Assert.StartsWith("AR-", order.OrderNumber, StringComparison.Ordinal);
        Assert.Equal("New", order.Status);
        Assert.Equal("Unpaid", order.PaymentStatus);
        Assert.Equal(360m, order.Subtotal);
        Assert.Equal(50m, order.PickupFee);
        Assert.Equal(410m, order.TotalAmount);
        Assert.Single(order.Items);
        Assert.Contains("Str. Alexandru Ioan Cuza 14", order.BillingAddressSnapshot, StringComparison.Ordinal);

        // Cart is cleared
        var cart = await client.GetFromJsonAsync<CartDto>("/api/v1/cart");
        Assert.Empty(cart!.Items);

        // Address was saved to user profile
        var profile = await client.GetFromJsonAsync<UserProfileDto>("/api/v1/auth/me");
        Assert.Equal("Str. Alexandru Ioan Cuza 14", profile!.AddressLine);
        Assert.Equal("Craiova", profile.City);
        Assert.Equal("200585", profile.PostalCode);
    }

    [Fact]
    public async Task Order_snapshots_stay_immutable_when_catalog_prices_change()
    {
        var client = api.CreateClient();
        var auth = await client.RegisterAsync(UniqueEmail("snapshot"));
        client.WithToken(auth.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var clio = await db.Cars.AsNoTracking()
            .Include(c => c.CarModel)
            .FirstAsync(c => c.CarModel.Name == "Clio");
        var extraDriver = await db.ExtraOptions.AsNoTracking().SingleAsync(e => e.Name == "Additional driver");
        var office = await db.PickupLocations.AsNoTracking().SingleAsync(p => p.Fee == 0m);

        var start = DateTimeOffset.UtcNow.AddDays(50);
        await client.PostAsJsonAsync("/api/v1/cart/items", new
        {
            carId = clio.Id,
            startDate = start,
            endDate = start.AddDays(2),
            extraOptionIds = new[] { extraDriver.Id },
        });

        var placed = await (await client.PostAsJsonAsync("/api/v1/checkout/orders", new
        {
            pickupLocationId = office.Id,
            billingAddress = SampleBilling(),
        })).Content.ReadFromJsonAsync<OrderDetailDto>();
        Assert.NotNull(placed);

        var originalBase = clio.CarModel.BasePricePerDay;
        var originalExtra = extraDriver.Price;

        // Mutate live catalog & extra prices directly in DB
        await db.CarModels.Where(m => m.Id == clio.CarModelId)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.BasePricePerDay, originalBase + 500m));
        await db.ExtraOptions.Where(e => e.Id == extraDriver.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Price, originalExtra + 200m));

        try
        {
            var fetched = await client.GetFromJsonAsync<OrderDetailDto>($"/api/v1/orders/by-number/{placed.OrderNumber}");
            Assert.NotNull(fetched);
            Assert.Equal(placed.TotalAmount, fetched.TotalAmount);
            Assert.Equal(originalBase, fetched.Items[0].BasePricePerDay);
            Assert.Equal(originalExtra, fetched.Items[0].ExtraOptions[0].UnitPrice);
        }
        finally
        {
            // Restore seeded prices so other tests stay deterministic
            await db.CarModels.Where(m => m.Id == clio.CarModelId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.BasePricePerDay, originalBase));
            await db.ExtraOptions.Where(e => e.Id == extraDriver.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.Price, originalExtra));
        }
    }

    [Fact]
    public async Task Checkout_rejects_empty_cart()
    {
        var client = api.CreateClient();
        var auth = await client.RegisterAsync(UniqueEmail("empty-co"));
        client.WithToken(auth.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var office = await db.PickupLocations.AsNoTracking().FirstAsync();

        var previewRes = await client.PostAsJsonAsync("/api/v1/checkout/preview", new { pickupLocationId = office.Id });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, previewRes.StatusCode);
        Assert.Equal("checkout.empty_cart", await previewRes.ReadProblemCodeAsync());

        var placeRes = await client.PostAsJsonAsync("/api/v1/checkout/orders", new
        {
            pickupLocationId = office.Id,
            billingAddress = SampleBilling(),
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, placeRes.StatusCode);
        Assert.Equal("checkout.empty_cart", await placeRes.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task Order_history_details_and_cancellation_enforce_ownership_and_status_rules()
    {
        var ownerClient = api.CreateClient();
        var owner = await ownerClient.RegisterAsync(UniqueEmail("orders-owner"));
        ownerClient.WithToken(owner.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var car = await db.Cars.AsNoTracking().FirstAsync();
        var office = await db.PickupLocations.AsNoTracking().FirstAsync();

        var start = DateTimeOffset.UtcNow.AddDays(60);
        await ownerClient.PostAsJsonAsync("/api/v1/cart/items", new { carId = car.Id, startDate = start, endDate = start.AddDays(2) });
        var placed = await (await ownerClient.PostAsJsonAsync("/api/v1/checkout/orders", new
        {
            pickupLocationId = office.Id,
            billingAddress = SampleBilling(),
        })).Content.ReadFromJsonAsync<OrderDetailDto>();
        Assert.NotNull(placed);

        // Owner sees order in their history
        var history = await ownerClient.GetFromJsonAsync<PagedResult<OrderSummaryDto>>("/api/v1/orders");
        Assert.Single(history!.Items);
        Assert.Equal(placed.OrderNumber, history.Items[0].OrderNumber);

        // Another regular user is blocked from viewing or cancelling
        var otherClient = api.CreateClient();
        var other = await otherClient.RegisterAsync(UniqueEmail("orders-other"));
        otherClient.WithToken(other.AccessToken);

        var otherList = await otherClient.GetFromJsonAsync<PagedResult<OrderSummaryDto>>("/api/v1/orders");
        Assert.Empty(otherList!.Items);

        Assert.Equal(HttpStatusCode.Forbidden, (await otherClient.GetAsync($"/api/v1/orders/{placed.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherClient.GetAsync($"/api/v1/orders/by-number/{placed.OrderNumber}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherClient.PostAsync($"/api/v1/orders/{placed.Id}/cancel", null)).StatusCode);

        // Admin CAN view the order
        var adminClient = api.CreateClient();
        var admin = await adminClient.LoginAsync(AdminEmail, api.AdminPassword);
        var adminView = await adminClient.WithToken(admin.AccessToken).GetAsync($"/api/v1/orders/{placed.Id}");
        Assert.Equal(HttpStatusCode.OK, adminView.StatusCode);

        // Owner cancels the New order; second cancel is rejected
        var cancelRes = await ownerClient.PostAsync($"/api/v1/orders/{placed.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);
        var cancelled = await cancelRes.Content.ReadFromJsonAsync<OrderDetailDto>();
        Assert.Equal("Cancelled", cancelled!.Status);
        Assert.False(cancelled.CanCancel);

        var secondCancel = await ownerClient.PostAsync($"/api/v1/orders/{placed.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, secondCancel.StatusCode);
        Assert.Equal("order.cannot_cancel", await secondCancel.ReadProblemCodeAsync());
    }
}
