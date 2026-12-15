using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using AutoRent.Application.DTOs.Admin;
using AutoRent.Application.DTOs.Catalog;
using AutoRent.Application.DTOs.Orders;
using AutoRent.Application.DTOs.Payments;
using AutoRent.Domain.Enums;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using static AutoRent.IntegrationTests.Infrastructure.ApiClientExtensions;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class AdminFleetEndpointsTests(ApiFixture api)
{
    private static readonly byte[] ValidPngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
    private static readonly byte[] ValidJpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];

    [Fact]
    public async Task Non_admin_cannot_access_admin_fleet_endpoints()
    {
        var client = api.CreateClient();
        var auth = await client.RegisterAsync(UniqueEmail("nonadmin-fleet"));
        client.WithToken(auth.AccessToken);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/car-brands")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/car-models")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/cars")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/extra-options")).StatusCode);
    }

    [Fact]
    public async Task Admin_can_create_brand_model_and_car_with_feature_and_uniqueness_guards()
    {
        var admin = await CreateAdminClientAsync();
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        // 1. Create brand
        var brandRes = await admin.PostAsJsonAsync("/api/v1/admin/car-brands", new { name = $"Hyundai-{uniqueSuffix}" });
        Assert.Equal(HttpStatusCode.Created, brandRes.StatusCode);
        var brand = await brandRes.Content.ReadFromJsonAsync<AdminCarBrandDto>();
        Assert.NotNull(brand);

        // Lookup seeded FeatureDefinitions (2 engines, 1 transmission, 1 comfort)
        await using var db = await api.CreateDbContextAsync();
        var engines = await db.FeatureDefinitions.AsNoTracking()
            .Where(f => f.FeatureGroup == FeatureGroup.Engine)
            .OrderBy(f => f.Id)
            .Take(2)
            .ToListAsync();
        var manual = await db.FeatureDefinitions.AsNoTracking().SingleAsync(f => f.Name == "Manual");
        var heatedSeats = await db.FeatureDefinitions.AsNoTracking().SingleAsync(f => f.Name == "Heated seats");

        // 2. Create model with model-specific feature prices
        var modelRes = await admin.PostAsJsonAsync("/api/v1/admin/car-models", new
        {
            carBrandId = brand.Id,
            name = $"i30-{uniqueSuffix}",
            modelYear = 2025,
            seats = 5,
            basePricePerDay = 180m,
            description = "Compact hatchback for fleet test.",
            isActive = true,
            features = new[]
            {
                new { featureDefinitionId = engines[0].Id, extraPricePerDay = 0m },
                new { featureDefinitionId = engines[1].Id, extraPricePerDay = 25m },
                new { featureDefinitionId = manual.Id, extraPricePerDay = 0m },
                new { featureDefinitionId = heatedSeats.Id, extraPricePerDay = 12m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, modelRes.StatusCode);
        var model = await modelRes.Content.ReadFromJsonAsync<AdminCarModelDto>();
        Assert.NotNull(model);
        Assert.Equal(4, model.Features.Count);

        var engine1Cf = model.Features.Single(f => f.FeatureDefinitionId == engines[0].Id).CarFeatureId;
        var engine2Cf = model.Features.Single(f => f.FeatureDefinitionId == engines[1].Id).CarFeatureId;
        var manualCf = model.Features.Single(f => f.FeatureDefinitionId == manual.Id).CarFeatureId;
        var heatedCf = model.Features.Single(f => f.FeatureDefinitionId == heatedSeats.Id).CarFeatureId;

        // 3. Assigning 2 engines to one car violates UniquePerCar
        var twoEnginesRes = await admin.PostAsJsonAsync("/api/v1/admin/cars", new
        {
            carModelId = model.Id,
            vin = $"HYU{uniqueSuffix}00000001",
            licensePlate = $"DJ-91-{uniqueSuffix[..3]}",
            status = "Available",
            carFeatureIds = new[] { engine1Cf, engine2Cf, manualCf },
        });
        Assert.Equal(HttpStatusCode.BadRequest, twoEnginesRes.StatusCode);
        Assert.Equal("admin.exclusive_feature_conflict", await twoEnginesRes.ReadProblemCodeAsync());

        // 4. Valid car creation calculates dailyRate = 180 + 25 + 0 + 12 = 217
        var vin = $"HYU{uniqueSuffix}00000002";
        var plate = $"DJ-92-{uniqueSuffix[..3]}";
        var carRes = await admin.PostAsJsonAsync("/api/v1/admin/cars", new
        {
            carModelId = model.Id,
            vin,
            licensePlate = plate,
            status = "Available",
            carFeatureIds = new[] { engine2Cf, manualCf, heatedCf },
        });
        Assert.Equal(HttpStatusCode.Created, carRes.StatusCode);
        var car = await carRes.Content.ReadFromJsonAsync<AdminCarDto>();
        Assert.NotNull(car);
        Assert.Equal(217m, car.DailyRate);
        Assert.Equal(plate, car.LicensePlate);

        // 5. Duplicate VIN & duplicate plate are rejected with 409
        var dupVinRes = await admin.PostAsJsonAsync("/api/v1/admin/cars", new
        {
            carModelId = model.Id,
            vin,
            licensePlate = $"DJ-93-{uniqueSuffix[..3]}",
            status = "Available",
            carFeatureIds = new[] { engine1Cf, manualCf },
        });
        Assert.Equal(HttpStatusCode.Conflict, dupVinRes.StatusCode);
        Assert.Equal("admin.vin_exists", await dupVinRes.ReadProblemCodeAsync());

        var dupPlateRes = await admin.PostAsJsonAsync("/api/v1/admin/cars", new
        {
            carModelId = model.Id,
            vin = $"HYU{uniqueSuffix}00000003",
            licensePlate = plate,
            status = "Available",
            carFeatureIds = new[] { engine1Cf, manualCf },
        });
        Assert.Equal(HttpStatusCode.Conflict, dupPlateRes.StatusCode);
        Assert.Equal("admin.plate_exists", await dupPlateRes.ReadProblemCodeAsync());

        // 6. Removing an in-use feature from the model is blocked with 422
        var removeInUseRes = await admin.PutAsJsonAsync($"/api/v1/admin/car-models/{model.Id}", new
        {
            carBrandId = brand.Id,
            name = model.Name,
            modelYear = model.ModelYear,
            seats = model.Seats,
            basePricePerDay = 190m,
            description = model.Description,
            isActive = true,
            features = new[]
            {
                new { featureDefinitionId = engines[0].Id, extraPricePerDay = 0m },
                new { featureDefinitionId = manual.Id, extraPricePerDay = 0m },
            },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, removeInUseRes.StatusCode);
        Assert.Equal("admin.feature_in_use", await removeInUseRes.ReadProblemCodeAsync());

        // 7. Toggle model active hides it from public catalog
        Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"/api/v1/admin/car-models/{model.Id}/active", new { isActive = false })).StatusCode);
        var publicHidden = await api.CreateClient().GetAsync($"/api/v1/car-models/{model.Id}");
        Assert.Equal(HttpStatusCode.NotFound, publicHidden.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await admin.PatchAsJsonAsync($"/api/v1/admin/car-models/{model.Id}/active", new { isActive = true })).StatusCode);
        var publicVisible = await api.CreateClient().GetAsync($"/api/v1/car-models/{model.Id}");
        Assert.Equal(HttpStatusCode.OK, publicVisible.StatusCode);

        // 8. Quick status change to Retired deactivates car, Available reactivates
        var retired = await (await admin.PatchAsJsonAsync($"/api/v1/admin/cars/{car.Id}/status", new { status = "Retired" }))
            .Content.ReadFromJsonAsync<AdminCarDto>();
        Assert.Equal("Retired", retired!.Status);
        Assert.False(retired.IsActive);

        var restored = await (await admin.PatchAsJsonAsync($"/api/v1/admin/cars/{car.Id}/status", new { status = "Available" }))
            .Content.ReadFromJsonAsync<AdminCarDto>();
        Assert.Equal("Available", restored!.Status);
        Assert.True(restored.IsActive);
    }

    [Fact]
    public async Task Admin_can_upload_promote_and_delete_model_images_and_rejects_spoofed_files()
    {
        var admin = await CreateAdminClientAsync();
        await using var db = await api.CreateDbContextAsync();
        var brandId = await db.CarBrands.AsNoTracking().Select(b => b.Id).FirstAsync();

        var model = await (await admin.PostAsJsonAsync("/api/v1/admin/car-models", new
        {
            carBrandId = brandId,
            name = $"GalleryTest-{Guid.NewGuid():N}"[..18],
            modelYear = 2025,
            seats = 5,
            basePricePerDay = 160m,
            description = "Image upload test model",
            isActive = true,
        })).Content.ReadFromJsonAsync<AdminCarModelDto>();
        Assert.NotNull(model);

        // Spoofed PNG bytes rejected with 400
        var spoofedRes = await UploadImageAsync(admin, model.Id, "fake.png", "image/png", "not-a-png"u8.ToArray(), isPrimary: false);
        Assert.Equal(HttpStatusCode.BadRequest, spoofedRes.StatusCode);
        Assert.Equal("storage.invalid_image_signature", await spoofedRes.ReadProblemCodeAsync());

        // First valid PNG automatically becomes primary
        var firstRes = await UploadImageAsync(admin, model.Id, "front.png", "image/png", ValidPngBytes, isPrimary: false);
        Assert.Equal(HttpStatusCode.Created, firstRes.StatusCode);
        var firstImg = await firstRes.Content.ReadFromJsonAsync<AdminCarModelImageDto>();
        Assert.NotNull(firstImg);
        Assert.True(firstImg.IsPrimary);
        Assert.StartsWith($"/uploads/models/{model.Id}/", firstImg.ImageUrl, StringComparison.Ordinal);

        // Second valid JPEG with isPrimary=true swaps primary cleanly (no UX_CarModelImages_CarModelId_Primary collision)
        var secondRes = await UploadImageAsync(admin, model.Id, "side.jpg", "image/jpeg", ValidJpegBytes, isPrimary: true);
        Assert.Equal(HttpStatusCode.Created, secondRes.StatusCode);
        var secondImg = await secondRes.Content.ReadFromJsonAsync<AdminCarModelImageDto>();
        Assert.NotNull(secondImg);
        Assert.True(secondImg.IsPrimary);

        // Promote first image back to primary
        var promoteRes = await admin.PatchAsync($"/api/v1/admin/car-models/{model.Id}/images/{firstImg.Id}/primary", null);
        Assert.Equal(HttpStatusCode.OK, promoteRes.StatusCode);
        var afterPromote = await promoteRes.Content.ReadFromJsonAsync<List<AdminCarModelImageDto>>();
        Assert.NotNull(afterPromote);
        Assert.True(afterPromote.Single(i => i.Id == firstImg.Id).IsPrimary);
        Assert.False(afterPromote.Single(i => i.Id == secondImg.Id).IsPrimary);

        // Delete primary image -> promotes remaining image automatically
        var deleteRes = await admin.DeleteAsync($"/api/v1/admin/car-models/{model.Id}/images/{firstImg.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var remainingImages = await db.CarModelImages.AsNoTracking()
            .Where(i => i.CarModelId == model.Id)
            .ToListAsync();
        var survivor = Assert.Single(remainingImages);
        Assert.Equal(secondImg.Id, survivor.Id);
        Assert.True(survivor.IsPrimary);
    }

    [Fact]
    public async Task Admin_maintenance_blocks_affect_availability_and_cannot_overlap_confirmed_rentals()
    {
        var admin = await CreateAdminClientAsync();
        await using var db = await api.CreateDbContextAsync();
        var car = await db.Cars.AsNoTracking()
            .Where(c => c.IsActive && c.Status == CarStatus.Available)
            .OrderByDescending(c => c.Id)
            .FirstAsync();

        var start = DateTimeOffset.UtcNow.AddDays(240);
        var end = start.AddDays(3);

        var createRes = await admin.PostAsJsonAsync($"/api/v1/admin/cars/{car.Id}/maintenance-blocks", new
        {
            startDate = start,
            endDate = end,
            reason = "Scheduled brake service",
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var block = await createRes.Content.ReadFromJsonAsync<AdminMaintenanceBlockDto>();
        Assert.NotNull(block);

        // Public car detail shows unavailable during overlapping dates
        var overlapStart = Uri.EscapeDataString(start.AddDays(1).ToString("O", CultureInfo.InvariantCulture));
        var overlapEnd = Uri.EscapeDataString(end.AddDays(1).ToString("O", CultureInfo.InvariantCulture));
        var detailWhileBlocked = await api.CreateClient()
            .GetFromJsonAsync<CarDetailDto>($"/api/v1/cars/{car.Id}?startDate={overlapStart}&endDate={overlapEnd}");
        Assert.False(detailWhileBlocked!.IsAvailable);

        // Delete block -> car becomes available again
        var delRes = await admin.DeleteAsync($"/api/v1/admin/cars/{car.Id}/maintenance-blocks/{block.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        var detailAfterDelete = await api.CreateClient()
            .GetFromJsonAsync<CarDetailDto>($"/api/v1/cars/{car.Id}?startDate={overlapStart}&endDate={overlapEnd}");
        Assert.True(detailAfterDelete!.IsAvailable);

        // Book and pay for the car on days 250..253, then verify maintenance overlap is rejected with 409
        var customer = api.CreateClient();
        var auth = await customer.RegisterAsync(UniqueEmail("maint-overlap"));
        customer.WithToken(auth.AccessToken);
        var office = await db.PickupLocations.AsNoTracking().SingleAsync(p => p.Fee == 0m);

        var rentStart = DateTimeOffset.UtcNow.AddDays(250);
        var rentEnd = rentStart.AddDays(3);
        Assert.Equal(HttpStatusCode.Created, (await customer.PostAsJsonAsync("/api/v1/cart/items", new
        {
            carId = car.Id,
            startDate = rentStart,
            endDate = rentEnd,
            extraOptionIds = Array.Empty<long>(),
        })).StatusCode);

        var order = await (await customer.PostAsJsonAsync("/api/v1/checkout/orders", new
        {
            pickupLocationId = office.Id,
            billingAddress = new
            {
                fullName = "Radu Marin",
                addressLine = "Str. Libertatii 5",
                city = "Craiova",
                county = "Dolj",
                postalCode = "200585",
                country = "Romania",
                phone = "+40 744 222 333",
            },
        })).Content.ReadFromJsonAsync<OrderDetailDto>();

        var checkout = await (await customer.PostAsJsonAsync("/api/v1/payments/checkout", new { orderId = order!.Id }))
            .Content.ReadFromJsonAsync<StartPaymentCheckoutResponse>();

        var minorUnits = (long)decimal.Round(order.TotalAmount * 100m, 0, MidpointRounding.AwayFromZero);
        var payload = string.Format(
            CultureInfo.InvariantCulture,
            """
            {{
              "id": "evt_maint_{0}",
              "object": "event",
              "api_version": "2024-06-20",
              "type": "checkout.session.completed",
              "data": {{
                "object": {{
                  "id": "{1}",
                  "object": "checkout.session",
                  "payment_intent": "pi_maint_{0}",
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

        using var webhookReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/webhook")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        webhookReq.Headers.Add("Stripe-Signature", api.PaymentGateway.BuildValidStripeSignature(payload));
        Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().SendAsync(webhookReq)).StatusCode);

        var overlapMaintRes = await admin.PostAsJsonAsync($"/api/v1/admin/cars/{car.Id}/maintenance-blocks", new
        {
            startDate = rentStart.AddDays(1),
            endDate = rentEnd.AddDays(1),
            reason = "Should conflict",
        });
        Assert.Equal(HttpStatusCode.Conflict, overlapMaintRes.StatusCode);
        Assert.Equal("admin.maintenance_overlaps_reservation", await overlapMaintRes.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task Admin_can_create_and_deactivate_extra_options()
    {
        var admin = await CreateAdminClientAsync();
        var name = $"Ski rack {Guid.NewGuid():N}"[..16];

        var createRes = await admin.PostAsJsonAsync("/api/v1/admin/extra-options", new
        {
            name,
            price = 35m,
            pricingType = "PerDay",
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<AdminExtraOptionDto>();
        Assert.NotNull(created);

        var updateRes = await admin.PutAsJsonAsync($"/api/v1/admin/extra-options/{created.Id}", new
        {
            name,
            price = 40m,
            pricingType = "Fixed",
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updated = await updateRes.Content.ReadFromJsonAsync<AdminExtraOptionDto>();
        Assert.Equal(40m, updated!.Price);
        Assert.Equal("Fixed", updated.PricingType);
        Assert.False(updated.IsActive);

        var publicExtras = await api.CreateClient().GetFromJsonAsync<List<ExtraOptionDto>>("/api/v1/extra-options");
        Assert.DoesNotContain(publicExtras!, e => e.Id == created.Id);

        var adminExtras = await admin.GetFromJsonAsync<List<AdminExtraOptionDto>>("/api/v1/admin/extra-options");
        Assert.Contains(adminExtras!, e => e.Id == created.Id && !e.IsActive);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = api.CreateClient();
        var auth = await client.LoginAsync(AdminEmail, api.AdminPassword);
        return client.WithToken(auth.AccessToken);
    }

    private static async Task<HttpResponseMessage> UploadImageAsync(
        HttpClient admin,
        long modelId,
        string fileName,
        string contentType,
        byte[] bytes,
        bool isPrimary)
    {
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(fileContent, "file", fileName);
        form.Add(new StringContent(isPrimary ? "true" : "false"), "isPrimary");
        return await admin.PostAsync($"/api/v1/admin/car-models/{modelId}/images", form);
    }
}
