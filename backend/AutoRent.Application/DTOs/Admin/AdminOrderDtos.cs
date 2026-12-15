using System.ComponentModel.DataAnnotations;

namespace AutoRent.Application.DTOs.Admin;

public sealed record AdminOrderItemDto(
    long Id,
    long CarId,
    string LicensePlate,
    string Description,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    decimal LineTotal,
    string? BookingReference,
    string? ReservationStatus);

public sealed record AdminOrderSummaryDto(
    long Id,
    string OrderNumber,
    long UserId,
    string CustomerName,
    string CustomerEmail,
    string Status,
    string PaymentStatus,
    decimal TotalAmount,
    string Currency,
    string PickupLocationName,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> AllowedNextStatuses,
    IReadOnlyList<AdminOrderItemDto> Items);

public sealed record UpdateAdminOrderStatusRequest(
    [Required] string Status);
