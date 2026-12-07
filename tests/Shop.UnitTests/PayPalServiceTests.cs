using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shop.Modules.Payments.Application;

namespace Shop.UnitTests;

public sealed class PayPalServiceTests
{
    [Fact]
    public async Task Crear_orden_obtiene_token_oauth_y_devuelve_id_de_paypal()
    {
        var factory = new FakeHttpClientFactory(
            """{"access_token":"token-prueba","expires_in":3600}""",
            """{"id":"PAYPAL-ORDER-1","status":"CREATED"}""");
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CrearServicio(factory, cache);

        var result = await service.CreateOrderAsync(10.25m, "USD", "PED-0001");

        Assert.True(result.IsSuccess);
        Assert.Equal("PAYPAL-ORDER-1", result.Value!.OrderId);
        Assert.Equal(2, factory.RequestCount);
    }

    [Fact]
    public async Task Capturar_orden_devuelve_importe_y_referencia_de_captura()
    {
        var factory = new FakeHttpClientFactory(
            """{"access_token":"token-prueba","expires_in":3600}""",
            """
            {
              "id":"PAYPAL-ORDER-1",
              "status":"COMPLETED",
              "purchase_units":[{
                "payments":{"captures":[{
                  "id":"CAPTURE-1",
                  "status":"COMPLETED",
                  "amount":{"currency_code":"USD","value":"10.25"}
                }]}
              }]
            }
            """);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CrearServicio(factory, cache);

        var result = await service.CaptureOrderAsync("PAYPAL-ORDER-1");

        Assert.True(result.IsSuccess);
        Assert.Equal("PAYPAL-ORDER-1", result.Value!.OrderId);
        Assert.Equal("CAPTURE-1", result.Value.CaptureId);
        Assert.Equal("USD", result.Value.Currency);
        Assert.Equal(10.25m, result.Value.Amount);
    }

    [Fact]
    public async Task Sin_credenciales_no_intenta_conectarse_a_paypal()
    {
        var factory = new FakeHttpClientFactory();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CrearServicio(factory, cache, new PayPalOptions());

        var result = await service.CreateOrderAsync(10m, "USD", "PED-0001");

        Assert.False(result.IsSuccess);
        Assert.Equal(0, factory.RequestCount);
    }

    private static PayPalService CrearServicio(
        FakeHttpClientFactory factory,
        IMemoryCache cache,
        PayPalOptions? options = null) =>
        new(
            factory,
            cache,
            new StaticOptionsMonitor<PayPalOptions>(options ?? new PayPalOptions
            {
                ClientId = "client-id",
                ClientSecret = "client-secret",
                Mode = "Sandbox",
                Currency = "USD"
            }),
            NullLogger<PayPalService>.Instance);

    private sealed class FakeHttpClientFactory(params string[] responses) : IHttpClientFactory
    {
        private readonly Queue<string> responseBodies = new(responses);
        public int RequestCount { get; private set; }

        public HttpClient CreateClient(string name) =>
            new(new FakeHandler(this), disposeHandler: true);

        private sealed class FakeHandler(FakeHttpClientFactory owner) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                owner.RequestCount++;
                var body = owner.responseBodies.Dequeue();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(body)
                });
            }
        }
    }

    private sealed class StaticOptionsMonitor<TOptions>(TOptions value) : IOptionsMonitor<TOptions>
    {
        public TOptions CurrentValue => value;
        public TOptions Get(string? name) => value;
        public IDisposable? OnChange(Action<TOptions, string?> listener) => null;
    }
}
