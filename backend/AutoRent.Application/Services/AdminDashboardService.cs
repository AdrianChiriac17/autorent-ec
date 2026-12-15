using AutoRent.Application.Abstractions;
using AutoRent.Application.DTOs.Admin;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.Application.Services;

public sealed class AdminDashboardService(IAutoRentDbContextProvider dbProvider, TimeProvider timeProvider)
{
    public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var nowUtc = timeProvider.GetUtcNow();
        var thirtyDaysAgo = nowUtc.AddDays(-30);
        var currentWeekStart = StartOfWeekUtc(nowUtc);
        var eightWeeksStart = currentWeekStart.AddDays(-7 * 7);
        var counterWindowStart = nowUtc.AddHours(-12);
        var counterWindowEnd = nowUtc.AddDays(7);

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var paidOrders = await db.Orders.AsNoTracking()
            .Where(o => o.PaymentStatus == PaymentStatus.Paid)
            .Select(o => new { o.TotalAmount, o.CreatedAt })
            .ToListAsync(ct);

        var totalPaidRevenue = decimal.Round(paidOrders.Sum(o => o.TotalAmount), 2, MidpointRounding.AwayFromZero);
        var revenueLast30Days = decimal.Round(
            paidOrders.Where(o => o.CreatedAt >= thirtyDaysAgo).Sum(o => o.TotalAmount),
            2,
            MidpointRounding.AwayFromZero);

        var pendingOrdersCount = await db.Orders.AsNoTracking()
            .CountAsync(o => o.Status == OrderStatus.New, ct);

        var activeRentalsCount = await db.Reservations.AsNoTracking()
            .CountAsync(r => r.Status == ReservationStatus.Active, ct);

        var confirmedUpcomingCount = await db.Reservations.AsNoTracking()
            .CountAsync(r => r.Status == ReservationStatus.Confirmed, ct);

        var carStatuses = await db.Cars.AsNoTracking()
            .Select(c => new { c.IsActive, c.Status })
            .ToListAsync(ct);

        var totalCars = carStatuses.Count;
        var availableCars = carStatuses.Count(c => c.IsActive && c.Status == CarStatus.Available);
        var maintenanceCars = carStatuses.Count(c => c.Status == CarStatus.InMaintenance);
        var totalUsers = await db.Users.AsNoTracking().CountAsync(ct);

        // Weekly paid revenue across the last 8 calendar weeks (Monday-aligned UTC).
        var weeklyRevenue = new List<AdminWeeklyRevenueDto>(8);
        for (var i = 0; i < 8; i++)
        {
            var weekStart = eightWeeksStart.AddDays(i * 7);
            var weekEnd = weekStart.AddDays(7);
            var bucket = paidOrders.Where(o => o.CreatedAt >= weekStart && o.CreatedAt < weekEnd).ToList();
            weeklyRevenue.Add(new AdminWeeklyRevenueDto(
                weekStart,
                decimal.Round(bucket.Sum(o => o.TotalAmount), 2, MidpointRounding.AwayFromZero),
                bucket.Count));
        }

        // Upcoming pick-ups (Confirmed) & returns (Active) in the counter window.
        var counterRows = await db.Reservations.AsNoTracking()
            .Where(r =>
                (r.Status == ReservationStatus.Confirmed && r.StartDate >= counterWindowStart && r.StartDate <= counterWindowEnd) ||
                (r.Status == ReservationStatus.Active && r.EndDate >= counterWindowStart && r.EndDate <= counterWindowEnd))
            .Select(r => new
            {
                r.Status,
                r.StartDate,
                r.EndDate,
                r.Car.LicensePlate,
                r.OrderItem.Order.OrderNumber,
                CustomerName = r.OrderItem.Order.User.FullName,
            })
            .ToListAsync(ct);

        var upcomingCounter = counterRows
            .Select(r => new AdminCounterEventDto(
                ScheduledAtUtc: r.Status == ReservationStatus.Confirmed ? r.StartDate : r.EndDate,
                Action: r.Status == ReservationStatus.Confirmed ? "Pick-up" : "Return",
                LicensePlate: r.LicensePlate,
                OrderNumber: r.OrderNumber,
                CustomerName: r.CustomerName))
            .OrderBy(e => e.ScheduledAtUtc)
            .Take(8)
            .ToList();

        // Top earning models across paid orders.
        var paidItems = await db.OrderItems.AsNoTracking()
            .Where(i => i.Order.PaymentStatus == PaymentStatus.Paid)
            .Select(i => new
            {
                i.Car.CarModelId,
                BrandName = i.Car.CarModel.CarBrand.Name,
                ModelName = i.Car.CarModel.Name,
                i.StartDate,
                i.EndDate,
                i.LineTotal,
            })
            .ToListAsync(ct);

        var ratingsByModel = await db.Reviews.AsNoTracking()
            .Where(r => !r.IsHidden)
            .GroupBy(r => r.CarModelId)
            .Select(g => new { CarModelId = g.Key, Avg = g.Average(r => (double)r.Rating) })
            .ToDictionaryAsync(x => x.CarModelId, x => Math.Round(x.Avg, 1), ct);

        var topModels = paidItems
            .GroupBy(i => new { i.CarModelId, FullName = $"{i.BrandName} {i.ModelName}" })
            .Select(g => new AdminTopModelDto(
                g.Key.CarModelId,
                g.Key.FullName,
                RentalsCount: g.Count(),
                DaysRented: g.Sum(x => PricingService.CalculateRentalDays(x.StartDate, x.EndDate)),
                Revenue: decimal.Round(g.Sum(x => x.LineTotal), 2, MidpointRounding.AwayFromZero),
                AverageRating: ratingsByModel.TryGetValue(g.Key.CarModelId, out var avg) ? avg : null))
            .OrderByDescending(m => m.Revenue)
            .ThenByDescending(m => m.RentalsCount)
            .Take(6)
            .ToList();

        return new AdminDashboardDto(
            nowUtc,
            totalPaidRevenue,
            revenueLast30Days,
            paidOrders.Count,
            pendingOrdersCount,
            activeRentalsCount,
            confirmedUpcomingCount,
            totalCars,
            availableCars,
            maintenanceCars,
            totalUsers,
            weeklyRevenue,
            upcomingCounter,
            topModels);
    }

    private static DateTimeOffset StartOfWeekUtc(DateTimeOffset value)
    {
        var utc = value.ToUniversalTime();
        var diff = ((int)utc.DayOfWeek + 6) % 7; // Monday = 0
        var monday = utc.Date.AddDays(-diff);
        return new DateTimeOffset(monday, TimeSpan.Zero);
    }
}
