using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Application.DTOs.Admin;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.Application.Services;

public sealed class AdminFleetService(
    IAutoRentDbContextProvider dbProvider,
    IImageStorage imageStorage,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<AdminCarBrandDto>> ListBrandsAsync(CancellationToken ct = default)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);
        return await db.CarBrands.AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new AdminCarBrandDto(b.Id, b.Name, b.CarModels.Count))
            .ToListAsync(ct);
    }

    public async Task<AdminCarBrandDto> CreateBrandAsync(CreateCarBrandRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        var lower = name.ToLowerInvariant();

        await using var db = await dbProvider.CreateDbContextAsync(ct);
#pragma warning disable CA1304, CA1311, CA1862
        var exists = await db.CarBrands.AsNoTracking().AnyAsync(b => b.Name.ToLower() == lower, ct);
#pragma warning restore CA1304, CA1311, CA1862
        if (exists)
        {
            throw AppException.Conflict("admin.brand_exists", $"Brand '{name}' already exists.");
        }

        var brand = new CarBrand { Name = name };
        db.CarBrands.Add(brand);
        await db.SaveChangesAsync(ct);
        return new AdminCarBrandDto(brand.Id, brand.Name, 0);
    }

    public async Task<IReadOnlyList<AdminCarModelDto>> ListModelsAsync(string? search = null, CancellationToken ct = default)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var query = IncludeModelGraph(db.CarModels.AsNoTracking());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
