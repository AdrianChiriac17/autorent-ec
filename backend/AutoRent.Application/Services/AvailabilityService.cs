using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.Application.Services;

public sealed record HoldRequest(long OrderItemId, long CarId, DateTimeOffset StartDate, DateTimeOffset EndDate);

public sealed record ReservationHoldResult(
    long ReservationId,
    long OrderItemId,
    long CarId,
    string BookingReference,
    DateTimeOffset ExpiresAt);

public sealed class AvailabilityService(IAutoRentDbContextProvider dbProvider, TimeProvider timeProvider)
{
    private static readonly ReservationStatus[] BlockingStatuses =
    [
        ReservationStatus.PendingPayment,
        ReservationStatus.Confirmed,
        ReservationStatus.Active,
    ];

    public async Task<int> ExpireStaleHoldsAsync(CancellationToken ct = default)
    {
        var now = timeProvider.GetUtcNow();
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        return await db.Reservations
            .Where(r =>
                r.Status == ReservationStatus.PendingPayment &&
                r.ExpiresAt != null &&
                r.ExpiresAt <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ReservationStatus.Expired), ct);
    }

    public async Task<bool> IsCarAvailableAsync(
        long carId,
        DateTimeOffset startDate,
        DateTimeOffset endDate,
        CancellationToken ct = default)
    {
        var unavailable = await GetUnavailableCarIdsAsync([carId], startDate, endDate, ct);
        return !unavailable.Contains(carId);
    }

    public async Task<IReadOnlySet<long>> GetUnavailableCarIdsAsync(
        IEnumerable<long> carIds,
        DateTimeOffset startDate,
        DateTimeOffset endDate,
        CancellationToken ct = default)
    {
        ValidateInterval(startDate, endDate);

        var requestedIds = carIds.Distinct().ToList();
        if (requestedIds.Count == 0)
        {
            return new HashSet<long>();
        }

        var now = timeProvider.GetUtcNow();
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var activeAvailableIds = await db.Cars.AsNoTracking()
            .Where(c => requestedIds.Contains(c.Id) && c.IsActive && c.Status == CarStatus.Available)
            .Select(c => c.Id)
            .ToListAsync(ct);

        var unavailable = new HashSet<long>(requestedIds);
        foreach (var id in activeAvailableIds)
        {
            unavailable.Remove(id);
        }

        if (activeAvailableIds.Count == 0)
        {
            return unavailable;
        }

        var maintenanceBlocked = await db.MaintenanceBlocks.AsNoTracking()
            .Where(m =>
                activeAvailableIds.Contains(m.CarId) &&
                m.StartDate < endDate &&
                m.EndDate > startDate)
            .Select(m => m.CarId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var id in maintenanceBlocked)
        {
            unavailable.Add(id);
        }

        var reservationBlocked = await db.Reservations.AsNoTracking()
            .Where(r =>
                activeAvailableIds.Contains(r.CarId) &&
                (r.Status == ReservationStatus.Confirmed ||
                 r.Status == ReservationStatus.Active ||
                 (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > now))) &&
                r.StartDate < endDate &&
                r.EndDate > startDate)
            .Select(r => r.CarId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var id in reservationBlocked)
        {
            unavailable.Add(id);
        }

        return unavailable;
    }

    public async Task<IReadOnlyList<ReservationHoldResult>> CreateHoldsAsync(
        IReadOnlyList<HoldRequest> requests,
        TimeSpan holdDuration,
        CancellationToken ct = default)
    {
        if (requests.Count == 0)
        {
            throw AppException.Validation("availability.empty_holds", "At least one reservation hold is required.");
        }

        if (holdDuration <= TimeSpan.Zero)
        {
            throw AppException.Validation("availability.invalid_hold_duration", "Hold duration must be positive.");
        }

        foreach (var req in requests)
        {
            ValidateInterval(req.StartDate, req.EndDate);
        }

        for (var i = 0; i < requests.Count; i++)
        {
            for (var j = i + 1; j < requests.Count; j++)
            {
                if (requests[i].CarId == requests[j].CarId &&
                    requests[i].StartDate < requests[j].EndDate &&
                    requests[i].EndDate > requests[j].StartDate)
                {
                    throw AppException.Conflict(
                        "availability.car_unavailable",
                        "One or more selected cars have overlapping intervals in the same request.");
                }
            }
        }

        var carIds = requests.Select(r => r.CarId).Distinct().ToList();
        var minStart = requests.Min(r => r.StartDate);
        var maxEnd = requests.Max(r => r.EndDate);
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.Add(holdDuration);

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        return await db.ExecuteInTransactionAsync(async innerCt =>
        {
            // Clear stale PendingPayment holds for these cars first so they do not trip EX_Reservations_NoOverlap.
            await db.Reservations
                .Where(r =>
                    carIds.Contains(r.CarId) &&
                    r.Status == ReservationStatus.PendingPayment &&
                    r.ExpiresAt != null &&
                    r.ExpiresAt <= now)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ReservationStatus.Expired), innerCt);

            var cars = await db.Cars.AsNoTracking()
                .Where(c => carIds.Contains(c.Id))
                .Select(c => new { c.Id, c.IsActive, c.Status })
                .ToDictionaryAsync(c => c.Id, innerCt);

            foreach (var carId in carIds)
            {
                if (!cars.TryGetValue(carId, out var car))
                {
                    throw AppException.NotFound("availability.car_not_found", $"Car {carId} was not found.");
                }

                if (!car.IsActive || car.Status != CarStatus.Available)
                {
                    throw AppException.Conflict("availability.car_unavailable", "One or more selected cars are not available.");
                }
            }

            var candidateBlocks = await db.MaintenanceBlocks.AsNoTracking()
                .Where(m => carIds.Contains(m.CarId) && m.StartDate < maxEnd && m.EndDate > minStart)
                .Select(m => new { m.CarId, m.StartDate, m.EndDate })
                .ToListAsync(innerCt);

            foreach (var req in requests)
            {
                if (candidateBlocks.Any(b =>
                        b.CarId == req.CarId &&
                        b.StartDate < req.EndDate &&
                        b.EndDate > req.StartDate))
                {
                    throw AppException.Conflict(
                        "availability.car_unavailable",
                        "One or more selected cars are scheduled for maintenance during the requested dates.");
                }
            }

            var orderItemIds = requests.Select(r => r.OrderItemId).Distinct().ToList();
            var existingByOrderItem = await db.Reservations
                .Where(r => orderItemIds.Contains(r.OrderItemId))
                .ToDictionaryAsync(r => r.OrderItemId, innerCt);

            foreach (var existing in existingByOrderItem.Values)
            {
                if (existing.Status is ReservationStatus.Confirmed or ReservationStatus.Active or ReservationStatus.Completed)
                {
                    throw AppException.Conflict(
                        "availability.already_confirmed",
                        "This order already has a confirmed reservation.");
                }
            }

            var candidateReservations = await db.Reservations.AsNoTracking()
                .Where(r =>
                    carIds.Contains(r.CarId) &&
                    !orderItemIds.Contains(r.OrderItemId) &&
                    BlockingStatuses.Contains(r.Status) &&
                    r.StartDate < maxEnd &&
                    r.EndDate > minStart)
                .Select(r => new { r.CarId, r.StartDate, r.EndDate })
                .ToListAsync(innerCt);

            foreach (var req in requests)
            {
                if (candidateReservations.Any(r =>
                        r.CarId == req.CarId &&
                        r.StartDate < req.EndDate &&
                        r.EndDate > req.StartDate))
                {
                    throw AppException.Conflict(
                        "availability.car_unavailable",
                        "One or more selected cars are no longer available for the requested dates.");
                }
            }

            var reservations = new List<Reservation>(requests.Count);
            foreach (var req in requests)
            {
                if (existingByOrderItem.TryGetValue(req.OrderItemId, out var existing))
                {
                    // Retry-safe: re-activate a previously cancelled/expired hold (or extend an active pending hold)
                    // without colliding with the unique index on Reservations.OrderItemId.
                    existing.CarId = req.CarId;
                    existing.StartDate = req.StartDate;
                    existing.EndDate = req.EndDate;
                    existing.ExpiresAt = expiresAt;
                    existing.Status = ReservationStatus.PendingPayment;
                    reservations.Add(existing);
                }
                else
                {
                    var created = new Reservation
                    {
                        OrderItemId = req.OrderItemId,
                        CarId = req.CarId,
                        BookingReference = GenerateBookingReference(),
                        CreatedAt = now,
                        ExpiresAt = expiresAt,
                        StartDate = req.StartDate,
                        EndDate = req.EndDate,
                        Status = ReservationStatus.PendingPayment,
                    };
                    db.Reservations.Add(created);
                    reservations.Add(created);
                }
            }

            try
            {
                await db.SaveChangesAsync(innerCt);
            }
            catch (DbUpdateException ex) when (db.IsReservationOverlapViolation(ex))
            {
                throw AppException.Conflict(
                    "availability.car_unavailable",
                    "One or more selected cars are no longer available for the requested dates.");
            }

            return (IReadOnlyList<ReservationHoldResult>)reservations
                .Select(r => new ReservationHoldResult(r.Id, r.OrderItemId, r.CarId, r.BookingReference, expiresAt))
                .ToList();
        }, ct);
    }

    public async Task<int> ReleaseHoldsAsync(
        long orderId,
        ReservationStatus targetStatus = ReservationStatus.Cancelled,
        CancellationToken ct = default)
    {
        if (targetStatus is not (ReservationStatus.Cancelled or ReservationStatus.Expired))
        {
            throw AppException.Validation(
                "availability.invalid_release_status",
                "Released holds must transition to Cancelled or Expired.");
        }

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        return await db.ExecuteInTransactionAsync(innerCt =>
            db.Reservations
                .Where(r =>
                    db.OrderItems.Any(oi => oi.Id == r.OrderItemId && oi.OrderId == orderId) &&
                    (r.Status == ReservationStatus.PendingPayment || r.Status == ReservationStatus.Confirmed))
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, targetStatus), innerCt),
            ct);
    }

    private static void ValidateInterval(DateTimeOffset startDate, DateTimeOffset endDate)
    {
        if (startDate >= endDate)
        {
            throw AppException.Validation("availability.invalid_dates", "Return date must be after pick-up date.");
        }
    }

    private static string GenerateBookingReference() =>
        $"BK-{Guid.NewGuid():N}"[..13].ToUpperInvariant();
}
