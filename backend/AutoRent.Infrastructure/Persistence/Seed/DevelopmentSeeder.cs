using AutoRent.Application.Services;
using AutoRent.Domain.Entities;
using AutoRent.Domain.Enums;
using AutoRent.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace AutoRent.Infrastructure.Persistence.Seed;

/// <summary>
/// Deterministic, idempotent development seed: each section only runs when its table is empty.
/// Contains fictional data only; account passwords come from <see cref="SeedOptions"/>. Never enabled outside Development/tests.
/// </summary>
internal static class DevelopmentSeeder
{
    private static readonly string[] BrandNames = ["Dacia", "Renault", "Volkswagen", "Skoda", "Toyota", "Ford"];

    public static async Task SeedAsync(DbContext db, SeedOptions options, CancellationToken ct)
    {
        await SeedUsersAsync(db, options, ct);
        await SeedCatalogAsync(db, options, ct);
        await SeedExtraOptionsAsync(db, ct);
        await SeedPickupLocationsAsync(db, ct);
        await SeedDemoActivityAsync(db, ct);
    }

    private static async Task SeedUsersAsync(DbContext db, SeedOptions options, CancellationToken ct)
    {
        if (await db.Set<User>().AnyAsync(ct))
        {
            return;
        }

        var hasher = new BcryptPasswordHasher();
        var adminHash = hasher.Hash(options.AdminPassword);
        var userHash = hasher.Hash(options.UserPassword);

        db.Set<User>().AddRange(
            new User
            {
                Email = SeedOptions.AdminEmail, PasswordHash = adminHash, FullName = "AutoRent Admin",
                Phone = "+40 700 000 001", IsAdmin = true, IsAccountActive = true,
                AddressLine = "Str. Unirii 1", City = "Craiova", County = "Dolj", PostalCode = "200585", Country = "Romania",
            },
            new User
            {
                Email = "ana.popescu@autorent.local", PasswordHash = userHash, FullName = "Ana Popescu",
                Phone = "+40 744 100 002", IsAccountActive = true,
                AddressLine = "Calea Bucuresti 10", City = "Craiova", County = "Dolj", PostalCode = "200515", Country = "Romania",
            },
            new User
            {
                Email = "mihai.ionescu@autorent.local", PasswordHash = userHash, FullName = "Mihai Ionescu",
                Phone = "+40 744 100 003", IsAccountActive = true,
                AddressLine = "Str. Alexandru Ioan Cuza 24", City = "Craiova", County = "Dolj", PostalCode = "200585", Country = "Romania",
            },
            new User
            {
                Email = "ioana.dumitru@autorent.local", PasswordHash = userHash, FullName = "Ioana Dumitru",
                Phone = "+40 744 100 004", IsAccountActive = true,
                AddressLine = "Bd. Carol I 48", City = "Craiova", County = "Dolj", PostalCode = "200452", Country = "Romania",
            },
            new User
            {
                Email = "andrei.stanciu@autorent.local", PasswordHash = userHash, FullName = "Andrei Stanciu",
                Phone = "+40 744 100 005", IsAccountActive = true,
                AddressLine = "Str. Brazda lui Novac 62", City = "Craiova", County = "Dolj", PostalCode = "200690", Country = "Romania",
            },
            new User
            {
                Email = "elena.marinescu@autorent.local", PasswordHash = userHash, FullName = "Elena Marinescu",
                Phone = "+40 744 100 006", IsAccountActive = true,
                AddressLine = "Bd. Dacia 118", City = "Craiova", County = "Dolj", PostalCode = "200612", Country = "Romania",
            },
            new User
            {
                Email = "vlad.georgescu@autorent.local", PasswordHash = userHash, FullName = "Vlad Georgescu",
                Phone = "+40 744 100 007", IsAccountActive = true,
                AddressLine = "Str. Craiovei 15", City = "Slatina", County = "Olt", PostalCode = "230037", Country = "Romania",
            },
            new User
            {
                Email = "raluca.stan@autorent.local", PasswordHash = userHash, FullName = "Raluca Stan",
                Phone = "+40 744 100 008", IsAccountActive = true,
                AddressLine = "Str. Victoriei 9", City = "Targu Jiu", County = "Gorj", PostalCode = "210105", Country = "Romania",
            },
            new User
            {
                Email = "cristian.vasile@autorent.local", PasswordHash = userHash, FullName = "Cristian Vasile",
                Phone = "+40 744 100 009", IsAccountActive = true,
                AddressLine = "Str. Nanterre 31", City = "Craiova", County = "Dolj", PostalCode = "200718", Country = "Romania",
            },
            new User
            {
                Email = "diana.radu@autorent.local", PasswordHash = userHash, FullName = "Diana Radu",
                Phone = "+40 744 100 010", IsAccountActive = true,
                AddressLine = "Str. Libertatii 19", City = "Craiova", County = "Dolj", PostalCode = "200419", Country = "Romania",
            },
            new User
            {
                Email = "bogdan.ilinca@autorent.local", PasswordHash = userHash, FullName = "Bogdan Ilinca",
                Phone = "+40 744 100 011", IsAccountActive = true,
                AddressLine = "Bd. Oltenia 33", City = "Craiova", County = "Dolj", PostalCode = "200668", Country = "Romania",
            },
            new User
            {
                Email = "cont.suspendat@autorent.local", PasswordHash = userHash, FullName = "Sorin Nistor (Suspended)",
                Phone = "+40 744 100 099", IsAccountActive = false,
                AddressLine = "Str. Dezrobirii 4", City = "Craiova", County = "Dolj", PostalCode = "200520", Country = "Romania",
            });

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedCatalogAsync(DbContext db, SeedOptions options, CancellationToken ct)
    {
        if (await db.Set<CarBrand>().AnyAsync(ct))
        {
            return;
        }

        var definitions = new Dictionary<string, FeatureDefinition>();
        void Define(FeatureGroup group, bool uniquePerCar, params string[] names)
        {
            foreach (var name in names)
            {
                definitions[name] = new FeatureDefinition { Name = name, FeatureGroup = group, UniquePerCar = uniquePerCar };
            }
        }

        // Brand-accurate global engine definitions (Engine/Transmission exclusive per car; Comfort/Assistance multi-select).
        Define(FeatureGroup.Engine, true,
            // Dacia & Renault
            "1.0 TCe 90 HP", "1.0 ECO-G 100 HP", "1.2 TCe 130 HP", "1.3 TCe 140 HP", "1.5 dCi 115 HP", "1.6 E-Tech Hybrid 145 HP",
            // Volkswagen & Skoda
            "1.0 TSI 115 HP", "1.5 TSI 150 HP", "2.0 TDI 150 HP", "2.0 TSI 204 HP",
            // Toyota
            "1.5 Hybrid 116 HP", "1.8 Hybrid 140 HP", "2.0 Hybrid 196 HP", "2.5 Hybrid 218 HP",
            // Ford
            "1.0 EcoBoost 125 HP", "1.5 EcoBoost 150 HP", "2.0 EcoBlue 150 HP");
        Define(FeatureGroup.Transmission, true, "Manual", "Automatic");
        Define(FeatureGroup.Comfort, false, "Heated seats", "Navigation", "Panoramic roof");
        Define(FeatureGroup.Assistance, false, "Parking sensors", "Rear camera", "Adaptive cruise control");
        db.Set<FeatureDefinition>().AddRange(definitions.Values);

        var brands = BrandNames.ToDictionary(n => n, n => new CarBrand { Name = n });
        db.Set<CarBrand>().AddRange(brands.Values);

        var plateNumber = 0;
        var cdnBase = options.SeedImageBaseUrl?.TrimEnd('/');

        foreach (var spec in CatalogSeedData.Models)
        {
            var model = new CarModel
            {
                CarBrand = brands[spec.Brand],
                Name = spec.Name,
                ModelYear = spec.Year,
                Seats = spec.Seats,
                BasePricePerDay = spec.BasePricePerDay,
                Description = spec.Description,
                IsActive = true,
            };
            db.Set<CarModel>().Add(model);

            // Use Supabase Storage HD photos when configured; deterministic local SVG/PNG fallback offline & in CI/tests.
            IReadOnlyList<string> imageUrls = cdnBase is not null
                ? [$"{cdnBase}/{spec.Slug}-1.jpg?v=2", $"{cdnBase}/{spec.Slug}-2.jpg?v=2"]
                : spec.LocalImages;

            db.Set<CarModelImage>().AddRange(imageUrls.Select((url, idx) => new CarModelImage
            {
                CarModel = model,
                ImageUrl = url,
                SortOrder = idx,
                IsPrimary = idx == 0,
            }));

            var features = spec.FeaturePrices.ToDictionary(
                p => p.Key,
                p => new CarFeature { CarModel = model, FeatureDefinition = definitions[p.Key], ExtraPricePerDay = p.Value });
            db.Set<CarFeature>().AddRange(features.Values);

            var serial = 0;
            foreach (var installed in spec.Cars)
            {
                serial++;
                plateNumber++;
                var car = new Car
                {
                    CarModel = model,
                    Vin = $"{spec.Wmi}{spec.VinCode}{serial:D6}",
                    LicensePlate = $"DJ-{plateNumber:D2}-ARC",
                    Status = CarStatus.Available,
                    IsActive = true,
                };
                db.Set<Car>().Add(car);
                db.Set<CarFeatureAssignment>().AddRange(
                    installed.Select(name => new CarFeatureAssignment { Car = car, CarFeature = features[name] }));
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedExtraOptionsAsync(DbContext db, CancellationToken ct)
    {
        if (await db.Set<ExtraOption>().AnyAsync(ct))
        {
            return;
        }

        db.Set<ExtraOption>().AddRange(
            new ExtraOption { Name = "Child seat", Price = 15m, PricingType = PricingType.PerDay },
            new ExtraOption { Name = "Booster seat", Price = 10m, PricingType = PricingType.PerDay },
            new ExtraOption { Name = "Roof box", Price = 25m, PricingType = PricingType.PerDay },
            new ExtraOption { Name = "Bike/ski rack", Price = 20m, PricingType = PricingType.PerDay },
            new ExtraOption { Name = "Extended insurance", Price = 35m, PricingType = PricingType.PerDay },
            new ExtraOption { Name = "Additional driver", Price = 50m, PricingType = PricingType.Fixed },
            new ExtraOption { Name = "Prepaid full tank", Price = 300m, PricingType = PricingType.Fixed });

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedPickupLocationsAsync(DbContext db, CancellationToken ct)
    {
        if (await db.Set<PickupLocation>().AnyAsync(ct))
        {
            return;
        }

        db.Set<PickupLocation>().AddRange(
            new PickupLocation { Name = "AutoRent office", Address = "Str. Unirii 1, Craiova", Fee = 0m },
            new PickupLocation { Name = "Craiova International Airport", Address = "Calea Bucuresti 325, Craiova", Fee = 50m },
            new PickupLocation { Name = "Delivery in Craiova", Address = "Any address within Craiova city limits", Fee = 80m });

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Seeds realistic historical rentals, active counter rentals, confirmed upcoming overlap showcases,
    /// unpaid/cancelled orders, and maintenance blocks anchored relative to UTC today.
    /// Deliberately avoids blocking Dacia Logan units so integration test date ranges never collide.
    /// </summary>
    private static async Task SeedDemoActivityAsync(DbContext db, CancellationToken ct)
    {
        if (await db.Set<Order>().AnyAsync(ct) || await db.Set<MaintenanceBlock>().AnyAsync(ct))
        {
            return;
        }

        var users = await db.Set<User>().ToDictionaryAsync(u => u.Email, ct);
        var pickups = await db.Set<PickupLocation>().ToDictionaryAsync(p => p.Name, ct);
        var extras = await db.Set<ExtraOption>().ToDictionaryAsync(e => e.Name, ct);
        var cars = await db.Set<Car>()
            .Include(c => c.CarModel)
                .ThenInclude(m => m.CarBrand)
            .Include(c => c.FeatureAssignments)
                .ThenInclude(a => a.CarFeature)
                    .ThenInclude(cf => cf.FeatureDefinition)
            .OrderBy(c => c.Id)
            .ToListAsync(ct);

        Car PickCar(string modelName, int unitIndex) =>
            cars.Where(c => c.CarModel.Name == modelName).ElementAt(unitIndex);

        var today = new DateTimeOffset(DateTimeOffset.UtcNow.Date, TimeSpan.Zero);
        var orderSeq = 1001;

        void AddDemoOrder(
            string customerEmail,
            string pickupName,
            Car car,
            DateTimeOffset startUtc,
            DateTimeOffset endUtc,
            DateTimeOffset createdAtUtc,
            OrderStatus orderStatus,
            PaymentStatus paymentStatus,
            ReservationStatus? reservationStatus,
            string[]? extraNames = null)
        {
            var customer = users[customerEmail];
            var pickup = pickups[pickupName];
            var days = PricingService.CalculateRentalDays(startUtc, endUtc);
            var selectedExtras = (extraNames ?? []).Select(n => extras[n]).ToList();

            var dailyRate = PricingService.CalculateCarDailyRate(
                car.CarModel.BasePricePerDay,
                car.FeatureAssignments.Select(a => a.CarFeature.ExtraPricePerDay));
            var lineTotal = PricingService.CalculateLineTotal(
                dailyRate,
                days,
                selectedExtras.Select(e => (e.Price, e.PricingType)));
            var totalAmount = decimal.Round(lineTotal + pickup.Fee, 2, MidpointRounding.AwayFromZero);

            var seq = orderSeq++;
            var orderNumber = $"AR-{today.Year}-{seq:D6}";
            var billing = $"{customer.FullName}\n{customer.AddressLine ?? "Str. Unirii 1"}\n{customer.PostalCode ?? "200585"} {customer.City ?? "Craiova"}, {customer.County ?? "Dolj"}, {customer.Country ?? "Romania"}";

            var order = new Order
            {
                UserId = customer.Id,
                PickupLocationId = pickup.Id,
                OrderNumber = orderNumber,
                CreatedAt = createdAtUtc,
                Status = orderStatus,
                PaymentStatus = paymentStatus,
                Subtotal = lineTotal,
                PickupFeeSnapshot = pickup.Fee,
                TotalAmount = totalAmount,
                Currency = "RON",
                BillingAddressSnapshot = billing,
            };

            var item = new OrderItem
            {
                Order = order,
                CarId = car.Id,
                CarDescriptionSnapshot = $"{car.CarModel.CarBrand.Name} {car.CarModel.Name} {car.CarModel.ModelYear} ({car.LicensePlate})",
                BasePriceSnapshot = car.CarModel.BasePricePerDay,
                StartDate = startUtc,
                EndDate = endUtc,
                LineTotal = lineTotal,
            };

            foreach (var assignment in car.FeatureAssignments)
            {
                item.Features.Add(new OrderItemFeature
                {
                    OrderItem = item,
                    CarFeatureId = assignment.CarFeatureId,
                    NameSnapshot = assignment.CarFeature.FeatureDefinition.Name,
                    PricePerDaySnapshot = assignment.CarFeature.ExtraPricePerDay,
                });
            }

            foreach (var extra in selectedExtras)
            {
                item.ExtraOptions.Add(new OrderItemExtraOption
                {
                    OrderItem = item,
                    ExtraOptionId = extra.Id,
                    NameSnapshot = extra.Name,
                    PriceSnapshot = extra.Price,
                    PricingTypeSnapshot = extra.PricingType,
                });
            }

            order.Items.Add(item);
            db.Set<Order>().Add(order);

            if (paymentStatus == PaymentStatus.Paid)
            {
                db.Set<Payment>().Add(new Payment
                {
                    Order = order,
                    Provider = "Stripe",
                    StripeSessionId = $"cs_test_seed_{seq}",
                    StripePaymentIntentId = $"pi_test_seed_{seq}",
                    Amount = totalAmount,
                    Status = PaymentAttemptStatus.Succeeded,
                    ConfirmedAt = createdAtUtc.AddMinutes(3),
                });
            }

            if (reservationStatus is { } resStatus)
            {
                db.Set<Reservation>().Add(new Reservation
                {
                    OrderItem = item,
                    CarId = car.Id,
                    BookingReference = $"BK-SD{seq:D6}",
                    CreatedAt = createdAtUtc,
                    ExpiresAt = resStatus == ReservationStatus.PendingPayment ? createdAtUtc.AddMinutes(15) : null,
                    StartDate = startUtc,
                    EndDate = endUtc,
                    Status = resStatus,
                });
            }
        }

        // 1. Historical completed rentals (populate 8-week Admin Dashboard revenue chart + Top Models)
        AddDemoOrder("ana.popescu@autorent.local", "AutoRent office", PickCar("Duster", 0),
            today.AddDays(-38).AddHours(10), today.AddDays(-34).AddHours(10), today.AddDays(-40),
            OrderStatus.Delivered, PaymentStatus.Paid, ReservationStatus.Completed, ["Extended insurance", "Roof box"]);

        AddDemoOrder("mihai.ionescu@autorent.local", "Craiova International Airport", PickCar("Golf 8", 0),
            today.AddDays(-30).AddHours(9), today.AddDays(-26).AddHours(18), today.AddDays(-32),
            OrderStatus.Delivered, PaymentStatus.Paid, ReservationStatus.Completed, ["Additional driver"]);

        AddDemoOrder("ioana.dumitru@autorent.local", "AutoRent office", PickCar("Octavia Sedan", 0),
            today.AddDays(-22).AddHours(8), today.AddDays(-17).AddHours(18), today.AddDays(-25),
            OrderStatus.Delivered, PaymentStatus.Paid, ReservationStatus.Completed, ["Child seat", "Extended insurance"]);

        AddDemoOrder("vlad.georgescu@autorent.local", "Craiova International Airport", PickCar("Corolla Sedan", 1),
            today.AddDays(-16).AddHours(10), today.AddDays(-12).AddHours(10), today.AddDays(-18),
            OrderStatus.Delivered, PaymentStatus.Paid, ReservationStatus.Completed, ["Prepaid full tank"]);

        AddDemoOrder("elena.marinescu@autorent.local", "Delivery in Craiova", PickCar("Puma", 0),
            today.AddDays(-11).AddHours(9), today.AddDays(-8).AddHours(17), today.AddDays(-13),
            OrderStatus.Delivered, PaymentStatus.Paid, ReservationStatus.Completed, ["Booster seat"]);

        AddDemoOrder("cristian.vasile@autorent.local", "AutoRent office", PickCar("Clio", 1),
            today.AddDays(-7).AddHours(10), today.AddDays(-4).AddHours(14), today.AddDays(-9),
            OrderStatus.Delivered, PaymentStatus.Paid, ReservationStatus.Completed);

        // 2. Active on-the-road rentals (Admin Dashboard "On the road now" + upcoming Returns)
        AddDemoOrder("raluca.stan@autorent.local", "AutoRent office", PickCar("Duster", 0),
            today.AddDays(-2).AddHours(9), today.AddDays(3).AddHours(18), today.AddDays(-5),
            OrderStatus.Shipped, PaymentStatus.Paid, ReservationStatus.Active, ["Extended insurance"]);

        AddDemoOrder("diana.radu@autorent.local", "Craiova International Airport", PickCar("Corolla Sedan", 0),
            today.AddDays(-1).AddHours(10), today.AddDays(2).AddHours(16), today.AddDays(-4),
            OrderStatus.Shipped, PaymentStatus.Paid, ReservationStatus.Active, ["Additional driver"]);

        // 3. Confirmed upcoming rentals — TEMPORAL OVERLAP SHOWCASES!
        //    Skoda Octavia Sedan #1 booked today+1..today+6 (units #2 and #3 remain available!)
        AddDemoOrder("bogdan.ilinca@autorent.local", "AutoRent office", PickCar("Octavia Sedan", 0),
            today.AddDays(1).AddHours(10), today.AddDays(6).AddHours(10), today.AddDays(-1),
            OrderStatus.Paid, PaymentStatus.Paid, ReservationStatus.Confirmed, ["Extended insurance"]);

        //    VW Golf 8 #1 booked today+2..today+5 (while #2 has maintenance today+3..today+6 and #3 is free!)
        AddDemoOrder("ioana.dumitru@autorent.local", "Craiova International Airport", PickCar("Golf 8", 0),
            today.AddDays(2).AddHours(9), today.AddDays(5).AddHours(18), today.AddDays(-1),
            OrderStatus.Paid, PaymentStatus.Paid, ReservationStatus.Confirmed, ["Child seat"]);

        //    Renault Clio #1 booked today+1..today+4 (units #2 and #3 remain free!)
        AddDemoOrder("elena.marinescu@autorent.local", "AutoRent office", PickCar("Clio", 0),
            today.AddDays(1).AddHours(12), today.AddDays(4).AddHours(12), today.AddHours(-6),
            OrderStatus.Paid, PaymentStatus.Paid, ReservationStatus.Confirmed);

        // 4. Unpaid (New) & Cancelled orders for full lifecycle showcase
        AddDemoOrder("ana.popescu@autorent.local", "Craiova International Airport", PickCar("Scala", 1),
            today.AddDays(9).AddHours(10), today.AddDays(12).AddHours(10), today.AddHours(-2),
            OrderStatus.New, PaymentStatus.Unpaid, null, ["Extended insurance"]);

        AddDemoOrder("andrei.stanciu@autorent.local", "AutoRent office", PickCar("Focus", 1),
            today.AddDays(11).AddHours(9), today.AddDays(14).AddHours(18), today.AddHours(-1),
            OrderStatus.New, PaymentStatus.Unpaid, null);

        AddDemoOrder("vlad.georgescu@autorent.local", "AutoRent office", PickCar("Tiguan", 0),
            today.AddDays(15).AddHours(10), today.AddDays(18).AddHours(10), today.AddDays(-3),
            OrderStatus.Cancelled, PaymentStatus.Unpaid, ReservationStatus.Cancelled);

        // 5. Maintenance blocks — MAINTENANCE OVERLAP SHOWCASES!
        db.Set<MaintenanceBlock>().AddRange(
            new MaintenanceBlock
            {
                CarId = PickCar("Golf 8", 1).Id,
                StartDate = today.AddDays(3).AddHours(8),
                EndDate = today.AddDays(6).AddHours(18),
                Reason = "Revizie 60.000 km & schimb placute frana",
            },
            new MaintenanceBlock
            {
                CarId = PickCar("Duster", 1).Id,
                StartDate = today.AddDays(4).AddHours(8),
                EndDate = today.AddDays(7).AddHours(18),
                Reason = "Schimb anvelope sezon & geometrie roti",
            },
            new MaintenanceBlock
            {
                CarId = PickCar("Focus", 0).Id,
                StartDate = today.AddDays(1).AddHours(8),
                EndDate = today.AddDays(3).AddHours(18),
                Reason = "Inspectie ITP & verificare sistem AC",
            });

        await db.SaveChangesAsync(ct);
    }
}
