using System.Globalization;
using AutoRent.Application.Abstractions;
using AutoRent.Application.Common;
using Stripe;
using Stripe.Checkout;

namespace AutoRent.Infrastructure.Payments;

public sealed class StripePaymentGateway(StripeOptions options) : IPaymentGateway
{
    public string FrontendBaseUrl => options.FrontendBaseUrl;
    public TimeSpan HoldDuration => TimeSpan.FromMinutes(options.HoldMinutes);

    public async Task<PaymentCheckoutSessionResult> CreateCheckoutSessionAsync(
        PaymentCheckoutSessionRequest request,
        CancellationToken ct = default)
    {
        EnsureSecretKeyConfigured();

        var client = new StripeClient(options.SecretKey);
        var sessionService = new SessionService(client);

        // Stripe Checkout requires expires_at to be at least 30 minutes in the future.
        var minStripeExpiry = DateTimeOffset.UtcNow.AddMinutes(31);
        var stripeExpiry = request.ExpiresAt > minStripeExpiry ? request.ExpiresAt : minStripeExpiry;

        var sessionOptions = new SessionCreateOptions
        {
            Mode = "payment",
            CustomerEmail = request.CustomerEmail,
            ClientReferenceId = request.OrderNumber,
            SuccessUrl = request.SuccessUrl,
            CancelUrl = request.CancelUrl,
            ExpiresAt = stripeExpiry.UtcDateTime,
            Metadata = new Dictionary<string, string>
            {
                ["orderId"] = request.OrderId.ToString(CultureInfo.InvariantCulture),
                ["orderNumber"] = request.OrderNumber,
            },
            PaymentIntentData = new SessionPaymentIntentDataOptions
            {
                Metadata = new Dictionary<string, string>
                {
                    ["orderId"] = request.OrderId.ToString(CultureInfo.InvariantCulture),
                    ["orderNumber"] = request.OrderNumber,
                },
            },
            LineItems = request.LineItems.Select(item => new SessionLineItemOptions
            {
                Quantity = 1,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = request.Currency.ToLowerInvariant(),
                    UnitAmount = ToMinorUnits(item.UnitAmount),
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = item.Name,
                        Description = string.IsNullOrWhiteSpace(item.Description) ? null : item.Description,
                    },
                },
            }).ToList(),
        };

        try
        {
            var session = await sessionService.CreateAsync(sessionOptions, cancellationToken: ct);
            if (string.IsNullOrWhiteSpace(session.Id) || string.IsNullOrWhiteSpace(session.Url))
            {
                throw AppException.BusinessRule("payment.stripe_invalid_session", "Stripe did not return a checkout URL.");
            }

            return new PaymentCheckoutSessionResult(session.Id, session.Url);
        }
        catch (StripeException ex)
        {
            throw AppException.BusinessRule(
                "payment.stripe_error",
                $"Could not start Stripe Checkout: {ex.StripeError?.Message ?? ex.Message}");
        }
    }

    public VerifiedPaymentWebhook VerifyAndParseWebhook(string rawBody, string? signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(options.WebhookSecret) ||
            options.WebhookSecret.Equals("whsec_xxx", StringComparison.OrdinalIgnoreCase))
        {
            throw AppException.BusinessRule(
                "payment.webhook_not_configured",
                "Stripe webhook secret is not configured. Set STRIPE_WEBHOOK_SECRET in .env.");
        }

        if (string.IsNullOrWhiteSpace(signatureHeader))
        {
            throw AppException.Validation("payment.missing_signature", "Missing Stripe-Signature header.");
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                rawBody,
                signatureHeader,
                options.WebhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (StripeException)
        {
            throw AppException.Validation("payment.invalid_signature", "Invalid Stripe webhook signature.");
        }

        return stripeEvent.Type switch
        {
            EventTypes.CheckoutSessionCompleted => ParseSessionEvent(stripeEvent, PaymentWebhookOutcome.Succeeded),
            EventTypes.CheckoutSessionAsyncPaymentSucceeded => ParseSessionEvent(stripeEvent, PaymentWebhookOutcome.Succeeded),
            EventTypes.CheckoutSessionAsyncPaymentFailed => ParseSessionEvent(stripeEvent, PaymentWebhookOutcome.Failed),
            EventTypes.CheckoutSessionExpired => ParseSessionEvent(stripeEvent, PaymentWebhookOutcome.Expired),
            EventTypes.PaymentIntentPaymentFailed => ParsePaymentIntentEvent(stripeEvent, PaymentWebhookOutcome.Failed),
            _ => new VerifiedPaymentWebhook(
                stripeEvent.Id,
                stripeEvent.Type,
                PaymentWebhookOutcome.Ignored,
                null,
                null,
                null,
                null,
                null),
        };
    }

    private static VerifiedPaymentWebhook ParseSessionEvent(Event stripeEvent, PaymentWebhookOutcome outcome)
    {
        var session = stripeEvent.Data.Object as Session;
        var effectiveOutcome = outcome;

        // Only treat checkout.session.completed as Succeeded when Stripe reports payment_status == "paid".
        if (stripeEvent.Type == EventTypes.CheckoutSessionCompleted &&
            !string.Equals(session?.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
        {
            effectiveOutcome = PaymentWebhookOutcome.Ignored;
        }

        return new VerifiedPaymentWebhook(
            stripeEvent.Id,
            stripeEvent.Type,
            effectiveOutcome,
            session?.Id,
            session?.PaymentIntentId,
            TryParseOrderId(session?.Metadata),
            session?.AmountTotal is { } minor ? minor / 100m : null,
            session?.Currency?.ToUpperInvariant());
    }

    private static VerifiedPaymentWebhook ParsePaymentIntentEvent(Event stripeEvent, PaymentWebhookOutcome outcome)
    {
        var intent = stripeEvent.Data.Object as PaymentIntent;
        return new VerifiedPaymentWebhook(
            stripeEvent.Id,
            stripeEvent.Type,
            outcome,
            null,
            intent?.Id,
            TryParseOrderId(intent?.Metadata),
            intent?.Amount > 0 ? intent.Amount / 100m : null,
            intent?.Currency?.ToUpperInvariant());
    }

    private static long? TryParseOrderId(Dictionary<string, string>? metadata) =>
        metadata is not null &&
        metadata.TryGetValue("orderId", out var raw) &&
        long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;

    private static long ToMinorUnits(decimal amount) =>
        (long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);

    private void EnsureSecretKeyConfigured()
    {
        if (string.IsNullOrWhiteSpace(options.SecretKey) ||
            options.SecretKey.Equals("sk_test_xxx", StringComparison.OrdinalIgnoreCase))
        {
            throw AppException.BusinessRule(
                "payment.stripe_not_configured",
                "Stripe Test Mode secret key is not configured. Set STRIPE_SECRET_KEY in .env.");
        }

        if (!options.SecretKey.StartsWith("sk_test_", StringComparison.OrdinalIgnoreCase))
        {
            throw AppException.BusinessRule(
                "payment.live_key_forbidden",
                "Only Stripe Test Mode keys (sk_test_*) are permitted.");
        }
    }
}
