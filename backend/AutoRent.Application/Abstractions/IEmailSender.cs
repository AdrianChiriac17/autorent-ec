namespace AutoRent.Application.Abstractions;

public sealed record EmailMessage(
    string ToEmail,
    string ToName,
    string Subject,
    string PlainTextBody,
    string? HtmlBody = null);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}