#pragma warning disable CA1304, CA1311, CA1862
            query = query.Where(m =>
                m.Name.ToLower().Contains(term) ||
                m.CarBrand.Name.ToLower().Contains(term));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var models = await query
            .OrderBy(m => m.CarBrand.Name)
            .ThenBy(m => m.Name)
            .ThenByDescending(m => m.ModelYear)
            .ToListAsync(ct);

        return models.Select(MapModel).ToList();
    }

    public async Task<AdminCarModelDto> CreateModelAsync(UpsertCarModelRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        var featureInputs = NormalizeFeatureInputs(request.Features);

        await using var db = await dbProvider.CreateDbContextAsync(ct);
        var brandExists = await db.CarBrands.AsNoTracking().AnyAsync(b => b.Id == request.CarBrandId, ct);
        if (!brandExists)
        {
            throw AppException.NotFound("admin.brand_not_found", "Selected car brand does not exist.");
        }

        await ValidateFeatureDefinitionsExistAsync(db, featureInputs, ct);

        var model = new CarModel
        {
            CarBrandId = request.CarBrandId,
            Name = name,
            ModelYear = request.ModelYear,
            Seats = request.Seats,
            BasePricePerDay = decimal.Round(request.BasePricePerDay, 2, MidpointRounding.AwayFromZero),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsActive = request.IsActive,
        };

        foreach (var f in featureInputs)
        {
            model.CarFeatures.Add(new CarFeature
            {
                FeatureDefinitionId = f.FeatureDefinitionId,
                ExtraPricePerDay = decimal.Round(f.ExtraPricePerDay, 2, MidpointRounding.AwayFromZero),
            });
        }

        db.CarModels.Add(model);
        await db.SaveChangesAsync(ct);

        var created = await IncludeModelGraph(db.CarModels.AsNoTracking())
            .SingleAsync(m => m.Id == model.Id, ct);
        return MapModel(created);
    }

    public async Task<AdminCarModelDto> UpdateModelAsync(long modelId, UpsertCarModelRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        var featureInputs = request.Features is not null ? NormalizeFeatureInputs(request.Features) : null;

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var brandExists = await db.CarBrands.AsNoTracking().AnyAsync(b => b.Id == request.CarBrandId, ct);
        if (!brandExists)
        {
            throw AppException.NotFound("admin.brand_not_found", "Selected car brand does not exist.");
        }

        if (featureInputs is not null)
        {
            await ValidateFeatureDefinitionsExistAsync(db, featureInputs, ct);
        }

        await db.ExecuteInTransactionAsync(async innerCt =>
        {
            var model = await db.CarModels
                .Include(m => m.CarFeatures)
                .SingleOrDefaultAsync(m => m.Id == modelId, innerCt)
                ?? throw AppException.NotFound("car_model.not_found", "Car model not found.");

            model.CarBrandId = request.CarBrandId;
            model.Name = name;
            model.ModelYear = request.ModelYear;
            model.Seats = request.Seats;
            model.BasePricePerDay = decimal.Round(request.BasePricePerDay, 2, MidpointRounding.AwayFromZero);
            model.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            model.IsActive = request.IsActive;

            if (featureInputs is not null)
            {
                var desiredByDefId = featureInputs.ToDictionary(f => f.FeatureDefinitionId, f => f.ExtraPricePerDay);
                var existingByDefId = model.CarFeatures.ToDictionary(cf => cf.FeatureDefinitionId);

                var toRemove = model.CarFeatures
                    .Where(cf => !desiredByDefId.ContainsKey(cf.FeatureDefinitionId))
                    .ToList();

                if (toRemove.Count > 0)
                {
                    var removeIds = toRemove.Select(r => r.Id).ToList();
                    var inUse = await db.CarFeatureAssignments.AsNoTracking()
                        .AnyAsync(a => removeIds.Contains(a.CarFeatureId), innerCt);
                    if (inUse)
                    {
                        throw AppException.BusinessRule(
                            "admin.feature_in_use",
                            "Cannot remove a model feature that is currently assigned to one or more physical cars.");
                    }

                    db.CarFeatures.RemoveRange(toRemove);
                }

                foreach (var (defId, price) in desiredByDefId)
                {
                    var rounded = decimal.Round(price, 2, MidpointRounding.AwayFromZero);
                    if (existingByDefId.TryGetValue(defId, out var existing))
                    {
                        existing.ExtraPricePerDay = rounded;
                    }
                    else
                    {
                        model.CarFeatures.Add(new CarFeature
                        {
                            CarModelId = model.Id,
                            FeatureDefinitionId = defId,
                            ExtraPricePerDay = rounded,
                        });
                    }
                }
            }

            await db.SaveChangesAsync(innerCt);
        }, ct);

        var updated = await IncludeModelGraph(db.CarModels.AsNoTracking())
            .SingleAsync(m => m.Id == modelId, ct);
        return MapModel(updated);
    }

    public async Task<AdminCarModelDto> SetModelActiveAsync(long modelId, bool isActive, CancellationToken ct = default)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);
        var model = await db.CarModels.SingleOrDefaultAsync(m => m.Id == modelId, ct)
            ?? throw AppException.NotFound("car_model.not_found", "Car model not found.");

        model.IsActive = isActive;
        await db.SaveChangesAsync(ct);

        var updated = await IncludeModelGraph(db.CarModels.AsNoTracking())
            .SingleAsync(m => m.Id == modelId, ct);
        return MapModel(updated);
    }

    public async Task<AdminCarModelImageDto> UploadModelImageAsync(
        long modelId,
        Stream content,
        string contentType,
        bool setAsPrimary,
        CancellationToken ct = default)
    {
        await using (var checkDb = await dbProvider.CreateDbContextAsync(ct))
        {
            var exists = await checkDb.CarModels.AsNoTracking().AnyAsync(m => m.Id == modelId, ct);
            if (!exists)
            {
                throw AppException.NotFound("car_model.not_found", "Car model not found.");
            }
        }

        // Upload outside any SQL transaction (never hold DB locks across external HTTP storage calls).
        var stored = await imageStorage.UploadCarModelImageAsync(modelId, content, contentType, ct);

        try
        {
            await using var db = await dbProvider.CreateDbContextAsync(ct);
            return await db.ExecuteInTransactionAsync(async innerCt =>
            {
                var existing = await db.CarModelImages
                    .Where(img => img.CarModelId == modelId)
                    .OrderBy(img => img.SortOrder)
                    .ToListAsync(innerCt);

                var makePrimary = setAsPrimary || existing.Count == 0;
                if (makePrimary)
                {
                    var currentPrimaries = existing.Where(img => img.IsPrimary).ToList();
                    if (currentPrimaries.Count > 0)
                    {
                        foreach (var img in currentPrimaries)
                        {
                            img.IsPrimary = false;
                        }

                        // Persist clearing old primary first so UX_CarModelImages_CarModelId_Primary never conflicts.
                        await db.SaveChangesAsync(innerCt);
                    }
                }

                var nextSortOrder = existing.Count == 0 ? 0 : existing.Max(i => i.SortOrder) + 1;
                var created = new CarModelImage
                {
                    CarModelId = modelId,
                    ImageUrl = stored.Url,
                    SortOrder = nextSortOrder,
                    IsPrimary = makePrimary,
                };
                db.CarModelImages.Add(created);
                await db.SaveChangesAsync(innerCt);

                return new AdminCarModelImageDto(created.Id, created.ImageUrl, created.SortOrder, created.IsPrimary);
            }, ct);
        }
        catch
        {
            await imageStorage.DeleteAsync(stored.Url, CancellationToken.None);
            throw;
        }
    }

    public async Task<IReadOnlyList<AdminCarModelImageDto>> SetPrimaryImageAsync(
        long modelId,
        long imageId,
        CancellationToken ct = default)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);
        return await db.ExecuteInTransactionAsync(async innerCt =>
        {
            var images = await db.CarModelImages
                .Where(img => img.CarModelId == modelId)
                .OrderBy(img => img.SortOrder)
                .ThenBy(img => img.Id)
                .ToListAsync(innerCt);

            var target = images.SingleOrDefault(img => img.Id == imageId)
                ?? throw AppException.NotFound("admin.image_not_found", "Model image not found.");

            if (!target.IsPrimary)
            {
                foreach (var img in images.Where(i => i.IsPrimary))
                {
                    img.IsPrimary = false;
                }

                await db.SaveChangesAsync(innerCt);

                target.IsPrimary = true;
                await db.SaveChangesAsync(innerCt);
            }

            return (IReadOnlyList<AdminCarModelImageDto>)images
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.SortOrder)
                .Select(i => new AdminCarModelImageDto(i.Id, i.ImageUrl, i.SortOrder, i.IsPrimary))
                .ToList();
        }, ct);
    }

    public async Task DeleteModelImageAsync(long modelId, long imageId, CancellationToken ct = default)
    {
        string deletedUrl;
        await using (var db = await dbProvider.CreateDbContextAsync(ct))
        {
            deletedUrl = await db.ExecuteInTransactionAsync(async innerCt =>
            {
                var images = await db.CarModelImages
                    .Where(img => img.CarModelId == modelId)
                    .OrderBy(img => img.SortOrder)
                    .ThenBy(img => img.Id)
                    .ToListAsync(innerCt);

                var target = images.SingleOrDefault(img => img.Id == imageId)
                    ?? throw AppException.NotFound("admin.image_not_found", "Model image not found.");

                var wasPrimary = target.IsPrimary;
                var url = target.ImageUrl;
                db.CarModelImages.Remove(target);
                await db.SaveChangesAsync(innerCt);

                if (wasPrimary)
                {
                    var nextPrimary = images.FirstOrDefault(i => i.Id != imageId);
                    if (nextPrimary is not null)
                    {
                        nextPrimary.IsPrimary = true;
                        await db.SaveChangesAsync(innerCt);
                    }
                }

                return url;
            }, ct);
        }

        await imageStorage.DeleteAsync(deletedUrl, ct);
    }

    public async Task<IReadOnlyList<AdminCarDto>> ListCarsAsync(
        string? search = null,
        long? carModelId = null,
        CancellationToken ct = default)
    {
        var nowUtc = timeProvider.GetUtcNow();
        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var query = IncludeCarGraph(db.Cars.AsNoTracking());
        if (carModelId is { } modelFilter)
        {
            query = query.Where(c => c.CarModelId == modelFilter);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
#pragma warning disable CA1304, CA1311, CA1862
            query = query.Where(c =>
                c.LicensePlate.ToLower().Contains(term) ||
                c.Vin.ToLower().Contains(term) ||
                c.CarModel.Name.ToLower().Contains(term) ||
                c.CarModel.CarBrand.Name.ToLower().Contains(term));
#pragma warning restore CA1304, CA1311, CA1862
        }

        var cars = await query
            .OrderBy(c => c.CarModel.CarBrand.Name)
            .ThenBy(c => c.CarModel.Name)
            .ThenBy(c => c.LicensePlate)
            .ToListAsync(ct);

        return cars.Select(c => MapCar(c, nowUtc)).ToList();
    }

    public async Task<AdminCarDto> CreateCarAsync(CreateCarRequest request, CancellationToken ct = default)
    {
        var status = ParseCarStatus(request.Status);
        var vin = request.Vin.Trim().ToUpperInvariant();
        var plate = request.LicensePlate.Trim().ToUpperInvariant();
        var featureIds = (request.CarFeatureIds ?? []).Distinct().ToList();

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        var modelExists = await db.CarModels.AsNoTracking().AnyAsync(m => m.Id == request.CarModelId, ct);
        if (!modelExists)
        {
            throw AppException.NotFound("car_model.not_found", "Selected car model does not exist.");
        }

        await EnsureUniqueVinAndPlateAsync(db, vin, plate, excludeCarId: null, ct);
        await ValidateCarFeaturesForModelAsync(db, request.CarModelId, featureIds, ct);

        var car = new Car
        {
            CarModelId = request.CarModelId,
            Vin = vin,
            LicensePlate = plate,
            Status = status,
            IsActive = status != CarStatus.Retired,
        };

        foreach (var cfId in featureIds)
        {
            car.FeatureAssignments.Add(new CarFeatureAssignment { CarFeatureId = cfId });
        }

        db.Cars.Add(car);
        await db.SaveChangesAsync(ct);

        var created = await IncludeCarGraph(db.Cars.AsNoTracking()).SingleAsync(c => c.Id == car.Id, ct);
        return MapCar(created, timeProvider.GetUtcNow());
    }

    public async Task<AdminCarDto> UpdateCarAsync(long carId, UpdateCarRequest request, CancellationToken ct = default)
    {
        var status = ParseCarStatus(request.Status);
        var vin = request.Vin.Trim().ToUpperInvariant();
        var plate = request.LicensePlate.Trim().ToUpperInvariant();
        var featureIds = request.CarFeatureIds?.Distinct().ToList();

        await using var db = await dbProvider.CreateDbContextAsync(ct);

        await db.ExecuteInTransactionAsync(async innerCt =>
        {
            var car = await db.Cars
                .Include(c => c.FeatureAssignments)
                .SingleOrDefaultAsync(c => c.Id == carId, innerCt)
                ?? throw AppException.NotFound("car.not_found", "Car not found.");

            await EnsureUniqueVinAndPlateAsync(db, vin, plate, excludeCarId: carId, innerCt);
            if (featureIds is not null)
            {
                await ValidateCarFeaturesForModelAsync(db, car.CarModelId, featureIds, innerCt);
            }

            car.Vin = vin;
            car.LicensePlate = plate;
            car.Status = status;
            car.IsActive = status != CarStatus.Retired && request.IsActive;

            if (featureIds is not null)
            {
                db.CarFeatureAssignments.RemoveRange(car.FeatureAssignments);
                car.FeatureAssignments.Clear();
                foreach (var cfId in featureIds)
                {
                    car.FeatureAssignments.Add(new CarFeatureAssignment
                    {
                        CarId = car.Id,
                        CarFeatureId = cfId,
                    });
                }
            }

            await db.SaveChangesAsync(innerCt);
        }, ct);

        var updated = await IncludeCarGraph(db.Cars.AsNoTracking()).SingleAsync(c => c.Id == carId, ct);
        return MapCar(updated, timeProvider.GetUtcNow());
    }

    public async Task<AdminCarDto> UpdateCarStatusAsync(
        long carId,
        UpdateCarStatusRequest request,
        CancellationToken ct = default)
    {
        var status = ParseCarStatus(request.Status);

        await using var db = await dbProvider.CreateDbContextAsync(ct);
        var car = await db.Cars.SingleOrDefaultAsync(c => c.Id == carId, ct)
            ?? throw AppException.NotFound("car.not_found", "Car not found.");

        car.Status = status;
        car.IsActive = status != CarStatus.Retired;
        await db.SaveChangesAsync(ct);

        var updated = await IncludeCarGraph(db.Cars.AsNoTracking()).SingleAsync(c => c.Id == carId, ct);
        return MapCar(updated, timeProvider.GetUtcNow());
    }

    public async Task<IReadOnlyList<AdminMaintenanceBlockDto>> ListMaintenanceBlocksAsync(
        long carId,
        CancellationToken ct = default)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);
        var exists = await db.Cars.AsNoTracking().AnyAsync(c => c.Id == carId, ct);
        if (!exists)
        {
            throw AppException.NotFound("car.not_found", "Car not found.");
        }

        return await db.MaintenanceBlocks.AsNoTracking()
            .Where(m => m.CarId == carId)
            .OrderByDescending(m => m.StartDate)
            .Select(m => new AdminMaintenanceBlockDto(m.Id, m.CarId, m.StartDate, m.EndDate, m.Reason))
            .ToListAsync(ct);
    }

    public async Task<AdminMaintenanceBlockDto> CreateMaintenanceBlockAsync(
        long carId,
        CreateMaintenanceBlockRequest request,
        CancellationToken ct = default)
    {
        var startUtc = request.StartDate.ToUniversalTime();
        var endUtc = request.EndDate.ToUniversalTime();
        if (startUtc >= endUtc)
        {
            throw AppException.Validation("dates.invalid_range", "Maintenance end date must be after start date.");
        }

        await using var db = await dbProvider.CreateDbContextAsync(ct);
        var exists = await db.Cars.AsNoTracking().AnyAsync(c => c.Id == carId, ct);
        if (!exists)
        {
            throw AppException.NotFound("car.not_found", "Car not found.");
        }

        var overlapsConfirmedRental = await db.Reservations.AsNoTracking()
            .AnyAsync(r =>
                r.CarId == carId &&
                (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Active) &&
                r.StartDate < endUtc &&
                r.EndDate > startUtc, ct);

        if (overlapsConfirmedRental)
        {
            throw AppException.Conflict(
                "admin.maintenance_overlaps_reservation",
                "Cannot schedule maintenance during dates that overlap an existing confirmed or active reservation.");
        }

        var block = new MaintenanceBlock
        {
            CarId = carId,
            StartDate = startUtc,
            EndDate = endUtc,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
        };
        db.MaintenanceBlocks.Add(block);
        await db.SaveChangesAsync(ct);

        return new AdminMaintenanceBlockDto(block.Id, block.CarId, block.StartDate, block.EndDate, block.Reason);
    }

    public async Task DeleteMaintenanceBlockAsync(long carId, long blockId, CancellationToken ct = default)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);
        var block = await db.MaintenanceBlocks
            .SingleOrDefaultAsync(m => m.Id == blockId && m.CarId == carId, ct)
            ?? throw AppException.NotFound("admin.maintenance_not_found", "Maintenance block not found.");

        db.MaintenanceBlocks.Remove(block);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AdminExtraOptionDto>> ListExtraOptionsAsync(CancellationToken ct = default)
    {
        await using var db = await dbProvider.CreateDbContextAsync(ct);
        return await db.ExtraOptions.AsNoTracking()
            .OrderBy(e => e.Name)
            .Select(e => new AdminExtraOptionDto(e.Id, e.Name, e.Price, e.PricingType.ToString(), e.IsActive))
            .ToListAsync(ct);
    }

    public async Task<AdminExtraOptionDto> CreateExtraOptionAsync(
        UpsertExtraOptionRequest request,
        CancellationToken ct = default)
    {
        var pricingType = ParsePricingType(request.PricingType);
        var name = request.Name.Trim();

        await using var db = await dbProvider.CreateDbContextAsync(ct);
        var extra = new ExtraOption
        {
            Name = name,
            Price = decimal.Round(request.Price, 2, MidpointRounding.AwayFromZero),
            PricingType = pricingType,
            IsActive = request.IsActive,
        };
        db.ExtraOptions.Add(extra);
        await db.SaveChangesAsync(ct);

        return new AdminExtraOptionDto(extra.Id, extra.Name, extra.Price, extra.PricingType.ToString(), extra.IsActive);
    }

    public async Task<AdminExtraOptionDto> UpdateExtraOptionAsync(
        long id,
        UpsertExtraOptionRequest request,
        CancellationToken ct = default)
    {
        var pricingType = ParsePricingType(request.PricingType);
        var name = request.Name.Trim();

        await using var db = await dbProvider.CreateDbContextAsync(ct);
        var extra = await db.ExtraOptions.SingleOrDefaultAsync(e => e.Id == id, ct)
            ?? throw AppException.NotFound("admin.extra_not_found", "Extra option not found.");

        extra.Name = name;
        extra.Price = decimal.Round(request.Price, 2, MidpointRounding.AwayFromZero);
        extra.PricingType = pricingType;
        extra.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);

        return new AdminExtraOptionDto(extra.Id, extra.Name, extra.Price, extra.PricingType.ToString(), extra.IsActive);
    }

    private static IReadOnlyList<ModelFeaturePriceInput> NormalizeFeatureInputs(IReadOnlyList<ModelFeaturePriceInput>? inputs)
    {
        if (inputs is null || inputs.Count == 0)
        {
            return [];
        }

        var seen = new HashSet<long>();
        foreach (var input in inputs)
        {
            if (!seen.Add(input.FeatureDefinitionId))
            {
                throw AppException.Validation(
                    "admin.duplicate_model_feature",
                    "Duplicate featureDefinitionId in model features list.");
            }
        }

        return inputs;
    }

    private static async Task ValidateFeatureDefinitionsExistAsync(
        IAutoRentDbContext db,
        IReadOnlyList<ModelFeaturePriceInput> inputs,
        CancellationToken ct)
    {
        if (inputs.Count == 0)
        {
            return;
        }

        var ids = inputs.Select(i => i.FeatureDefinitionId).ToList();
        var count = await db.FeatureDefinitions.AsNoTracking().CountAsync(d => ids.Contains(d.Id), ct);
        if (count != ids.Count)
        {
            throw AppException.Validation(
                "admin.unknown_feature_definition",
                "One or more selected feature definitions do not exist.");
        }
    }

    private static async Task EnsureUniqueVinAndPlateAsync(
        IAutoRentDbContext db,
        string vin,
        string plate,
        long? excludeCarId,
        CancellationToken ct)
    {
        var vinTaken = await db.Cars.AsNoTracking()
            .AnyAsync(c => c.Vin == vin && (excludeCarId == null || c.Id != excludeCarId.Value), ct);
        if (vinTaken)
        {
            throw AppException.Conflict("admin.vin_exists", $"A car with VIN '{vin}' already exists.");
        }

        var plateTaken = await db.Cars.AsNoTracking()
            .AnyAsync(c => c.LicensePlate == plate && (excludeCarId == null || c.Id != excludeCarId.Value), ct);
        if (plateTaken)
        {
            throw AppException.Conflict("admin.plate_exists", $"A car with license plate '{plate}' already exists.");
        }
    }

    private static async Task ValidateCarFeaturesForModelAsync(
        IAutoRentDbContext db,
        long carModelId,
        List<long> carFeatureIds,
        CancellationToken ct)
    {
        if (carFeatureIds.Count == 0)
        {
            return;
        }

        var features = await db.CarFeatures.AsNoTracking()
            .Include(cf => cf.FeatureDefinition)
            .Where(cf => carFeatureIds.Contains(cf.Id) && cf.CarModelId == carModelId)
            .ToListAsync(ct);

        if (features.Count != carFeatureIds.Count)
        {
            throw AppException.Validation(
                "admin.invalid_car_feature",
                "All assigned car features must belong to the car's model.");
        }

        var exclusiveViolation = features
            .Where(f => f.FeatureDefinition.UniquePerCar)
            .GroupBy(f => f.FeatureDefinition.FeatureGroup)
            .FirstOrDefault(g => g.Count() > 1);

        if (exclusiveViolation is not null)
        {
            throw AppException.Validation(
                "admin.exclusive_feature_conflict",
                $"A car can have at most one '{exclusiveViolation.Key}' feature.");
        }
    }

    private static CarStatus ParseCarStatus(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) ||
            !Enum.TryParse<CarStatus>(raw.Trim(), ignoreCase: true, out var status))
        {
            throw AppException.Validation(
                "admin.invalid_car_status",
                "Car status must be Available, InMaintenance, or Retired.");
        }

        return status;
    }

    private static PricingType ParsePricingType(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) ||
            !Enum.TryParse<PricingType>(raw.Trim(), ignoreCase: true, out var pricingType))
        {
            throw AppException.Validation(
                "admin.invalid_pricing_type",
                "Pricing type must be Fixed or PerDay.");
        }

        return pricingType;
    }

    private static IQueryable<CarModel> IncludeModelGraph(IQueryable<CarModel> query) =>
        query
            .Include(m => m.CarBrand)
            .Include(m => m.Images)
            .Include(m => m.Cars)
            .Include(m => m.CarFeatures)
                .ThenInclude(cf => cf.FeatureDefinition);

    private static IQueryable<Car> IncludeCarGraph(IQueryable<Car> query) =>
        query
            .Include(c => c.CarModel)
                .ThenInclude(m => m.CarBrand)
            .Include(c => c.FeatureAssignments)
                .ThenInclude(a => a.CarFeature)
                    .ThenInclude(cf => cf.FeatureDefinition)
            .Include(c => c.MaintenanceBlocks);

    private static AdminCarModelDto MapModel(CarModel m) =>
        new(
            m.Id,
            m.CarBrandId,
            m.CarBrand.Name,
            m.Name,
            m.ModelYear,
            m.Seats,
            m.BasePricePerDay,
            m.Description,
            m.IsActive,
            m.Cars.Count,
            m.Images
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.SortOrder)
                .ThenBy(i => i.Id)
                .Select(i => new AdminCarModelImageDto(i.Id, i.ImageUrl, i.SortOrder, i.IsPrimary))
                .ToList(),
            m.CarFeatures
                .OrderBy(cf => cf.FeatureDefinition.FeatureGroup)
                .ThenBy(cf => cf.FeatureDefinition.Name)
                .Select(cf => new AdminCarModelFeatureDto(
                    cf.Id,
                    cf.FeatureDefinitionId,
                    cf.FeatureDefinition.Name,
                    cf.FeatureDefinition.FeatureGroup.ToString(),
                    cf.FeatureDefinition.UniquePerCar,
                    cf.ExtraPricePerDay))
                .ToList());

    private static AdminCarDto MapCar(Car c, DateTimeOffset nowUtc)
    {
        var features = c.FeatureAssignments
            .OrderBy(a => a.CarFeature.FeatureDefinition.FeatureGroup)
            .ThenBy(a => a.CarFeature.FeatureDefinition.Name)
            .Select(a => new AdminCarFeatureDto(
                a.CarFeatureId,
                a.CarFeature.FeatureDefinitionId,
                a.CarFeature.FeatureDefinition.Name,
                a.CarFeature.FeatureDefinition.FeatureGroup.ToString(),
                a.CarFeature.ExtraPricePerDay))
            .ToList();

        var dailyRate = PricingService.CalculateCarDailyRate(
            c.CarModel.BasePricePerDay,
            features.Select(f => f.ExtraPricePerDay));

        var upcomingMaintenance = c.MaintenanceBlocks.Count(b => b.EndDate > nowUtc);

        return new AdminCarDto(
            c.Id,
            c.CarModelId,
            c.CarModel.CarBrand.Name,
            c.CarModel.Name,
            c.CarModel.ModelYear,
            c.Vin,
            c.LicensePlate,
            c.Status.ToString(),
            c.IsActive,
            dailyRate,
            features,
            upcomingMaintenance);
    }
}
