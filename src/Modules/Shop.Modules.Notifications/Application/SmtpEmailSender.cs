using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Shop.Contracts.Notifications;
using Shop.Modules.Notifications.Infrastructure;

namespace Shop.Modules.Notifications.Application;

public sealed class SmtpEmailSender(
    IOptions<EmailOptions> options,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions emailOptions = options.Value;

    public bool IsConfigured => emailOptions.IsConfigured;

    public async Task<bool> SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            logger.LogWarning(
                "No se envió el email a {Destinatario} porque el servidor SMTP no está configurado.",
                message.To);
            return false;
        }

        if (!System.Net.Mail.MailAddress.TryCreate(message.To, out _))
        {
            logger.LogWarning(
                "No se envió el email porque la dirección {Destinatario} no es válida.",
                message.To);
            return false;
        }

        try
        {
            var mime = new MimeMessage();
            mime.From.Add(new MailboxAddress(emailOptions.FromName, emailOptions.From));
            mime.To.Add(MailboxAddress.Parse(message.To));
            mime.Subject = message.Subject;
            mime.Body = message.IsHtml
                ? new TextPart("html") { Text = message.Body }
                : new TextPart("plain") { Text = message.Body };

            using var client = new MailKit.Net.Smtp.SmtpClient();
            var socketOptions = emailOptions.AllowInsecure
                ? SecureSocketOptions.None
                : emailOptions.UseSsl
                    ? SecureSocketOptions.StartTls
                    : SecureSocketOptions.Auto;

            await client.ConnectAsync(
                emailOptions.Host,
                emailOptions.Port,
                socketOptions,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(emailOptions.UserName))
            {
                await client.AuthenticateAsync(
                    emailOptions.UserName,
                    emailOptions.Password,
                    cancellationToken);
            }

            await IMailTransportExtensions.SendAsync(client, mime, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            logger.LogInformation("Email enviado a {Destinatario}: {Asunto}.", message.To, message.Subject);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "No se pudo enviar el email a {Destinatario} mediante {Servidor}:{Puerto}.",
                message.To,
                emailOptions.Host,
                emailOptions.Port);
            return false;
        }
    }
}
