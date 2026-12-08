using Shop.Contracts.Notifications;
using Shop.Contracts.Payments;
using Shop.Modules.Notifications.Application;
using Shop.Modules.Notifications.Infrastructure;

namespace Shop.UnitTests;

public sealed class NotificationEmailTests
{
    [Fact]
    public void El_email_de_confirmacion_incluye_los_datos_del_pedido()
    {
        var mensaje = OrderConfirmationEmailFactory.Create(CrearDetalles());

        Assert.Equal("cliente@shop.local", mensaje.To);
        Assert.Contains("PED-0042", mensaje.Subject);
        Assert.Contains("Ana Compradora", mensaje.Body);
        Assert.Contains("PED-0042", mensaje.Body);
        Assert.Contains("Pagado", mensaje.Body);
        Assert.Contains("Teclado mecánico", mensaje.Body);
        Assert.Contains("Calle Principal 123", mensaje.Body);
        Assert.Contains("Tegucigalpa", mensaje.Body);
        Assert.False(mensaje.IsHtml);
    }

    [Fact]
    public void El_email_incluye_el_importe_en_dolares_cuando_existe()
    {
        var mensaje = OrderConfirmationEmailFactory.Create(
            CrearDetalles() with { TotalUsd = 2.26m });

        Assert.Contains("2.26", mensaje.Body);
    }

    [Fact]
    public void El_email_omite_el_importe_en_dolares_cuando_no_existe()
    {
        var mensaje = OrderConfirmationEmailFactory.Create(
            CrearDetalles() with { TotalUsd = null });

        Assert.DoesNotContain("Importe cobrado en dólares", mensaje.Body);
    }

    [Fact]
    public void El_destinatario_usa_el_correo_del_pedido()
    {
        var detalles = OrderConfirmationDetailsFactory.Create(CrearEvento());

        Assert.Equal("cliente@shop.local", detalles.Email);
        Assert.Single(detalles.Lines);
        Assert.Equal("Teclado mecánico", detalles.Lines[0].ProductName);
        Assert.Equal(2, detalles.Lines[0].Quantity);
        Assert.Equal(30m, detalles.Lines[0].Total);
    }

    [Fact]
    public void La_cola_entrega_los_mensajes_en_el_orden_encolado()
    {
        var cola = new EmailQueue();
        cola.Enqueue(new EmailMessage("a@shop.local", "Uno", "cuerpo"));
        cola.Enqueue(new EmailMessage("b@shop.local", "Dos", "cuerpo"));

        var lote = cola.DequeueAll();

        Assert.Equal(2, lote.Count);
        Assert.Equal("Uno", lote.First().Subject);
        Assert.Empty(cola.DequeueAll());
    }

    [Fact]
    public void El_remitente_se_considera_configurado_solo_con_host_y_origen()
    {
        Assert.False(new EmailOptions().IsConfigured);
        Assert.False(new EmailOptions { Host = "smtp.shop.local" }.IsConfigured);
        Assert.False(new EmailOptions { From = "tienda@shop.local" }.IsConfigured);
        Assert.True(new EmailOptions { Host = "smtp.shop.local", From = "tienda@shop.local" }.IsConfigured);
    }

    private static OrderConfirmationDetails CrearDetalles() =>
        OrderConfirmationDetailsFactory.Create(CrearEvento());

    private static OrderPaid CrearEvento() =>
        new(
            Guid.NewGuid(),
            "PED-0042",
            "CAPTURE-1",
            2.26m,
            new DateTime(2026, 12, 8, 15, 0, 0, DateTimeKind.Utc),
            "Ana Compradora",
            "cliente@shop.local",
            new DateTime(2026, 12, 8, 14, 30, 0, DateTimeKind.Utc),
            "Pagado",
            59.90m,
            [new OrderPaidLine("Teclado mecánico", 2, 15m, 30m)],
            "Ana Compradora" + Environment.NewLine +
            "Calle Principal 123" + Environment.NewLine +
            "Tegucigalpa, 11101" + Environment.NewLine +
            "Honduras");
}
