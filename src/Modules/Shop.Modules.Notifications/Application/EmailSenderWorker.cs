using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shop.Contracts.Notifications;

namespace Shop.Modules.Notifications.Application;

public sealed class EmailSenderWorker(
    IEmailQueue cola,
    IEmailSender sender,
    ILogger<EmailSenderWorker> logger) : BackgroundService
{
    private const int MaximoIntentos = 3;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var lote = cola.DequeueAll();
            if (lote.Count == 0)
            {
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                continue;
            }

            foreach (var mensaje in lote)
            {
                await EnviarConReintentosAsync(mensaje, stoppingToken);
            }
        }
    }

    private async Task EnviarConReintentosAsync(
        EmailMessage mensaje,
        CancellationToken cancellationToken)
    {
        for (var intento = 1; intento <= MaximoIntentos; intento++)
        {
            try
            {
                var enviado = await sender.SendAsync(mensaje, cancellationToken);
                if (enviado)
                {
                    return;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "Intento {Intento} de envío del email a {Destinatario} falló.",
                    intento,
                    mensaje.To);
            }

            if (intento < MaximoIntentos)
            {
                await Task.Delay(TimeSpan.FromSeconds(2 * intento), cancellationToken);
            }
        }

        logger.LogError(
            "Se agotaron los intentos de envío del email a {Destinatario}. El pedido no se modifica.",
            mensaje.To);
    }
}
