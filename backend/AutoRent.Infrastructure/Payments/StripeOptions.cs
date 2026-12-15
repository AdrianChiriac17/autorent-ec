using Microsoft.Extensions.Configuration;

namespace AutoRent.Infrastructure.Payments;

/// <summary>
/// Stripe Test Mode configuration loaded from <c>Stripe:*</c> or the root <c>.env</c> keys
/// (<c>STRIPE_SECRET_KEY</c>, <c>STRIPE_WEBHOOK_SECRET</c>). Live keys are rejected.
/// </summary>
public sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    public string SecretKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
    public int HoldMinutes { get; set; } = 15;

    public static StripeOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        var secretKey = FirstNonEmpty(section["SecretKey"], configuration["STRIPE_SECRET_KEY"]);
        var webhookSecret = FirstNonEmpty(section["WebhookSecret"], configuration["STRIPE_WEBHOOK_SECRET"]);

        var corsFirstOrigin = (configuration["Cors:AllowedOrigins"] ?? string.Empty)
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();

        var frontendBaseUrl = FirstNonEmpty(
            section["FrontendBaseUrl"],
            configuration["STRIPE_FRONTEND_BASE_URL"],
            corsFirstOrigin,
            "http://localhost:5173").TrimEnd('/');

        var holdMinutes = section.GetValue("HoldMinutes", 15);
        if (holdMinutes < 5 || holdMinutes > 120)
        {
            holdMinutes = 15;
        }

        if (secretKey.StartsWith("sk_live_", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Live Stripe keys (sk_live_*) are forbidden in AutoRent. Use Stripe Test Mode keys (sk_test_*) only.");
        }

        return new StripeOptions
        {
            SecretKey = secretKey,
            WebhookSecret = webhookSecret,
            FrontendBaseUrl = frontendBaseUrl,
            HoldMinutes = holdMinutes,
        };
    }

    private static string FirstNonEmpty(params string?[] candidates) =>
        candidates.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s))?.Trim() ?? string.Empty;
}
