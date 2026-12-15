using AutoRent.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace AutoRent.Infrastructure.Email;

public sealed class NoOpEmailSender(ILogger<NoOpEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "SMTP not configured; skipping transactional email '{Subject}' to {Recipient}.",
                message.Subject,
                message.ToEmail);
        }

        return Task.CompletedTask;
    }
}
