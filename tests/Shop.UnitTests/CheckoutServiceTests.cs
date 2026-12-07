using Shop.Contracts.Cart;
using Shop.Contracts.Catalog;
using Shop.Modules.Checkout.Application;

namespace Shop.UnitTests;

public sealed class CheckoutServiceTests
{
    [Fact]
    public async Task Iniciar_avisa_si_cambio_el_precio_y_bloquea_confirmacion()
    {
        var productId = Guid.NewGuid();
        var cartReader = new FakeCartReader(new CartSnapshot(
            Guid.NewGuid(),
            "token-prueba",
            [new CartLineSnapshot(Guid.NewGuid(), productId, "Producto", 10m, 2, 20m)],
            20m));
        var productReader = new FakeProductReader(new ProductSummary(
            productId,
            "Producto",
            "producto",
            12m,
            10,
            true));
        var service = CrearServicio(cartReader, productReader);

        var result = await service.IniciarAsync("token-prueba");

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.CanConfirm);
        Assert.Contains("cambió", result.Value.Warnings.Single());
        Assert.Equal(24m, result.Value.Total);
    }

    [Fact]
    public async Task Iniciar_avisa_si_el_stock_actual_es_insuficiente()
    {
        var productId = Guid.NewGuid();
        var cartReader = new FakeCartReader(new CartSnapshot(
            Guid.NewGuid(),
            "token-prueba",
            [new CartLineSnapshot(Guid.NewGuid(), productId, "Producto", 10m, 3, 30m)],
            30m));
        var productReader = new FakeProductReader(new ProductSummary(
            productId,
            "Producto",
            "producto",
            10m,
            2,
            true));
        var service = CrearServicio(cartReader, productReader);

        var result = await service.IniciarAsync("token-prueba");

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.CanConfirm);
        Assert.Contains("Solo quedan 2", result.Value.Warnings.Single());
    }

    [Fact]
    public async Task Confirmar_rechaza_si_el_precio_cambio_desde_el_carrito()
    {
        var productId = Guid.NewGuid();
        var cartReader = new FakeCartReader(new CartSnapshot(
            Guid.NewGuid(),
            "token-prueba",
            [new CartLineSnapshot(Guid.NewGuid(), productId, "Producto", 10m, 1, 10m)],
            10m));
        var productReader = new FakeProductReader(new ProductSummary(
            productId,
            "Producto",
            "producto",
            11m,
            10,
            true));
        var service = CrearServicio(cartReader, productReader);

        var result = await service.ConfirmarAsync("token-prueba", new ShippingAddressForm());

        Assert.True(result.IsFailure);
        Assert.Contains("precios", result.Error);
    }

    private static CheckoutService CrearServicio(
        ICartReader cartReader,
        IProductReader productReader) =>
        new(
            cartReader,
            null!,
            productReader,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);

    private sealed class FakeCartReader(CartSnapshot snapshot) : ICartReader
    {
        public Task<CartSnapshot> GetAsync(
            string cartToken,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(snapshot);
    }

    private sealed class FakeProductReader(ProductSummary? product) : IProductReader
    {
        public Task<ProductSummary?> GetByIdAsync(
            Guid productId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(product?.Id == productId ? product : null);

        public Task<ProductSummary?> GetBySlugAsync(
            string slug,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(product?.Slug == slug ? product : null);
    }
}
