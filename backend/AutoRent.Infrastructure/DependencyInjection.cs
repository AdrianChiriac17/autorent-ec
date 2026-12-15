using AutoRent.Application.Abstractions;
using AutoRent.Infrastructure.Authentication;
using AutoRent.Infrastructure.Email;
using AutoRent.Infrastructure.Payments;
using AutoRent.Infrastructure.Persistence;
using AutoRent.Infrastructure.Persistence.Seed;
using AutoRent.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AutoRent.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration, bool seedDevelopmentData)
    {
        var connectionString = configuration.GetConnectionString("AutoRent")
            ?? throw new InvalidOperationException(
                "Connection string 'AutoRent' is missing. Set ConnectionStrings__AutoRent (see .env.example).");

        var seed = seedDevelopmentData ? SeedOptions.FromConfiguration(configuration) : null;

        services.AddDbContextFactory<AutoRentDbContext>(options =>
            AutoRentDbOptions.Configure(options, connectionString, seed));
        services.AddScoped<IAutoRentDbContextProvider, AutoRentDbContextProvider>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var stripeOptions = StripeOptions.FromConfiguration(configuration);
        services.AddSingleton(stripeOptions);
        services.AddSingleton<IPaymentGateway, StripePaymentGateway>();

        var storageOptions = StorageOptions.FromConfiguration(configuration);
        services.AddSingleton(storageOptions);
        if (storageOptions.IsSupabaseConfigured)
        {
            services.AddSingleton<IImageStorage>(sp =>
            {
                var client = new HttpClient(new SocketsHttpHandler
                {
                    PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                })
                {
                    Timeout = TimeSpan.FromSeconds(30),
                };
                return new SupabaseImageStorage(client, sp.GetRequiredService<StorageOptions>());
            });
        }
        else
        {
            services.AddSingleton<IImageStorage, LocalImageStorage>();
        }

        var emailOptions = EmailOptions.FromConfiguration(configuration);
        services.AddSingleton(emailOptions);
        if (emailOptions.IsConfigured)
        {
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, NoOpEmailSender>();
        }

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        return services;
    }
}
