using Microsoft.Extensions.Options;
using Shop.BuildingBlocks.Events;
using Shop.Contracts.Catalog;
using Shop.Contracts.Orders;
using Shop.Contracts.Payments;
using Shop.Modules.Checkout.Application;

namespace Shop.UnitTests;

public sealed class CheckoutPaymentTests
{
    [Fact]
    public async Task Crear_pago_convierte_a_usd_y_fija_la_tasa_en_el_pedido()
    {
        var pedido = CrearPedido(totalHnl: 255m);
        var lector = new FakeOrderStore(pedido);
        var paypal = new FakePayPalGateway();
        var servicio = CrearServicio(
            lector,
            lector,
            paypal,
            new ExchangeRateOptions { ExchangeRateHnlPerUsd = 25.5m },
            new FakeEventBus());

        var result = await servicio.CrearOrdenPaypalAsync(pedido.Number, "token-prueba");

        Assert.True(result.Success);
        Assert.Equal(10m, result.AmountUsd);
        Assert.Equal(25.5m, result.ExchangeRateHnlPerUsd);
        Assert.Equal("paypal-order-1", result.OrderId);
        Assert.Equal(10m, lector.Pedido.PaypalAmountUsd);
        Assert.Equal(25.5m, lector.Pedido.ExchangeRateHnlPerUsd);

        // El reintento conserva el snapshot aunque cambie la tasa de configuración.
        var retryService = CrearServicio(
            lector,
            lector,
            paypal,
            new ExchangeRateOptions { ExchangeRateHnlPerUsd = 30m },
            new FakeEventBus());
        var retry = await retryService.CrearOrdenPaypalAsync(pedido.Number, "token-prueba");

        Assert.True(retry.Success);
        Assert.Equal(10m, retry.AmountUsd);
        Assert.Equal(25.5m, retry.ExchangeRateHnlPerUsd);
        Assert.Equal(1, paypal.CreateCount);
    }

    [Fact]
    public async Task Capturar_pago_valida_monto_y_marca_pedido_pagado()
    {
        var pedido = CrearPedido(
            totalHnl: 255m,
            paypalOrderId: "paypal-order-1",
            rate: 25.5m,
            amountUsd: 10m);
        var lector = new FakeOrderStore(pedido);
        var paypal = new FakePayPalGateway
        {
            Capture = new PayPalCapture(
                "paypal-order-1",
                "COMPLETED",
                "capture-1",
                "USD",
                10m)
        };
        var events = new FakeEventBus();
        var servicio = CrearServicio(
            lector,
            lector,
            paypal,
            new ExchangeRateOptions { ExchangeRateHnlPerUsd = 25.5m },
            events);

        var result = await servicio.CapturarPagoPaypalAsync(
            pedido.Number,
            "token-prueba",
            "paypal-order-1");

        Assert.True(result.Success);
        Assert.Equal("capture-1", result.CaptureId);
        Assert.Equal("Pagado", lector.Pedido.Status);
        Assert.Equal("capture-1", lector.Pedido.PaymentReference);
        Assert.Equal(1, events.Published);
    }

    [Fact]
    public async Task Capturar_pago_rechaza_un_importe_distinto_al_congelado()
    {
        var pedido = CrearPedido(
            totalHnl: 255m,
            paypalOrderId: "paypal-order-1",
            rate: 25.5m,
            amountUsd: 10m);
        var lector = new FakeOrderStore(pedido);
        var paypal = new FakePayPalGateway
        {
            Capture = new PayPalCapture(
                "paypal-order-1",
                "COMPLETED",
                "capture-1",
                "USD",
                12m)
        };
        var servicio = CrearServicio(
            lector,
            lector,
            paypal,
            new ExchangeRateOptions { ExchangeRateHnlPerUsd = 25.5m },
            new FakeEventBus());

        var result = await servicio.CapturarPagoPaypalAsync(
            pedido.Number,
            "token-prueba",
            "paypal-order-1");

        Assert.False(result.Success);
        Assert.Contains("no coinciden", result.Message);
        Assert.Equal("PendienteDePago", lector.Pedido.Status);
    }

    [Fact]
    public async Task Captura_rechazada_deja_pedido_pendiente_y_permita_reintentar()
    {
        var pedido = CrearPedido(
            totalHnl: 255m,
            paypalOrderId: "paypal-order-1",
            rate: 25.5m,
            amountUsd: 10m);
        var lector = new FakeOrderStore(pedido);
        var paypal = new FakePayPalGateway
        {
            CaptureError = "El instrumento fue rechazado."
        };
        var servicio = CrearServicio(
            lector,
            lector,
            paypal,
            new ExchangeRateOptions { ExchangeRateHnlPerUsd = 30m },
            new FakeEventBus());

        var result = await servicio.CapturarPagoPaypalAsync(
            pedido.Number,
            "token-prueba",
            "paypal-order-1");
        var retry = await servicio.CrearOrdenPaypalAsync(pedido.Number, "token-prueba");

        Assert.False(result.Success);
        Assert.Equal("PendienteDePago", lector.Pedido.Status);
        Assert.True(retry.Success);
        Assert.Equal(10m, retry.AmountUsd);
        Assert.Equal(25.5m, retry.ExchangeRateHnlPerUsd);
        Assert.Equal(0, paypal.CreateCount);
    }

