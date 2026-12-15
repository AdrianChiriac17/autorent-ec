using AutoRent.Application.Abstractions;
using AutoRent.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace AutoRent.IntegrationTests.Infrastructure;

/// <summary>
/// One real PostgreSQL 17 container and one API instance shared by every integration test.
/// The API applies the migration and the development seed on startup, exactly like local dev.
/// Requires Docker.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    // Generated per test run: no credentials or keys live in the repository.
    public string AdminPassword { get; } = NewSecret();
    public string UserPassword { get; } = NewSecret();
    public FakePaymentGateway PaymentGateway { get; } = new($"whsec_test_{NewSecret()}");
    public FakeEmailSender EmailSender { get; } = new();
    private readonly string _signingKey = NewSecret() + NewSecret();
    private readonly string _uploadsDir = Path.Combine(Path.GetTempPath(), $"autorent-it-uploads-{NewSecret()}");

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("autorent_tests")
        .Build();

    private WebApplicationFactory<Program> _factory = null!;

    public HttpClient CreateClient() => _factory.CreateClient();

    public IServiceScope CreateScope() => _factory.Services.CreateScope();

    public async Task<AutoRentDbContext> CreateDbContextAsync() =>
        await _factory.Services.GetRequiredService<IDbContextFactory<AutoRentDbContext>>().CreateDbContextAsync();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        // Program reads configuration before the host is built, so settings are passed as
        // environment variables. They also take precedence over any developer .env file.
        Environment.SetEnvironmentVariable("ConnectionStrings__AutoRent", _postgres.GetConnectionString());
        Environment.SetEnvironmentVariable("Jwt__Issuer", "autorent-api");
        Environment.SetEnvironmentVariable("Jwt__Audience", "autorent-web");
        Environment.SetEnvironmentVariable("Jwt__SigningKey", _signingKey);
        Environment.SetEnvironmentVariable("Seed__AdminPassword", AdminPassword);
        Environment.SetEnvironmentVariable("Seed__UserPassword", UserPassword);
        Environment.SetEnvironmentVariable("Database__MigrateOnStartup", "true");
        Environment.SetEnvironmentVariable("Database__SeedDevelopmentData", "true");
        Environment.SetEnvironmentVariable("RateLimiting__AuthPermitPerMinute", "10000");
        Environment.SetEnvironmentVariable("STRIPE_SECRET_KEY", $"sk_test_{NewSecret()}");
        Environment.SetEnvironmentVariable("STRIPE_WEBHOOK_SECRET", PaymentGateway.WebhookSecret);
        Environment.SetEnvironmentVariable("SUPABASE_URL", string.Empty);
        Environment.SetEnvironmentVariable("SUPABASE_SECRET_KEY", string.Empty);
        Environment.SetEnvironmentVariable("SMTP_HOST", string.Empty);
        Environment.SetEnvironmentVariable("SMTP_USERNAME", string.Empty);
        Environment.SetEnvironmentVariable("SMTP_PASSWORD", string.Empty);
        Environment.SetEnvironmentVariable("Storage__LocalRoot", _uploadsDir);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.ConfigureServices(services =>
            {
                services.RemoveAll<IPaymentGateway>();
                services.AddSingleton<IPaymentGateway>(PaymentGateway);
                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender>(EmailSender);
            });
        });
        _ = _factory.Server; // start the host now, so the migration runs once here
    }

    private static string NewSecret() => Guid.NewGuid().ToString("N");

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
        if (Directory.Exists(_uploadsDir))
        {
            Directory.Delete(_uploadsDir, recursive: true);
        }
    }
}

[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
