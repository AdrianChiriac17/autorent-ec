namespace AutoRent.Infrastructure.Persistence.Seed;

/// <summary>
/// Realistic Craiova rental catalog: 6 brands, 32 models (A1 compliant), 48 physical cars
/// (3 distinct trims on each of the 8 flagship models + 1 unit on the remaining 24 models),
/// 100% brand-accurate engine lineups, and Supabase Storage CDN slugs with local fallbacks.
/// Prices are RON per day.
/// </summary>
internal static class CatalogSeedData
{
    public sealed record ModelSpec(
        string Slug,
        string Brand,
        string Name,
        short Year,
        short Seats,
        decimal BasePricePerDay,
        string Description,
        string Wmi,
        string VinCode,
        IReadOnlyList<string> LocalImages,
        IReadOnlyDictionary<string, decimal> FeaturePrices,
        IReadOnlyList<string[]> Cars);

    public static readonly IReadOnlyList<ModelSpec> Models =
    [
        // --- Dacia (6 models · 10 physical cars) ---
        // Hero model #1: 3 units (preserves unit #1 manual = 155 lei/day, unit #2 auto = 223 lei/day)
        new("dacia-logan", "Dacia", "Logan", 2024, 5, 150m,
            "Practical Romanian saloon with a generous 528 L boot. Ideal for city errands and motorway trips across Oltenia.",
            Wmi: "UU1", VinCode: "LOGAN024",
            LocalImages: ["/images/cars/logan.png", "/images/cars/logan-side.png"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.0 ECO-G 100 HP"] = 8m, ["1.5 dCi 115 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 25m,
                ["Heated seats"] = 10m, ["Navigation"] = 10m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Parking sensors"],
                ["1.5 dCi 115 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
                ["1.0 ECO-G 100 HP", "Manual", "Navigation", "Parking sensors"],
            ]),
        new("dacia-sandero", "Dacia", "Sandero", 2024, 5, 135m,
            "Compact city hatchback, effortless to park on Craiova's narrow streets and frugal on fuel.",
            Wmi: "UU1", VinCode: "SANDR024",
            LocalImages: ["/images/cars/hatch-silver-front.svg", "/images/cars/hatch-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.0 ECO-G 100 HP"] = 8m,
                ["Manual"] = 0m, ["Automatic"] = 22m,
                ["Heated seats"] = 8m, ["Navigation"] = 9m,
                ["Parking sensors"] = 5m, ["Rear camera"] = 7m,
            },
            Cars:
            [
                ["1.0 ECO-G 100 HP", "Manual", "Parking sensors", "Rear camera"],
            ]),
        new("dacia-sandero-stepway", "Dacia", "Sandero Stepway", 2024, 5, 160m,
            "Raised crossover hatchback with protective cladding and modular roof rails for weekend escapes.",
            Wmi: "UU1", VinCode: "STEPW024",
            LocalImages: ["/images/cars/hatch-blue-front.svg", "/images/cars/hatch-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.0 ECO-G 100 HP"] = 10m,
                ["Manual"] = 0m, ["Automatic"] = 25m,
                ["Heated seats"] = 10m, ["Navigation"] = 10m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 9m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        // Hero model #2: 3 units (Dacia Duster III)
        new("dacia-duster", "Dacia", "Duster", 2024, 5, 220m,
            "Third-generation compact SUV with 217 mm ground clearance, comfortable on country roads and Carpathian passes.",
            Wmi: "UU1", VinCode: "DUSTR024",
            LocalImages: ["/images/cars/suv-olive-front.svg", "/images/cars/suv-olive-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 ECO-G 100 HP"] = 0m, ["1.2 TCe 130 HP"] = 20m, ["1.6 E-Tech Hybrid 145 HP"] = 35m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 12m, ["Navigation"] = 12m, ["Panoramic roof"] = 20m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.2 TCe 130 HP", "Manual", "Heated seats", "Parking sensors", "Rear camera"],
                ["1.6 E-Tech Hybrid 145 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
                ["1.0 ECO-G 100 HP", "Manual", "Parking sensors"],
            ]),
        new("dacia-jogger", "Dacia", "Jogger", 2024, 7, 210m,
            "Versatile 7-seat family estate with generous luggage room for group trips and airport transfers.",
            Wmi: "UU1", VinCode: "JOGGR024",
            LocalImages: ["/images/cars/estate-slate-front.svg", "/images/cars/estate-slate-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 ECO-G 100 HP"] = 0m, ["1.6 E-Tech Hybrid 145 HP"] = 32m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 10m, ["Navigation"] = 12m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 10m,
            },
            Cars:
            [
                ["1.6 E-Tech Hybrid 145 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("dacia-bigster", "Dacia", "Bigster", 2025, 5, 255m,
            "Spacious C-segment SUV built for long motorway journeys and extra rear cabin legroom.",
            Wmi: "UU1", VinCode: "BIGST025",
            LocalImages: ["/images/cars/suv-graphite-front.svg", "/images/cars/suv-graphite-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.2 TCe 130 HP"] = 0m, ["1.6 E-Tech Hybrid 145 HP"] = 30m,
                ["Manual"] = 0m, ["Automatic"] = 32m,
                ["Heated seats"] = 12m, ["Navigation"] = 14m, ["Panoramic roof"] = 22m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 12m, ["Adaptive cruise control"] = 16m,
            },
            Cars:
            [
                ["1.6 E-Tech Hybrid 145 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera", "Adaptive cruise control"],
            ]),

        // --- Renault (6 models · 8 physical cars) ---
        // Hero model #3: 3 units (Renault Clio V)
        new("renault-clio", "Renault", "Clio", 2024, 5, 180m,
            "Nimble fifth-generation hatchback with refined cabin materials, easy to park and economical in town.",
            Wmi: "VF1", VinCode: "CLIO5024",
            LocalImages: ["/images/cars/hatch-red-front.svg", "/images/cars/hatch-red-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.5 dCi 115 HP"] = 18m, ["1.6 E-Tech Hybrid 145 HP"] = 30m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 10m, ["Navigation"] = 12m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 14m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.6 E-Tech Hybrid 145 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
                ["1.5 dCi 115 HP", "Manual", "Navigation", "Parking sensors"],
            ]),
        new("renault-megane-hatchback", "Renault", "Megane Hatchback", 2023, 5, 205m,
            "Balanced compact hatchback with composed suspension and crisp highway refinement.",
            Wmi: "VF1", VinCode: "MEGHB023",
            LocalImages: ["/images/cars/hatch-navy-front.svg", "/images/cars/hatch-navy-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.3 TCe 140 HP"] = 0m, ["1.5 dCi 115 HP"] = 15m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 12m, ["Navigation"] = 12m,
                ["Parking sensors"] = 7m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.3 TCe 140 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("renault-megane-estate", "Renault", "Megane Estate", 2024, 5, 225m,
            "Long-roof touring estate offering low diesel consumption and a wide flat-floor boot.",
            Wmi: "VF1", VinCode: "MEGES024",
            LocalImages: ["/images/cars/estate-blue-front.svg", "/images/cars/estate-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.3 TCe 140 HP"] = 0m, ["1.5 dCi 115 HP"] = 12m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 12m, ["Navigation"] = 14m, ["Panoramic roof"] = 20m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.5 dCi 115 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
            ]),
        new("renault-captur", "Renault", "Captur", 2024, 5, 230m,
            "Urban crossover with elevated driving position and sliding rear bench for flexible cargo.",
            Wmi: "VF1", VinCode: "CAPTR024",
            LocalImages: ["/images/cars/suv-orange-front.svg", "/images/cars/suv-orange-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m, ["1.3 TCe 140 HP"] = 18m, ["1.6 E-Tech Hybrid 145 HP"] = 30m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 12m,
                ["Parking sensors"] = 7m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 14m,
            },
            Cars:
            [
                ["1.6 E-Tech Hybrid 145 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("renault-austral", "Renault", "Austral", 2024, 5, 290m,
            "Modern hybrid SUV with Google built-in cockpit, quiet motorway cruising, and full driver assistance.",
            Wmi: "VF1", VinCode: "AUSTR024",
            LocalImages: ["/images/cars/suv-red-front.svg", "/images/cars/suv-red-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.3 TCe 140 HP"] = 0m, ["1.6 E-Tech Hybrid 145 HP"] = 25m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 14m, ["Navigation"] = 15m, ["Panoramic roof"] = 24m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 12m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["1.6 E-Tech Hybrid 145 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera", "Adaptive cruise control"],
            ]),
        new("renault-taliant", "Renault", "Taliant", 2024, 5, 155m,
            "Straightforward four-door saloon ideal for Craiova airport transfers and daily business errands.",
            Wmi: "VF1", VinCode: "TALNT024",
            LocalImages: ["/images/cars/sedan-silver-front.svg", "/images/cars/sedan-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TCe 90 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 22m,
                ["Navigation"] = 10m, ["Parking sensors"] = 6m, ["Rear camera"] = 8m,
            },
            Cars:
            [
                ["1.0 TCe 90 HP", "Automatic", "Navigation", "Parking sensors", "Rear camera"],
            ]),

        // --- Volkswagen (6 models · 8 physical cars — 100% VAG TSI/TDI engines!) ---
        new("vw-polo", "Volkswagen", "Polo", 2024, 5, 185m,
            "Refined supermini with solid build quality, digital cockpit, and composed highway manners.",
            Wmi: "WVW", VinCode: "POLO6024",
            LocalImages: ["/images/cars/hatch-white-front.svg", "/images/cars/hatch-white-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TSI 115 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 10m, ["Navigation"] = 12m,
                ["Parking sensors"] = 7m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 14m,
            },
            Cars:
            [
                ["1.0 TSI 115 HP", "Automatic", "Heated seats", "Navigation", "Parking sensors", "Rear camera"],
            ]),
        // Hero model #4: 3 units (VW Golf 8)
        new("vw-golf-8", "Volkswagen", "Golf 8", 2024, 5, 250m,
            "Benchmark European compact with refined interior acoustics, DSG option, and modern IQ.Drive assistance.",
            Wmi: "WVW", VinCode: "GOLF8024",
            LocalImages: ["/images/cars/hatch-graphite-front.svg", "/images/cars/hatch-graphite-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TSI 115 HP"] = 0m, ["1.5 TSI 150 HP"] = 22m, ["2.0 TDI 150 HP"] = 30m,
                ["Manual"] = 0m, ["Automatic"] = 35m,
                ["Heated seats"] = 12m, ["Navigation"] = 15m, ["Panoramic roof"] = 22m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 12m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Parking sensors", "Rear camera"],
                ["1.0 TSI 115 HP", "Manual", "Parking sensors", "Rear camera"],
            ]),
        new("vw-passat-variant", "Volkswagen", "Passat Variant", 2024, 5, 295m,
            "Executive business estate engineered for effortless long-distance travel across Romania.",
            Wmi: "WVW", VinCode: "PASST024",
            LocalImages: ["/images/cars/estate-black-front.svg", "/images/cars/estate-black-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 20m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 14m, ["Navigation"] = 16m, ["Panoramic roof"] = 25m,
                ["Parking sensors"] = 9m, ["Rear camera"] = 12m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera", "Adaptive cruise control"],
            ]),
        new("vw-t-cross", "Volkswagen", "T-Cross", 2024, 5, 235m,
            "Compact urban SUV with flexible rear seating, high visibility, and nimble turning circle.",
            Wmi: "WVW", VinCode: "TCRSS024",
            LocalImages: ["/images/cars/suv-blue-front.svg", "/images/cars/suv-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TSI 115 HP"] = 0m, ["1.5 TSI 150 HP"] = 24m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 12m, ["Navigation"] = 14m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 TSI 115 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),
        new("vw-tiguan", "Volkswagen", "Tiguan", 2024, 5, 330m,
            "Flagship family SUV combining quiet cabin refinement, 4Motion poise, and generous boot volume.",
            Wmi: "WVW", VinCode: "TIGUN024",
            LocalImages: ["/images/cars/suv-white-front.svg", "/images/cars/suv-white-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 20m, ["2.0 TSI 204 HP"] = 35m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 15m, ["Navigation"] = 16m, ["Panoramic roof"] = 26m,
                ["Parking sensors"] = 9m, ["Rear camera"] = 12m, ["Adaptive cruise control"] = 20m,
            },
            Cars:
            [
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera", "Adaptive cruise control"],
            ]),
        new("vw-jetta", "Volkswagen", "Jetta", 2023, 5, 230m,
            "Classic four-door saloon with generous rear legroom and quiet motorway composure.",
            Wmi: "WVW", VinCode: "JETTA023",
            LocalImages: ["/images/cars/sedan-blue-front.svg", "/images/cars/sedan-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 12m, ["Navigation"] = 14m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 16m,
            },
            Cars:
            [
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Rear camera"],
            ]),

        // --- Skoda (5 models · 9 physical cars — 100% VAG TSI/TDI engines!) ---
        new("skoda-fabia", "Skoda", "Fabia", 2024, 5, 170m,
            "Clever supermini with class-leading 380 L boot capacity and practical Simply Clever storage.",
            Wmi: "TMB", VinCode: "FABIA024",
            LocalImages: ["/images/cars/hatch-yellow-front.svg", "/images/cars/hatch-yellow-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TSI 115 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 26m,
                ["Heated seats"] = 10m, ["Navigation"] = 11m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 9m,
            },
            Cars:
            [
                ["1.0 TSI 115 HP", "Manual", "Heated seats", "Parking sensors", "Rear camera"],
            ]),
        // Hero model #5: 3 units (Skoda Scala)
        new("skoda-scala", "Skoda", "Scala", 2024, 5, 195m,
            "Roomy family hatchback bridging supermini agility with compact-class legroom and boot space.",
            Wmi: "TMB", VinCode: "SCALA024",
            LocalImages: ["/images/cars/hatch-silver-front.svg", "/images/cars/hatch-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 TSI 115 HP"] = 0m, ["1.5 TSI 150 HP"] = 22m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 11m, ["Navigation"] = 12m, ["Panoramic roof"] = 18m,
                ["Parking sensors"] = 7m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 TSI 115 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera"],
                ["1.0 TSI 115 HP", "Automatic", "Heated seats", "Parking sensors"],
            ]),
        // Hero model #6: 3 units (Skoda Octavia Sedan — primary overlap showcase model!)
        new("skoda-octavia-sedan", "Skoda", "Octavia Sedan", 2024, 5, 245m,
            "Liftback saloon offering executive cabin comfort, low fuel consumption, and a massive 600 L tailgate boot.",
            Wmi: "TMB", VinCode: "OCTSD024",
            LocalImages: ["/images/cars/sedan-graphite-front.svg", "/images/cars/sedan-graphite-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 22m,
                ["Manual"] = 0m, ["Automatic"] = 32m,
                ["Heated seats"] = 12m, ["Navigation"] = 14m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 11m, ["Adaptive cruise control"] = 16m,
            },
            Cars:
            [
                ["1.5 TSI 150 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Navigation", "Parking sensors", "Rear camera"],
                ["1.5 TSI 150 HP", "Manual", "Parking sensors", "Rear camera"],
            ]),
        new("skoda-octavia-combi", "Skoda", "Octavia Combi", 2024, 5, 260m,
            "Spacious touring estate with 640 L luggage bay, ideal for families and long road trips.",
            Wmi: "TMB", VinCode: "OCTCB024",
            LocalImages: ["/images/cars/estate-silver-front.svg", "/images/cars/estate-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 TSI 150 HP"] = 0m, ["2.0 TDI 150 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 32m,
                ["Heated seats"] = 12m, ["Navigation"] = 15m, ["Panoramic roof"] = 22m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 12m, ["Adaptive cruise control"] = 16m,
            },
            Cars:
            [
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera", "Adaptive cruise control"],
            ]),
        new("skoda-kodiaq", "Skoda", "Kodiaq", 2024, 7, 360m,
            "Seven-seat flagship SUV suited for ski holidays, mountain passes, and large groups.",
            Wmi: "TMB", VinCode: "KODIQ024",
            LocalImages: ["/images/cars/suv-black-front.svg", "/images/cars/suv-black-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["2.0 TDI 150 HP"] = 0m, ["2.0 TSI 204 HP"] = 25m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 15m, ["Navigation"] = 18m, ["Panoramic roof"] = 28m,
                ["Parking sensors"] = 10m, ["Rear camera"] = 14m, ["Adaptive cruise control"] = 20m,
            },
            Cars:
            [
                ["2.0 TDI 150 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera", "Adaptive cruise control"],
            ]),

