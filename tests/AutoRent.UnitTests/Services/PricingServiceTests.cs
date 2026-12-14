using AutoRent.Application.Common;
using AutoRent.Application.Services;
using AutoRent.Domain.Enums;

namespace AutoRent.UnitTests.Services;

public sealed class PricingServiceTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(24, 1)]
    [InlineData(25, 2)]
    [InlineData(48, 2)]
    [InlineData(72, 3)]
    [InlineData(73, 4)]
    public void Rental_days_rounds_started_24h_units_up(int hours, int expectedDays)
    {
        var start = new DateTimeOffset(2027, 5, 1, 10, 0, 0, TimeSpan.Zero);
        var end = start.AddHours(hours);

        Assert.Equal(expectedDays, PricingService.CalculateRentalDays(start, end));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rental_days_rejects_end_not_after_start(int hours)
    {
        var start = new DateTimeOffset(2027, 5, 1, 10, 0, 0, TimeSpan.Zero);
        var ex = Assert.Throws<AppException>(() => PricingService.CalculateRentalDays(start, start.AddHours(hours)));

        Assert.Equal(ErrorKind.Validation, ex.Kind);
        Assert.Equal("dates.invalid_range", ex.Code);
    }

    [Fact]
    public void Validate_rental_period_rejects_pickup_in_the_past()
    {
        var now = new DateTimeOffset(2027, 5, 1, 10, 0, 0, TimeSpan.Zero);
        var start = now.AddHours(-1);
        var end = now.AddDays(2);

        var ex = Assert.Throws<AppException>(() => PricingService.ValidateRentalPeriod(start, end, now));

        Assert.Equal(ErrorKind.Validation, ex.Kind);
        Assert.Equal("dates.in_past", ex.Code);
    }

    [Fact]
    public void Car_daily_rate_adds_base_price_and_installed_feature_surcharges()
    {
        // Dacia Logan: 150 base + 1.5 dCi (20) + Automatic (25) + Heated seats (10) + Navigation (10) + Rear camera (8) = 223
        var rate = PricingService.CalculateCarDailyRate(150m, [20m, 25m, 10m, 10m, 8m]);

        Assert.Equal(223m, rate);
    }

    [Fact]
    public void Line_total_combines_daily_rate_per_day_extras_and_fixed_extras()
    {
        // 3 days * 223 = 669; Child seat 15/day * 3 = 45; Additional driver 50 fixed; Total = 764
        var total = PricingService.CalculateLineTotal(
            223m,
            rentalDays: 3,
            [
                (15m, PricingType.PerDay),
                (50m, PricingType.Fixed),
            ]);

        Assert.Equal(764m, total);
    }

    [Fact]
    public void Order_total_sums_all_lines_plus_pickup_fee()
    {
        var total = PricingService.CalculateOrderTotal([764m, 495m], pickupFee: 50m);

        Assert.Equal(1309m, total);
    }
}
