using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Catalog;
using AutoRent.Application.Services;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;

namespace AutoRent.UnitTests.Services;

public sealed class CarFilterServiceTests
{
    private readonly CarCatalogService _catalogService;

    public CarFilterServiceTests()
    {
        var noDb = new NoDatabaseProvider();
        _catalogService = new CarCatalogService(noDb, TimeProvider.System);
    }

    [Fact]
    public void ParseFeatureIds_handles_comma_separated_repeated_and_duplicate_values()
    {
        var ids = CarFilterService.ParseFeatureIds(["1, 2", "2", "5,8", "", null]);

        Assert.Equal([1L, 2L, 5L, 8L], ids);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("1,abc")]
    public void ParseFeatureIds_rejects_invalid_tokens(string raw)
    {
        var error = Assert.Throws<AppException>(() => CarFilterService.ParseFeatureIds([raw]));

        Assert.Equal(ErrorKind.Validation, error.Kind);
        Assert.Equal("filter.invalid_features", error.Code);
    }

    [Fact]
    public void ValidateDateRange_accepts_both_null_or_valid_interval()
    {
        var start = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(3);

        CarFilterService.ValidateDateRange(null, null);
        CarFilterService.ValidateDateRange(start, end);
    }

    [Fact]
    public void ValidateDateRange_rejects_single_bound_or_non_positive_interval()
    {
        var start = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

        var missingEnd = Assert.Throws<AppException>(() => CarFilterService.ValidateDateRange(start, null));
        var missingStart = Assert.Throws<AppException>(() => CarFilterService.ValidateDateRange(null, start));
        var equal = Assert.Throws<AppException>(() => CarFilterService.ValidateDateRange(start, start));
        var inverted = Assert.Throws<AppException>(() => CarFilterService.ValidateDateRange(start, start.AddHours(-1)));

        Assert.All([missingEnd, missingStart, equal, inverted], e =>
        {
            Assert.Equal(ErrorKind.Validation, e.Kind);
            Assert.Equal("dates.invalid", e.Code);
        });
    }

    [Fact]
    public void ValidateFeatureSelection_allows_one_per_exclusive_group_and_multiple_non_exclusive()
    {
        var definitions = SampleDefinitions();

        CarFilterService.ValidateFeatureSelection([1, 3, 5, 6, 7], definitions);
    }

    [Theory]
    [InlineData(1L, 2L)] // Two Engine definitions
    [InlineData(3L, 4L)] // Two Transmission definitions
    public void ValidateFeatureSelection_rejects_multiple_selections_in_exclusive_group(long firstId, long secondId)
    {
        var definitions = SampleDefinitions();

        var error = Assert.Throws<AppException>(() =>
            CarFilterService.ValidateFeatureSelection([firstId, secondId, 5], definitions));

        Assert.Equal(ErrorKind.Validation, error.Kind);
        Assert.Equal("filter.exclusive_group_conflict", error.Code);
    }

    [Fact]
    public void ValidateFeatureSelection_rejects_unknown_feature_id()
    {
        var definitions = SampleDefinitions();

        var error = Assert.Throws<AppException>(() =>
            CarFilterService.ValidateFeatureSelection([1, 999], definitions));

        Assert.Equal(ErrorKind.Validation, error.Kind);
        Assert.Equal("filter.unknown_feature", error.Code);
    }

    [Fact]
    public void CalculateDailyRate_sums_base_price_and_installed_feature_surcharges()
    {
        var dailyRate = CarFilterService.CalculateDailyRate(150m, [20m, 25m, 10m, 10m, 8m]);

        Assert.Equal(223m, dailyRate);
    }

    [Theory]
    [InlineData(0, 12)]
    [InlineData(1, 0)]
    [InlineData(1, CarCatalogService.MaxPageSize + 1)]
    public async Task ListModelsAsync_rejects_invalid_pagination_before_touching_database(int page, int pageSize)
    {
        var error = await Assert.ThrowsAsync<AppException>(() =>
            _catalogService.ListModelsAsync(new CarModelQuery(Page: page, PageSize: pageSize), CancellationToken.None));

        Assert.Equal("pagination.invalid", error.Code);
    }

    [Theory]
    [InlineData(-1, null)]
    [InlineData(null, -5)]
    [InlineData(300, 200)]
    public async Task ListModelsAsync_rejects_invalid_price_range(int? min, int? max)
    {
        var error = await Assert.ThrowsAsync<AppException>(() =>
            _catalogService.ListModelsAsync(
                new CarModelQuery(MinPrice: min, MaxPrice: max),
                CancellationToken.None));

        Assert.Equal("price_range.invalid", error.Code);
    }

    [Fact]
    public async Task ListModelsAsync_rejects_unknown_sort_value()
    {
        var error = await Assert.ThrowsAsync<AppException>(() =>
            _catalogService.ListModelsAsync(new CarModelQuery(Sort: "random"), CancellationToken.None));

        Assert.Equal("sort.invalid", error.Code);
    }

    private static List<FeatureDefinition> SampleDefinitions() =>
    [
        new() { Id = 1, Name = "1.0 TCe 90 HP", FeatureGroup = FeatureGroup.Engine, UniquePerCar = true },
        new() { Id = 2, Name = "1.5 dCi 115 HP", FeatureGroup = FeatureGroup.Engine, UniquePerCar = true },
        new() { Id = 3, Name = "Manual", FeatureGroup = FeatureGroup.Transmission, UniquePerCar = true },
        new() { Id = 4, Name = "Automatic", FeatureGroup = FeatureGroup.Transmission, UniquePerCar = true },
        new() { Id = 5, Name = "Heated seats", FeatureGroup = FeatureGroup.Comfort, UniquePerCar = false },
        new() { Id = 6, Name = "Navigation", FeatureGroup = FeatureGroup.Comfort, UniquePerCar = false },
        new() { Id = 7, Name = "Rear camera", FeatureGroup = FeatureGroup.Assistance, UniquePerCar = false },
    ];

    private sealed class NoDatabaseProvider : IAutoRentDbContextProvider
    {
        public Task<IAutoRentDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("The database must not be touched for this rule.");
    }
}
