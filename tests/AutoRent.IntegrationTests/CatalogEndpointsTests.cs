using System.Net;
using System.Net.Http.Json;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Catalog;
using AutoRent.Domain.Entities;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class CatalogEndpointsTests(ApiFixture api)
{
    [Fact]
    public async Task CarBrands_returns_seeded_brands_with_model_counts()
    {
        var brands = await api.CreateClient().GetFromJsonAsync<List<CarBrandDto>>("/api/v1/car-brands");

        Assert.NotNull(brands);
        Assert.True(brands.Count >= 4);
        Assert.All(brands, b => Assert.True(b.ModelCount > 0));
    }

    [Fact]
    public async Task CarModels_paginates_up_to_24_and_rejects_larger_page_sizes()
    {
        var client = api.CreateClient();

        var page1 = await client.GetFromJsonAsync<PagedResult<CarModelSummaryDto>>("/api/v1/car-models?page=1&pageSize=24");
        Assert.NotNull(page1);
        Assert.True(page1.TotalCount >= 30);
        Assert.Equal(24, page1.Items.Count);
        Assert.True(page1.TotalPages >= 2);
        Assert.All(page1.Items, m =>
        {
            Assert.False(string.IsNullOrWhiteSpace(m.PrimaryImageUrl));
            Assert.True(m.TotalCarCount > 0);
        });

        var invalid = await client.GetAsync("/api/v1/car-models?pageSize=25");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("pagination.invalid", await invalid.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task CarModels_search_matches_case_insensitively_and_returns_empty_result_when_missing()
    {
        var client = api.CreateClient();

        var found = await client.GetFromJsonAsync<PagedResult<CarModelSummaryDto>>("/api/v1/car-models?search=dacia%20logan");
        Assert.NotNull(found);
        var logan = Assert.Single(found.Items);
        Assert.Equal("Dacia", logan.BrandName);
        Assert.Equal("Logan", logan.Name);

        var empty = await client.GetFromJsonAsync<PagedResult<CarModelSummaryDto>>("/api/v1/car-models?search=nonexistent-hypercar-xyz");
        Assert.NotNull(empty);
        Assert.Empty(empty.Items);
        Assert.Equal(0, empty.TotalCount);
    }

    [Fact]
    public async Task CarModels_filters_by_brand_price_and_sorts_deterministically()
    {
        var client = api.CreateClient();
        var brands = await client.GetFromJsonAsync<List<CarBrandDto>>("/api/v1/car-brands");
        var dacia = brands!.Single(b => b.Name == "Dacia");

        var daciaAsc = await client.GetFromJsonAsync<PagedResult<CarModelSummaryDto>>(
            $"/api/v1/car-models?brandId={dacia.Id}&sort=priceAsc&pageSize=24");

        Assert.NotNull(daciaAsc);
        Assert.Equal(dacia.ModelCount, daciaAsc.TotalCount);
        Assert.All(daciaAsc.Items, m => Assert.Equal("Dacia", m.BrandName));
        Assert.Equal(daciaAsc.Items.OrderBy(m => m.BasePricePerDay).Select(m => m.Id), daciaAsc.Items.Select(m => m.Id));

        var newest = await client.GetFromJsonAsync<PagedResult<CarModelSummaryDto>>("/api/v1/car-models?sort=newest&pageSize=10");
        Assert.NotNull(newest);
        Assert.Equal(newest.Items.OrderByDescending(m => m.Id).Select(m => m.Id), newest.Items.Select(m => m.Id));
    }

    [Fact]
    public async Task CarModel_by_id_returns_ordered_images_and_404_when_missing()
    {
        var client = api.CreateClient();
        var page = await client.GetFromJsonAsync<PagedResult<CarModelSummaryDto>>("/api/v1/car-models?search=Logan");
        var loganId = page!.Items.Single(m => m.Name == "Logan").Id;

        var detail = await client.GetFromJsonAsync<CarModelDetailDto>($"/api/v1/car-models/{loganId}");
        Assert.NotNull(detail);
        Assert.Equal("Logan", detail.Name);
        Assert.True(detail.Images.Count >= 2);
        Assert.True(detail.Images[0].IsPrimary);
        Assert.Equal(detail.Images.OrderBy(i => i.SortOrder).Select(i => i.Id), detail.Images.Select(i => i.Id));
        Assert.NotEmpty(detail.AvailableFeatures);

        var missing = await client.GetAsync("/api/v1/car-models/999999");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("car_model.not_found", await missing.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task FeatureDefinitions_returns_all_four_groups_with_exclusivity_flags()
    {
        var features = await api.CreateClient().GetFromJsonAsync<List<FeatureDefinitionDto>>("/api/v1/feature-definitions");

        Assert.NotNull(features);
        Assert.Contains(features, f => f.FeatureGroup == "Engine" && f.UniquePerCar);
        Assert.Contains(features, f => f.FeatureGroup == "Transmission" && f.UniquePerCar);
        Assert.Contains(features, f => f.FeatureGroup == "Comfort" && !f.UniquePerCar);
        Assert.Contains(features, f => f.FeatureGroup == "Assistance" && !f.UniquePerCar);
    }

    [Fact]
    public async Task Cars_filter_uses_AND_semantics_computes_daily_rate_and_rejects_exclusive_group_conflicts()
    {
        var client = api.CreateClient();
        var features = await client.GetFromJsonAsync<List<FeatureDefinitionDto>>("/api/v1/feature-definitions");
        var page = await client.GetFromJsonAsync<PagedResult<CarModelSummaryDto>>("/api/v1/car-models?search=Logan");
        var logan = page!.Items.Single(m => m.Name == "Logan");

        var automatic = features!.Single(f => f.Name == "Automatic");
        var heatedSeats = features!.Single(f => f.Name == "Heated seats");
        var rearCamera = features!.Single(f => f.Name == "Rear camera");
        var manual = features!.Single(f => f.Name == "Manual");
        var engines = features!.Where(f => f.FeatureGroup == "Engine").Take(2).ToList();

        // AND semantics: Logan car matching Automatic + Heated seats + Rear camera
        var matched = await client.GetFromJsonAsync<List<CarSummaryDto>>(
            $"/api/v1/cars?carModelId={logan.Id}&featureIds={automatic.Id},{heatedSeats.Id},{rearCamera.Id}");

        Assert.NotNull(matched);
        var car = Assert.Single(matched);
        Assert.Equal(logan.BasePricePerDay + car.Features.Sum(f => f.ExtraPricePerDay), car.DailyRate);
        Assert.Contains(car.Features, f => f.FeatureDefinitionId == automatic.Id);
        Assert.Contains(car.Features, f => f.FeatureDefinitionId == heatedSeats.Id);
        Assert.Contains(car.Features, f => f.FeatureDefinitionId == rearCamera.Id);

        // Two transmissions -> 400
        var twoTransmissions = await client.GetAsync($"/api/v1/cars?featureIds={manual.Id},{automatic.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, twoTransmissions.StatusCode);
        Assert.Equal("filter.exclusive_group_conflict", await twoTransmissions.ReadProblemCodeAsync());

        // Two engines -> 400
        var twoEngines = await client.GetAsync($"/api/v1/cars?featureIds={engines[0].Id},{engines[1].Id}");
        Assert.Equal(HttpStatusCode.BadRequest, twoEngines.StatusCode);
        Assert.Equal("filter.exclusive_group_conflict", await twoEngines.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task Cars_returns_isAvailable_false_for_blocked_dates_and_excludes_when_onlyAvailable_is_true()
    {
        var client = api.CreateClient();
        var page = await client.GetFromJsonAsync<PagedResult<CarModelSummaryDto>>("/api/v1/car-models?search=Logan");
        var loganId = page!.Items.Single(m => m.Name == "Logan").Id;
        var cars = await client.GetFromJsonAsync<List<CarSummaryDto>>($"/api/v1/cars?carModelId={loganId}");
        Assert.NotNull(cars);
        Assert.True(cars.Count >= 2);

        var blockedCarId = cars[0].Id;
        var start = new DateTimeOffset(2027, 3, 10, 10, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(3);

        await using var db = await api.CreateDbContextAsync();
        var block = new MaintenanceBlock
        {
            CarId = blockedCarId,
            StartDate = start,
            EndDate = end,
            Reason = "Scheduled service test",
        };
        db.MaintenanceBlocks.Add(block);
        await db.SaveChangesAsync();

        try
        {
            var startParam = Uri.EscapeDataString(start.ToString("O"));
            var endParam = Uri.EscapeDataString(end.ToString("O"));

            var allForDates = await client.GetFromJsonAsync<List<CarSummaryDto>>(
                $"/api/v1/cars?carModelId={loganId}&startDate={startParam}&endDate={endParam}");
            Assert.NotNull(allForDates);
            Assert.False(allForDates.Single(c => c.Id == blockedCarId).IsAvailable);
            Assert.Contains(allForDates, c => c.Id != blockedCarId && c.IsAvailable);

            var onlyFree = await client.GetFromJsonAsync<List<CarSummaryDto>>(
                $"/api/v1/cars?carModelId={loganId}&startDate={startParam}&endDate={endParam}&onlyAvailable=true");
            Assert.NotNull(onlyFree);
            Assert.DoesNotContain(onlyFree, c => c.Id == blockedCarId);

            var detail = await client.GetFromJsonAsync<CarDetailDto>(
                $"/api/v1/cars/{blockedCarId}?startDate={startParam}&endDate={endParam}");
            Assert.NotNull(detail);
            Assert.False(detail.IsAvailable);
            Assert.NotEmpty(detail.Vin);
            Assert.NotEmpty(detail.Images);
        }
        finally
        {
            await db.MaintenanceBlocks.Where(b => b.Id == block.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Car_by_id_returns_404_when_missing()
    {
        var response = await api.CreateClient().GetAsync("/api/v1/cars/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("car.not_found", await response.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task Car_by_plate_returns_detail_and_404_when_missing()
    {
        var client = api.CreateClient();

        var car = await client.GetFromJsonAsync<CarDetailDto>("/api/v1/cars/by-plate/dj-02-arc");
        Assert.NotNull(car);
        Assert.Equal("DJ-02-ARC", car.LicensePlate);
        Assert.True(car.DailyRate >= car.BasePricePerDay);

        var missing = await client.GetAsync("/api/v1/cars/by-plate/DJ-99-ZZZ");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("car.not_found", await missing.ReadProblemCodeAsync());
    }

    [Fact]
    public async Task ExtraOptions_returns_all_seeded_add_ons()
    {
        var extras = await api.CreateClient().GetFromJsonAsync<List<ExtraOptionDto>>("/api/v1/extra-options");

        Assert.NotNull(extras);
        Assert.True(extras.Count >= 7);
        Assert.Contains(extras, e => e.Name == "Child seat" && e.PricingType == "PerDay");
        Assert.Contains(extras, e => e.Name == "Booster seat");
        Assert.Contains(extras, e => e.Name == "Roof box");
        Assert.Contains(extras, e => e.Name == "Bike/ski rack");
        Assert.Contains(extras, e => e.Name == "Extended insurance");
        Assert.Contains(extras, e => e.Name == "Additional driver" && e.PricingType == "Fixed");
        Assert.Contains(extras, e => e.Name == "Prepaid full tank" && e.PricingType == "Fixed");
    }
}
