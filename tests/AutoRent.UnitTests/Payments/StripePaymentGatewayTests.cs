using System.Security.Cryptography;
using System.Text;
using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using AutoRent.Infrastructure.Payments;
using Microsoft.Extensions.Configuration;

namespace AutoRent.UnitTests.Payments;

public sealed class StripePaymentGatewayTests
{
    private const string TestWebhookSecret = "whsec_unit_test_secret_1234567890";

    [Fact]
    public void Live_stripe_secret_key_is_rejected_at_configuration_time()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["STRIPE_SECRET_KEY"] = "sk_live_not_allowed",
            })
            .Build();

        Assert.Throws<InvalidOperationException>(() => StripeOptions.FromConfiguration(config));
    }

    [Fact]
    public void Webhook_rejects_missing_or_forged_signature()
    {
        var gateway = new StripePaymentGateway(new StripeOptions { WebhookSecret = TestWebhookSecret });
        const string payload = """{"id":"evt_1","object":"event","type":"checkout.session.completed"}""";

        var missing = Assert.Throws<AppException>(() => gateway.VerifyAndParseWebhook(payload, null));
        Assert.Equal(ErrorKind.Validation, missing.Kind);
        Assert.Equal("payment.missing_signature", missing.Code);

        var forged = Assert.Throws<AppException>(() => gateway.VerifyAndParseWebhook(payload, "t=1700000000,v1=deadbeef"));
        Assert.Equal(ErrorKind.Validation, forged.Kind);
        Assert.Equal("payment.invalid_signature", forged.Code);
    }

    [Fact]
    public void Webhook_verifies_valid_stripe_hmac_and_parses_completed_checkout_session()
    {
        var gateway = new StripePaymentGateway(new StripeOptions { WebhookSecret = TestWebhookSecret });
        var payload = """
            {
              "id": "evt_test_123",
              "object": "event",
              "api_version": "2024-06-20",
              "type": "checkout.session.completed",
              "data": {
                "object": {
                  "id": "cs_test_abc",
                  "object": "checkout.session",
                  "payment_intent": "pi_test_xyz",
                  "payment_status": "paid",
                  "amount_total": 41000,
                  "currency": "ron",
                  "metadata": {
                    "orderId": "42",
                    "orderNumber": "AR-2026-123456"
                  }
                }
              }
            }
            """;

        var signature = BuildStripeSignature(payload, TestWebhookSecret);
        var verified = gateway.VerifyAndParseWebhook(payload, signature);

        Assert.Equal("evt_test_123", verified.EventId);
        Assert.Equal("checkout.session.completed", verified.EventType);
        Assert.Equal(PaymentWebhookOutcome.Succeeded, verified.Outcome);
        Assert.Equal("cs_test_abc", verified.StripeSessionId);
        Assert.Equal("pi_test_xyz", verified.StripePaymentIntentId);
        Assert.Equal(42L, verified.OrderId);
        Assert.Equal(410.00m, verified.AmountTotal);
        Assert.Equal("RON", verified.Currency);
    }

    private static string BuildStripeSignature(string payload, string secret)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signedPayload = $"{timestamp}.{payload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload)));
        return $"t={timestamp},v1={hash}";
    }
}
