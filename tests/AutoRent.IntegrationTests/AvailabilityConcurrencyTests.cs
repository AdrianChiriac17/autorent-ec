using AutoRent.Application.Common;
using AutoRent.Application.Services;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using AutoRent.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AutoRent.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class AvailabilityConcurrencyTests(ApiFixture api)
{
    [Fact]
    public async Task Two_parallel_hold_requests_for_the_same_car_and_overlapping_dates_cannot_both_succeed()
    {
        await using var db = await api.CreateDbContextAsync();
        var carId = await db.Cars.Select(c => c.Id).FirstAsync();
        var start = new DateTimeOffset(2028, 3, 10, 10, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(3);

        var orderItem1 = await CreateOrderItemAsync(carId, start, end);
        var orderItem2 = await CreateOrderItemAsync(carId, start.AddDays(1), end.AddDays(1));

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<Exception?> TryHoldAsync(long orderItemId, DateTimeOffset s, DateTimeOffset e)
        {
            using var scope = api.CreateScope();
            var availability = scope.ServiceProvider.GetRequiredService<AvailabilityService>();
            await gate.Task;
            try
            {
                await availability.CreateHoldsAsync([new HoldRequest(orderItemId, carId, s, e)], TimeSpan.FromMinutes(15));
                return null;
            }
            catch (Exception ex)
            {
                return ex;
            }
        }

        var task1 = Task.Run(() => TryHoldAsync(orderItem1.Id, start, end));
        var task2 = Task.Run(() => TryHoldAsync(orderItem2.Id, start.AddDays(1), end.AddDays(1)));
        gate.SetResult();

        var results = await Task.WhenAll(task1, task2);
        var successes = results.Count(r => r is null);
        var failures = results.Where(r => r is not null).ToList();

        Assert.Equal(1, successes);
        var failure = Assert.IsType<AppException>(Assert.Single(failures));
        Assert.Equal(ErrorKind.Conflict, failure.Kind);
        Assert.Equal("availability.car_unavailable", failure.Code);

        var activeHoldCount = await db.Reservations.CountAsync(r =>
            r.CarId == carId &&
            r.Status == ReservationStatus.PendingPayment &&
            r.StartDate < end.AddDays(1) &&
            r.EndDate > start);
        Assert.Equal(1, activeHoldCount);
    }

    [Fact]
    public async Task Back_to_back_intervals_on_the_same_car_both_succeed()
    {
        await using var db = await api.CreateDbContextAsync();
        var carId = await db.Cars.Select(c => c.Id).FirstAsync();
        var start = new DateTimeOffset(2028, 4, 1, 10, 0, 0, TimeSpan.Zero);
        var mid = start.AddDays(3);
        var end = mid.AddDays(2);

        var item1 = await CreateOrderItemAsync(carId, start, mid);
        var item2 = await CreateOrderItemAsync(carId, mid, end);

        using var scope = api.CreateScope();
        var availability = scope.ServiceProvider.GetRequiredService<AvailabilityService>();

        var hold1 = await availability.CreateHoldsAsync([new HoldRequest(item1.Id, carId, start, mid)], TimeSpan.FromMinutes(15));
        var hold2 = await availability.CreateHoldsAsync([new HoldRequest(item2.Id, carId, mid, end)], TimeSpan.FromMinutes(15));

        Assert.Single(hold1);
        Assert.Single(hold2);
    }

    [Fact]
    public async Task Maintenance_block_prevents_availability_and_hold_creation()
    {
        await using var db = await api.CreateDbContextAsync();
        var carId = await db.Cars.Select(c => c.Id).FirstAsync();
        var start = new DateTimeOffset(2028, 5, 10, 10, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(2);

        db.MaintenanceBlocks.Add(new MaintenanceBlock
        {
            CarId = carId,
            StartDate = start.AddHours(2),
            EndDate = end.AddHours(-2),
            Reason = "Scheduled brake inspection",
        });
        await db.SaveChangesAsync();

        var item = await CreateOrderItemAsync(carId, start, end);

        using var scope = api.CreateScope();
        var availability = scope.ServiceProvider.GetRequiredService<AvailabilityService>();

        Assert.False(await availability.IsCarAvailableAsync(carId, start, end));
        var unavailable = await availability.GetUnavailableCarIdsAsync([carId], start, end);
        Assert.Contains(carId, unavailable);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            availability.CreateHoldsAsync([new HoldRequest(item.Id, carId, start, end)], TimeSpan.FromMinutes(15)));
        Assert.Equal("availability.car_unavailable", ex.Code);
    }

    [Fact]
    public async Task Expired_pending_hold_is_expired_and_replaced_by_a_new_hold()
    {
        await using var db = await api.CreateDbContextAsync();
        var carId = await db.Cars.Select(c => c.Id).FirstAsync();
        var start = new DateTimeOffset(2028, 6, 1, 10, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(3);

        var staleItem = await CreateOrderItemAsync(carId, start, end);
        var freshItem = await CreateOrderItemAsync(carId, start, end);

        db.Reservations.Add(new Reservation
        {
            OrderItemId = staleItem.Id,
            CarId = carId,
            BookingReference = $"BK-{Guid.NewGuid():N}"[..13].ToUpperInvariant(),
            CreatedAt = DateTimeOffset.UtcNow.AddHours(-1),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            StartDate = start,
            EndDate = end,
            Status = ReservationStatus.PendingPayment,
        });
        await db.SaveChangesAsync();

        using var scope = api.CreateScope();
        var availability = scope.ServiceProvider.GetRequiredService<AvailabilityService>();

        Assert.True(await availability.IsCarAvailableAsync(carId, start, end));

        var created = await availability.CreateHoldsAsync([new HoldRequest(freshItem.Id, carId, start, end)], TimeSpan.FromMinutes(15));
        Assert.Single(created);

        var oldHold = await db.Reservations.AsNoTracking().SingleAsync(r => r.OrderItemId == staleItem.Id);
        Assert.Equal(ReservationStatus.Expired, oldHold.Status);
    }

    [Fact]
    public async Task ReleaseHoldsAsync_frees_the_car_for_a_subsequent_booking()
    {
        await using var db = await api.CreateDbContextAsync();
        var carId = await db.Cars.Select(c => c.Id).FirstAsync();
        var start = new DateTimeOffset(2028, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var end = start.AddDays(2);

        var firstItem = await CreateOrderItemAsync(carId, start, end);
        var secondItem = await CreateOrderItemAsync(carId, start, end);

        using var scope = api.CreateScope();
        var availability = scope.ServiceProvider.GetRequiredService<AvailabilityService>();

        await availability.CreateHoldsAsync([new HoldRequest(firstItem.Id, carId, start, end)], TimeSpan.FromMinutes(15));
        Assert.False(await availability.IsCarAvailableAsync(carId, start, end));

        var released = await availability.ReleaseHoldsAsync(firstItem.OrderId, ReservationStatus.Cancelled);
        Assert.Equal(1, released);
        Assert.True(await availability.IsCarAvailableAsync(carId, start, end));

        var rebooked = await availability.CreateHoldsAsync([new HoldRequest(secondItem.Id, carId, start, end)], TimeSpan.FromMinutes(15));
        Assert.Single(rebooked);
    }

    private async Task<OrderItem> CreateOrderItemAsync(long carId, DateTimeOffset start, DateTimeOffset end)
    {
        await using var db = await api.CreateDbContextAsync();
        var userId = await db.Users.Select(u => u.Id).FirstAsync();
        var pickupId = await db.PickupLocations.Select(p => p.Id).FirstAsync();

        var order = new Order
        {
            UserId = userId,
            PickupLocationId = pickupId,
            OrderNumber = $"AR-T-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            Status = OrderStatus.New,
            PaymentStatus = PaymentStatus.Unpaid,
            Subtotal = 450m,
            PickupFeeSnapshot = 0m,
            TotalAmount = 450m,
            Currency = "RON",
            BillingAddressSnapshot = "Str. Unirii 1, Craiova",
            CreatedAt = DateTimeOffset.UtcNow,
            Items =
            {
                new OrderItem
                {
                    CarId = carId,
                    StartDate = start,
                    EndDate = end,
                    BasePriceSnapshot = 150m,
                    LineTotal = 450m,
                    CarDescriptionSnapshot = "Test car",
                },
            },
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order.Items.Single();
    }
}
