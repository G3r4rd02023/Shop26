using Microsoft.Extensions.Logging.Abstractions;
using Shop.Contracts.Payments;
using Shop.Modules.Notifications.Application;

namespace Shop.UnitTests;

public sealed class OrderPaidEmailHandlerTests
{
    [Fact]
    public async Task El_manejador_encola_el_email_con_el_pedido_pagado()
    {
        var cola = new EmailQueue();
        var manejador = new OrderPaidEmailHandler(cola, NullLogger<OrderPaidEmailHandler>.Instance);

        await manejador.HandleAsync(CrearEventoPaid());

        var lote = cola.DequeueAll();
        var mensaje = Assert.Single(lote);
        Assert.Equal("cliente.prueba@shop.local", mensaje.To);
        Assert.Contains("PED-0005", mensaje.Subject);
        Assert.Contains("PED-0005", mensaje.Body);
        Assert.Contains("Teclado mecánico compacto", mensaje.Body);
        Assert.Contains("89.00", mensaje.Body);
    }

    [Fact]
    public async Task El_manejador_omite_el_email_sin_direccion_de_correo()
    {
        var cola = new EmailQueue();
        var manejador = new OrderPaidEmailHandler(cola, NullLogger<OrderPaidEmailHandler>.Instance);

        await manejador.HandleAsync(CrearEventoPaid() with { Email = null });

        Assert.Empty(cola.DequeueAll());
    }

    private static OrderPaid CrearEventoPaid() =>
        new(
            Guid.NewGuid(),
            "PED-0005",
            "CAPTURE-1",
            3.38m,
            new DateTime(2026, 12, 8, 16, 30, 0, DateTimeKind.Utc),
            "Ana Compradora",
            "cliente.prueba@shop.local",
            new DateTime(2026, 12, 8, 16, 25, 0, DateTimeKind.Utc),
            "Pagado",
            89.00m,
            [new OrderPaidLine("Teclado mecánico compacto", 1, 89.00m, 89.00m)],
            "Ana Compradora" + Environment.NewLine +
            "Calle Principal 123" + Environment.NewLine +
            "Tegucigalpa, 11101" + Environment.NewLine +
            "Honduras");
}
