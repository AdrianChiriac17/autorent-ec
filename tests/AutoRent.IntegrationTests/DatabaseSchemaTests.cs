using AutoRent.Domain.Entities;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class DatabaseSchemaTests(ApiFixture api)
{
    [Fact]
    public async Task Migration_creates_exactly_the_23_ERD_v3_tables()
    {
        await using var db = await api.CreateDbContextAsync();

        var tables = await db.Database
            .SqlQueryRaw<string>(
                """SELECT table_name AS "Value" FROM information_schema.tables WHERE table_schema = 'public' AND table_name <> '__EFMigrationsHistory'""")
            .ToListAsync();

        string[] expected =
        [
            "CarBrands", "CarModels", "CarModelImages", "FeatureDefinitions", "CarFeatures", "Cars", "CarFeatureAssignments",
            "Users", "Carts", "CartItems", "ExtraOptions", "CartItemExtraOptions", "WishlistItems",
            "PickupLocations", "Orders", "OrderItems", "OrderItemFeatures", "OrderItemExtraOptions", "Payments", "PaymentWebhookEvents",
            "Reservations", "MaintenanceBlocks", "Reviews",
        ];
        Assert.Equal(expected.Order(), tables.Order());
    }

    [Fact]
    public async Task Development_seed_loads_accounts_and_a_consistent_catalog()
    {
        await using var db = await api.CreateDbContextAsync();

        Assert.True(await db.Users.AnyAsync(u => u.Email == ApiClientExtensions.AdminEmail && u.IsAdmin));
        Assert.True(await db.CarBrands.CountAsync() >= 4);
        Assert.True(await db.CarModels.CountAsync() >= 30);
        Assert.True(await db.Cars.CountAsync() >= 40);
        Assert.True(await db.ExtraOptions.CountAsync() >= 7);
        Assert.True(await db.PickupLocations.CountAsync() >= 2);
        Assert.True(await db.Orders.CountAsync() >= 10);
        Assert.True(await db.Reservations.CountAsync() >= 10);
        Assert.True(await db.MaintenanceBlocks.CountAsync() >= 3);

        // Every seeded model has ordered gallery images with exactly one primary image at SortOrder 0.
        var modelImageSummaries = await db.CarModels
            .Select(m => new
            {
                Total = m.Images.Count,
                Primary = m.Images.Count(i => i.IsPrimary && i.SortOrder == 0),
            })
            .ToListAsync();
        Assert.All(modelImageSummaries, s =>
        {
            Assert.True(s.Total >= 2);
            Assert.Equal(1, s.Primary);
        });

        // Every installed feature belongs to the same model as the car it is installed on.
        Assert.False(await db.CarFeatureAssignments.AnyAsync(a => a.CarFeature.CarModelId != a.Car.CarModelId));

        // Every car has exactly one engine and one transmission (the exclusive groups).
        var exclusiveCounts = await db.Cars
            .Select(c => c.FeatureAssignments.Count(a => a.CarFeature.FeatureDefinition.UniquePerCar))
            .ToListAsync();
        Assert.All(exclusiveCounts, count => Assert.Equal(2, count));
    }

    [Fact]
    public async Task A_model_cannot_price_the_same_global_feature_twice()
    {
        await using var db = await api.CreateDbContextAsync();
        var existing = await db.CarFeatures.AsNoTracking().FirstAsync();

        db.CarFeatures.Add(new CarFeature
        {
            CarModelId = existing.CarModelId,
            FeatureDefinitionId = existing.FeatureDefinitionId,
            ExtraPricePerDay = 1m,
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Database_rejects_a_cart_item_whose_end_is_not_after_its_start()
    {
        await using var db = await api.CreateDbContextAsync();
        var user = await db.Users.FirstAsync(u => u.Email == "mihai.ionescu@autorent.local");
        var car = await db.Cars.FirstAsync();
        var start = DateTimeOffset.UtcNow.AddDays(10);

        db.Carts.Add(new Cart
        {
            UserId = user.Id,
            UpdatedAt = DateTimeOffset.UtcNow,
            Items = { new CartItem { CarId = car.Id, StartDate = start, EndDate = start } },
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task A_model_can_have_at_most_one_primary_image_but_multiple_secondary_images()
    {
        await using var db = await api.CreateDbContextAsync();
        var model = await db.CarModels.AsNoTracking().FirstAsync();

        var secondary1 = new CarModelImage { CarModelId = model.Id, ImageUrl = "/img/secondary-test-1.png", SortOrder = 10, IsPrimary = false };
        var secondary2 = new CarModelImage { CarModelId = model.Id, ImageUrl = "/img/secondary-test-2.png", SortOrder = 11, IsPrimary = false };
        db.CarModelImages.AddRange(secondary1, secondary2);
        await db.SaveChangesAsync();

        try
        {
            await using var secondContext = await api.CreateDbContextAsync();
            secondContext.CarModelImages.Add(new CarModelImage
            {
                CarModelId = model.Id,
                ImageUrl = "/img/primary-duplicate.png",
                SortOrder = 12,
                IsPrimary = true,
            });

            await Assert.ThrowsAsync<DbUpdateException>(() => secondContext.SaveChangesAsync());
        }
        finally
        {
            await db.CarModelImages
                .Where(i => i.Id == secondary1.Id || i.Id == secondary2.Id)
                .ExecuteDeleteAsync();
        }
    }
}
