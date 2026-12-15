using System.ComponentModel.DataAnnotations;

namespace AutoRent.Application.DTOs.Payments;

public sealed record StartPaymentCheckoutRequest(
    [Range(1, long.MaxValue)] long OrderId);

public sealed record StartPaymentCheckoutResponse(
    long PaymentId,
    long OrderId,
    string OrderNumber,
    string StripeSessionId,
    string CheckoutUrl,
    DateTimeOffset HoldExpiresAt);
