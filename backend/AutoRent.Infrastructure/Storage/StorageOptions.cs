using Microsoft.Extensions.Configuration;

namespace AutoRent.Infrastructure.Storage;

public sealed class StorageOptions
{
    public const string DefaultBucket = "car-images";
    public const string DefaultLocalRoot = "wwwroot/uploads";

    public string SupabaseUrl { get; init; } = string.Empty;
    public string SupabaseSecretKey { get; init; } = string.Empty;
    public string SupabaseBucket { get; init; } = DefaultBucket;
    public string LocalRoot { get; init; } = DefaultLocalRoot;

    public bool IsSupabaseConfigured =>
        !string.IsNullOrWhiteSpace(SupabaseUrl) &&
        !string.IsNullOrWhiteSpace(SupabaseSecretKey) &&
        !IsPlaceholder(SupabaseUrl) &&
        !IsPlaceholder(SupabaseSecretKey);

    public static StorageOptions FromConfiguration(IConfiguration configuration)
    {
        var url = (configuration["Supabase:Url"]
            ?? configuration["SUPABASE_URL"]
            ?? string.Empty).Trim().TrimEnd('/');

        var secretKey = (configuration["Supabase:SecretKey"]
            ?? configuration["SUPABASE_SECRET_KEY"]
            ?? configuration["SUPABASE_SERVICE_ROLE_KEY"]
            ?? string.Empty).Trim();

        if (!string.IsNullOrEmpty(secretKey) &&
            secretKey.StartsWith("sb_publishable_", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "SUPABASE_SECRET_KEY must be a server-side secret key (sb_secret_* or service_role), never a publishable key.");
        }

        if (!string.IsNullOrEmpty(url) && !IsPlaceholder(url))
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed) ||
                (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp))
            {
                throw new InvalidOperationException(
                    "SUPABASE_URL must be an absolute http(s) URL (e.g. https://<project-ref>.supabase.co).");
            }
        }

        var bucket = (configuration["Supabase:StorageBucket"]
            ?? configuration["SUPABASE_STORAGE_BUCKET"]
            ?? DefaultBucket).Trim().Trim('/');
        if (string.IsNullOrWhiteSpace(bucket))
        {
            bucket = DefaultBucket;
        }

        var localRoot = (configuration["Storage:LocalRoot"] ?? DefaultLocalRoot).Trim();
        if (string.IsNullOrWhiteSpace(localRoot))
        {
            localRoot = DefaultLocalRoot;
        }

        return new StorageOptions
        {
            SupabaseUrl = url,
            SupabaseSecretKey = secretKey,
            SupabaseBucket = bucket,
            LocalRoot = localRoot,
        };
    }

    private static bool IsPlaceholder(string value) =>
        value.Contains("xxx", StringComparison.OrdinalIgnoreCase) ||
        value.Contains("your-project", StringComparison.OrdinalIgnoreCase) ||
        value.Contains("change-me", StringComparison.OrdinalIgnoreCase);
}
