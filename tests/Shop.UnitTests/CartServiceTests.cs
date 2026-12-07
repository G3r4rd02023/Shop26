using Microsoft.EntityFrameworkCore;
using Shop.BuildingBlocks.Events;
using Shop.Contracts.Catalog;
using Shop.Modules.Cart.Application;
using Shop.Modules.Cart.Infrastructure;

namespace Shop.UnitTests;

public sealed class CartServiceTests
{
    [Fact]
    public async Task Añadir_producto_guarda_snapshot_del_precio()
    {
        var factory = CreateFactory();
        var product = new ProductSummary(
            Guid.NewGuid(),
            "Producto de prueba",
            "producto-prueba",
            19.99m,
            10,
            true);
        var service = new CartService(
            factory,
            new FakeProductReader(product),
            new FakeEventBus());

        var result = await service.AddAsync("token-prueba", product.Id, 2);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(19.99m, result.Value!.Lines.Single().UnitPrice);
        Assert.Equal(39.98m, result.Value.Total);
    }

    [Fact]
    public async Task Añadir_cantidad_superior_al_stock_devuelve_error()
    {
        var factory = CreateFactory();
        var product = new ProductSummary(
            Guid.NewGuid(),
            "Producto limitado",
            "producto-limitado",
            10m,
            2,
            true);
        var service = new CartService(
            factory,
            new FakeProductReader(product),
            new FakeEventBus());

        var result = await service.AddAsync("token-prueba", product.Id, 3);

        Assert.True(result.IsFailure);
        Assert.Contains("disponibles", result.Error);
    }

    [Fact]
    public async Task Actualizar_cantidad_rechaza_valores_fuera_del_limite()
    {
        var factory = CreateFactory();
        var product = new ProductSummary(
            Guid.NewGuid(),
            "Producto",
            "producto",
            10m,
            10,
            true);
        var service = new CartService(
            factory,
            new FakeProductReader(product),
            new FakeEventBus());

        var added = await service.AddAsync("token-prueba", product.Id, 1);
        var lineId = added.Value!.Lines.Single().Id;
        var result = await service.UpdateQuantityAsync("token-prueba", lineId, 100);

        Assert.True(result.IsFailure);
        Assert.Contains("entre 1 y 99", result.Error);
    }

    [Fact]
    public async Task Eliminar_linea_la_quita_del_carrito()
    {
        var factory = CreateFactory();
        var product = new ProductSummary(
            Guid.NewGuid(),
            "Producto",
            "producto",
            10m,
            10,
            true);
        var service = new CartService(
            factory,
            new FakeProductReader(product),
            new FakeEventBus());

        var added = await service.AddAsync("token-prueba", product.Id, 2);
        var lineId = added.Value!.Lines.Single().Id;
        var result = await service.RemoveAsync("token-prueba", lineId);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Lines);
        Assert.Equal(0m, result.Value.Total);
    }

    [Fact]
    public async Task Consultas_concurrentes_no_comparten_contexto()
    {
        var factory = CreateFactory();
        var product = new ProductSummary(
            Guid.NewGuid(),
            "Producto",
            "producto",
            10m,
            10,
            true);
        var service = new CartService(
            factory,
            new FakeProductReader(product),
            new FakeEventBus());

        await service.AddAsync("token-prueba", product.Id, 1);

        var results = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => service.GetViewAsync("token-prueba")));

        Assert.All(results, cart => Assert.Single(cart.Lines));
    }

    [Fact]
    public async Task Añadir_segunda_linea_persiste_ambas_lineas()
    {
        var factory = CreateFactory();
        var primerProducto = new ProductSummary(
            Guid.NewGuid(),
            "Primer producto",
            "primer-producto",
            10m,
            10,
            true);
        var segundoProducto = new ProductSummary(
            Guid.NewGuid(),
            "Segundo producto",
            "segundo-producto",
            20m,
            10,
            true);
        var service = new CartService(
            factory,
            new FakeProductReader(primerProducto, segundoProducto),
            new FakeEventBus());

        await service.AddAsync("token-prueba", primerProducto.Id, 1);
        await service.AddAsync("token-prueba", segundoProducto.Id, 1);

        var cart = await service.GetViewAsync("token-prueba");

        Assert.Equal(2, cart.Lines.Count);
        Assert.Equal(30m, cart.Total);
    }

    private static TestCartDbContextFactory CreateFactory()
    {
        var options = new DbContextOptionsBuilder<CartDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new TestCartDbContextFactory(options);
    }

    private sealed class TestCartDbContextFactory(DbContextOptions<CartDbContext> options)
        : IDbContextFactory<CartDbContext>
    {
        public CartDbContext CreateDbContext() => new(options);

        public Task<CartDbContext> CreateDbContextAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }

    private sealed class FakeProductReader(params ProductSummary[] products) : IProductReader
    {
        public Task<ProductSummary?> GetByIdAsync(
            Guid productId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(products.SingleOrDefault(product => product.Id == productId));

        public Task<ProductSummary?> GetBySlugAsync(
            string slug,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(products.SingleOrDefault(product => product.Slug == slug));
    }

    private sealed class FakeEventBus : IIntegrationEventBus
    {
        public Task PublishAsync<TEvent>(
            TEvent integrationEvent,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
