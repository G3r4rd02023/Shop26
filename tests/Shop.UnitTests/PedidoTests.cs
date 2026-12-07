using Shop.Modules.Orders.Domain.Entities;
using Shop.Modules.Orders.Domain.ValueObjects;

namespace Shop.UnitTests;

public sealed class PedidoTests
{
    [Fact]
    public void Pedido_nuevo_inicia_pendiente_de_pago()
    {
        var pedido = CrearPedido();

        Assert.Equal(EstadoPedido.PendienteDePago, pedido.Estado);
        Assert.Equal(20m, pedido.Total);
        Assert.Equal("usuario-prueba", pedido.UserId);
    }

    [Fact]
    public void Pedido_pagado_puede_avanzar_a_enviado_y_entregado()
    {
        var pedido = CrearPedido();

        pedido.RegistrarOrdenPaypal("paypal-123", 25m, 4m);
        pedido.MarcarPagado("paypal-123", "capture-123", 4m, "USD");
        pedido.MarcarEnviado();
        pedido.MarcarEntregado();

        Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
    }

    [Fact]
    public void Pedido_cancelado_no_puede_marcarse_como_enviado()
    {
        var pedido = CrearPedido();
        pedido.Cancelar();

        Assert.Throws<InvalidOperationException>(pedido.MarcarEnviado);
    }

    [Fact]
    public void Pedido_pendiente_no_puede_marcarse_como_enviado()
    {
        var pedido = CrearPedido();

        Assert.Throws<InvalidOperationException>(pedido.MarcarEnviado);
    }

    [Fact]
    public void Pedido_conserva_tasa_y_monto_usd_del_primer_intento_de_pago()
    {
        var pedido = CrearPedido();

        pedido.RegistrarOrdenPaypal("paypal-1", 25.5m, 4m);

        Assert.Throws<InvalidOperationException>(
            () => pedido.RegistrarOrdenPaypal("paypal-2", 30m, 3.33m));
    }

    [Fact]
    public void Pedido_no_acepta_captura_con_moneda_o_importe_distinto()
    {
        var pedido = CrearPedido();
        pedido.RegistrarOrdenPaypal("paypal-1", 25m, 0.8m);

        Assert.Throws<InvalidOperationException>(
            () => pedido.MarcarPagado("paypal-1", "capture-1", 0.8m, "EUR"));
        Assert.Throws<InvalidOperationException>(
            () => pedido.MarcarPagado("paypal-1", "capture-1", 1m, "USD"));
        Assert.Equal(EstadoPedido.PendienteDePago, pedido.Estado);
    }

    private static Pedido CrearPedido() =>
        Pedido.Crear(
            "token-prueba",
            "usuario-prueba",
            DireccionEnvio.Crear(
                "Ana Compradora",
                "Calle Principal 123",
                null,
                "Tegucigalpa",
                "11101",
                "Honduras",
                "+504 9999-0000"),
            [LineaPedido.Crear(Guid.NewGuid(), "Producto de prueba", 10m, 2)]);
}
