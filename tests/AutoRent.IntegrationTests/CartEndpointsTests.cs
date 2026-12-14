using System.Net;
using System.Net.Http.Json;
using AutoRent.Application.DTOs.Cart;
using AutoRent.Domain.Entities;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static AutoRent.IntegrationTests.Infrastructure.ApiClientExtensions;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class CartEndpointsTests(ApiFixture api)
{
    private static (DateTimeOffset Start, DateTimeOffset End) FutureRange(int startInDays, int durationDays)
    {
        var start = DateTimeOffset.UtcNow.AddDays(startInDays);
        return (start, start.AddDays(durationDays));
    }

    [Fact]
    public async Task Cart_add_update_and_remove_recalculates_totals_server_side()
    {
        var client = api.CreateClient();
        var user = await client.RegisterAsync(UniqueEmail("cart"));
        client.WithToken(user.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        // Seeded Dacia Logan #2: base 150 + 1.5 dCi (20) + Automatic (25) + Heated seats (10) + Navigation (10) + Rear camera (8) = 223/day
        var loganAuto = await db.Cars.AsNoTracking()
            .Where(c => c.CarModel.Name == "Logan" && c.FeatureAssignments.Any(a => a.CarFeature.FeatureDefinition.Name == "Automatic"))
            .FirstAsync();
        var childSeat = await db.ExtraOptions.AsNoTracking().SingleAsync(e => e.Name == "Child seat"); // 15/day
        var extraDriver = await db.ExtraOptions.AsNoTracking().SingleAsync(e => e.Name == "Additional driver"); // 50 fixed

        var (start, end) = FutureRange(10, 3);
        var addRes = await client.PostAsJsonAsync("/api/v1/cart/items", new
        {
            carId = loganAuto.Id,
            startDate = start,
            endDate = end,
            extraOptionIds = new[] { childSeat.Id, extraDriver.Id },
        });
        Assert.Equal(HttpStatusCode.Created, addRes.StatusCode);

        var cart = await addRes.Content.ReadFromJsonAsync<CartDto>();
        Assert.NotNull(cart);
        Assert.Single(cart.Items);
        var item = cart.Items[0];
        Assert.Equal(3, item.RentalDays);
        Assert.Equal(223m, item.DailyRate);
        Assert.Equal(95m, item.ExtrasTotal); // 15*3 + 50
        Assert.Equal(764m, item.LineTotal); // 223*3 + 95
        Assert.Equal(764m, cart.Subtotal);
        Assert.True(item.IsAvailable);
        Assert.True(cart.AvailableExtraOptions.Count >= 4);

        // Update to 4 days with only child seat
        var updateRes = await client.PutAsJsonAsync($"/api/v1/cart/items/{item.Id}", new
        {
            startDate = start,
            endDate = start.AddDays(4),
            extraOptionIds = new[] { childSeat.Id },
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updated = await updateRes.Content.ReadFromJsonAsync<CartDto>();
        Assert.Equal(4, updated!.Items[0].RentalDays);
        Assert.Equal(60m, updated.Items[0].ExtrasTotal); // 15*4
        Assert.Equal(952m, updated.Items[0].LineTotal); // 223*4 + 60
        Assert.Equal(952m, updated.Subtotal);

        // Remove the item
        var deleteRes = await client.DeleteAsync($"/api/v1/cart/items/{item.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var empty = await client.GetFromJsonAsync<CartDto>("/api/v1/cart");
        Assert.Empty(empty!.Items);
        Assert.Equal(0m, empty.Subtotal);
    }

    [Fact]
    public async Task Cart_persists_across_logout_and_relogin()
    {
        var email = UniqueEmail("persist");
        var client1 = api.CreateClient();
        var auth1 = await client1.RegisterAsync(email);
        client1.WithToken(auth1.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var car = await db.Cars.AsNoTracking().FirstAsync();
        var (start, end) = FutureRange(15, 2);

        var addRes = await client1.PostAsJsonAsync("/api/v1/cart/items", new { carId = car.Id, startDate = start, endDate = end });
        Assert.Equal(HttpStatusCode.Created, addRes.StatusCode);

        var logoutRes = await client1.PostAsync("/api/v1/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logoutRes.StatusCode);

        // Brand-new client logging back in sees the persisted cart
        var client2 = api.CreateClient();
        var auth2 = await client2.LoginAsync(email, TestPassword);
        var cart = await client2.WithToken(auth2.AccessToken).GetFromJsonAsync<CartDto>("/api/v1/cart");

        Assert.Single(cart!.Items);
        Assert.Equal(car.Id, cart.Items[0].CarId);
    }

    [Fact]
    public async Task Cart_rejects_a_fourth_car()
    {
        var client = api.CreateClient();
        var user = await client.RegisterAsync(UniqueEmail("max3"));
        client.WithToken(user.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var cars = await db.Cars.AsNoTracking().OrderBy(c => c.Id).Take(4).ToListAsync();
        var (start, end) = FutureRange(20, 2);

        for (var i = 0; i < 3; i++)
        {
            var res = await client.PostAsJsonAsync("/api/v1/cart/items", new { carId = cars[i].Id, startDate = start, endDate = end });
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        }

        var fourth = await client.PostAsJsonAsync("/api/v1/cart/items", new { carId = cars[3].Id, startDate = start, endDate = end });
        Assert.Equal(HttpStatusCode.Conflict, fourth.StatusCode);
        Assert.Equal("cart.max_items_reached", await fourth.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task Cart_allows_two_distinct_cars_of_the_same_model_and_rejects_overlapping_same_car()
    {
        var client = api.CreateClient();
        var user = await client.RegisterAsync(UniqueEmail("same-model"));
        client.WithToken(user.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var logans = await db.Cars.AsNoTracking()
            .Where(c => c.CarModel.Name == "Logan")
            .OrderBy(c => c.Id)
            .ToListAsync();
        Assert.True(logans.Count >= 2);

        var (start, end) = FutureRange(25, 3);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/cart/items", new { carId = logans[0].Id, startDate = start, endDate = end })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/cart/items", new { carId = logans[1].Id, startDate = start, endDate = end })).StatusCode);

        var overlap = await client.PostAsJsonAsync("/api/v1/cart/items", new { carId = logans[0].Id, startDate = start.AddDays(1), endDate = end.AddDays(1) });
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);
        Assert.Equal("cart.duplicate_car_interval", await overlap.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task Cart_rejects_a_car_blocked_by_maintenance()
    {
        var client = api.CreateClient();
        var user = await client.RegisterAsync(UniqueEmail("maint"));
        client.WithToken(user.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var car = await db.Cars.AsNoTracking().OrderBy(c => c.Id).LastAsync();
        var (start, end) = FutureRange(90, 3);

        var block = new MaintenanceBlock
        {
            CarId = car.Id,
            StartDate = start.AddDays(1),
            EndDate = start.AddDays(2),
            Reason = "Scheduled brake inspection",
        };
        db.MaintenanceBlocks.Add(block);
        await db.SaveChangesAsync();

        try
        {
            var res = await client.PostAsJsonAsync("/api/v1/cart/items", new { carId = car.Id, startDate = start, endDate = end });
            Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
            Assert.Equal("cart.car_unavailable", await res.ReadProblemCodeAsync());
        }
        finally
        {
            db.MaintenanceBlocks.Remove(block);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task User_cannot_update_or_remove_another_users_cart_item()
    {
        var ownerClient = api.CreateClient();
        var owner = await ownerClient.RegisterAsync(UniqueEmail("owner"));
        ownerClient.WithToken(owner.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var car = await db.Cars.AsNoTracking().FirstAsync();
        var (start, end) = FutureRange(30, 2);

        var addRes = await ownerClient.PostAsJsonAsync("/api/v1/cart/items", new { carId = car.Id, startDate = start, endDate = end });
        var cart = await addRes.Content.ReadFromJsonAsync<CartDto>();
        var itemId = cart!.Items[0].Id;

        var otherClient = api.CreateClient();
        var other = await otherClient.RegisterAsync(UniqueEmail("other"));
        otherClient.WithToken(other.AccessToken);

        var putRes = await otherClient.PutAsJsonAsync($"/api/v1/cart/items/{itemId}", new { startDate = start, endDate = end.AddDays(1) });
        Assert.Equal(HttpStatusCode.Forbidden, putRes.StatusCode);
        Assert.Equal("cart.forbidden", await putRes.ReadProblemCodeAsync());

        var delRes = await otherClient.DeleteAsync($"/api/v1/cart/items/{itemId}");
        Assert.Equal(HttpStatusCode.Forbidden, delRes.StatusCode);
        Assert.Equal("cart.forbidden", await delRes.ReadProblemCodeAsync());
    }
}
