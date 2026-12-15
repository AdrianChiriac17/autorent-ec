namespace AutoRent.Application.DTOs.Admin;

public sealed record AdminWeeklyRevenueDto(
    DateTimeOffset WeekStartUtc,
    decimal Revenue,
    int OrderCount);

public sealed record AdminCounterEventDto(
    DateTimeOffset ScheduledAtUtc,
    string Action,
    string LicensePlate,
    string OrderNumber,
    string CustomerName);

public sealed record AdminTopModelDto(
    long CarModelId,
    string ModelName,
    int RentalsCount,
    int DaysRented,
    decimal Revenue,
    double? AverageRating);

public sealed record AdminDashboardDto(
    DateTimeOffset GeneratedAtUtc,
    decimal TotalPaidRevenue,
    decimal RevenueLast30Days,
    int PaidOrdersCount,
    int PendingOrdersCount,
    int ActiveRentalsCount,
    int ConfirmedUpcomingCount,
    int TotalCarsCount,
    int AvailableCarsCount,
    int InMaintenanceCarsCount,
    int TotalUsersCount,
    IReadOnlyList<AdminWeeklyRevenueDto> WeeklyRevenue,
    IReadOnlyList<AdminCounterEventDto> UpcomingCounterEvents,
    IReadOnlyList<AdminTopModelDto> TopModels);
