using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Catalog;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.Application.Services;

public sealed class CarFilterService(IAutoRentDbContextProvider dbProvider, TimeProvider timeProvider)
{
    public static IReadOnlyList<long> ParseFeatureIds(IEnumerable<string?>? rawValues)
    {
        if (rawValues is null)
        {
            return [];
        }

        var ids = new List<long>();
        var seen = new HashSet<long>();

        foreach (var raw in rawValues)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!long.TryParse(part, out var id) || id <= 0)
                {
                    throw AppException.Validation(
                        "filter.invalid_features",
                        $"Feature filter value '{part}' is not a valid feature ID.");
                }

                if (seen.Add(id))
                {
                    ids.Add(id);
                }
            }
        }

        return ids;
    }

    public static void ValidateDateRange(DateTimeOffset? startDate, DateTimeOffset? endDate)
    {
        if (startDate is null && endDate is null)
        {
            return;
        }

        if (startDate is null || endDate is null)
        {
            throw AppException.Validation(
                "dates.invalid",
                "Both startDate and endDate must be provided when filtering by rental interval.");
        }

        if (startDate.Value >= endDate.Value)
        {
            throw AppException.Validation(
                "dates.invalid",
                "endDate must be strictly after startDate.");
        }
    }

    public static void ValidateFeatureSelection(
        IReadOnlyCollection<long> requestedIds,
        IReadOnlyList<FeatureDefinition> definitions)
    {
        if (requestedIds.Count == 0)
        {
            return;
        }

        var byId = definitions.ToDictionary(d => d.Id);
        foreach (var id in requestedIds)
        {
            if (!byId.ContainsKey(id))
            {
                throw AppException.Validation(
                    "filter.unknown_feature",
                    $"Feature definition {id} does not exist.");
            }
        }

        var conflict = requestedIds
            .Select(id => byId[id])
            .Where(d => d.UniquePerCar)
            .GroupBy(d => d.FeatureGroup)
            .FirstOrDefault(g => g.Count() > 1);

        if (conflict is not null)
        {
            throw AppException.Validation(
                "filter.exclusive_group_conflict",
                $"At most one {conflict.Key} feature may be selected at a time.");
        }
    }

    public static decimal CalculateDailyRate(decimal basePricePerDay, IEnumerable<decimal> installedFeatureExtraPrices) =>
        PricingService.CalculateCarDailyRate(basePricePerDay, installedFeatureExtraPrices);

    public static async Task ValidateFeatureIdsAsync(
        IAutoRentDbContext db,
        IReadOnlyList<long>? featureIds,
        CancellationToken ct)
    {
        if (featureIds is null || featureIds.Count == 0)
        {
            return;
        }

        var distinctIds = featureIds.Distinct().ToList();
        var definitions = await db.FeatureDefinitions
            .AsNoTracking()
            .Where(f => distinctIds.Contains(f.Id))
            .ToListAsync(ct);

        ValidateFeatureSelection(distinctIds, definitions);
    }

    public async Task<IReadOnlyList<CarSummaryDto>> FilterCarsAsync(CarFilterQuery query, CancellationToken ct)
    {
        ValidateDateRange(query.StartDate, query.EndDate);

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var featureIds = query.FeatureIds?.Distinct().ToList() ?? [];
        await ValidateFeatureIdsAsync(db, featureIds, ct);

        var cars = db.Cars
            .AsNoTracking()
            .Where(c => c.IsActive && c.CarModel.IsActive);

        if (query.CarModelId is { } modelId)
        {
            cars = cars.Where(c => c.CarModelId == modelId);
        }

        // Global feature filter: AND semantics across all selected FeatureDefinition IDs.
        foreach (var featureId in featureIds)
        {
            var id = featureId;
            cars = cars.Where(c => c.FeatureAssignments.Any(a =>
                a.CarFeature.IsActive && a.CarFeature.FeatureDefinitionId == id));
        }

        var hasDates = query.StartDate is not null && query.EndDate is not null;
        var start = query.StartDate ?? default;
        var end = query.EndDate ?? default;
        var now = timeProvider.GetUtcNow();

        var projected = await cars
            .Select(c => new
            {
                c.Id,
                c.CarModelId,
                BrandName = c.CarModel.CarBrand.Name,
                ModelName = c.CarModel.Name,
                c.CarModel.ModelYear,
                c.CarModel.Seats,
                c.LicensePlate,
                c.Status,
                c.CarModel.BasePricePerDay,
                PrimaryImageUrl = c.CarModel.Images
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => i.ImageUrl)
                    .FirstOrDefault(),
                IsAvailable = c.Status == CarStatus.Available
                    && (!hasDates || (
                        !c.Reservations.Any(r =>
                            (r.Status == ReservationStatus.Confirmed
                             || r.Status == ReservationStatus.Active
                             || (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > now)))
                            && r.StartDate < end && r.EndDate > start)
                        && !c.MaintenanceBlocks.Any(b => b.StartDate < end && b.EndDate > start))),
                Features = c.FeatureAssignments
                    .Where(a => a.CarFeature.IsActive)
                    .OrderBy(a => a.CarFeature.FeatureDefinition.FeatureGroup)
                    .ThenBy(a => a.CarFeature.FeatureDefinition.Name)
                    .Select(a => new InstalledFeatureDto(
                        a.CarFeatureId,
                        a.CarFeature.FeatureDefinitionId,
                        a.CarFeature.FeatureDefinition.Name,
                        a.CarFeature.FeatureDefinition.FeatureGroup.ToString(),
                        a.CarFeature.FeatureDefinition.UniquePerCar,
                        a.CarFeature.ExtraPricePerDay))
                    .ToList(),
            })
            .ToListAsync(ct);

        IEnumerable<CarSummaryDto> result = projected.Select(c => new CarSummaryDto(
            c.Id,
            c.CarModelId,
            c.BrandName,
            c.ModelName,
            c.ModelYear,
            c.Seats,
            c.LicensePlate,
            c.Status.ToString(),
            c.BasePricePerDay,
            CalculateDailyRate(c.BasePricePerDay, c.Features.Select(f => f.ExtraPricePerDay)),
            c.IsAvailable,
            c.PrimaryImageUrl,
            c.Features));

        if (query.OnlyAvailable)
        {
            result = result.Where(c => c.IsAvailable);
        }

        return result
            .OrderBy(c => c.DailyRate)
            .ThenBy(c => c.Id)
            .ToList();
    }

    public Task<CarDetailDto> GetCarByIdAsync(
        long id,
        DateTimeOffset? startDate,
        DateTimeOffset? endDate,
        CancellationToken ct) =>
        GetCarAsync(c => c.Id == id, startDate, endDate, ct);

    public Task<CarDetailDto> GetCarByPlateAsync(
        string plate,
        DateTimeOffset? startDate,
        DateTimeOffset? endDate,
        CancellationToken ct)
    {
        var normalized = NormalizePlate(plate);
        if (string.IsNullOrEmpty(normalized))
        {
            throw AppException.NotFound("car.not_found", "Car not found.");
        }

        // Translated to SQL UPPER(...); culture/StringComparison overloads are unsupported in EF LINQ.
#pragma warning disable CA1304, CA1311, CA1862
        return GetCarAsync(c => c.LicensePlate.ToUpper() == normalized, startDate, endDate, ct);
#pragma warning restore CA1304, CA1311, CA1862
    }

    private static string NormalizePlate(string? plate)
    {
        if (string.IsNullOrWhiteSpace(plate))
        {
            return string.Empty;
        }

        return string.Join('-', plate.Trim().Split(['-', ' '], StringSplitOptions.RemoveEmptyEntries))
            .ToUpperInvariant();
    }

    private async Task<CarDetailDto> GetCarAsync(
        System.Linq.Expressions.Expression<Func<Car, bool>> predicate,
        DateTimeOffset? startDate,
        DateTimeOffset? endDate,
        CancellationToken ct)
    {
        ValidateDateRange(startDate, endDate);

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var hasDates = startDate is not null && endDate is not null;
        var start = startDate ?? default;
        var end = endDate ?? default;
        var now = timeProvider.GetUtcNow();

        var car = await db.Cars
            .AsNoTracking()
            .Where(c => c.IsActive && c.CarModel.IsActive)
            .Where(predicate)
            .Select(c => new
            {
                c.Id,
                c.CarModelId,
                BrandName = c.CarModel.CarBrand.Name,
                ModelName = c.CarModel.Name,
                c.CarModel.ModelYear,
                c.CarModel.Seats,
                ModelDescription = c.CarModel.Description,
                c.Vin,
                c.LicensePlate,
                c.Status,
                c.CarModel.BasePricePerDay,
                IsAvailable = c.Status == CarStatus.Available
                    && (!hasDates || (
                        !c.Reservations.Any(r =>
                            (r.Status == ReservationStatus.Confirmed
                             || r.Status == ReservationStatus.Active
                             || (r.Status == ReservationStatus.PendingPayment && (r.ExpiresAt == null || r.ExpiresAt > now)))
                            && r.StartDate < end && r.EndDate > start)
                        && !c.MaintenanceBlocks.Any(b => b.StartDate < end && b.EndDate > start))),
                Images = c.CarModel.Images
                    .OrderBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => new CarModelImageDto(i.Id, i.ImageUrl, i.SortOrder, i.IsPrimary))
                    .ToList(),
                Features = c.FeatureAssignments
                    .Where(a => a.CarFeature.IsActive)
                    .OrderBy(a => a.CarFeature.FeatureDefinition.FeatureGroup)
                    .ThenBy(a => a.CarFeature.FeatureDefinition.Name)
                    .Select(a => new InstalledFeatureDto(
                        a.CarFeatureId,
                        a.CarFeature.FeatureDefinitionId,
                        a.CarFeature.FeatureDefinition.Name,
                        a.CarFeature.FeatureDefinition.FeatureGroup.ToString(),
                        a.CarFeature.FeatureDefinition.UniquePerCar,
                        a.CarFeature.ExtraPricePerDay))
                    .ToList(),
            })
            .SingleOrDefaultAsync(ct)
            ?? throw AppException.NotFound("car.not_found", "Car not found.");

        var dailyRate = CalculateDailyRate(car.BasePricePerDay, car.Features.Select(f => f.ExtraPricePerDay));

        return new CarDetailDto(
            car.Id,
            car.CarModelId,
            car.BrandName,
            car.ModelName,
            car.ModelYear,
            car.Seats,
            car.ModelDescription,
            car.Vin,
            car.LicensePlate,
            car.Status.ToString(),
            car.BasePricePerDay,
            dailyRate,
            car.IsAvailable,
            car.Images,
            car.Features);
    }
}
