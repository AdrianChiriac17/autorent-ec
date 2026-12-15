using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Infrastructure.Payments;

namespace AutoRent.IntegrationTests.Infrastructure;

/// <summary>
/// Deterministic test double for <see cref="IPaymentGateway"/>:
/// stubs outbound Stripe Checkout session creation (no external HTTP calls) while delegating
/// webhook signature verification and event parsing to the real <see cref="StripePaymentGateway"/>.
/// </summary>
public sealed class FakePaymentGateway : IPaymentGateway
{
    private readonly StripePaymentGateway _realWebhookVerifier;
    private readonly ConcurrentDictionary<long, byte> _failNextForOrderIds = new();
    private long _sessionSequence;

    public FakePaymentGateway(string webhookSecret, string frontendBaseUrl = "http://localhost:5173", int holdMinutes = 15)
    {
        WebhookSecret = webhookSecret;
        FrontendBaseUrl = frontendBaseUrl;
        HoldDuration = TimeSpan.FromMinutes(holdMinutes);
        _realWebhookVerifier = new StripePaymentGateway(new StripeOptions
        {
            SecretKey = "sk_test_integration_fake",
            WebhookSecret = webhookSecret,
            FrontendBaseUrl = frontendBaseUrl,
            HoldMinutes = holdMinutes,
        });
    }

    public string WebhookSecret { get; }
    public string FrontendBaseUrl { get; }
    public TimeSpan HoldDuration { get; }

    public void FailNextCheckoutForOrder(long orderId) =>
        _failNextForOrderIds[orderId] = 0;

    public Task<PaymentCheckoutSessionResult> CreateCheckoutSessionAsync(
        PaymentCheckoutSessionRequest request,
        CancellationToken ct = default)
    {
        if (_failNextForOrderIds.TryRemove(request.OrderId, out _))
        {
            throw AppException.BusinessRule(
                "payment.stripe_error",
                "Simulated Stripe Checkout API failure.");
        }

        var seq = Interlocked.Increment(ref _sessionSequence);
        var sessionId = $"cs_test_fake_{seq}";
        var checkoutUrl = $"https://checkout.stripe.test/c/pay/{sessionId}";
        return Task.FromResult(new PaymentCheckoutSessionResult(sessionId, checkoutUrl));
    }

    public VerifiedPaymentWebhook VerifyAndParseWebhook(string rawBody, string? signatureHeader) =>
        _realWebhookVerifier.VerifyAndParseWebhook(rawBody, signatureHeader);

    public string BuildValidStripeSignature(string payload)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signedPayload = $"{timestamp}.{payload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(WebhookSecret));
        var hash = Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload)));
        return $"t={timestamp},v1={hash}";
    }
}