    [Fact]
    public async Task Captura_no_acepta_una_orden_de_paypal_distinta_a_la_asociada()
    {
        var pedido = CrearPedido(
            totalHnl: 255m,
            paypalOrderId: "paypal-order-1",
            rate: 25.5m,
            amountUsd: 10m);
        var lector = new FakeOrderStore(pedido);
        var paypal = new FakePayPalGateway();
        var servicio = CrearServicio(
            lector,
            lector,
            paypal,
            new ExchangeRateOptions { ExchangeRateHnlPerUsd = 25.5m },
            new FakeEventBus());

        var result = await servicio.CapturarPagoPaypalAsync(
            pedido.Number,
            "token-prueba",
            "paypal-order-ajena");

        Assert.False(result.Success);
        Assert.Equal(0, paypal.CaptureCount);
        Assert.Equal("PendienteDePago", lector.Pedido.Status);
    }

    [Fact]
    public void Sin_tasa_de_cambio_no_habilita_paypal()
    {
        var service = CrearServicio(
            new FakeOrderStore(CrearPedido(255m)),
            new FakeOrderStore(CrearPedido(255m)),
            new FakePayPalGateway { IsConfigured = false },
            new ExchangeRateOptions { ExchangeRateHnlPerUsd = 0 },
            new FakeEventBus());

        Assert.False(service.PayPalDisponible);
    }

    private static CheckoutService CrearServicio(
        IOrderReader lector,
        IOrderPaymentStore escritor,
        IPayPalGateway paypal,
        ExchangeRateOptions tasa,
        IIntegrationEventBus eventBus) =>
        new(
            null!,
            null!,
            null!,
            null!,
            null!,
            lector,
            escritor,
            paypal,
            Options.Create(tasa),
            null!,
            eventBus);

    private static OrderDetails CrearPedido(
        decimal totalHnl,
        string? paypalOrderId = null,
        decimal? rate = null,
        decimal? amountUsd = null) =>
        new(
            Guid.NewGuid(),
            "PED-0042",
            "PendienteDePago",
            new OrderAddressData(
                "Ana Compradora",
                "Calle 1",
                null,
                "Tegucigalpa",
                "11101",
                "Honduras",
                "+504 9999-0000"),
            [new OrderLineDetails(Guid.NewGuid(), "Producto", totalHnl, 1, totalHnl)],
            totalHnl,
            DateTime.UtcNow,
            paypalOrderId,
            rate,
            amountUsd,
            null);

    private sealed class FakeOrderStore(OrderDetails pedido) : IOrderReader, IOrderPaymentStore
    {
        public OrderDetails Pedido { get; private set; } = pedido;

        public Task<OrderDetails?> GetByNumberAsync(
            string number,
            string cartToken,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<OrderDetails?>(
                number == Pedido.Number && cartToken == "token-prueba" ? Pedido : null);

        public Task<bool> RegisterPayPalOrderAsync(
            string number,
            string cartToken,
            string paypalOrderId,
            decimal exchangeRateHnlPerUsd,
            decimal amountUsd,
            CancellationToken cancellationToken = default)
        {
            Pedido = Pedido with
            {
                PaypalOrderId = paypalOrderId,
                ExchangeRateHnlPerUsd = exchangeRateHnlPerUsd,
                PaypalAmountUsd = amountUsd
            };
            return Task.FromResult(true);
        }

        public Task<bool> MarkPaidAsync(
            string number,
            string cartToken,
            string paypalOrderId,
            string captureId,
            decimal amountUsd,
            string currency,
            CancellationToken cancellationToken = default)
        {
            Pedido = Pedido with
            {
                Status = "Pagado",
                PaymentReference = captureId
            };
            return Task.FromResult(true);
        }
    }

    private sealed class FakePayPalGateway : IPayPalGateway
    {
        public bool IsConfigured { get; init; } = true;
        public string ClientId => "sandbox-client-id";
        public int CreateCount { get; private set; }
        public int CaptureCount { get; private set; }
        public string? CaptureError { get; init; }
        public PayPalCapture Capture { get; init; } =
            new("paypal-order-1", "COMPLETED", "capture-1", "USD", 10m);

        public Task<PaymentGatewayResult<PayPalOrderCreated>> CreateOrderAsync(
            decimal amount,
            string currency,
            string referenceId,
            CancellationToken cancellationToken = default)
        {
            CreateCount++;
            Assert.Equal(10m, amount);
            Assert.Equal("USD", currency);
            return Task.FromResult(
                PaymentGatewayResult<PayPalOrderCreated>.Success(
                    new PayPalOrderCreated("paypal-order-1", "CREATED")));
        }

        public Task<PaymentGatewayResult<PayPalCapture>> CaptureOrderAsync(
            string orderId,
            CancellationToken cancellationToken = default)
        {
            CaptureCount++;
            return Task.FromResult(CaptureError is null
                ? PaymentGatewayResult<PayPalCapture>.Success(Capture)
                : PaymentGatewayResult<PayPalCapture>.Failure(CaptureError));
        }
    }

    private sealed class FakeEventBus : IIntegrationEventBus
    {
        public int Published { get; private set; }

        public Task PublishAsync<TEvent>(
            TEvent integrationEvent,
            CancellationToken cancellationToken = default)
        {
            Published++;
            return Task.CompletedTask;
        }
    }
}
