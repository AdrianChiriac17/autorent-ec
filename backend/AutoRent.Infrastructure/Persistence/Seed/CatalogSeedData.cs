namespace AutoRent.Infrastructure.Persistence.Seed;

/// <summary>Development catalog: 6 brands, 32 models, 64 cars, deterministic local images. Prices are RON per day.</summary>
internal static class CatalogSeedData
{
    public sealed record ModelSpec(
        string Brand,
        string Name,
        short Year,
        short Seats,
        decimal BasePricePerDay,
        string Description,
        string Wmi,
        string VinCode,
        IReadOnlyList<string> Images,
        IReadOnlyDictionary<string, decimal> FeaturePrices,
        IReadOnlyList<string[]> Cars);

    public static readonly IReadOnlyList<ModelSpec> Models =
    [
        // --- Dacia (6 models) ---
        new("Dacia", "Logan", 2024, 5, 150m,
            "Practical saloon with a large boot. A budget-friendly choice for city and highway driving.",
            Wmi: "UU1", VinCode: "LOGAN024",
            Images: ["/images/cars/logan.png", "/images/cars/logan-side.png"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.5 dCi 115 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 25m,
                ["Heated seats"] = 10m, ["Navigation"] = 10m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Parking sensors"],
                ["1.5 dCi 115 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("Dacia", "Sandero", 2024, 5, 135m,
            "Compact city hatchback, easy to park on Craiova's narrow streets and light on fuel.",
            Wmi: "UU1", VinCode: "SANDR024",
            Images: ["/images/cars/hatch-silver-front.svg", "/images/cars/hatch-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 22m,
                ["Heated seats"] = 8m, ["Navigation"] = 9m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 7m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Parking sensors"],
                ["1.0 TCe 90 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("Dacia", "Sandero Stepway", 2024, 5, 160m,
            "Raised hatchback with protective cladding and roof rails for weekend escapes.",
            Wmi: "UU1", VinCode: "STEPW024",
            Images: ["/images/cars/hatch-blue-front.svg", "/images/cars/hatch-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.5 dCi 115 HP"] = 18m,
                ["Manual"] = 0m, ["Automatic"] = 24m,
                ["Heated seats"] = 10m, ["Navigation"] = 10m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Navigation", "Parking sensors"],
                ["1.5 dCi 115 HP", "Automatic", "Heated seats", "Rear camera"],
            ]),
        new("Dacia", "Duster", 2024, 5, 220m,
            "Compact SUV with high ground clearance, comfortable on country roads and mountain trips.",
            Wmi: "UU1", VinCode: "DUSTR024",
            Images: ["/images/cars/suv-amber-front.svg", "/images/cars/suv-amber-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.5 dCi 115 HP"] = 25m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 10m, ["Navigation"] = 12m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.5 dCi 115 HP", "Manual", "Navigation", "Rear camera"],
                ["1.0 TCe 90 HP", "Automatic", "Heated seats", "Parking sensors"],
            ]),
        new("Dacia", "Jogger", 2024, 7, 210m,
            "Versatile 7-seat family estate with generous luggage space for group trips.",
            Wmi: "UU1", VinCode: "JOGGR024",
            Images: ["/images/cars/estate-forest-front.svg", "/images/cars/estate-forest-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.8 Hybrid 140 HP"] = 30m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 10m, ["Navigation"] = 10m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("Dacia", "Bigster", 2025, 5, 255m,
            "Spacious C-segment SUV built for long motorway journeys and extra cabin comfort.",
            Wmi: "UU1", VinCode: "BIGST025",
            Images: ["/images/cars/suv-olive-front.svg", "/images/cars/suv-olive-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 dCi 115 HP"] = 15m, ["1.8 Hybrid 140 HP"] = 35m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 12m, ["Navigation"] = 12m, ["Panoramic roof"] = 20m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.5 dCi 115 HP", "Manual", "Navigation", "Parking sensors", "Rear camera"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Panoramic roof", "Adaptive cruise control"],
            ]),

        // --- Renault (6 models) ---
        new("Renault", "Clio", 2023, 5, 180m,
            "Nimble hatchback, easy to park and economical in town.",
            Wmi: "VF1", VinCode: "CLIO5023",
            Images: ["/images/cars/hatch-red-front.svg", "/images/cars/hatch-red-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 25m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Navigation"],
                ["1.0 TCe 90 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
            ]),
        new("Renault", "Megane Hatchback", 2023, 5, 205m,
            "Balanced compact hatchback with composed suspension and crisp cabin ergonomics.",
            Wmi: "VF1", VinCode: "MEGAN023",
            Images: ["/images/cars/hatch-slate-front.svg", "/images/cars/hatch-slate-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 dCi 115 HP"] = 15m, ["1.5 TSI 150 HP"] = 25m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.5 dCi 115 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Adaptive cruise control"],
            ]),
        new("Renault", "Megane Estate", 2024, 5, 225m,
            "Long-roof touring estate offering low diesel consumption and wide boot opening.",
            Wmi: "VF1", VinCode: "MEGES024",
            Images: ["/images/cars/estate-blue-front.svg", "/images/cars/estate-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 dCi 115 HP"] = 15m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.5 dCi 115 HP", "Manual", "Navigation", "Parking sensors"],
                ["1.5 dCi 115 HP", "Automatic", "Heated seats", "Rear camera", "Adaptive cruise control"],
            ]),
        new("Renault", "Captur", 2024, 5, 230m,
            "Urban crossover with elevated seating position and sliding rear bench.",
            Wmi: "VF1", VinCode: "CAPTR024",
            Images: ["/images/cars/suv-teal-front.svg", "/images/cars/suv-teal-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.8 Hybrid 140 HP"] = 30m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 12m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 9m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Navigation", "Adaptive cruise control"],
            ]),
        new("Renault", "Austral", 2024, 5, 290m,
            "Modern hybrid SUV with quiet motorway cruising and premium driver assistance.",
            Wmi: "VF1", VinCode: "AUSTR024",
            Images: ["/images/cars/suv-charcoal-front.svg", "/images/cars/suv-charcoal-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.8 Hybrid 140 HP"] = 25m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 14m, ["Navigation"] = 12m, ["Panoramic roof"] = 22m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["1.8 Hybrid 140 HP", "Automatic", "Navigation", "Parking sensors", "Rear camera"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Panoramic roof", "Adaptive cruise control"],
            ]),
        new("Renault", "Taliant", 2024, 5, 155m,
            "Straightforward four-door saloon ideal for airport transfers and daily errands.",
            Wmi: "VF1", VinCode: "TALNT024",
            Images: ["/images/cars/saloon-silver-front.svg", "/images/cars/saloon-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 22m,
                ["Heated seats"] = 9m, ["Navigation"] = 9m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 7m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Parking sensors"],
                ["1.0 TCe 90 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),

        // --- Volkswagen (6 models) ---
        new("Volkswagen", "Polo", 2023, 5, 185m,
            "Refined supermini with solid build quality and composed highway manners.",
            Wmi: "WVW", VinCode: "POLO6023",
            Images: ["/images/cars/hatch-white-front.svg", "/images/cars/hatch-white-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.5 TSI 150 HP"] = 22m,
                ["Manual"] = 0m, ["Automatic"] = 26m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Parking sensors"],
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("Volkswagen", "Golf 8", 2023, 5, 250m,
            "Premium compact with a refined interior and modern driver assistance.",
            Wmi: "WVW", VinCode: "GOLF8023",
            Images: ["/images/cars/golf8.png", "/images/cars/hatch-slate-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 15m, ["Navigation"] = 12m, ["Panoramic roof"] = 25m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["1.5 TSI 150 HP", "Manual", "Parking sensors", "Rear camera"],
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Adaptive cruise control"],
            ]),
        new("Volkswagen", "Passat Variant", 2024, 5, 295m,
            "Executive business estate engineered for effortless long-distance travel.",
            Wmi: "WVW", VinCode: "PASST024",
            Images: ["/images/cars/estate-graphite-front.svg", "/images/cars/estate-graphite-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 25m,
                ["Manual"] = 0m, ["Automatic"] = 32m,
                ["Heated seats"] = 15m, ["Navigation"] = 12m, ["Panoramic roof"] = 24m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["2.0 TDI 150 HP", "Automatic", "Navigation", "Parking sensors", "Rear camera"],
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Panoramic roof", "Adaptive cruise control"],
            ]),
        new("Volkswagen", "T-Cross", 2024, 5, 235m,
            "Compact urban SUV with flexible rear seating and nimble turning circle.",
            Wmi: "WVW", VinCode: "TCROS024",
            Images: ["/images/cars/suv-white-front.svg", "/images/cars/suv-white-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m, ["1.5 TSI 150 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 EcoBoost 125 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Adaptive cruise control"],
            ]),
        new("Volkswagen", "Tiguan", 2024, 5, 330m,
            "Flagship family SUV combining quiet cabin refinement with confident road holding.",
            Wmi: "WVW", VinCode: "TIGUN024",
            Images: ["/images/cars/suv-charcoal-front.svg", "/images/cars/suv-charcoal-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 25m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 15m, ["Navigation"] = 12m, ["Panoramic roof"] = 25m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["1.5 TSI 150 HP", "Automatic", "Navigation", "Parking sensors", "Rear camera"],
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Panoramic roof", "Adaptive cruise control"],
            ]),
        new("Volkswagen", "Jetta", 2023, 5, 230m,
            "Classic four-door saloon with generous rear legroom and low highway noise.",
            Wmi: "WVW", VinCode: "JETTA023",
            Images: ["/images/cars/saloon-navy-front.svg", "/images/cars/saloon-navy-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.5 TSI 150 HP", "Manual", "Navigation", "Parking sensors"],
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Rear camera"],
            ]),

        // --- Skoda (5 models) ---
        new("Skoda", "Fabia", 2023, 5, 170m,
            "Clever supermini with class-leading boot capacity and practical cabin storage.",
            Wmi: "TMB", VinCode: "FABIA023",
            Images: ["/images/cars/hatch-blue-front.svg", "/images/cars/hatch-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.5 TSI 150 HP"] = 22m,
                ["Manual"] = 0m, ["Automatic"] = 25m,
                ["Heated seats"] = 10m, ["Navigation"] = 10m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Parking sensors"],
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("Skoda", "Scala", 2024, 5, 195m,
            "Roomy family hatchback bridging supermini agility with compact-class space.",
            Wmi: "TMB", VinCode: "SCALA024",
            Images: ["/images/cars/hatch-silver-front.svg", "/images/cars/hatch-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m, ["1.5 TSI 150 HP"] = 18m,
                ["Manual"] = 0m, ["Automatic"] = 26m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m, ["Panoramic roof"] = 20m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.0 EcoBoost 125 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof"],
            ]),
        new("Skoda", "Octavia Sedan", 2024, 5, 245m,
            "Liftback saloon offering executive cabin comfort and an enormous tailgate boot.",
            Wmi: "TMB", VinCode: "OCTSD024",
            Images: ["/images/cars/saloon-graphite-front.svg", "/images/cars/saloon-graphite-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.5 TSI 150 HP", "Manual", "Navigation", "Parking sensors"],
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Rear camera", "Adaptive cruise control"],
            ]),
        new("Skoda", "Octavia Combi", 2024, 5, 260m,
            "Spacious estate car, ideal for families and long trips with luggage.",
            Wmi: "TMB", VinCode: "OCTAV024",
            Images: ["/images/cars/estate-silver-front.svg", "/images/cars/estate-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Navigation", "Parking sensors", "Adaptive cruise control"],
                ["1.5 TSI 150 HP", "Manual", "Rear camera"],
            ]),
        new("Skoda", "Kodiaq", 2024, 7, 360m,
            "Seven-seat flagship SUV suited for ski holidays, mountain passes, and large groups.",
            Wmi: "TMB", VinCode: "KODIQ024",
            Images: ["/images/cars/suv-teal-front.svg", "/images/cars/suv-teal-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["2.0 TDI 150 HP"] = 0m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 15m, ["Navigation"] = 12m, ["Panoramic roof"] = 25m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["2.0 TDI 150 HP", "Automatic", "Navigation", "Parking sensors", "Rear camera"],
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Panoramic roof", "Adaptive cruise control"],
            ]),

        // --- Toyota (5 models) ---
        new("Toyota", "Yaris", 2024, 5, 190m,
            "Self-charging city hybrid delivering quiet urban driving and remarkably low fuel bills.",
            Wmi: "SB1", VinCode: "YARIS024",
            Images: ["/images/cars/hatch-red-front.svg", "/images/cars/hatch-red-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.8 Hybrid 140 HP"] = 0m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 14m,
            },
            Cars:
            [
                ["1.8 Hybrid 140 HP", "Automatic", "Rear camera", "Adaptive cruise control"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Navigation", "Parking sensors"],
            ]),
        new("Toyota", "Corolla Hatchback", 2024, 5, 225m,
            "Reliable hybrid hatchback built for smooth commutes and weekend road trips.",
            Wmi: "SB1", VinCode: "CORHB024",
            Images: ["/images/cars/hatch-white-front.svg", "/images/cars/hatch-white-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.8 Hybrid 140 HP"] = 0m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.8 Hybrid 140 HP", "Automatic", "Parking sensors", "Rear camera"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Navigation", "Adaptive cruise control"],
            ]),
        new("Toyota", "Corolla Sedan", 2024, 5, 235m,
            "Comfortable hybrid saloon favored for business travel and serene highway rides.",
            Wmi: "NMT", VinCode: "CORSD024",
            Images: ["/images/cars/saloon-pearl-front.svg", "/images/cars/saloon-pearl-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.8 Hybrid 140 HP"] = 0m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.8 Hybrid 140 HP", "Automatic", "Navigation", "Rear camera"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Parking sensors", "Adaptive cruise control"],
            ]),
        new("Toyota", "Corolla Touring Sports", 2024, 5, 255m,
            "Hybrid family estate pairing huge luggage space with effortless city-to-highway economy.",
            Wmi: "SB1", VinCode: "CORTS024",
            Images: ["/images/cars/estate-silver-front.svg", "/images/cars/estate-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.8 Hybrid 140 HP"] = 0m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m, ["Panoramic roof"] = 22m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.8 Hybrid 140 HP", "Automatic", "Navigation", "Parking sensors", "Rear camera"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Panoramic roof", "Adaptive cruise control"],
            ]),
        new("Toyota", "RAV4", 2024, 5, 345m,
            "Rugged yet refined hybrid SUV with commanding visibility and generous cabin room.",
            Wmi: "JTM", VinCode: "RAV4H024",
            Images: ["/images/cars/suv-white-front.svg", "/images/cars/suv-white-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.8 Hybrid 140 HP"] = 0m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 15m, ["Navigation"] = 12m, ["Panoramic roof"] = 25m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["1.8 Hybrid 140 HP", "Automatic", "Navigation", "Parking sensors", "Rear camera"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Panoramic roof", "Adaptive cruise control"],
            ]),

        // --- Ford (4 models) ---
        new("Ford", "Fiesta", 2023, 5, 165m,
            "Engaging supermini with responsive steering and punchy turbocharged performance.",
            Wmi: "WF0", VinCode: "FIEST023",
            Images: ["/images/cars/hatch-blue-front.svg", "/images/cars/hatch-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 25m,
                ["Heated seats"] = 10m, ["Navigation"] = 10m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.0 EcoBoost 125 HP", "Manual", "Parking sensors"],
                ["1.0 EcoBoost 125 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("Ford", "Focus", 2024, 5, 215m,
            "Driver-focused compact hatchback with generous rear space and intuitive infotainment.",
            Wmi: "WF0", VinCode: "FOCUS024",
            Images: ["/images/cars/hatch-slate-front.svg", "/images/cars/hatch-slate-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m, ["1.5 TSI 150 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 EcoBoost 125 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Adaptive cruise control"],
            ]),
        new("Ford", "Focus Turnier", 2024, 5, 240m,
            "Practical estate version of the Focus built for family vacations and airport luggage.",
            Wmi: "WF0", VinCode: "FOCTR024",
            Images: ["/images/cars/estate-blue-front.svg", "/images/cars/estate-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m, ["2.0 TDI 150 HP"] = 25m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 EcoBoost 125 HP", "Manual", "Navigation", "Parking sensors"],
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Rear camera", "Adaptive cruise control"],
            ]),
        new("Ford", "Puma", 2024, 5, 245m,
            "Sporty compact crossover featuring the clever MegaBox underfloor boot compartment.",
            Wmi: "WF0", VinCode: "PUMAS024",
            Images: ["/images/cars/suv-amber-front.svg", "/images/cars/suv-amber-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 10m, ["Panoramic roof"] = 20m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 8m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 EcoBoost 125 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.0 EcoBoost 125 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Adaptive cruise control"],
            ]),
    ];
}
