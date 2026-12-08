using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shop.BuildingBlocks.Events;
using Shop.Contracts.Notifications;
using Shop.Contracts.Payments;
using Shop.Modules.Notifications.Application;
using Shop.Modules.Notifications.Infrastructure;

namespace Shop.Modules.Notifications;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));

        services.TryAddSingleton<IEmailQueue, EmailQueue>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<OrderPaidEmailHandler>();
        services.AddHostedService<EmailSenderWorker>();

        // El bus de eventos es singleton y se construye una sola vez. El manejador
        // de notificaciones también es singleton para poder resolverlo desde el
        // proveedor raíz sin crear un ámbito por publicación.
        services.AddSingleton<InMemoryIntegrationEventBus>(provider =>
        {
            var bus = new InMemoryIntegrationEventBus(provider);
            bus.Register<OrderPaid, OrderPaidEmailHandler>(provider =>
                provider.GetRequiredService<OrderPaidEmailHandler>());
            return bus;
        });

        return services;
    }
}
