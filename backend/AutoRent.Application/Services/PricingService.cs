using AutoRent.Application.Common;
using AutoRent.Domain.Enums;

namespace AutoRent.Application.Services;

/// <summary>
/// Single authoritative pricing and rental-duration policy for AutoRent.
/// All monetary math uses <see cref="decimal"/>; client-supplied totals are never trusted.
/// </summary>
public static class PricingService
{
    /// <summary>Tolerance for minor clock drift between client and server when validating pick-up dates.</summary>
    public static readonly TimeSpan PastStartGrace = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Computes billable rental days for an interval [startDate, endDate):
    /// each started 24-hour unit counts as 1 day (rounded up, minimum 1 day).
    /// </summary>
    public static int CalculateRentalDays(DateTimeOffset startDate, DateTimeOffset endDate)
    {
        if (endDate <= startDate)
        {
            throw AppException.Validation("dates.invalid_range", "Return date must be after pick-up date.");
        }

        var totalHours = (endDate - startDate).TotalHours;
        return Math.Max(1, (int)Math.Ceiling(totalHours / 24.0));
    }

    /// <summary>Validates that a rental period has end after start and does not start in the past.</summary>
    public static int ValidateRentalPeriod(DateTimeOffset startDate, DateTimeOffset endDate, DateTimeOffset nowUtc)
    {
        var days = CalculateRentalDays(startDate, endDate);
        if (startDate < nowUtc - PastStartGrace)
        {
            throw AppException.Validation("dates.in_past", "Pick-up date cannot be in the past.");
        }

        return days;
    }

    /// <summary>Daily rate of a concrete car: model base price plus all permanently installed feature surcharges.</summary>
    public static decimal CalculateCarDailyRate(decimal basePricePerDay, IEnumerable<decimal> featurePricesPerDay)
    {
        var total = basePricePerDay;
        foreach (var surcharge in featurePricesPerDay)
        {
            total += surcharge;
        }

        return decimal.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Total cost of one extra option for a given number of rental days.</summary>
    public static decimal CalculateExtraTotal(decimal unitPrice, PricingType pricingType, int rentalDays) =>
        decimal.Round(
            pricingType == PricingType.PerDay ? unitPrice * rentalDays : unitPrice,
            2,
            MidpointRounding.AwayFromZero);

    /// <summary>Full line total for one car rental item including all chosen extras.</summary>
    public static decimal CalculateLineTotal(
        decimal carDailyRate,
        int rentalDays,
        IEnumerable<(decimal Price, PricingType PricingType)> extras)
    {
        var total = carDailyRate * rentalDays;
        foreach (var (price, pricingType) in extras)
        {
            total += CalculateExtraTotal(price, pricingType, rentalDays);
        }

        return decimal.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Order grand total: sum of line totals plus pickup location fee.</summary>
    public static decimal CalculateOrderTotal(IEnumerable<decimal> lineTotals, decimal pickupFee)
    {
        var subtotal = 0m;
        foreach (var lineTotal in lineTotals)
        {
            subtotal += lineTotal;
        }

        return decimal.Round(subtotal + pickupFee, 2, MidpointRounding.AwayFromZero);
    }
}
