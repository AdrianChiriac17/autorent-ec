using Microsoft.Extensions.Configuration;

namespace AutoRent.Infrastructure.Email;

/// <summary>
/// SMTP settings (Mailtrap Sandbox or compatible SMTP relay) loaded from <c>Smtp:*</c> or root <c>.env</c> keys
/// (<c>SMTP_HOST</c>, <c>SMTP_PORT</c>, <c>SMTP_USERNAME</c>, <c>SMTP_PASSWORD</c>, <c>SMTP_FROM_EMAIL</c>).
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 2525;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = "noreply@autorent-craiova.local";
    public string FromName { get; set; } = "AutoRent Craiova";
    public bool EnableSsl { get; set; } = true;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) &&
        !string.IsNullOrWhiteSpace(Username) &&
        !string.IsNullOrWhiteSpace(Password);

    public static EmailOptions FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        var host = FirstNonEmpty(section["Host"], configuration["SMTP_HOST"]);
        var username = FirstNonEmpty(section["Username"], configuration["SMTP_USERNAME"]);
        var password = FirstNonEmpty(section["Password"], configuration["SMTP_PASSWORD"]);
        var fromEmail = FirstNonEmpty(section["FromEmail"], configuration["SMTP_FROM_EMAIL"], "noreply@autorent-craiova.local");
        var fromName = FirstNonEmpty(section["FromName"], configuration["SMTP_FROM_NAME"], "AutoRent Craiova");

        var portRaw = FirstNonEmpty(section["Port"], configuration["SMTP_PORT"]);
        var port = int.TryParse(portRaw, out var parsedPort) && parsedPort > 0 && parsedPort <= 65535
            ? parsedPort
            : 2525;

        var sslRaw = FirstNonEmpty(section["EnableSsl"], configuration["SMTP_ENABLE_SSL"]);
        var enableSsl = !bool.TryParse(sslRaw, out var parsedSsl) || parsedSsl;

        return new EmailOptions
        {
            Host = host,
            Port = port,
            Username = username,
            Password = password,
            FromEmail = fromEmail,
            FromName = fromName,
            EnableSsl = enableSsl,
        };
    }

    private static string FirstNonEmpty(params string?[] candidates) =>
        candidates.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s))?.Trim() ?? string.Empty;
}
