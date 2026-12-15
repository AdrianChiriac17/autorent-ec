using System.Net;
using System.Net.Http.Json;
using AutoRent.Application.DTOs.Wishlist;
using AutoRent.Domain.Entities;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static AutoRent.IntegrationTests.Infrastructure.ApiClientExtensions;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class WishlistEndpointsTests(ApiFixture api)
{
    [Fact]
    public async Task Wishlist_requires_authentication()
    {
        var client = api.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/wishlist")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/wishlist", new { carId = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync("/api/v1/wishlist/1")).StatusCode);
    }

    [Fact]
    public async Task Wishlist_add_persists_across_sessions_and_reflects_date_availability()
    {
        var email = UniqueEmail("wishlist");
        var client1 = api.CreateClient();
        var auth1 = await client1.RegisterAsync(email);
        client1.WithToken(auth1.AccessToken);

        await using var db = await api.CreateDbContextAsync();
        var loganAuto = await db.Cars.AsNoTracking()
            .Where(c => c.CarModel.Name == "Logan" && c.FeatureAssignments.Any(a => a.CarFeature.FeatureDefinition.Name == "Automatic"))
            .FirstAsync();

        var addRes = await client1.PostAsJsonAsync("/api/v1/wishlist", new { carId = loganAuto.Id });
        Assert.Equal(HttpStatusCode.Created, addRes.StatusCode);

        var created = await addRes.Content.ReadFromJsonAsync<WishlistItemDto>();
        Assert.NotNull(created);
        Assert.Equal(loganAuto.Id, created.CarId);
        Assert.Equal(loganAuto.LicensePlate, created.LicensePlate);
        Assert.Equal(223m, created.DailyRate);
        Assert.NotEmpty(created.Features);
        Assert.False(string.IsNullOrWhiteSpace(created.PrimaryImageUrl));

        // Adding the same car twice is idempotent
        var duplicateRes = await client1.PostAsJsonAsync("/api/v1/wishlist", new { carId = loganAuto.Id });
        Assert.Equal(HttpStatusCode.Created, duplicateRes.StatusCode);

        // Add a maintenance block so we can verify live availability on GET /api/v1/wishlist
        var blockStart = DateTimeOffset.UtcNow.AddDays(40);
        var blockEnd = blockStart.AddDays(3);
        db.MaintenanceBlocks.Add(new MaintenanceBlock
        {
            CarId = loganAuto.Id,
            StartDate = blockStart,
            EndDate = blockEnd,
            Reason = "Wishlist test block",
        });
        await db.SaveChangesAsync();

        // Persists across logout + fresh login
        await client1.PostAsync("/api/v1/auth/logout", null);
        var client2 = api.CreateClient();
        var auth2 = await client2.LoginAsync(email, TestPassword);
        client2.WithToken(auth2.AccessToken);

        var duringBlock = await client2.GetFromJsonAsync<List<WishlistItemDto>>(
            $"/api/v1/wishlist?startDate={Uri.EscapeDataString(blockStart.ToString("O"))}&endDate={Uri.EscapeDataString(blockEnd.ToString("O"))}");
        Assert.NotNull(duringBlock);
        var itemBlocked = Assert.Single(duringBlock);
        Assert.False(itemBlocked.IsAvailable);

        var freeStart = blockEnd.AddDays(2);
        var freeEnd = freeStart.AddDays(2);
        var freeWindow = await client2.GetFromJsonAsync<List<WishlistItemDto>>(
            $"/api/v1/wishlist?startDate={Uri.EscapeDataString(freeStart.ToString("O"))}&endDate={Uri.EscapeDataString(freeEnd.ToString("O"))}");
        Assert.NotNull(freeWindow);
        Assert.True(Assert.Single(freeWindow).IsAvailable);

        // Delete removes item
        var deleteRes = await client2.DeleteAsync($"/api/v1/wishlist/{loganAuto.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var afterDelete = await client2.GetFromJsonAsync<List<WishlistItemDto>>("/api/v1/wishlist");
        Assert.Empty(afterDelete!);
    }

    [Fact]
    public async Task Wishlist_isolates_users_and_rejects_missing_car()
    {
        var userA = api.CreateClient();
        var authA = await userA.RegisterAsync(UniqueEmail("wisha"));
        userA.WithToken(authA.AccessToken);

        var userB = api.CreateClient();
        var authB = await userB.RegisterAsync(UniqueEmail("wishb"));
        userB.WithToken(authB.AccessToken);

        var missingRes = await userA.PostAsJsonAsync("/api/v1/wishlist", new { carId = 999999 });
        Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);
        Assert.Equal("wishlist.car_not_found", await missingRes.ReadProblemCodeAsync());

        await using var db = await api.CreateDbContextAsync();
        var car = await db.Cars.AsNoTracking().OrderBy(c => c.Id).FirstAsync();

        await userA.PostAsJsonAsync("/api/v1/wishlist", new { carId = car.Id });

        // User B cannot see or remove User A's saved car
        var listB = await userB.GetFromJsonAsync<List<WishlistItemDto>>("/api/v1/wishlist");
        Assert.Empty(listB!);

        await userB.DeleteAsync($"/api/v1/wishlist/{car.Id}");

        var listA = await userA.GetFromJsonAsync<List<WishlistItemDto>>("/api/v1/wishlist");
        Assert.Single(listA!);
    }
}
