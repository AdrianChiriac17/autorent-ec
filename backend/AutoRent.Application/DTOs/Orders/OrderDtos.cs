namespace AutoRent.Application.DTOs.Orders;

public sealed record OrderItemFeatureDto(
    long CarFeatureId,
    string Name,
    decimal PricePerDay);

public sealed record OrderItemExtraDto(
    long ExtraOptionId,
    string Name,
    decimal UnitPrice,
    string PricingType,
    decimal TotalPrice);

public sealed record OrderItemDto(
    long Id,
    long CarId,
    long CarModelId,
    string LicensePlate,
    string Description,
    string? ImageUrl,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    int RentalDays,
    decimal BasePricePerDay,
    decimal DailyRate,
    decimal ExtrasTotal,
    decimal LineTotal,
    string? BookingReference,
    string? ReservationStatus,
    IReadOnlyList<OrderItemFeatureDto> Features,
    IReadOnlyList<OrderItemExtraDto> ExtraOptions);

public sealed record OrderSummaryDto(
    long Id,
    string OrderNumber,
    string Status,
    string PaymentStatus,
    decimal Subtotal,
    decimal PickupFee,
    decimal TotalAmount,
    string Currency,
    string PickupLocationName,
    DateTimeOffset CreatedAt,
    bool CanCancel,
    IReadOnlyList<OrderItemDto> Items);

public sealed record OrderDetailDto(
    long Id,
    string OrderNumber,
    string Status,
    string PaymentStatus,
    decimal Subtotal,
    decimal PickupFee,
    decimal TotalAmount,
    string Currency,
    long PickupLocationId,
    string PickupLocationName,
    string PickupLocationAddress,
    string BillingAddressSnapshot,
    DateTimeOffset CreatedAt,
    bool CanCancel,
    IReadOnlyList<OrderItemDto> Items);
