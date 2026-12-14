using System.ComponentModel.DataAnnotations;
using AutoRent.Application.DTOs.Cart;

namespace AutoRent.Application.DTOs.Checkout;

public sealed record PickupLocationDto(
    long Id,
    string Name,
    string Address,
    decimal Fee);

public sealed record BillingAddressInput(
    [Required, MinLength(2), MaxLength(150)] string FullName,
    [Required, MinLength(3), MaxLength(300)] string AddressLine,
    [Required, MinLength(2), MaxLength(100)] string City,
    [Required, MinLength(2), MaxLength(100)] string County,
    [Required, MinLength(3), MaxLength(20)] string PostalCode,
    [MaxLength(100)] string? Country = null,
    [Phone, MaxLength(30)] string? Phone = null);

public sealed record CheckoutPreviewRequest(
    [Range(1, long.MaxValue)] long PickupLocationId);

public sealed record CheckoutPreviewDto(
    IReadOnlyList<CartItemDto> Items,
    PickupLocationDto PickupLocation,
    decimal Subtotal,
    decimal PickupFee,
    decimal TotalAmount,
    string Currency,
    bool AllAvailable);

public sealed record PlaceOrderRequest(
    [Range(1, long.MaxValue)] long PickupLocationId,
    [Required] BillingAddressInput BillingAddress,
    bool SaveAddressToProfile = false,
    [MaxLength(300)] string? DeliveryAddress = null);
