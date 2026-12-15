namespace AutoRent.Application.Abstractions;

public sealed record PaymentLineItem(
    string Name,
    string? Description,
    decimal UnitAmount);

public sealed record PaymentCheckoutSessionRequest(
    long OrderId,
    string OrderNumber,
    string Currency,
    string CustomerEmail,
    IReadOnlyList<PaymentLineItem> LineItems,
    DateTimeOffset ExpiresAt,
    string SuccessUrl,
    string CancelUrl);

public sealed record PaymentCheckoutSessionResult(
    string SessionId,
    string CheckoutUrl);

public enum PaymentWebhookOutcome
{
    Ignored,
    Succeeded,
    Failed,
    Expired,
}

public sealed record VerifiedPaymentWebhook(
    string EventId,
    string EventType,
    PaymentWebhookOutcome Outcome,
    string? StripeSessionId,
    string? StripePaymentIntentId,
    long? OrderId,
    decimal? AmountTotal,
    string? Currency);

/// <summary>
/// Abstraction over Stripe Checkout and webhook signature verification so Application services
/// remain independent of Stripe SDK types and integration tests can run deterministically without live HTTP.
/// </summary>
public interface IPaymentGateway
{
    string FrontendBaseUrl { get; }
    TimeSpan HoldDuration { get; }

    Task<PaymentCheckoutSessionResult> CreateCheckoutSessionAsync(
        PaymentCheckoutSessionRequest request,
        CancellationToken ct = default);

    VerifiedPaymentWebhook VerifyAndParseWebhook(string rawBody, string? signatureHeader);
}