        // --- Toyota (5 models · 7 physical cars — 100% real Toyota Hybrid powertrains!) ---
        new("toyota-yaris", "Toyota", "Yaris", 2024, 5, 190m,
            "Self-charging city hybrid delivering quiet urban driving and sub-4 L/100 km fuel bills.",
            Wmi: "VNK", VinCode: "YARIS024",
            LocalImages: ["/images/cars/hatch-red-front.svg", "/images/cars/hatch-red-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.5 Hybrid 116 HP"] = 0m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 10m, ["Navigation"] = 12m,
                ["Parking sensors"] = 7m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 14m,
            },
            Cars:
            [
                ["1.5 Hybrid 116 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
            ]),
        new("toyota-corolla-hatchback", "Toyota", "Corolla Hatchback", 2024, 5, 225m,
            "Reliable fifth-generation hybrid hatchback built for smooth commutes and weekend road trips.",
            Wmi: "SB1", VinCode: "CORHB024",
            LocalImages: ["/images/cars/hatch-blue-front.svg", "/images/cars/hatch-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.8 Hybrid 140 HP"] = 0m, ["2.0 Hybrid 196 HP"] = 25m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 12m, ["Navigation"] = 14m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
            ]),
        // Hero model #7: 3 units (Toyota Corolla Sedan)
        new("toyota-corolla-sedan", "Toyota", "Corolla Sedan", 2024, 5, 235m,
            "Comfortable self-charging hybrid saloon favored for business travel and serene highway rides.",
            Wmi: "NMT", VinCode: "CORSD024",
            LocalImages: ["/images/cars/sedan-white-front.svg", "/images/cars/sedan-white-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.8 Hybrid 140 HP"] = 0m, ["2.0 Hybrid 196 HP"] = 24m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 12m, ["Navigation"] = 14m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 16m,
            },
            Cars:
            [
                ["1.8 Hybrid 140 HP", "Automatic", "Parking sensors", "Rear camera"],
                ["1.8 Hybrid 140 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
                ["2.0 Hybrid 196 HP", "Automatic", "Heated seats", "Navigation", "Parking sensors", "Rear camera"],
            ]),
        new("toyota-corolla-touring", "Toyota", "Corolla Touring Sports", 2024, 5, 255m,
            "Hybrid family estate pairing a 596 L luggage space with effortless city-to-highway economy.",
            Wmi: "SB1", VinCode: "CORTS024",
            LocalImages: ["/images/cars/estate-white-front.svg", "/images/cars/estate-white-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.8 Hybrid 140 HP"] = 0m, ["2.0 Hybrid 196 HP"] = 24m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 12m, ["Navigation"] = 15m, ["Panoramic roof"] = 22m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 11m, ["Adaptive cruise control"] = 16m,
            },
            Cars:
            [
                ["2.0 Hybrid 196 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera", "Adaptive cruise control"],
            ]),
        new("toyota-rav4", "Toyota", "RAV4", 2024, 5, 345m,
            "Rugged yet refined 2.5 Hybrid SUV with commanding road visibility and generous cabin room.",
            Wmi: "JTM", VinCode: "RAV4H024",
            LocalImages: ["/images/cars/suv-silver-front.svg", "/images/cars/suv-silver-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["2.5 Hybrid 218 HP"] = 0m,
                ["Automatic"] = 0m,
                ["Heated seats"] = 15m, ["Navigation"] = 16m, ["Panoramic roof"] = 26m,
                ["Parking sensors"] = 9m, ["Rear camera"] = 12m, ["Adaptive cruise control"] = 18m,
            },
            Cars:
            [
                ["2.5 Hybrid 218 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera", "Adaptive cruise control"],
            ]),

        // --- Ford (4 models · 6 physical cars — 100% real Ford EcoBoost/EcoBlue engines!) ---
        new("ford-fiesta", "Ford", "Fiesta", 2023, 5, 165m,
            "Engaging supermini with sharp steering and punchy EcoBoost turbocharged performance.",
            Wmi: "WF0", VinCode: "FIEST023",
            LocalImages: ["/images/cars/hatch-blue-front.svg", "/images/cars/hatch-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m,
                ["Manual"] = 0m, ["Automatic"] = 26m,
                ["Heated seats"] = 10m, ["Navigation"] = 11m,
                ["Parking sensors"] = 6m, ["Rear camera"] = 9m,
            },
            Cars:
            [
                ["1.0 EcoBoost 125 HP", "Manual", "Heated seats", "Parking sensors", "Rear camera"],
            ]),
        // Hero model #8: 3 units (Ford Focus)
        new("ford-focus", "Ford", "Focus", 2024, 5, 215m,
            "Driver-focused compact hatchback with crisp handling, SYNC 4 infotainment, and generous rear space.",
            Wmi: "WF0", VinCode: "FOCUS024",
            LocalImages: ["/images/cars/hatch-navy-front.svg", "/images/cars/hatch-navy-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m, ["1.5 EcoBoost 150 HP"] = 18m, ["2.0 EcoBlue 150 HP"] = 22m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 13m,
                ["Parking sensors"] = 7m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 EcoBoost 125 HP", "Manual", "Parking sensors", "Rear camera"],
                ["1.5 EcoBoost 150 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
                ["2.0 EcoBlue 150 HP", "Automatic", "Heated seats", "Navigation", "Parking sensors"],
            ]),
        new("ford-focus-turnier", "Ford", "Focus Turnier", 2024, 5, 240m,
            "Practical estate version of the Focus built for family vacations and bulky airport luggage.",
            Wmi: "WF0", VinCode: "FOCTU024",
            LocalImages: ["/images/cars/estate-blue-front.svg", "/images/cars/estate-blue-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m, ["2.0 EcoBlue 150 HP"] = 20m,
                ["Manual"] = 0m, ["Automatic"] = 30m,
                ["Heated seats"] = 12m, ["Navigation"] = 14m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 11m, ["Adaptive cruise control"] = 16m,
            },
            Cars:
            [
                ["2.0 EcoBlue 150 HP", "Automatic", "Heated seats", "Navigation", "Rear camera", "Adaptive cruise control"],
            ]),
        new("ford-puma", "Ford", "Puma", 2024, 5, 245m,
            "Sporty compact crossover built right here in Craiova, featuring the clever MegaBox underfloor boot.",
            Wmi: "WF0", VinCode: "PUMAC024",
            LocalImages: ["/images/cars/suv-red-front.svg", "/images/cars/suv-red-side.svg"],
            FeaturePrices: new Dictionary<string, decimal>
            {
                ["1.0 EcoBoost 125 HP"] = 0m, ["1.5 EcoBoost 150 HP"] = 22m,
                ["Manual"] = 0m, ["Automatic"] = 28m,
                ["Heated seats"] = 12m, ["Navigation"] = 14m, ["Panoramic roof"] = 20m,
                ["Parking sensors"] = 8m, ["Rear camera"] = 10m, ["Adaptive cruise control"] = 15m,
            },
            Cars:
            [
                ["1.0 EcoBoost 125 HP", "Automatic", "Heated seats", "Navigation", "Panoramic roof", "Rear camera"],
            ]),
    ];
}
