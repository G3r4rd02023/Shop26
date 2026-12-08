using System.Collections.Concurrent;
using Shop.Contracts.Notifications;

namespace Shop.Modules.Notifications.Application;

public interface IEmailQueue
{
    void Enqueue(EmailMessage message);

    IReadOnlyCollection<EmailMessage> DequeueAll();
}

public sealed class EmailQueue : IEmailQueue
{
    private readonly ConcurrentQueue<EmailMessage> pendientes = new();

    public void Enqueue(EmailMessage message) => pendientes.Enqueue(message);

    public IReadOnlyCollection<EmailMessage> DequeueAll()
    {
        var lote = new List<EmailMessage>();
        while (pendientes.TryDequeue(out var mensaje))
        {
            lote.Add(mensaje);
        }

        return lote;
    }
}
