using AutoRent.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;

namespace AutoRent.Infrastructure.Persistence.Seed;

/// <summary>
/// Passwords and optional public image CDN base URL for the development seed.
/// Passwords come from configuration (<c>Seed__AdminPassword</c> / <c>Seed__UserPassword</c> in .env)
/// and are never stored in source control.
/// </summary>
public sealed record SeedOptions(
    string AdminPassword,
    string UserPassword,
    string? SeedImageBaseUrl = null)
{
    public const string AdminEmail = "admin@autorent.local";

    public static SeedOptions FromConfiguration(IConfiguration configuration)
    {
        var storage = StorageOptions.FromConfiguration(configuration);
        var imageBaseUrl = storage.IsSupabaseConfigured
            ? $"{storage.SupabaseUrl}/storage/v1/object/public/{storage.SupabaseBucket}/seed"
            : null;

        return new SeedOptions(
            Require(configuration, "Seed:AdminPassword"),
            Require(configuration, "Seed:UserPassword"),
            imageBaseUrl);
    }

    private static string Require(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        return string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException(
                $"'{key}' is required when Database:SeedDevelopmentData is on. Set {key.Replace(":", "__", StringComparison.Ordinal)} in .env (see .env.example).")
            : value;
    }
}
