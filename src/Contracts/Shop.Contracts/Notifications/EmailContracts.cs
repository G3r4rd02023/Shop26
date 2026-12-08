namespace Shop.Contracts.Notifications;

public sealed record EmailMessage(
    string To,
    string Subject,
    string Body,
    bool IsHtml = false);

public interface IEmailSender
{
    bool IsConfigured { get; }

    Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
